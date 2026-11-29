using AFKRaiders.Server.Content;
using AFKRaiders.Server.Domain;

namespace AFKRaiders.Server.Tests;

public sealed class DiaryAsideSelectorTests
{
    private static readonly DateTimeOffset At = DateTimeOffset.Parse("2026-11-16T00:00:00Z");

    [Fact]
    public void OnlyApprovedPrivateCandidatesFillCommittedSlotsAndUseTheGovernor()
    {
        var selector = Enabled();
        var memory = new NarrationSelectionMemory();
        var evt = ItemAllocated("Single Sock");
        var selected = Enumerable.Range(0, 9)
            .Select(_ => Select(selector, evt, memory))
            .ToArray();

        Assert.All(selected, line => Assert.StartsWith("TEST LINE", line));
        Assert.DoesNotContain(selected, line => line.Contains("draft only", StringComparison.Ordinal));
        Assert.Contains("TEST LINE approved Single Sock.", selected);
        Assert.All(selected.Skip(1).Zip(selected, (next, previous) => (next, previous)),
            pair => Assert.NotEqual(pair.previous, pair.next));
    }

    [Fact]
    public void MissingSlotAndFailedFactSignOrOutcomeGatesAreIneligible()
    {
        var selector = Enabled();
        var memory = new NarrationSelectionMemory();
        Assert.Null(selector.TrySelect(
            new RaidEvent(1, At, "OpportunityExhausted", ["one"], Location: "Market",
                OpportunityId: "market-locker", OriginalText: "The opportunity is exhausted."),
            "one", "Brawler", [memory]));

        var zeroShield = ShieldEvent(0);
        Assert.Null(selector.TrySelect(zeroShield, "one", "Brawler", [memory]));
        Assert.Equal("TEST LINE positive shield loss.",
            Select(selector, ShieldEvent(2), memory));

        var heading = ExitEvent("heading for extraction");
        var staying = ExitEvent("staying for now");
        Assert.Equal("TEST LINE heading outcome.", Select(selector, heading, new()));
        Assert.Equal("TEST LINE staying outcome.", Select(selector, staying, new()));

        var otherItem = ItemAllocated("Other Item");
        var chosen = Enumerable.Range(0, 4).Select(_ => Select(selector, otherItem, new())).ToArray();
        Assert.DoesNotContain(chosen, line => line.Contains("approved Other Item", StringComparison.Ordinal));
    }

    [Fact]
    public void SharedEventsAndDisabledSettingNeverEnterTheNewPool()
    {
        var shared = ItemAllocated("Single Sock") with { ParticipantIds = ["one", "two"] };
        var memory = new NarrationSelectionMemory();
        Assert.Null(Enabled().TrySelect(shared, "one", "Brawler", [memory]));
        Assert.Null(new DiaryAsideSelector(false, AsidePoolContent.Default).TrySelect(
            ItemAllocated("Single Sock"), "one", "Brawler", [memory]));
        Assert.Equal(0, memory.Snapshot().QuoteCount);
    }

    [Fact]
    public void SameEventsAndMemoriesProduceTheSameResultEveryTime()
    {
        var events = Enumerable.Range(0, 30).Select(index =>
            (index % 3) switch
            {
                0 => ItemAllocated("Single Sock"),
                1 => ShieldEvent(3),
                _ => ExitEvent(index % 2 == 0 ? "heading for extraction" : "staying for now")
            }).ToArray();
        string[] Run()
        {
            var selector = Enabled();
            var memory = new NarrationSelectionMemory();
            return events.Select(evt => selector.TrySelect(evt, "one", "Brawler", [memory]) ?? "<fallback>").ToArray();
        }

        Assert.Equal(Run(), Run());
    }

    [Fact]
    public void EnabledEmptyProductionPoolAlwaysFallsBack()
    {
        var memory = new NarrationSelectionMemory();
        Assert.Null(new DiaryAsideSelector(true, AsidePoolContent.Empty).TrySelect(
            ItemAllocated("Single Sock"), "one", "Brawler", [memory]));
        Assert.Null(new DiaryAsideSelector(false, AsidePoolContent.Empty).TrySelect(
            ItemAllocated("Single Sock"), "one", "Brawler", [memory]));
        Assert.Equal(0, memory.Snapshot().QuoteCount);
    }

    [Fact]
    public void ApprovedProductionLineWithoutSelectionDependencyIsIneligible()
    {
        var evt = new RaidEvent(1, At, "OpportunityExhausted", ["one"], Location: "Market",
            OpportunityId: "market-locker", OriginalText: "The opportunity is exhausted.");
        Assert.Null(new DiaryAsideSelector(true, AsidePoolContent.Default)
            .TrySelect(evt, "one", "Cautious", [new()]));
    }

    [Fact]
    public void SparseNewPoolBlendsWithLegacyLinesThroughTheExistingGovernor()
    {
        var selector = new DiaryAsideSelector(true, Fixture(), 2);
        var memory = new NarrationSelectionMemory();
        var legacy = new[] { "LEGACY A", "LEGACY B", "LEGACY C" };
        var selected = Enumerable.Range(0, 100)
            .Select(_ => selector.TrySelect(ItemAllocated("Single Sock"), "one",
                "Brawler", [memory], legacy))
            .ToArray();

        var newCount = selected.Count(line =>
            line?.StartsWith("TEST LINE", StringComparison.Ordinal) == true);
        Assert.All(selected, line => Assert.NotNull(line));
        Assert.InRange(newCount, 55, 65);
        Assert.Contains(selected, line => legacy.Contains(line, StringComparer.Ordinal));
        Assert.DoesNotContain(selected, line =>
            line?.Contains("draft only", StringComparison.Ordinal) == true);
    }

    private static string Select(DiaryAsideSelector selector, RaidEvent evt, NarrationSelectionMemory memory) =>
        selector.TrySelect(evt, "one", "Brawler", [memory])
            ?? throw new InvalidOperationException("Expected a fixture line.");

    private static DiaryAsideSelector Enabled() => new(true, Fixture());

    private static AsidePoolContent Fixture()
    {
        using var stream = File.OpenRead(Path.Combine(
            AppContext.BaseDirectory, "Fixtures", "aside-pool.fixture.json"));
        return AsidePoolContent.Read(stream);
    }

    private static RaidEvent ItemAllocated(string item) =>
        new(1, At, "ItemAllocated", ["one"], Location: "Market", ItemName: item, ItemValue: 1,
            OriginalText: $"One recovered {item} (+1 value). Securing cargo with industrial tape.");

    private static RaidEvent ShieldEvent(int loss) =>
        new(1, At, "ShieldAbsorbed", ["one"], Location: "Market",
            OriginalText: $"Shield lost {loss} charge, 0 HP got through. Raider called that 'a learning invoice.'");

    private static RaidEvent ExitEvent(string outcome) =>
        new(1, At, "ExtractionDecision", ["one"], Location: "Market", Reason: "GreedCheck",
            OriginalText: $"Greed Check: 30% exit chance; {outcome}. Greed 2.");
}
