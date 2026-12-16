using System.Diagnostics;
using System.Text.Json;
using AFKRaiders.Server.Domain;
using AFKRaiders.Server.Persistence;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

const string Confirmation = "RUN_SYNTHETIC_S1_LOAD";
var connectionString = Environment.GetEnvironmentVariable("AFK_LIVE_SQL_CONNECTION");
var cleanupOnly = args.Contains("--cleanup-only", StringComparer.Ordinal);
var confirmation = Value("--confirmation");
var runNamespace = Value("--namespace");
var raiderCount = Parse("raider-count", 200, minimum: 2, maximum: 500);
var windowMinutes = Parse("window-minutes", 30, minimum: 10, maximum: 60);
var seed = Parse("seed", 8675309, minimum: 1, maximum: int.MaxValue);
var expandedWorld = args.Contains("--expanded-world", StringComparer.OrdinalIgnoreCase);
var worldRaidCapacity = expandedWorld
    ? Parse("world-capacity", raiderCount, minimum: 2, maximum: 500)
    : RaidSimulation.MaxRaiders;

if (confirmation != Confirmation)
    throw new InvalidOperationException(
        $"Pass --confirmation {Confirmation}; the live load probe will not run otherwise.");
if (string.IsNullOrWhiteSpace(connectionString))
    throw new InvalidOperationException(
        "AFK_LIVE_SQL_CONNECTION is required.");
if (string.IsNullOrWhiteSpace(runNamespace)
    || runNamespace.Length > 96
    || !runNamespace.StartsWith("s1load-", StringComparison.Ordinal)
    || runNamespace.Any(character =>
        !char.IsLetterOrDigit(character) && character is not '-'))
    throw new InvalidOperationException(
        "The namespace must be the workflow-generated s1load-... identifier.");

var options = new DbContextOptionsBuilder<AfkDbContext>()
    .UseSqlServer(connectionString, sql =>
        sql.UseCompatibilityLevel(160))
    .Options;
var factory = new ProbeFactory(options);
var realAccountCountBefore = 0;
var cleanupNeeded = false;
var operationLatencies = new List<double>();
var throttlingEvents = 0;
var resultStatus = "failed";
try
{
    if (!cleanupOnly)
    {
        await using var database = factory.CreateDbContext();
            var schema = await database.StoreMetadata.AsNoTracking().SingleAsync();
            if (schema.SchemaVersion != "s6-5-v1")
                throw new InvalidOperationException(
                    $"Live schema '{schema.SchemaVersion}' is not s6-5-v1.");
            if (await database.WorldCheckpoints.AnyAsync(row => row.IsActive))
                throw new InvalidOperationException(
                    "A non-synthetic in-flight world exists; aborting the live load probe.");
            realAccountCountBefore = await database.Accounts.CountAsync(
                row => !row.RaiderId.StartsWith($"{runNamespace}-"));
            if (await IsNamespacePresentAsync(database, runNamespace))
                throw new InvalidOperationException(
                    $"Namespace '{runNamespace}' already contains rows.");
    }

    cleanupNeeded = true;
    if (!cleanupOnly)
    {
        var nextId = 0;
        var nextSeed = seed;
        var store = new SqlGameStateStore(
            factory, isolationNamespace: runNamespace);
        var coordinator = new RaidCoordinator(
            TimeProvider.System,
            null,
            null,
            null,
            fastPacing: false,
            nextSeed: () => nextSeed++,
            traderSeed: seed,
            nextId: () => $"{runNamespace}-raider-{++nextId:0000}",
            balanceExperimentArm: BalanceExperimentArm.Arm3Baseline,
            stateStore: store,
            liveRaiderCapacity: raiderCount,
            worldRaidCapacity: worldRaidCapacity);
        var enrolled = new List<EnrolledHandler>(raiderCount);
        for (var ordinal = 1; ordinal <= raiderCount; ordinal++)
        {
            var stopwatch = Stopwatch.StartNew();
            var handler = coordinator.EnrollHandler(
                $"raider-{900000 + ordinal:000000}");
            coordinator.ReadyUp(
                handler.AccessToken,
                new ReadyUpRequest($"{runNamespace}-ready-{ordinal:0000}"));
            stopwatch.Stop();
            operationLatencies.Add(stopwatch.Elapsed.TotalMilliseconds);
            enrolled.Add(handler);
        }

        var fixedWindow = Stopwatch.StartNew();
        var nextPulse = Stopwatch.StartNew();
        while (fixedWindow.Elapsed < TimeSpan.FromMinutes(windowMinutes))
        {
            var remainingToPulse = TimeSpan.FromSeconds(30) - nextPulse.Elapsed;
            if (remainingToPulse > TimeSpan.Zero)
                await Task.Delay(remainingToPulse);
            nextPulse.Restart();
            var stopwatch = Stopwatch.StartNew();
            try
            {
                coordinator.AdvanceRaids();
            }
            catch (SqlException exception)
                when (exception.Number is 10928 or 10929 or 10936)
            {
                throttlingEvents++;
                throw;
            }
            finally
            {
                stopwatch.Stop();
                operationLatencies.Add(stopwatch.Elapsed.TotalMilliseconds);
            }
        }
    }
    resultStatus = "completed";
}
finally
{
    if (cleanupNeeded || cleanupOnly)
    {
        await using (var manifestDatabase = factory.CreateDbContext())
        {
            var manifest = await CaptureManifestAsync(manifestDatabase, runNamespace);
            await File.WriteAllTextAsync(
                "live-s1-manifest.json",
                JsonSerializer.Serialize(
                    manifest, new JsonSerializerOptions { WriteIndented = true }));
        }
        await CleanupNamespaceAsync(factory, runNamespace);
    }
}

await using (var database = factory.CreateDbContext())
{
    if (!cleanupOnly)
    {
        var realAccountCountAfter = await database.Accounts.CountAsync(
            row => !row.RaiderId.StartsWith($"{runNamespace}-"));
        if (realAccountCountBefore != realAccountCountAfter)
            throw new InvalidOperationException(
                "The synthetic run changed the real-account count.");
    }
    if (await IsNamespacePresentAsync(database, runNamespace))
        throw new InvalidOperationException(
            "Synthetic namespace cleanup left residual rows.");
}

var sorted = operationLatencies.Order().ToArray();
Console.WriteLine(JsonSerializer.Serialize(new
{
    status = resultStatus,
    runNamespace,
    raiderCount,
    worldRaidCapacity,
    windowMinutes,
    seed,
    operations = sorted.Length,
    latencyP50Milliseconds = Percentile(sorted, 0.50),
    latencyP95Milliseconds = Percentile(sorted, 0.95),
    latencyP99Milliseconds = Percentile(sorted, 0.99),
    throttlingEvents,
    cleanupResidualRows = 0
}, new JsonSerializerOptions { WriteIndented = true }));

string? Value(string name)
{
    var index = Array.FindIndex(args, argument =>
        argument.StartsWith($"{name}=", StringComparison.Ordinal));
    if (index >= 0) return args[index][(name.Length + 1)..];
    index = Array.IndexOf(args, name);
    return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
}

int Parse(string name, int fallback, int minimum, int maximum)
{
    var raw = Value($"--{name}");
    var parsed = raw is null ? fallback : int.Parse(raw);
    if (parsed < minimum || parsed > maximum)
        throw new InvalidOperationException(
            $"--{name} must be between {minimum} and {maximum}.");
    return parsed;
}

static double? Percentile(double[] sorted, double percentile)
{
    if (sorted.Length == 0) return null;
    var index = (int)Math.Ceiling(percentile * sorted.Length) - 1;
    return sorted[Math.Clamp(index, 0, sorted.Length - 1)];
}

static async Task<bool> IsNamespacePresentAsync(
    AfkDbContext database,
    string runNamespace)
{
    var prefix = $"{runNamespace}-";
    return await database.Accounts.AnyAsync(row => row.RaiderId.StartsWith(prefix))
        || await database.RaiderStates.AnyAsync(row => row.RaiderId.StartsWith(prefix))
        || await database.InventoryStates.AnyAsync(row => row.RaiderId.StartsWith(prefix))
        || await database.BalanceStates.AnyAsync(row => row.RaiderId.StartsWith(prefix))
        || await database.RequestReceipts.AnyAsync(row =>
            row.AccountId.StartsWith(prefix) || row.AccountId.StartsWith($"account:{prefix}"))
        || await database.ActiveRaidRecoveries.AnyAsync(row => row.RaiderId.StartsWith(prefix))
        || await database.WorldCheckpoints.AnyAsync(row => row.RaidId.StartsWith(prefix))
        || await database.SharedStockStates.AnyAsync(row => row.IsolationNamespace == runNamespace)
        || await database.DomainLedgerEntries.AnyAsync(row =>
            (row.RaiderId != null && row.RaiderId.StartsWith(prefix))
            || row.TransactionId.Contains(runNamespace))
        || await database.PrivateEventCursors.AnyAsync(row => row.RaiderId.StartsWith(prefix));
}

static async Task CleanupNamespaceAsync(
    IDbContextFactory<AfkDbContext> factory,
    string runNamespace)
{
    var prefix = $"{runNamespace}-";
    await using var database = factory.CreateDbContext();
    await using var transaction = await database.Database.BeginTransactionAsync();
    var ledgerTransactions = await database.DomainLedgerEntries
        .Where(row =>
            (row.RaiderId != null && row.RaiderId.StartsWith(prefix))
            || row.TransactionId.Contains(runNamespace))
        .Select(row => row.TransactionId)
        .Distinct()
        .ToListAsync();

    await database.PrivateEventOutbox
        .Where(row => row.AccountId.StartsWith($"account:{prefix}"))
        .ExecuteDeleteAsync();
    await database.PrivateEventCursors
        .Where(row => row.RaiderId.StartsWith(prefix))
        .ExecuteDeleteAsync();
    await database.RaidSettlementReceipts
        .Where(row => row.RaiderId.StartsWith(prefix))
        .ExecuteDeleteAsync();
    await database.DomainLedgerEntries
        .Where(row =>
            (row.RaiderId != null && row.RaiderId.StartsWith(prefix))
            || row.TransactionId.Contains(runNamespace))
        .ExecuteDeleteAsync();
    if (ledgerTransactions.Count > 0)
        await database.DomainTransactions
            .Where(row => ledgerTransactions.Contains(row.TransactionId))
            .ExecuteDeleteAsync();
    await database.ActiveRaidRecoveries
        .Where(row => row.RaiderId.StartsWith(prefix))
        .ExecuteDeleteAsync();
    await database.WorldCheckpoints
        .Where(row => row.RaidId.StartsWith(prefix))
        .ExecuteDeleteAsync();
    await database.RequestReceipts
        .Where(row =>
            row.AccountId.StartsWith(prefix) || row.AccountId.StartsWith($"account:{prefix}"))
        .ExecuteDeleteAsync();
    await database.SharedStockStates
        .Where(row => row.IsolationNamespace == runNamespace)
        .ExecuteDeleteAsync();
    await database.InventoryStates
        .Where(row => row.RaiderId.StartsWith(prefix))
        .ExecuteDeleteAsync();
    await database.BalanceStates
        .Where(row => row.RaiderId.StartsWith(prefix))
        .ExecuteDeleteAsync();
    await database.RaiderStates
        .Where(row => row.RaiderId.StartsWith(prefix))
        .ExecuteDeleteAsync();
    await database.Accounts
        .Where(row => row.RaiderId.StartsWith(prefix))
        .ExecuteDeleteAsync();
    await transaction.CommitAsync();
}

static async Task<object> CaptureManifestAsync(
    AfkDbContext database,
    string runNamespace)
{
    var prefix = $"{runNamespace}-";
    return new
    {
        runNamespace,
        accountIds = await database.Accounts
            .Where(row => row.RaiderId.StartsWith(prefix))
            .Select(row => row.AccountId)
            .ToArrayAsync(),
        raiderIds = await database.RaiderStates
            .Where(row => row.RaiderId.StartsWith(prefix))
            .Select(row => row.RaiderId)
            .Distinct()
            .ToArrayAsync(),
        raidIds = await database.WorldCheckpoints
            .Where(row => row.RaidId.StartsWith(prefix))
            .Select(row => row.RaidId)
            .ToArrayAsync(),
        stockNamespace = runNamespace
    };
}

file sealed class ProbeFactory(DbContextOptions<AfkDbContext> options)
    : IDbContextFactory<AfkDbContext>
{
    public AfkDbContext CreateDbContext() => new(options);
}
