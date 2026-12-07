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
    _ => throw new ArgumentException("Usage: AFKRaiders.LoadProbe <InMemory|SqlServer> [2,50,200,500]")
};
var counts = args.Length > 1
    ? args[1].Split(',', StringSplitOptions.RemoveEmptyEntries).Select(int.Parse).ToArray()
    : [2, 50, 200, 500];
var runs = new List<ProbeResult>();

foreach (var count in counts)
{
    var clock = new FixedClock(DateTimeOffset.Parse("2026-12-05T12:00:00Z"));
    CommandCounter? counter = null;
    IGameStateStore store;
    if (provider == "SqlServer")
    {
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
        store = new SqlGameStateStore(new ProbeFactory(options));
    }
    else store = new InMemoryGameStateStore();

    var coordinator = new RaidCoordinator(
        clock, null, null, null, false, null, null, null,
        BalanceExperimentArm.Arm3Baseline,
        stateStore: store,
        liveRaiderCapacity: count);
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
    runs.Add(new ProbeResult(
        provider, count, durations[durations.Count / 2],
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
        fullTableReloads.Max()));
}

Console.WriteLine(JsonSerializer.Serialize(runs, new JsonSerializerOptions
{
    WriteIndented = true
}));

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
    long MaxFullTableReloads);
