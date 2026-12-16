using System.Data.Common;
using System.Diagnostics;
using System.Text.Json;
using AFKRaiders.Server.Domain;
using AFKRaiders.Server.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

var provider = args.FirstOrDefault()?.ToLowerInvariant() switch
{
    "sql" or "sqlserver" => "SqlServer",
    "memory" or "inmemory" => "InMemory",
    _ => throw new ArgumentException(
        "Usage: AFKRaiders.LoadProbe <InMemory|SqlServer> [2,50,200,500] " +
        "[--queue-wait --queue-hours=<hours>] " +
        "[--expanded-world --world-capacity=<capacity>]")
};
var counts = args.Length > 1 && !args[1].StartsWith("--", StringComparison.Ordinal)
    ? args[1].Split(',', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToArray()
    : [2, 50, 200, 500];
var measureQueueWait = args.Contains("--queue-wait", StringComparer.OrdinalIgnoreCase);
var queueWindowHours = int.TryParse(
    args.FirstOrDefault(arg => arg.StartsWith("--queue-hours=", StringComparison.OrdinalIgnoreCase))
        ?.Split('=', 2).Last(),
    out var parsedQueueWindowHours)
    ? parsedQueueWindowHours
    : 1;
if (queueWindowHours < 1)
    throw new ArgumentException("--queue-hours must be at least 1.");
var journalHours = int.TryParse(
    args.FirstOrDefault(arg =>
        arg.StartsWith("--journal-hours=", StringComparison.OrdinalIgnoreCase))
        ?.Split('=', 2).Last(),
    out var parsedJournalHours)
    ? parsedJournalHours
    : 0;
var expandedWorld = args.Contains("--expanded-world", StringComparer.OrdinalIgnoreCase);
var worldRaidCapacity = expandedWorld
    ? int.TryParse(
        args.FirstOrDefault(arg =>
            arg.StartsWith("--world-capacity=", StringComparison.OrdinalIgnoreCase))
            ?.Split('=', 2).Last(),
        out var parsedWorldRaidCapacity)
        ? parsedWorldRaidCapacity
        : 0
    : RaidSimulation.MaxRaiders;
if (worldRaidCapacity < 1)
    throw new ArgumentException(
        expandedWorld
            ? "--expanded-world requires --world-capacity=<capacity> of at least 1."
            : "--world-capacity must be at least 1.");
var runs = new List<ProbeResult>();

foreach (var count in counts)
{
    var clock = new FixedClock(DateTimeOffset.Parse("2026-12-05T12:00:00Z"));
    CommandCounter? counter = null;
    IGameStateStore store;
    ProbeFactory? sqlFactory = null;
    if (provider == "SqlServer")
    {
        if (!string.Equals(
                Environment.GetEnvironmentVariable("AFK_SQL_LOAD_PROBE_ALLOW_DESTRUCTIVE"),
                "DELETE_TEST_DATABASE",
                StringComparison.Ordinal))
            throw new InvalidOperationException(
                "SqlServer mode deletes and recreates the target database. Set " +
                "AFK_SQL_LOAD_PROBE_ALLOW_DESTRUCTIVE=DELETE_TEST_DATABASE only for a disposable local test database.");
        var connectionString = Environment.GetEnvironmentVariable("AFK_SQL_INTEGRATION_CONNECTION")
            ?? throw new InvalidOperationException(
                "AFK_SQL_INTEGRATION_CONNECTION is required for the SQL Server load probe.");
        counter = new CommandCounter();
        var options = new DbContextOptionsBuilder<AfkDbContext>()
            .UseSqlServer(connectionString, sql => sql.UseCompatibilityLevel(160))
            .AddInterceptors(counter)
            .Options;
        await using (var database = new AfkDbContext(options))
        {
            await database.Database.EnsureDeletedAsync();
            await database.Database.MigrateAsync();
        }
        sqlFactory = new ProbeFactory(options);
        store = new SqlGameStateStore(sqlFactory);
    }
    else store = new InMemoryGameStateStore();

    var nextWorldSeed = 101;
    var nextRaidOrdinal = 0;
    var coordinator = new RaidCoordinator(
        clock, null, null, null, false,
        () => nextWorldSeed++,
        101,
        () => $"probe-raid-{++nextRaidOrdinal:0000}",
        BalanceExperimentArm.Arm3Baseline,
        stateStore: store,
        liveRaiderCapacity: count,
        worldRaidCapacity: worldRaidCapacity);
    var enrolled = Enumerable.Range(1, count)
        .Select(ordinal => coordinator.EnrollHandler(ordinal switch
        {
            1 => "raider-one",
            2 => "raider-two",
            _ => $"raider-{ordinal:000}"
        }))
        .ToArray();
    foreach (var raider in enrolled)
        coordinator.ReadyUp(
            raider.AccessToken,
            new ReadyUpRequest($"probe-ready:{raider.Projection.PlayerId}"));
    var queueReadyAt = clock.Now;
    var firstAdmissions = new Dictionary<string, DateTimeOffset>(StringComparer.Ordinal);
    var concurrentWorldsObserved = 0;

    var durations = new List<double>();
    var commandCounts = new List<long>();
    var rowCounts = new List<long>();
    var fullTableReloads = new List<long>();
    for (var tick = 0; tick < 5; tick++)
    {
        counter?.Reset();
        clock.Now += TimeSpan.FromSeconds(30);
        var stopwatch = Stopwatch.StartNew();
        coordinator.AdvanceRaids();
        stopwatch.Stop();
        durations.Add(stopwatch.Elapsed.TotalMilliseconds);
        commandCounts.Add(counter?.Commands ?? 0);
        rowCounts.Add(counter?.RowsAffected ?? 0);
        fullTableReloads.Add(counter?.FullTableReloads ?? 0);
        if (measureQueueWait)
            RecordAdmissions(coordinator, firstAdmissions, ref concurrentWorldsObserved);
    }

    var noOpDurations = new List<double>();
    var noOpCommandCounts = new List<long>();
    for (var tick = 0; tick < 5; tick++)
    {
        counter?.Reset();
        var stopwatch = Stopwatch.StartNew();
        coordinator.AdvanceRaids();
        stopwatch.Stop();
        noOpDurations.Add(stopwatch.Elapsed.TotalMilliseconds);
        noOpCommandCounts.Add(counter?.Commands ?? 0);
    }

    var firstTickMilliseconds = durations[0];
    var firstTickCommands = commandCounts[0];
    var firstTickRowsAffected = rowCounts[0];
    var firstTickFullTableReloads = fullTableReloads[0];
    durations.Sort();
    commandCounts.Sort();
    rowCounts.Sort();
    fullTableReloads.Sort();
    noOpDurations.Sort();
    noOpCommandCounts.Sort();
    if (journalHours > 0)
    {
        var remainingJournalTicks =
            (int)(TimeSpan.FromHours(journalHours).TotalSeconds / 30) - 5;
        for (var tick = 0; tick < remainingJournalTicks; tick++)
        {
            clock.Now += TimeSpan.FromSeconds(30);
            coordinator.AdvanceRaids();
        }
    }
    QueueWaitResult? queueWait = null;
    if (measureQueueWait)
    {
        var remainingQueueTicks =
            (int)(TimeSpan.FromHours(queueWindowHours).TotalSeconds / 30) - 5;
        while (firstAdmissions.Count < enrolled.Length && remainingQueueTicks > 0)
        {
            clock.Now += TimeSpan.FromSeconds(30);
            coordinator.AdvanceRaids();
            RecordAdmissions(coordinator, firstAdmissions, ref concurrentWorldsObserved);
            remainingQueueTicks--;
        }
        var waits = firstAdmissions.Values
            .Select(admittedAt => (admittedAt - queueReadyAt).TotalSeconds)
            .Order()
            .ToArray();
        queueWait = new QueueWaitResult(
            firstAdmissions.Count,
            concurrentWorldsObserved,
            waits.Length == 0 ? null : waits[0],
            waits.Length == 0 ? null : Percentile(waits, 0.5),
            waits.Length == 0 ? null : Percentile(waits, 0.95),
            waits.Length == 0 ? null : waits[^1],
            waits.Length == 0 ? null : waits.Average(),
            firstAdmissions.Count == 0
                ? null
                : firstAdmissions.Values.Max(),
            firstAdmissions.Count == enrolled.Length,
            firstAdmissions.Count < enrolled.Length,
            queueWindowHours);
    }
    JournalMeasurement? journalMeasurement = null;
    if (journalHours > 0 && sqlFactory is not null)
    {
        using var database = sqlFactory.CreateDbContext();
        var rows = await database.PrivateEventOutbox.CountAsync();
        var payloadBytes = await database.PrivateEventOutbox
            .SumAsync(row => row.Payload.Length);
        var reservedBytes = await database.Database.SqlQueryRaw<long>(
                "SELECT CAST(SUM(reserved_page_count) AS bigint) * 8192 AS [Value] " +
                "FROM sys.dm_db_partition_stats " +
                "WHERE object_id = OBJECT_ID(N'PrivateEventOutbox')")
            .SingleAsync();
        journalMeasurement = new JournalMeasurement(
            journalHours, rows, payloadBytes, reservedBytes);
    }
    runs.Add(new ProbeResult(
        provider, count, worldRaidCapacity,
        expandedWorld,
        durations[durations.Count / 2],
        commandCounts[commandCounts.Count / 2],
        rowCounts[rowCounts.Count / 2],
        fullTableReloads[fullTableReloads.Count / 2],
        firstTickMilliseconds,
        firstTickCommands,
        firstTickRowsAffected,
        firstTickFullTableReloads,
        noOpDurations[noOpDurations.Count / 2],
        noOpDurations.Max(),
        noOpCommandCounts[noOpCommandCounts.Count / 2],
        durations.Max(),
        commandCounts.Max(),
        rowCounts.Max(),
        fullTableReloads.Max(),
        queueWait,
        journalMeasurement));
}

Console.WriteLine(JsonSerializer.Serialize(runs, new JsonSerializerOptions
{
    WriteIndented = true
}));

static void RecordAdmissions(
    RaidCoordinator coordinator,
    IDictionary<string, DateTimeOffset> firstAdmissions,
    ref int concurrentWorldsObserved)
{
    var snapshot = coordinator.GetAdmissionProbeSnapshot();
    concurrentWorldsObserved = Math.Max(
        concurrentWorldsObserved,
        snapshot
            .Where(raider => raider.CurrentRaidId is not null)
            .Select(raider => raider.CurrentRaidId!)
            .Distinct(StringComparer.Ordinal)
            .Count());
    foreach (var raider in snapshot)
    {
        if (raider.LastAdmittedAt is not { } admittedAt)
            continue;
        firstAdmissions.TryAdd(raider.PlayerId, admittedAt);
    }
}

static double Percentile(double[] sortedValues, double percentile)
{
    var index = (int)Math.Ceiling(percentile * sortedValues.Length) - 1;
    return sortedValues[Math.Clamp(index, 0, sortedValues.Length - 1)];
}

file sealed class FixedClock(DateTimeOffset now) : TimeProvider
{
    public DateTimeOffset Now { get; set; } = now;
    public override DateTimeOffset GetUtcNow() => Now;
}

file sealed class ProbeFactory(DbContextOptions<AfkDbContext> options)
    : IDbContextFactory<AfkDbContext>
{
    public AfkDbContext CreateDbContext() => new(options);
}

file sealed class CommandCounter : DbCommandInterceptor
{
    public long Commands { get; private set; }
    public long RowsAffected { get; private set; }
    public long FullTableReloads { get; private set; }

    public void Reset()
    {
        Commands = 0;
        RowsAffected = 0;
        FullTableReloads = 0;
    }

    public override InterceptionResult<int> NonQueryExecuting(
        DbCommand command, CommandEventData eventData, InterceptionResult<int> result)
    {
        Commands++;
        return result;
    }

    public override ValueTask<InterceptionResult<int>> NonQueryExecutingAsync(
        DbCommand command, CommandEventData eventData, InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        Commands++;
        return base.NonQueryExecutingAsync(command, eventData, result, cancellationToken);
    }

    public override int NonQueryExecuted(
        DbCommand command, CommandExecutedEventData eventData, int result)
    {
        RowsAffected += result;
        return result;
    }

    public override ValueTask<int> NonQueryExecutedAsync(
        DbCommand command, CommandExecutedEventData eventData, int result,
        CancellationToken cancellationToken = default)
    {
        RowsAffected += result;
        return base.NonQueryExecutedAsync(command, eventData, result, cancellationToken);
    }

    public override InterceptionResult<DbDataReader> ReaderExecuting(
        DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result)
    {
        Commands++;
        CountFullTableReload(command);
        return result;
    }

    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
        DbCommand command, CommandEventData eventData, InterceptionResult<DbDataReader> result,
        CancellationToken cancellationToken = default)
    {
        Commands++;
        CountFullTableReload(command);
        return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
    }

    public override InterceptionResult<object> ScalarExecuting(
        DbCommand command, CommandEventData eventData, InterceptionResult<object> result)
    {
        Commands++;
        return result;
    }

    public override ValueTask<InterceptionResult<object>> ScalarExecutingAsync(
        DbCommand command, CommandEventData eventData, InterceptionResult<object> result,
        CancellationToken cancellationToken = default)
    {
        Commands++;
        return base.ScalarExecutingAsync(command, eventData, result, cancellationToken);
    }

    private void CountFullTableReload(DbCommand command)
    {
        var text = command.CommandText;
        if (!text.Contains("SELECT", StringComparison.OrdinalIgnoreCase)
            || text.Contains("WHERE", StringComparison.OrdinalIgnoreCase))
            return;
        if (text.Contains("FROM [Accounts]", StringComparison.OrdinalIgnoreCase)
            || text.Contains("FROM [RaiderStates]", StringComparison.OrdinalIgnoreCase)
            || text.Contains("FROM [InventoryStates]", StringComparison.OrdinalIgnoreCase)
            || text.Contains("FROM [BalanceStates]", StringComparison.OrdinalIgnoreCase)
            || text.Contains("FROM [RequestReceipts]", StringComparison.OrdinalIgnoreCase)
            || text.Contains("FROM [SharedStockStates]", StringComparison.OrdinalIgnoreCase)
            || text.Contains("FROM [WorldCheckpoints]", StringComparison.OrdinalIgnoreCase)
            || text.Contains("FROM [ActiveRaidRecoveries]", StringComparison.OrdinalIgnoreCase))
            FullTableReloads++;
    }
}

file sealed record ProbeResult(
    string Provider,
    int Raiders,
    int WorldRaidCapacity,
    bool ExpandedWorld,
    double MedianTickMilliseconds,
    long MedianSqlCommands,
    long MedianRowsAffected,
    long MedianFullTableReloads,
    double FirstTickMilliseconds,
    long FirstTickSqlCommands,
    long FirstTickRowsAffected,
    long FirstTickFullTableReloads,
    double NoOpTickMedianMilliseconds,
    double NoOpTickMaxMilliseconds,
    long NoOpTickMedianSqlCommands,
    double MaxTickMilliseconds,
    long MaxSqlCommands,
    long MaxRowsAffected,
    long MaxFullTableReloads,
    QueueWaitResult? QueueWait,
    JournalMeasurement? Journal);

file sealed record JournalMeasurement(
    int Hours,
    int Rows,
    long PayloadBytes,
    long ReservedBytes);

file sealed record QueueWaitResult(
    int RaidersAdmitted,
    int MaximumConcurrentWorlds,
    double? MinimumWaitSeconds,
    double? MedianWaitSeconds,
    double? P95WaitSeconds,
    double? MaximumWaitSeconds,
    double? AverageWaitSeconds,
    DateTimeOffset? LastAdmissionAtUtc,
    bool AllAdmitted,
    bool WindowElapsed,
    int WindowHours);
