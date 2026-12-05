using AFKRaiders.Server.Domain;
using AFKRaiders.Server.Identity;
using AFKRaiders.Server.Persistence;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Security.Cryptography;
using System.Security.Claims;
using System.Text;

namespace AFKRaiders.Server.Tests;

[CollectionDefinition("SQL Server integration", DisableParallelization = true)]
public sealed class SqlServerIntegrationCollection;

[Collection("SQL Server integration")]
public sealed class SqlServerGameStateStoreContractTests : GameStateStoreContractTests
{
    protected override object CreateStoreInstance()
    {
        var factory = SqlServerTestDatabase.CreateFresh();
        return new SqlGameStateStore(factory);
    }
}

[Collection("SQL Server integration")]
public sealed class SqlServerCrashRestartTests
{
    [Fact]
    public void DataProtectionKeysSurviveAReplacementContainerScope()
    {
        var factory = SqlServerTestDatabase.CreateFresh();
        string protectedValue;
        using (var first = ProtectionServices(factory).BuildServiceProvider())
        {
            protectedValue = first.GetRequiredService<IDataProtectionProvider>()
                .CreateProtector("afk-s6-3-test")
                .Protect("durable-cookie");
        }

        using var replacement = ProtectionServices(factory).BuildServiceProvider();
        var unprotected = replacement.GetRequiredService<IDataProtectionProvider>()
            .CreateProtector("afk-s6-3-test")
            .Unprotect(protectedValue);

        Assert.Equal("durable-cookie", unprotected);
    }

    [Fact]
    public void RowVersionConflictRejectsAStaleBalanceCommit()
    {
        var factory = SqlServerTestDatabase.CreateFresh();
        var first = new SqlGameStateStore(factory);
        using (var seed = first.BeginUnitOfWork())
        {
            first.Accounts.Add(new AccountRecord(
                "account-concurrency", "raider-one", "token-concurrency", "raider-concurrency"));
            first.Inventory.Ensure("raider-concurrency", () =>
                ShopCatalog.CreateWeaponInstance(ShopCatalog.GetStarterWeapon()));
            first.Balances.Ensure("raider-concurrency").Coins = 10;
            seed.Commit();
        }
        var stale = new SqlGameStateStore(factory);
        using var staleTransaction = stale.BeginUnitOfWork();
        stale.Balances.Get("raider-concurrency").Coins = 11;
        var freshTransaction = first.BeginUnitOfWork();
        first.Balances.Get("raider-concurrency").Coins = 12;
        freshTransaction.Commit();

        Assert.Throws<DbUpdateConcurrencyException>(() => staleTransaction.Commit());
        Assert.Equal(12, new SqlGameStateStore(factory).Balances.Get("raider-concurrency").Coins);
    }

    [Fact]
    public void UnrelatedCommitDoesNotAdoptNewVersionsForStaleCachedValues()
    {
        var factory = SqlServerTestDatabase.CreateFresh();
        var seeded = new SqlGameStateStore(factory);
        using (var transaction = seeded.BeginUnitOfWork())
        {
            seeded.Balances.Ensure("raider-stale").Coins = 10;
            seeded.Balances.Ensure("raider-unrelated").Coins = 20;
            seeded.RequestReceipts.Store("account", "seed", "request",
                new Receipt("seeded"));
            transaction.Commit();
        }
        var stale = new SqlGameStateStore(factory);
        var fresh = new SqlGameStateStore(factory);
        using (var transaction = fresh.BeginUnitOfWork())
        {
            fresh.Balances.Get("raider-stale").Coins = 12;
            transaction.Commit();
        }
        using (var transaction = stale.BeginUnitOfWork())
        {
            stale.Balances.Get("raider-unrelated").Coins = 21;
            transaction.Commit();
        }
        using var staleWrite = stale.BeginUnitOfWork();
        stale.Balances.Get("raider-stale").Coins = 11;

        Assert.Throws<DbUpdateConcurrencyException>(() => staleWrite.Commit());
        Assert.Equal(12, new SqlGameStateStore(factory).Balances.Get("raider-stale").Coins);
    }

    [Fact]
    public async Task AlphaResetCanKeepProviderAccountWhileWipingAndReprovisioningRaiderState()
    {
        var factory = SqlServerTestDatabase.CreateFresh();
        var clock = new ManualTimeProvider(DateTimeOffset.Parse("2026-12-05T12:00:00Z"));
        var first = new RaidCoordinator(
            clock, null, null, null, false, null, null, null,
            BalanceExperimentArm.Arm3Baseline,
            stateStore: new SqlGameStateStore(factory));
        var original = first.CreateIdentityAccount("https://provider.example", "subject");
        var originalRaiderId = original.RaiderId;
        await using (var database = factory.CreateDbContext())
            await AlphaResetOperations.ResetGameStateAsync(database, keepAccounts: true);

        var restartedStore = new SqlGameStateStore(factory);
        var restarted = new RaidCoordinator(
            clock, null, null, null, false, null, null, null,
            BalanceExperimentArm.Arm3Baseline,
            stateStore: restartedStore);
        var restored = restarted.CreateIdentityAccount("https://provider.example", "subject");

        Assert.Equal(original.AccountId, restored.AccountId);
        Assert.NotEqual(originalRaiderId, restored.RaiderId);
        Assert.NotNull(restartedStore.Accounts.FindByProviderIdentity(
            "https://provider.example", "subject"));
        await using var check = factory.CreateDbContext();
        Assert.Single(await check.Accounts.AsNoTracking().ToListAsync());
        Assert.Single(await check.RaiderStates.AsNoTracking().ToListAsync());
        Assert.Single(await check.BalanceStates.AsNoTracking().ToListAsync());
        Assert.Single(await check.InventoryStates.AsNoTracking().ToListAsync());
    }

    [Fact]
    public async Task RecoveryReprovisionsRaiderForAResetRetainedSoftDeletedAccount()
    {
        var factory = SqlServerTestDatabase.CreateFresh();
        var clock = new ManualTimeProvider(DateTimeOffset.Parse("2026-12-05T12:00:00Z"));
        var first = new RaidCoordinator(
            clock, null, null, null, false, null, null, null,
            BalanceExperimentArm.Arm3Baseline,
            stateStore: new SqlGameStateStore(factory));
        var account = first.CreateIdentityAccount("https://provider.example", "subject");
        first.DeleteIdentityAccount(account.AccountId, account.SessionGeneration);
        await using (var database = factory.CreateDbContext())
            await AlphaResetOperations.ResetGameStateAsync(database, keepAccounts: true);

        var restarted = new RaidCoordinator(
            clock, null, null, null, false, null, null, null,
            BalanceExperimentArm.Arm3Baseline,
            stateStore: new SqlGameStateStore(factory));
        var recovered = restarted.RecoverIdentityAccount(
            "https://provider.example", "subject");

        Assert.Equal(account.AccountId, recovered.AccountId);
        Assert.NotEqual(account.RaiderId, recovered.RaiderId);
        Assert.NotEmpty(restarted.GetIdentityAccessToken(
            recovered.AccountId, recovered.SessionGeneration));
    }

    [Fact]
    public async Task CookieTicketsSurviveRestartAndRevokeByAccount()
    {
        var factory = SqlServerTestDatabase.CreateFresh();
        var clock = new ManualTimeProvider(DateTimeOffset.Parse("2026-12-05T12:00:00Z"));
        var first = new SqlTicketStore(factory, clock);
        var principal = IdentityClaims.Principal(
            new Claim(IdentityClaims.AccountId, "account-ticket"),
            new Claim(IdentityClaims.SessionId, "session-ticket"));
        var ticket = new AuthenticationTicket(
            principal,
            new AuthenticationProperties { ExpiresUtc = clock.Now.AddDays(14) },
            CookieAuthenticationDefaults.AuthenticationScheme);

        var key = await first.StoreAsync(ticket);
        var restarted = new SqlTicketStore(factory, clock);

        Assert.NotNull(await restarted.RetrieveAsync(key));
        Assert.True(restarted.HasSession("account-ticket", "session-ticket"));
        restarted.RevokeAccount("account-ticket");
        Assert.Null(await restarted.RetrieveAsync(key));
        Assert.False(restarted.HasSession("account-ticket", "session-ticket"));
    }

    [Fact]
    public async Task ConcurrentTicketRenewalAndExpiredDeletionAreIdempotent()
    {
        var factory = SqlServerTestDatabase.CreateFresh();
        var clock = new ManualTimeProvider(DateTimeOffset.Parse("2026-12-05T12:00:00Z"));
        var store = new SqlTicketStore(factory, clock);
        var principal = IdentityClaims.Principal(
            new Claim(IdentityClaims.AccountId, "account-concurrent"),
            new Claim(IdentityClaims.SessionId, "session-concurrent"));
        var ticket = new AuthenticationTicket(
            principal,
            new AuthenticationProperties { ExpiresUtc = clock.Now.AddMinutes(5) },
            CookieAuthenticationDefaults.AuthenticationScheme);
        var key = await store.StoreAsync(ticket);
        await Task.WhenAll(
            store.RenewAsync(key, ticket),
            store.RenewAsync(key, ticket));
        Assert.NotNull(await store.RetrieveAsync(key));

        clock.Now += TimeSpan.FromMinutes(6);
        var results = await Task.WhenAll(
            store.RetrieveAsync(key),
            store.RetrieveAsync(key));
        Assert.All(results, Assert.Null);
        Assert.Null(await store.RetrieveAsync(key));
    }

    [Fact]
    public void CommittedStoreUnitSurvivesRestartAndReceiptReplayIsIdentical()
    {
        var factory = SqlServerTestDatabase.CreateFresh();
        var first = new SqlGameStateStore(factory);
        var transaction = first.BeginUnitOfWork();
        first.Accounts.Add(new AccountRecord(
            "account-crash", "raider-one", "token-crash", "raider-crash"));
        first.Balances.Ensure("raider-crash").Coins = 72;
        first.RequestReceipts.Store(
            "account-crash", "support", "request-crash", new Receipt("accepted"));
        transaction.Commit();

        var restarted = new SqlGameStateStore(factory);

        Assert.Equal("raider-crash", restarted.Accounts.FindBySlot("raider-one")?.RaiderId);
        Assert.Equal(72, restarted.Balances.Get("raider-crash").Coins);
        Assert.True(restarted.RequestReceipts.TryGet<Receipt>(
            "account-crash", "support", "request-crash", out var replay));
        Assert.Equal(new Receipt("accepted"), replay);
    }

    [Fact]
    public void UncommittedStoreUnitIsLostWithoutPartialRows()
    {
        var factory = SqlServerTestDatabase.CreateFresh();
        var first = new SqlGameStateStore(factory);
        var transaction = first.BeginUnitOfWork();
        first.Accounts.Add(new AccountRecord(
            "account-abort", "raider-one", "token-abort", "raider-abort"));
        first.Balances.Ensure("raider-abort").Coins = 11;
        transaction.Rollback();

        var restarted = new SqlGameStateStore(factory);

        Assert.Null(restarted.Accounts.FindBySlot("raider-one"));
        Assert.Throws<InvalidOperationException>(() => restarted.Balances.Get("raider-abort"));
    }

    [Fact]
    public void RestartVoidsActiveRaidAndRestoresPreAdmissionAssetsOnce()
    {
        var factory = SqlServerTestDatabase.CreateFresh();
        var clock = new ManualTimeProvider(DateTimeOffset.Parse("2026-12-05T12:00:00Z"));
        var first = new RaidCoordinator(
            clock,
            null, null, null, false, null, null, null,
            BalanceExperimentArm.Arm3Baseline,
            stateStore: new SqlGameStateStore(factory));
        var enrolled = first.EnrollHandler("raider-one");
        var beforeAdmission = first.GetHandlerProjection(enrolled.AccessToken);
        first.ReadyUp(enrolled.AccessToken, new ReadyUpRequest("restart-ready"));
        clock.Now += TimeSpan.FromSeconds(30);
        first.AdvanceRaids();
        Assert.NotNull(first.GetHandlerProjection(enrolled.AccessToken).CurrentRaidId);

        var restartedStore = new SqlGameStateStore(factory);
        var restoredAccount = Assert.Single(restartedStore.Accounts.All());
        Assert.Equal(
            Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(enrolled.AccessToken))),
            restoredAccount.AccessTokenHash);
        Assert.True(restartedStore.ContainsRaider(restoredAccount.RaiderId));
        var restarted = new RaidCoordinator(
            clock,
            null, null, null, false, null, null, null,
            BalanceExperimentArm.Arm3Baseline,
            stateStore: restartedStore);

        var afterRestart = restarted.GetHandlerProjection(enrolled.AccessToken);
        Assert.True(afterRestart.IsHome);
        Assert.Null(afterRestart.CurrentRaidId);
        Assert.Equal(beforeAdmission.SignalCurrent - 2, afterRestart.SignalCurrent);
        Assert.Equal(beforeAdmission.StagedSupplies!.OrderBy(item => item.CatalogId),
            afterRestart.StagedSupplies!.OrderBy(item => item.CatalogId));
        Assert.Empty(new SqlGameStateStore(factory).PendingRaidRecoveries);
        Assert.Contains(restarted.GetHandlerComms(enrolled.AccessToken).Entries,
            entry => entry.Kind == "RestartRaidVoided");
    }

    [Fact]
    public void RestartPreservesDutyPauseCommittedDuringAnActiveRaid()
    {
        var factory = SqlServerTestDatabase.CreateFresh();
        var clock = new ManualTimeProvider(DateTimeOffset.Parse("2026-12-05T12:00:00Z"));
        var first = new RaidCoordinator(
            clock, null, null, null, false, null, null, null,
            BalanceExperimentArm.Arm3Baseline,
            stateStore: new SqlGameStateStore(factory));
        var enrolled = first.EnrollHandler("raider-one");
        first.ReadyUp(enrolled.AccessToken, new ReadyUpRequest("pause-ready"));
        clock.Now += TimeSpan.FromSeconds(30);
        first.AdvanceRaids();
        first.SetDuty(enrolled.AccessToken, false);

        var restarted = new RaidCoordinator(
            clock, null, null, null, false, null, null, null,
            BalanceExperimentArm.Arm3Baseline,
            stateStore: new SqlGameStateStore(factory));

        Assert.False(restarted.GetHandlerProjection(enrolled.AccessToken).DutyEnabled);
        Assert.True(restarted.GetHandlerProjection(enrolled.AccessToken).IsHome);
    }

    [Fact]
    public void RestartResumesPacedPreparationWithoutReplayingCommittedStops()
    {
        var factory = SqlServerTestDatabase.CreateFresh();
        var clock = new ManualTimeProvider(DateTimeOffset.Parse("2026-12-05T12:00:00Z"));
        var first = new RaidCoordinator(
            clock, null, null, null, false, null, null, null,
            BalanceExperimentArm.Arm3Baseline,
            stateStore: new SqlGameStateStore(factory));
        var enrolled = first.EnrollHandler("raider-one");
        first.ResetPreparationForTesting(
            enrolled.AccessToken, coins: 1000, clock.Now);

        var restarted = new RaidCoordinator(
            clock, null, null, null, false, null, null, null,
            BalanceExperimentArm.Arm3Baseline,
            stateStore: new SqlGameStateStore(factory));
        clock.Now += TimeSpan.FromMinutes(11);
        restarted.AdvanceRaids();

        var projection = restarted.GetHandlerProjection(enrolled.AccessToken);
        Assert.Single(projection.FullJournal!,
            entry => entry.Kind == "PreparationReady");
    }

    private static ServiceCollection ProtectionServices(
        IDbContextFactory<AfkDbContext> factory)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(factory);
        services.AddScoped(_ => factory.CreateDbContext());
        services.AddDataProtection()
            .SetApplicationName("AFK-Raiders-Online")
            .PersistKeysToDbContext<AfkDbContext>();
        return services;
    }

    [Fact]
    public void RestartRecoveryConsumesAllActiveRaidMarkersAtomically()
    {
        var factory = SqlServerTestDatabase.CreateFresh();
        var clock = new ManualTimeProvider(DateTimeOffset.Parse("2026-12-05T12:00:00Z"));
        var first = new RaidCoordinator(
            clock, null, null, null, false, null, null, null,
            BalanceExperimentArm.Arm3Baseline,
            stateStore: new SqlGameStateStore(factory));
        var one = first.EnrollHandler("raider-one");
        var two = first.EnrollHandler("raider-two");
        first.ReadyUp(one.AccessToken, new ReadyUpRequest("restart-ready-one"));
        first.ReadyUp(two.AccessToken, new ReadyUpRequest("restart-ready-two"));
        clock.Now += TimeSpan.FromSeconds(30);
        first.AdvanceRaids();
        Assert.NotNull(first.GetHandlerProjection(one.AccessToken).CurrentRaidId);
        Assert.NotNull(first.GetHandlerProjection(two.AccessToken).CurrentRaidId);

        var restarted = new RaidCoordinator(
            clock, null, null, null, false, null, null, null,
            BalanceExperimentArm.Arm3Baseline,
            stateStore: new SqlGameStateStore(factory));

        Assert.True(restarted.GetHandlerProjection(one.AccessToken).IsHome);
        Assert.True(restarted.GetHandlerProjection(two.AccessToken).IsHome);
        Assert.Empty(new SqlGameStateStore(factory).PendingRaidRecoveries);
        Assert.Single(restarted.GetHandlerComms(one.AccessToken).Entries,
            entry => entry.Kind == "RestartRaidVoided");
        Assert.Single(restarted.GetHandlerComms(two.AccessToken).Entries,
            entry => entry.Kind == "RestartRaidVoided");
    }

    private sealed record Receipt(string Value);
}

internal sealed class SqlServerTestDatabase
{
    private static readonly object Gate = new();
    private static readonly string ConnectionString =
        Environment.GetEnvironmentVariable("AFK_SQL_INTEGRATION_CONNECTION")
        ?? throw new InvalidOperationException(
            "Set AFK_SQL_INTEGRATION_CONNECTION before running the SQL Server integration suite.");

    public static IDbContextFactory<AfkDbContext> CreateFresh()
    {
        lock (Gate)
        {
            var options = new DbContextOptionsBuilder<AfkDbContext>()
                .UseSqlServer(ConnectionString, sql => sql.UseCompatibilityLevel(160))
                .Options;
            using (var database = new AfkDbContext(options))
            {
                database.Database.EnsureDeleted();
                database.Database.Migrate();
            }
            return new TestDbContextFactory(options);
        }
    }

    private sealed class TestDbContextFactory(
        DbContextOptions<AfkDbContext> options) : IDbContextFactory<AfkDbContext>
    {
        public AfkDbContext CreateDbContext() => new(options);
    }
}

internal sealed class ManualTimeProvider(DateTimeOffset now) : TimeProvider
{
    public DateTimeOffset Now { get; set; } = now;
    public override DateTimeOffset GetUtcNow() => Now;
}
