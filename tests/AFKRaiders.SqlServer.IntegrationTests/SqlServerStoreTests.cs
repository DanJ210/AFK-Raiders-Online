using AFKRaiders.Server.Domain;
using AFKRaiders.Server.Identity;
using AFKRaiders.Server.Persistence;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using System.Security.Cryptography;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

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
    public void S6_5MigrationPreservesPopulatedS6_4AccountAndInFlightRaid()
    {
        var options = SqlServerTestDatabase.CreateEmptyOptions();
        using (var database = new AfkDbContext(options))
        {
            var migrator = database.Database.GetService<IMigrator>();
            migrator.Migrate("20261207022007_S6_4DurableLedgerAndCheckpoints");
            database.Database.ExecuteSqlRaw("""
                INSERT INTO [Accounts]
                    ([AccountId], [Slot], [AccessTokenHash], [RaiderId], [SessionGeneration])
                VALUES
                    ('account:designer', 'designer', 'designertokenhash', 'designer-raider', 7);
                INSERT INTO [WorldCheckpoints]
                    ([RaidId], [InviteHash], [StateType], [Seed], [StartedAtUtc],
                     [RulesVersion], [BalanceExperimentArm], [UseTableBackedLoot],
                     [FastPacing], [RiskReward], [Danger], [StateJson], [Revision], [IsActive])
                VALUES
                    ('raid-in-flight', NULL, 'AFKRaiders.Server.Domain.RaidState', 104729,
                     '2026-12-07T12:00:00+00:00', 'desperanza-bal-4-arm3-econ3b-ko1-v1',
                     2, 1, 0, 1, 'High', '{{}}', 12, 1);
                INSERT INTO [ActiveRaidRecoveries]
                    ([RaiderId], [RaidId], [RecoveryToken], [StartedAtUtc], [DutyEnabled])
                VALUES
                    ('designer-raider', 'raid-in-flight', 'designer-recovery',
                     '2026-12-07T12:00:00+00:00', 1);
                """);
            migrator.Migrate();
        }

        using var migrated = new AfkDbContext(options);
        Assert.Equal("account:designer", Assert.Single(migrated.Accounts).AccountId);
        Assert.Equal("raid-in-flight", Assert.Single(migrated.WorldCheckpoints).RaidId);
        Assert.Equal("designer-raider", Assert.Single(migrated.ActiveRaidRecoveries).RaiderId);
        var cursor = Assert.Single(migrated.PrivateEventCursors);
        Assert.Equal("account:designer", cursor.AccountId);
        Assert.Equal(0, cursor.LastSequence);
        Assert.Equal("s6-5-v1", migrated.StoreMetadata.Single().SchemaVersion);
    }

    [Fact]
    public void SyntheticNamespaceStoreDoesNotLoadOrCountRealAccounts()
    {
        var factory = SqlServerTestDatabase.CreateFresh();
        var clock = new ManualTimeProvider(DateTimeOffset.Parse("2026-12-07T12:00:00Z"));
        var real = DeterministicCoordinator(clock, new SqlGameStateStore(factory));
        real.CreateIdentityAccount("real-provider", "real-subject");

        var syntheticStore = new SqlGameStateStore(
            factory, isolationNamespace: "s1load-local");
        var synthetic = new RaidCoordinator(
            clock, null, null, null, false,
            () => 42, 42, () => "s1load-local-raider-one",
            BalanceExperimentArm.Arm3Baseline,
            stateStore: syntheticStore,
            liveRaiderCapacity: 1);
        synthetic.CreateIdentityAccount(
            "synthetic-provider", "synthetic-subject", "raider-900001");

        Assert.Single(syntheticStore.Accounts.All());
        Assert.StartsWith(
            "s1load-local-",
            Assert.Single(syntheticStore.Accounts.All()).RaiderId);
        Assert.True(synthetic.IdentityCapacityFull());
        using var database = factory.CreateDbContext();
        Assert.Equal(2, database.Accounts.Count());
        Assert.Equal(1, database.Accounts.Count(row =>
            row.RaiderId.StartsWith("s1load-local-")));
        Assert.Single(new SqlGameStateStore(factory).Accounts.All());
    }

    [Fact]
    public void FinalAccountDeletionCascadesPrivateJournalOnlyAfterRecoveryGrace()
    {
        var factory = SqlServerTestDatabase.CreateFresh();
        var clock = new ManualTimeProvider(DateTimeOffset.Parse("2026-12-07T12:00:00Z"));
        var coordinator = new RaidCoordinator(
            clock, null, null, null, false, null, null, null,
            BalanceExperimentArm.Arm3Baseline,
            stateStore: new SqlGameStateStore(factory));
        var account = coordinator.CreateIdentityAccount("delete-provider", "delete-subject");
        var token = coordinator.GetIdentityAccessToken(
            account.AccountId, account.SessionGeneration);
        coordinator.SetDuty(token, false);
        coordinator.DeleteIdentityAccount(account.AccountId, account.SessionGeneration);

        using (var softDeleted = factory.CreateDbContext())
        {
            Assert.NotEmpty(softDeleted.PrivateEventOutbox);
            Assert.Single(softDeleted.PrivateEventCursors);
        }

        clock.Now += TimeSpan.FromDays(30);
        coordinator.CleanupDeletedIdentityAccounts();
        using var final = factory.CreateDbContext();
        Assert.Empty(final.PrivateEventOutbox);
        Assert.Empty(final.PrivateEventCursors);
        Assert.Empty(final.Accounts);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    public void MidRaidCheckpointCrashMatchesUninterruptedEndState(int crashPhaseValue)
    {
        var crashPhase = (SqlCommitPhase)crashPhaseValue;
        var baselineFactory = SqlServerTestDatabase.CreateFresh();
        var (baseline, baselineClock, baselineRaider) = AdmitDeterministicRaider(baselineFactory);
        baselineClock.Now += TimeSpan.FromSeconds(30);
        baseline.AdvanceRaids();
        var expected = StableProjection(baseline.GetHandlerProjection(baselineRaider.AccessToken));

        var crashFactory = SqlServerTestDatabase.CreateFresh();
        var fault = new OneShotSqlCrash(SqlCommitKind.Checkpoint, crashPhase);
        var (crashed, crashClock, crashRaider) = AdmitDeterministicRaider(crashFactory, fault);
        fault.Arm();
        crashClock.Now += TimeSpan.FromSeconds(30);
        Assert.Throws<SimulatedSqlCrashException>(() => crashed.AdvanceRaids());

        var recovered = DeterministicCoordinator(
            crashClock, new SqlGameStateStore(crashFactory));
        var actual = StableProjection(recovered.GetHandlerProjection(crashRaider.AccessToken));

        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    public void SettlementCrashIsExactlyOnceAndMatchesUninterruptedEndState(int crashPhaseValue)
    {
        var crashPhase = (SqlCommitPhase)crashPhaseValue;
        var baselineFactory = SqlServerTestDatabase.CreateFresh();
        var (baseline, baselineClock, baselineRaider) = AdmitDeterministicRaider(baselineFactory);
        AdvanceUntilHome(baseline, baselineClock, baselineRaider);
        var expected = StableProjection(baseline.GetHandlerProjection(baselineRaider.AccessToken));

        var crashFactory = SqlServerTestDatabase.CreateFresh();
        var fault = new OneShotSqlCrash(SqlCommitKind.Settlement, crashPhase);
        var (crashed, crashClock, crashRaider) = AdmitDeterministicRaider(crashFactory, fault);
        fault.Arm();
        AdvanceUntilCrash(crashed, crashClock, crashRaider);

        var recovered = DeterministicCoordinator(
            crashClock, new SqlGameStateStore(crashFactory));
        AdvanceUntilHome(recovered, crashClock, crashRaider);
        var actual = StableProjection(recovered.GetHandlerProjection(crashRaider.AccessToken));

        Assert.Equal(expected, actual);
        using var database = crashFactory.CreateDbContext();
        Assert.Single(database.RaidSettlementReceipts);
        Assert.Single(database.DomainLedgerEntries.Where(entry =>
            entry.Kind == "RaidSettlementStarted"));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    public void AdmissionCrashLeavesNoDuplicateOrCommittedPartialAssets(int crashPhaseValue)
    {
        var crashPhase = (SqlCommitPhase)crashPhaseValue;
        var factory = SqlServerTestDatabase.CreateFresh();
        var fault = new OneShotSqlCrash(SqlCommitKind.Admission, crashPhase);
        var clock = new ManualTimeProvider(DateTimeOffset.Parse("2026-12-05T12:00:00Z"));
        var first = DeterministicCoordinator(clock, new SqlGameStateStore(factory, fault));
        var enrolled = first.EnrollHandler("raider-one");
        first.ReadyUp(enrolled.AccessToken, new ReadyUpRequest("crash-admission-ready"));
        fault.Arm();
        clock.Now += TimeSpan.FromSeconds(30);
        Assert.Throws<SimulatedSqlCrashException>(() => first.AdvanceRaids());
        var committedAtCrash = crashPhase == SqlCommitPhase.AfterCommit;
        using (var atCrash = factory.CreateDbContext())
        {
            Assert.Equal(committedAtCrash, atCrash.WorldCheckpoints.Any());
            Assert.Equal(
                committedAtCrash,
                atCrash.PrivateEventOutbox.Any(row =>
                    row.SourceEventId.StartsWith("hub:admit:")));
        }
        if (crashPhase == SqlCommitPhase.AfterCommit)
            Assert.False(first.GetHandlerProjection(enrolled.AccessToken).IsHome);

        var restarted = DeterministicCoordinator(clock, new SqlGameStateStore(factory));
        var afterRestart = restarted.GetHandlerProjection(enrolled.AccessToken);
        if (crashPhase == SqlCommitPhase.AfterCommit)
        {
            Assert.False(afterRestart.IsHome);
            Assert.NotNull(afterRestart.CurrentRaidId);
        }
        else
        {
            Assert.True(afterRestart.IsHome);
            Assert.Null(afterRestart.CurrentRaidId);
            clock.Now += TimeSpan.FromSeconds(30);
            restarted.AdvanceRaids();
            afterRestart = restarted.GetHandlerProjection(enrolled.AccessToken);
            Assert.False(afterRestart.IsHome);
        }

        using var database = factory.CreateDbContext();
        Assert.Single(database.Accounts);
        Assert.Single(database.RaiderStates);
        Assert.Single(database.InventoryStates);
        Assert.Single(database.BalanceStates);
        Assert.Single(database.ActiveRaidRecoveries);
        Assert.Single(database.WorldCheckpoints);
    }

    [Fact]
    public void CorruptCheckpointUsesDocumentedVoidFallback()
    {
        var factory = SqlServerTestDatabase.CreateFresh();
        var clock = new ManualTimeProvider(DateTimeOffset.Parse("2026-12-05T12:00:00Z"));
        var first = DeterministicCoordinator(clock, new SqlGameStateStore(factory));
        var enrolled = first.EnrollHandler("raider-one");
        first.ReadyUp(enrolled.AccessToken, new ReadyUpRequest("corrupt-ready"));
        var beforeAdmission = first.GetHandlerProjection(enrolled.AccessToken);
        clock.Now += TimeSpan.FromSeconds(30);
        first.AdvanceRaids();
        using (var persisted = factory.CreateDbContext())
        {
            var recovery = Assert.Single(persisted.ActiveRaidRecoveries);
            Assert.False(string.IsNullOrWhiteSpace(recovery.PreAdmissionRaiderStateType));
            Assert.False(string.IsNullOrWhiteSpace(recovery.PreAdmissionRaiderStateJson));
            Assert.False(string.IsNullOrWhiteSpace(recovery.PreAdmissionInventoryJson));
            Assert.False(string.IsNullOrWhiteSpace(recovery.PreAdmissionBalanceJson));
        }
        using (var database = factory.CreateDbContext())
        {
            var checkpoint = Assert.Single(database.WorldCheckpoints);
            var state = JsonNode.Parse(checkpoint.StateJson)!.AsObject();
            state["Items"] = new JsonArray();
            checkpoint.StateJson = state.ToJsonString();
            database.SaveChanges();
        }

        var restarted = DeterministicCoordinator(clock, new SqlGameStateStore(factory));
        var projection = restarted.GetHandlerProjection(enrolled.AccessToken);

        Assert.True(projection.IsHome);
        Assert.Null(projection.CurrentRaidId);
        Assert.Equal(beforeAdmission.Coins, projection.Coins);
        Assert.Equal(beforeAdmission.SignalCurrent, projection.SignalCurrent);
        Assert.Equal(beforeAdmission.SupplyStock!.OrderBy(item => item.CatalogId),
            projection.SupplyStock!.OrderBy(item => item.CatalogId));
        Assert.Equal(beforeAdmission.StagedSupplies!.OrderBy(item => item.CatalogId),
            projection.StagedSupplies!.OrderBy(item => item.CatalogId));
        Assert.Contains(restarted.GetHandlerComms(
                enrolled.AccessToken, sinceSequence: 0, limit: 200).Entries,
            entry => entry.Kind == "RestartRaidCheckpointFallback");
        using var check = factory.CreateDbContext();
        Assert.Empty(check.ActiveRaidRecoveries);
        Assert.Empty(check.WorldCheckpoints);
    }

    [Fact]
    public void PreparationEntryIdsAreUniqueAcrossRaiderStreams()
    {
        var factory = SqlServerTestDatabase.CreateFresh();
        var clock = new ManualTimeProvider(DateTimeOffset.Parse("2026-12-05T12:00:00Z"));
        var coordinator = DeterministicCoordinator(clock, new SqlGameStateStore(factory));
        var one = coordinator.EnrollHandler("raider-one");
        var two = coordinator.EnrollHandler("raider-two");

        using var database = factory.CreateDbContext();
        var readyEntries = database.DomainLedgerEntries
            .Where(entry => entry.Kind == "PreparationReady")
            .ToArray();

        Assert.Equal(2, readyEntries.Length);
        Assert.Equal(2, readyEntries.Select(entry => entry.EntryId).Distinct().Count());
        Assert.Equal(2, readyEntries.Select(entry => entry.TransactionId).Distinct().Count());
        Assert.Contains(readyEntries, entry => entry.RaiderId == one.Projection.PlayerId);
        Assert.Contains(readyEntries, entry => entry.RaiderId == two.Projection.PlayerId);
    }

    [Fact]
    public void CustodyTransactionsUseItemAndBatchAggregatePolicies()
    {
        var factory = SqlServerTestDatabase.CreateFresh();
        var store = new SqlGameStateStore(factory);
        using (var seed = store.BeginUnitOfWork())
        {
            store.Inventory.Ensure("raider-indexed", () =>
                ShopCatalog.CreateWeaponInstance(ShopCatalog.GetStarterWeapon(), "weapon-indexed"));
            seed.Commit();
        }
        using (var change = store.BeginUnitOfWork())
        {
            store.Inventory.Get("raider-indexed").Stash.ReplaceItems([
                new ItemView("item-indexed", "catalog-indexed", "Indexed Item", 42, "Test item")
            ]);
            change.Commit();
        }

        using var database = factory.CreateDbContext();
        var transaction = database.DomainTransactions.Single(
            row => row.AggregateId == "item-indexed");

        Assert.Equal("Item", transaction.AggregateType);
        Assert.Equal("item-indexed", transaction.AggregateId);
        Assert.Equal(RaidSimulation.LegacyRulesVersion, transaction.RulesVersion);

        using (var batch = store.BeginUnitOfWork())
        {
            store.Inventory.Get("raider-indexed").Stash.ReplaceItems([
                new ItemView("item-indexed", "catalog-indexed", "Indexed Item", 42, "Test item"),
                new ItemView("item-batch-one", "catalog-batch-one", "Batch One", 4, "Test item"),
                new ItemView("item-batch-two", "catalog-batch-two", "Batch Two", 6, "Test item")
            ]);
            batch.Commit();
        }

        using var latest = factory.CreateDbContext();
        var batchEntryIds = latest.DomainLedgerEntries
            .Where(entry => entry.ItemInstanceId == "item-batch-one"
                || entry.ItemInstanceId == "item-batch-two")
            .Select(entry => entry.TransactionId)
            .ToArray();
        var batchTransactionId = Assert.Single(batchEntryIds.Distinct());
        var batchTransaction = latest.DomainTransactions.Single(
            row => row.TransactionId == batchTransactionId);
        Assert.Equal("Raider", batchTransaction.AggregateType);
        Assert.Equal("raider-indexed", batchTransaction.AggregateId);
    }

    [Fact]
    public void RaidTransactionsPersistTheEffectiveLifeRulesVersion()
    {
        var factory = SqlServerTestDatabase.CreateFresh();
        var (coordinator, clock, raider) = AdmitDeterministicRaider(
            factory,
            lifeOptions: new LifeDecisionOptions(true, false));
        AdvanceUntilHome(coordinator, clock, raider);

        using var database = factory.CreateDbContext();
        var settlement = database.DomainTransactions.Single(row =>
            row.AggregateType == "Raider" &&
            row.AggregateId == raider.Projection.PlayerId &&
            row.OperationType == "RaidSettlementStarted");
        Assert.Equal(RaidSimulation.LifeRulesVersion, settlement.RulesVersion);
        Assert.All(
            database.DomainTransactions.Where(row =>
                row.OperationType == "WorldItemCustodyChanged"),
            row => Assert.Equal(
                RaidSimulation.LifeRulesVersion,
                row.RulesVersion));
        Assert.All(database.DomainTransactions, row =>
            Assert.Equal(
                RaidSimulation.LifeRulesVersion,
                row.RulesVersion));
    }

    [Fact]
    public void CheckpointRollbackRestoresPrivateJournalEntries()
    {
        var factory = SqlServerTestDatabase.CreateFresh();
        var fault = new OneShotSqlCrash(
            SqlCommitKind.Checkpoint,
            SqlCommitPhase.BeforeSave);
        var (coordinator, clock, enrolled) = AdmitDeterministicRaider(factory, fault);
        var before = JsonSerializer.Serialize(
            coordinator.GetHandlerComms(
                enrolled.AccessToken, sinceSequence: 0, limit: 200).Entries);
        fault.Arm();
        clock.Now += TimeSpan.FromSeconds(30);

        Assert.Throws<SimulatedSqlCrashException>(() => coordinator.AdvanceRaids());

        Assert.Equal(
            before,
            JsonSerializer.Serialize(
                coordinator.GetHandlerComms(
                    enrolled.AccessToken, sinceSequence: 0, limit: 200).Entries));
    }

    [Fact]
    public void OutageRecoveryCompletesCommittedRaidWithoutStartingFutureRaids()
    {
        var recoveredFactory = SqlServerTestDatabase.CreateFresh();
        var (_, recoveryClock, recoveryRaider) = AdmitDeterministicRaider(recoveredFactory);
        recoveryClock.Now += TimeSpan.FromHours(1);

        var recovered = DeterministicCoordinator(
            recoveryClock, new SqlGameStateStore(recoveredFactory));
        var actual = recovered.GetHandlerProjection(recoveryRaider.AccessToken);

        Assert.True(actual.IsHome);
        Assert.Null(actual.CurrentRaidId);
        Assert.Equal(0, actual.Coins);
        using var database = recoveredFactory.CreateDbContext();
        Assert.Empty(database.WorldCheckpoints);
        Assert.Single(database.RaidSettlementReceipts);
        Assert.Empty(database.ActiveRaidRecoveries);
    }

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
        await using (var resetCheck = factory.CreateDbContext())
        {
            Assert.Empty(await resetCheck.PrivateEventOutbox.AsNoTracking().ToListAsync());
            Assert.Empty(await resetCheck.PrivateEventCursors.AsNoTracking().ToListAsync());
        }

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
        Assert.Equal(
            restored.RaiderId,
            (await check.PrivateEventCursors.AsNoTracking().SingleAsync()).RaiderId);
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
        await using (var resetCheck = factory.CreateDbContext())
        {
            Assert.Empty(await resetCheck.PrivateEventOutbox.AsNoTracking().ToListAsync());
            Assert.Empty(await resetCheck.PrivateEventCursors.AsNoTracking().ToListAsync());
        }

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
        await using var check = factory.CreateDbContext();
        Assert.Equal(
            recovered.RaiderId,
            (await check.PrivateEventCursors.AsNoTracking().SingleAsync()).RaiderId);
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
        first.Ledger.TryAppend(new DomainLedgerEntry(
            "ledger-crash", "raider-crash", "account-crash", "transaction-crash",
            "CoinsCredited", At: DateTimeOffset.UnixEpoch, CoinDelta: 72));
        transaction.Commit();

        var restarted = new SqlGameStateStore(factory);

        Assert.Equal("raider-crash", restarted.Accounts.FindBySlot("raider-one")?.RaiderId);
        Assert.Equal(72, restarted.Balances.Get("raider-crash").Coins);
        Assert.True(restarted.RequestReceipts.TryGet<Receipt>(
            "account-crash", "support", "request-crash", out var replay));
        Assert.Equal(new Receipt("accepted"), replay);
        Assert.Contains(restarted.Ledger.Read("raider-crash"),
            entry => entry.EntryId == "ledger-crash");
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
    public void RestartResumesCommittedActiveRaidFromCheckpoint()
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
        var beforeRestart = first.GetHandlerProjection(enrolled.AccessToken);
        Assert.NotNull(beforeRestart.CurrentRaidId);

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
        Assert.False(afterRestart.IsHome);
        Assert.Equal(beforeRestart.CurrentRaidId, afterRestart.CurrentRaidId);
        Assert.NotNull(afterRestart.CurrentRaidId);
        Assert.Equal(beforeAdmission.SignalCurrent - 2, afterRestart.SignalCurrent);
        Assert.Equal(beforeAdmission.StagedSupplies!.OrderBy(item => item.CatalogId),
            afterRestart.StagedSupplies!.OrderBy(item => item.CatalogId));
        Assert.Single(new SqlGameStateStore(factory).PendingRaidRecoveries);
        Assert.DoesNotContain(restarted.GetHandlerComms(
                enrolled.AccessToken, sinceSequence: 0, limit: 200).Entries,
            entry => entry.Kind is "RestartRaidVoided" or "RestartRaidCheckpointFallback");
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

        var projection = restarted.GetHandlerProjection(enrolled.AccessToken);
        Assert.False(projection.DutyEnabled);
        Assert.False(projection.IsHome);
        Assert.NotNull(projection.CurrentRaidId);
    }

    [Fact]
    public void RestartPreservesCommittedHubActivityAndHomeReadiness()
    {
        var factory = SqlServerTestDatabase.CreateFresh();
        var clock = new ManualTimeProvider(DateTimeOffset.Parse("2026-12-07T12:00:00Z"));
        var first = new RaidCoordinator(
            clock, null, null, null, false, null, null, null,
            BalanceExperimentArm.Arm3Baseline,
            stateStore: new SqlGameStateStore(factory));
        var enrolled = first.EnrollHandler("raider-one");
        first.SetDuty(enrolled.AccessToken, false);

        clock.Now += TimeSpan.FromMinutes(11);
        first.AdvanceRaids();

        var restarted = new RaidCoordinator(
            clock, null, null, null, false, null, null, null,
            BalanceExperimentArm.Arm3Baseline,
            stateStore: new SqlGameStateStore(factory));
        var entries = restarted.GetHandlerComms(
            enrolled.AccessToken, sinceSequence: 0, limit: 200).Entries;

        Assert.Contains(entries, entry => entry.Kind == "HubReady");
        Assert.Contains(entries, entry => entry.Kind == "HubActivity");
        Assert.Contains(
            restarted.GetHandlerProjection(enrolled.AccessToken).Comms,
            entry => entry.Kind is "HubReady" or "HubActivity");
    }

    [Fact]
    public void RetentionPrunePersistsCopiedCommsRemoval()
    {
        var factory = SqlServerTestDatabase.CreateFresh();
        var clock = new ManualTimeProvider(DateTimeOffset.Parse("2026-12-07T12:00:00Z"));
        var first = new RaidCoordinator(
            clock, null, null, null, false, null, null, null,
            BalanceExperimentArm.Arm3Baseline,
            stateStore: new SqlGameStateStore(factory));
        var enrolled = first.EnrollHandler("raider-one");
        first.SetDuty(enrolled.AccessToken, false);
        clock.Now += TimeSpan.FromMinutes(11);
        first.AdvanceRaids();
        clock.Now += TimeSpan.FromDays(31);

        Assert.True(first.CleanupPrivateEventRetention() > 0);

        var restarted = new RaidCoordinator(
            clock, null, null, null, false, null, null, null,
            BalanceExperimentArm.Arm3Baseline,
            stateStore: new SqlGameStateStore(factory));
        Assert.Empty(restarted.GetHandlerProjection(enrolled.AccessToken).Comms);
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
        Assert.Single(restarted.GetHandlerComms(
                enrolled.AccessToken, sinceSequence: 0, limit: 200).Entries,
            entry => entry.SourceEventId == "hub:preparation:2:ready");
        Assert.DoesNotContain(restarted.GetHandlerComms(
                enrolled.AccessToken, sinceSequence: 0, limit: 200).Entries,
            entry => entry.Kind == "PreparationVisitRecoveredAsIs");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    public void PreparationVisitCommitCrashNeverPersistsAStartedPlanWithoutErrands(
        int crashPhaseValue)
    {
        var crashPhase = (SqlCommitPhase)crashPhaseValue;
        var factory = SqlServerTestDatabase.CreateFresh();
        var clock = new ManualTimeProvider(
            DateTimeOffset.Parse("2026-12-07T12:00:00Z"));
        var allowed = new HashSet<string>(StringComparer.Ordinal);
        var fault = new OneShotSqlCrash(SqlCommitKind.Checkpoint, crashPhase);
        var store = new SqlGameStateStore(factory, fault);
        var first = DeterministicCoordinator(clock, store, allowed.Contains);
        var account = first.CreateIdentityAccount("issuer", "visit-crash");
        var token = first.GetIdentityAccessToken(
            account.AccountId, account.SessionGeneration);
        allowed.Add(account.AccountId);
        fault.Arm();
        clock.Now += TimeSpan.FromMinutes(10);

        Assert.Throws<SimulatedSqlCrashException>(() => first.AdvanceRaids());

        using (var atCrash = factory.CreateDbContext())
        {
            var row = Assert.Single(atCrash.RaiderStates);
            var state = JsonNode.Parse(row.StateJson)!.AsObject();
            var visit = state["HomeVisit"]!.GetValue<int>();
            var started = state["PreparationStartedVisit"]!.GetValue<int>();
            var completed = state["PreparationCompletedVisit"]!.GetValue<int>();
            var errands = state["PendingErrands"]!.AsArray();
            Assert.False(
                started == visit && completed != visit && errands.Count == 0,
                "The visit start was persisted without a plan or completion.");
        }

        var restarted = DeterministicCoordinator(
            clock, new SqlGameStateStore(factory), allowed.Contains);
        restarted.AdvanceRaids();
        Assert.True(restarted.GetHandlerProjection(token).IsHome);
        clock.Now += TimeSpan.FromSeconds(30);
        restarted.AdvanceRaids();
        Assert.False(restarted.GetHandlerProjection(token).IsHome);
        Assert.NotNull(restarted.GetHandlerProjection(token).CurrentRaidId);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    public void OrphanRecoverySqlCrashCommitsMarkerAndDetailAtomically(
        int crashPhaseValue)
    {
        var crashPhase = (SqlCommitPhase)crashPhaseValue;
        var factory = SqlServerTestDatabase.CreateFresh();
        var clock = new ManualTimeProvider(
            DateTimeOffset.Parse("2026-12-07T12:00:00Z"));
        var allowed = new HashSet<string>(StringComparer.Ordinal);
        var first = DeterministicCoordinator(
            clock, new SqlGameStateStore(factory), allowed.Contains);
        var account = first.CreateIdentityAccount("issuer", "orphan-crash");
        var token = first.GetIdentityAccessToken(
            account.AccountId, account.SessionGeneration);
        allowed.Add(account.AccountId);
        first.ResetPreparationForTesting(token, 500, clock.Now);
        first.DropPreparationErrandsForTesting(token);
        clock.Now += TimeSpan.FromMinutes(10);
        first.GetHandlerProjection(token);

        JsonObject beforeState;
        string beforeInventory;
        int beforeCoins;
        int beforeFreeSignal;
        int beforeBankedSignal;
        long beforeCursor;
        int beforeLedgerCount;
        var fault = new OneShotSqlCrash(
            SqlCommitKind.Checkpoint, crashPhase);
        var faultedStore = new SqlGameStateStore(factory, fault);
        using (var before = factory.CreateDbContext())
        {
            var raider = Assert.Single(before.RaiderStates);
            beforeState = JsonNode.Parse(raider.StateJson)!.AsObject();
            beforeInventory = Assert.Single(before.InventoryStates).StateJson;
            var balance = Assert.Single(before.BalanceStates);
            beforeCoins = balance.Coins;
            beforeFreeSignal = balance.FreeSignal;
            beforeBankedSignal = balance.BankedSignal;
            beforeCursor = Assert.Single(before.PrivateEventCursors).LastSequence;
            beforeLedgerCount = before.DomainLedgerEntries.Count();
        }
        fault.Arm();

        Assert.Throws<SimulatedSqlCrashException>(() =>
            DeterministicCoordinator(clock, faultedStore, allowed.Contains));

        var restarted = DeterministicCoordinator(
            clock, new SqlGameStateStore(factory), allowed.Contains);
        var recovered = restarted.GetHandlerProjection(token);
        Assert.True(recovered.IsHome);
        Assert.Single(restarted.GetHandlerComms(
                token, sinceSequence: 0, limit: 200).Entries,
            entry => entry.Kind == "PreparationVisitRecoveredAsIs");

        using (var after = factory.CreateDbContext())
        {
            var raider = Assert.Single(after.RaiderStates);
            var afterState = JsonNode.Parse(raider.StateJson)!.AsObject();
            var visit = beforeState["HomeVisit"]!.GetValue<int>();
            Assert.Equal(visit, afterState["PreparationCompletedVisit"]!.GetValue<int>());
            afterState["PreparationCompletedVisit"] = beforeState[
                "PreparationCompletedVisit"]!.GetValue<int>();
            Assert.True(JsonNode.DeepEquals(beforeState, afterState));

            Assert.Equal(beforeInventory,
                Assert.Single(after.InventoryStates).StateJson);
            var balance = Assert.Single(after.BalanceStates);
            Assert.Equal(beforeCoins, balance.Coins);
            Assert.Equal(beforeFreeSignal, balance.FreeSignal);
            Assert.Equal(beforeBankedSignal, balance.BankedSignal);
            Assert.Equal(beforeLedgerCount, after.DomainLedgerEntries.Count());
            Assert.Equal(beforeCursor + 1,
                Assert.Single(after.PrivateEventCursors).LastSequence);
            var detail = Assert.Single(after.PrivateEventOutbox.Where(
                row => row.SourceEventId.EndsWith(":completed-as-is")));
            Assert.Equal(beforeCursor + 1, detail.Sequence);
            Assert.Equal(clock.Now, detail.OccurredAtUtc);
        }

        clock.Now += TimeSpan.FromSeconds(30);
        restarted.AdvanceRaids();
        Assert.False(restarted.GetHandlerProjection(token).IsHome);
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

    private static (RaidCoordinator Coordinator, ManualTimeProvider Clock, EnrolledHandler Raider)
        AdmitDeterministicRaider(
            IDbContextFactory<AfkDbContext> factory,
            ISqlCommitFaultInjector? fault = null,
            LifeDecisionOptions? lifeOptions = null)
    {
        var clock = new ManualTimeProvider(DateTimeOffset.Parse("2026-12-05T12:00:00Z"));
        var coordinator = DeterministicCoordinator(
            clock,
            new SqlGameStateStore(factory, fault),
            lifeOptions: lifeOptions);
        var enrolled = coordinator.EnrollHandler("raider-one");
        coordinator.ReadyUp(enrolled.AccessToken, new ReadyUpRequest("deterministic-ready"));
        clock.Now += TimeSpan.FromSeconds(30);
        coordinator.AdvanceRaids();
        Assert.NotNull(coordinator.GetHandlerProjection(enrolled.AccessToken).CurrentRaidId);
        return (coordinator, clock, enrolled);
    }

    private static RaidCoordinator DeterministicCoordinator(
        ManualTimeProvider clock,
        IGameStateStore store,
        Func<string, bool>? canParticipateAutonomously = null,
        LifeDecisionOptions? lifeOptions = null)
    {
        var nextId = 0;
        var nextSeed = 0;
        return new RaidCoordinator(
            clock,
            null,
            null,
            null,
            fastPacing: false,
            nextSeed: () => 104729 + nextSeed++,
            traderSeed: 8675309,
            nextId: () => $"deterministic-{++nextId:0000}",
            BalanceExperimentArm.Arm3Baseline,
            stateStore: store,
            canParticipateAutonomously: canParticipateAutonomously,
            lifeOptions: lifeOptions);
    }

    private static void AdvanceUntilHome(
        RaidCoordinator coordinator,
        ManualTimeProvider clock,
        EnrolledHandler raider)
    {
        for (var pulse = 0;
             pulse < 80
             && !coordinator.GetHandlerProjection(raider.AccessToken).IsHome;
             pulse++)
        {
            clock.Now += TimeSpan.FromSeconds(30);
            coordinator.AdvanceRaids();
        }
        Assert.True(coordinator.GetHandlerProjection(raider.AccessToken).IsHome);
    }

    private static void AdvanceUntilCrash(
        RaidCoordinator coordinator,
        ManualTimeProvider clock,
        EnrolledHandler raider)
    {
        for (var pulse = 0; pulse < 80; pulse++)
        {
            clock.Now += TimeSpan.FromSeconds(30);
            try
            {
                coordinator.AdvanceRaids();
            }
            catch (SimulatedSqlCrashException)
            {
                return;
            }
            Assert.NotNull(coordinator.GetHandlerProjection(raider.AccessToken));
        }
        throw new Xunit.Sdk.XunitException("The settlement crash phase was not reached.");
    }

    private static string StableProjection(HandlerProjection projection)
    {
        var raid = projection.Raid;
        return JsonSerializer.Serialize(new ProjectionFingerprint(
            projection.IsHome,
            projection.CurrentRaidId,
            projection.Coins,
            projection.SignalCurrent,
            projection.StashCount,
            projection.StashValue,
            projection.EquippedWeapon is null
                ? null
                : $"{projection.EquippedWeapon.CatalogId}:{projection.EquippedWeapon.CurrentDurability}",
            projection.OwnedWeapons?
                .OrderBy(weapon => weapon.CatalogId)
                .Select(weapon => $"{weapon.CatalogId}:{weapon.CurrentDurability}")
                .ToArray() ?? [],
            projection.Stash?
                .OrderBy(item => item.CatalogId)
                .Select(item => $"{item.CatalogId}:{item.Value}")
                .ToArray() ?? [],
            projection.SupplyStock?.OrderBy(item => item.CatalogId).ToArray() ?? [],
            projection.Shield,
            raid?.Revision,
            raid?.Status,
            raid?.MyHealth,
            raid?.Players.OrderBy(player => player.PlayerId).ToArray() ?? []));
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

        Assert.False(restarted.GetHandlerProjection(one.AccessToken).IsHome);
        Assert.False(restarted.GetHandlerProjection(two.AccessToken).IsHome);
        Assert.Equal(2, new SqlGameStateStore(factory).PendingRaidRecoveries.Count);
        Assert.DoesNotContain(restarted.GetHandlerComms(
                one.AccessToken, sinceSequence: 0, limit: 200).Entries,
            entry => entry.Kind is "RestartRaidVoided" or "RestartRaidCheckpointFallback");
        Assert.DoesNotContain(restarted.GetHandlerComms(
                two.AccessToken, sinceSequence: 0, limit: 200).Entries,
            entry => entry.Kind is "RestartRaidVoided" or "RestartRaidCheckpointFallback");
    }

    private sealed record Receipt(string Value);

    private sealed record ProjectionFingerprint(
        bool IsHome,
        string? CurrentRaidId,
        int Coins,
        int SignalCurrent,
        int StashCount,
        int StashValue,
        string? EquippedWeapon,
        IReadOnlyList<string> OwnedWeapons,
        IReadOnlyList<string> Stash,
        IReadOnlyList<OwnedSupplyStack> SupplyStock,
        OwnedShieldView? Shield,
        int? RaidRevision,
        string? RaidStatus,
        int? Health,
        IReadOnlyList<PlayerView> Players);

    private sealed class OneShotSqlCrash(
        SqlCommitKind targetKind,
        SqlCommitPhase targetPhase) : ISqlCommitFaultInjector
    {
        private bool armed;
        private bool thrown;

        public void Arm() => armed = true;

        public void BeforePhase(SqlCommitPhase phase, SqlCommitKind kind)
        {
            if (!armed || thrown || kind != targetKind || phase != targetPhase)
                return;
            thrown = true;
            throw new SimulatedSqlCrashException();
        }
    }

    private sealed class SimulatedSqlCrashException : Exception;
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
            var options = CreateEmptyOptions();
            using (var database = new AfkDbContext(options))
            {
                database.Database.EnsureDeleted();
                database.Database.Migrate();
            }
            return new TestDbContextFactory(options);
        }
    }

    public static DbContextOptions<AfkDbContext> CreateEmptyOptions()
    {
        lock (Gate)
        {
            var options = new DbContextOptionsBuilder<AfkDbContext>()
                .UseSqlServer(ConnectionString, sql => sql.UseCompatibilityLevel(160))
                .Options;
            using var database = new AfkDbContext(options);
            database.Database.EnsureDeleted();
            return options;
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
