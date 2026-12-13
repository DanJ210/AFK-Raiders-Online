using System.IO.Compression;
using System.Text.Json;
using AFKRaiders.Server.Domain;
using AFKRaiders.Server.Persistence;

namespace AFKRaiders.Server.Tests;

public sealed class PrivateJournalReconnectTests
{
    [Fact]
    public void ExpiredCursorReturnsReplacementSnapshotAndResetSequence()
    {
        var clock = new JournalClock(DateTimeOffset.Parse("2026-12-07T12:00:00Z"));
        var store = new InMemoryGameStateStore();
        var coordinator = new RaidCoordinator(
            clock, null, null, null, false,
            () => 104729, 8675309, null,
            BalanceExperimentArm.Arm3Baseline,
            stateStore: store);
        var handler = coordinator.EnrollHandler("raider-one");
        var oldSequence = store.PrivateEvents.Cursor(
            handler.Projection.PlayerId).LastSequence + 1;
        store.PrivateEvents.Upsert(
            handler.Projection.PlayerId,
            new HandlerJournalEntryView(
                oldSequence,
                "expired:source",
                null,
                clock.Now.AddDays(-31),
                "ExpiredPrivateEvent",
                "Diary",
                "expired private entry"));

        Assert.Equal(1, coordinator.CleanupPrivateEventRetention());
        var response = coordinator.GetHandlerComms(
            handler.AccessToken, sinceSequence: 0, limit: 200);

        Assert.Equal("cursor_expired", response.SnapshotReset);
        Assert.Equal(handler.Projection.PlayerId, response.Snapshot!.PlayerId);
        Assert.Equal(oldSequence, response.Cursor!.RetentionFloorSequence);
        Assert.Equal(oldSequence, response.NextSequence);
    }

    [Fact]
    public void RetentionPrunesCopiedCommsFromReplacementSnapshots()
    {
        var clock = new JournalClock(DateTimeOffset.Parse("2026-12-07T12:00:00Z"));
        var coordinator = new RaidCoordinator(
            clock, null, null, null, false,
            () => 104729, 8675309, null,
            BalanceExperimentArm.Arm3Baseline,
            stateStore: new InMemoryGameStateStore());
        var handler = coordinator.EnrollHandler("raider-one");
        coordinator.SetDuty(handler.AccessToken, false);
        clock.Now += TimeSpan.FromMinutes(11);
        coordinator.AdvanceRaids();
        Assert.Contains(
            coordinator.GetHandlerProjection(handler.AccessToken).Comms,
            entry => entry.Kind is "HubReady" or "HubActivity");

        clock.Now += TimeSpan.FromDays(31);
        Assert.True(coordinator.CleanupPrivateEventRetention() > 0);
        var response = coordinator.GetHandlerComms(
            handler.AccessToken, sinceSequence: 0, limit: 200);

        Assert.NotNull(response.SnapshotReset);
        Assert.Empty(response.Snapshot!.Comms);
    }

    [Fact]
    public void DurableJournalPayloadReplaysOwnerAllocationsAndReadsLegacyRows()
    {
        var entry = new HandlerJournalEntryView(
            12,
            "raid:old:12",
            "raid-old",
            DateTimeOffset.Parse("2026-12-07T12:00:00Z"),
            "ItemAllocated",
            "Raid",
            "I recover a Signal Fan.\nRaider: The reception improved.",
            Location: "Market",
            ItemName: "Signal Fan",
            ItemInstanceId: "item-signal-fan",
            OpportunityId: "market-locker",
            ThreadId: "market:one",
            FactsText: "Mira recovered Signal Fan. Tess recovered Forbidden Tape.",
            CorrelationId: "support:legacy",
            ActionType: "Spend",
            ReceiptOutcome: "applied")
        {
            OwnerAllocations =
            [
                new OwnedJournalAllocation(
                    "raid:old:12",
                    "raid-old",
                    "market-locker",
                    "market:one",
                    12,
                    "Signal Fan",
                    "item-signal-fan")
            ]
        };

        var restored = PrivateEventJournalPayload.Deserialize(
            PrivateEventJournalPayload.Serialize(entry));
        var response = RaidCoordinator.ProjectCommsForTransport(
            new PagedCommsResponse([restored], 1, 12, false)
            {
                OwnerDisplayName = "Mira"
            });
        var safe = Assert.Single(response.Entries);
        Assert.Contains("Signal Fan", safe.FactsText);
        Assert.DoesNotContain("Forbidden Tape", safe.FactsText);
        Assert.Contains("reception improved", safe.Text);
        Assert.Single(restored.OwnerAllocations!);
        Assert.Equal("support:legacy", restored.CorrelationId);
        Assert.Equal("Spend", restored.ActionType);
        Assert.Equal("applied", restored.ReceiptOutcome);

        var legacyJson = JsonSerializer.SerializeToUtf8Bytes(entry with
        {
            OwnerAllocations = null,
            CorrelationId = null,
            ActionType = null,
            ReceiptOutcome = null
        });
        using var legacyOutput = new MemoryStream();
        using (var compressor = new BrotliStream(
                   legacyOutput,
                   CompressionLevel.Fastest,
                   leaveOpen: true))
            compressor.Write(legacyJson);
        var legacy = PrivateEventJournalPayload.Deserialize(legacyOutput.ToArray());

        Assert.Null(legacy.OwnerAllocations);
        Assert.Null(legacy.CorrelationId);
        Assert.Null(legacy.ActionType);
        Assert.Null(legacy.ReceiptOutcome);
        Assert.Equal(entry.Text, legacy.Text);
    }

    [Fact]
    public void OwnershipMetadataUpdateKeepsExistingJournalSequence()
    {
        var store = new InMemoryPrivateEventStore();
        var original = new HandlerJournalEntryView(
            1,
            "raid:one:7",
            "raid-one",
            DateTimeOffset.Parse("2026-12-07T12:00:00Z"),
            "EncounterResolved",
            "Diary",
            "I finish the search.",
            Location: "Market",
            OpportunityId: "market-locker",
            FactsText: "Search complete.");

        Assert.True(store.Upsert("raider-one", original));
        Assert.True(store.Upsert("raider-one", original with
        {
            Sequence = 2,
            OwnerAllocations =
            [
                new OwnedJournalAllocation(
                    "raid:one:8",
                    "raid-one",
                    "market-locker",
                    "search:market",
                    8,
                    "Signal Fan",
                    "item-signal-fan")
            ]
        }));

        var updated = Assert.Single(store.Read("raider-one"));
        Assert.Equal(1, updated.Sequence);
        Assert.Single(updated.OwnerAllocations!);
        Assert.Equal(1, store.Cursor("raider-one").LastSequence);
    }

    [Fact]
    public void IncrementalCommsPageAvoidsFullJournalReadAndResetSnapshot()
    {
        var clock = new JournalClock(DateTimeOffset.Parse("2026-12-07T12:00:00Z"));
        var inner = new InMemoryGameStateStore();
        var privateEvents = new CountingPrivateEventStore(inner.PrivateEvents);
        var store = new CountingGameStateStore(inner, privateEvents);
        var coordinator = new RaidCoordinator(
            clock, null, null, null, false,
            () => 104729, 8675309, null,
            BalanceExperimentArm.Arm3Baseline,
            stateStore: store);
        var handler = coordinator.EnrollHandler("raider-one");
        var current = privateEvents.Cursor(handler.Projection.PlayerId).LastSequence;
        privateEvents.ResetReadCount();

        var incremental = coordinator.GetHandlerComms(
            handler.AccessToken, sinceSequence: current, limit: 200);

        Assert.Empty(incremental.Entries);
        Assert.Null(incremental.Snapshot);
        Assert.Equal(0, privateEvents.ReadCount);

        var reset = coordinator.GetHandlerComms(handler.AccessToken);

        Assert.NotNull(reset.Snapshot);
        Assert.True(privateEvents.ReadCount > 0);
    }

    private sealed class CountingGameStateStore(
        IGameStateStore inner,
        IPrivateEventStore privateEvents) : IGameStateStore
    {
        public IAccountStore Accounts => inner.Accounts;
        public IInventoryStore Inventory => inner.Inventory;
        public IBalanceStore Balances => inner.Balances;
        public IDomainLedgerStore Ledger => inner.Ledger;
        public IRequestReceiptStore RequestReceipts => inner.RequestReceipts;
        public IPrivateEventStore PrivateEvents => privateEvents;
        public IRaiderStateStore<TState> Raiders<TState>() => inner.Raiders<TState>();
        public IRaidWorldStateStore<TState> Worlds<TState>() => inner.Worlds<TState>();
        public ISharedStockStore<TKey, TStock> SharedStock<TKey, TStock>()
            where TKey : notnull => inner.SharedStock<TKey, TStock>();
        public IStorageUnitOfWork BeginUnitOfWork(
            bool captureRollback = true,
            StorageCheckpoint checkpoint = StorageCheckpoint.All) =>
            inner.BeginUnitOfWork(captureRollback, checkpoint);
        public void CaptureUnitOfWorkSnapshot(
            StorageCheckpoint checkpoint = StorageCheckpoint.All) =>
            inner.CaptureUnitOfWorkSnapshot(checkpoint);
    }

    private sealed class CountingPrivateEventStore(
        IPrivateEventStore inner) : IPrivateEventStore
    {
        public bool IncludeFullJournalInProjection => inner.IncludeFullJournalInProjection;
        public int ReadCount { get; private set; }
        public int Count(string raiderId) => inner.Count(raiderId);
        public PrivateJournalCursor Cursor(string raiderId) => inner.Cursor(raiderId);
        public IReadOnlyList<HandlerJournalEntryView> Read(string raiderId)
        {
            ReadCount++;
            return inner.Read(raiderId);
        }
        public PagedCommsResponse Page(
            string raiderId,
            long? sinceSequence,
            int limit) =>
            inner.Page(raiderId, sinceSequence, limit);
        public bool Upsert(string raiderId, HandlerJournalEntryView entry) =>
            inner.Upsert(raiderId, entry);
        public void Remove(string raiderId) => inner.Remove(raiderId);
        public int Prune(DateTimeOffset cutoffUtc) => inner.Prune(cutoffUtc);
        public void ResetReadCount() => ReadCount = 0;
    }

    private sealed class JournalClock(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = now;
        public override DateTimeOffset GetUtcNow() => Now;
    }
}
