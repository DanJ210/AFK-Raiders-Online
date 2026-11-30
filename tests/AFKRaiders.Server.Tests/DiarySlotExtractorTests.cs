using System.Text;
using System.Text.Json;
using AFKRaiders.Server.Content;
using AFKRaiders.Server.Domain;

namespace AFKRaiders.Server.Tests;

public sealed class DiarySlotExtractorTests
{
    private static readonly DateTimeOffset At = DateTimeOffset.Parse("2026-11-08T00:00:00Z");

    [Fact]
    public void ExtractsOnlyCommittedOwnerVisibleFacts()
    {
        var item = Event("HiddenPocketSalvaged", "Secret Hidden Pocket preserved Raider's Widget, Mk. II (Value: 3)! Medbay drones recovered the concealed salvage.",
            item: "Raider's Widget, Mk. II") with { ItemValue = 3, ItemInstanceId = "item-one" };
        Assert.Equal("Raider's Widget, Mk. II", DiarySlotExtractor.Extract(item, "one").Item);
        Assert.Equal(new DiarySlots(), DiarySlotExtractor.Extract(item, "other"));

        var damage = Event("UnmitigatedDamage", "Shield depleted! Chassis takes 4 unmitigated kinetic damage from Captain's robot, Mk. II.");
        Assert.Equal("Captain's robot, Mk. II", DiarySlotExtractor.Extract(damage, "one").Source);
        Assert.Equal("Market", DiarySlotExtractor.Extract(damage, "one").Location);
        Assert.Null(DiarySlotExtractor.Extract(Event("Downed", "One is downed.", reason: "secret attacker"), "one").Source);
        Assert.Null(DiarySlotExtractor.Extract(Event("Downed", "One is downed. The floor is judgmental.", reason: "floor"), "one").Source);
        Assert.Null(DiarySlotExtractor.Extract(Event("KnockedOut", "One was knocked out. floor is mentioned.", reason: "floor"), "one").Source);
        Assert.Equal("Captain's robot, Mk. II", DiarySlotExtractor.Extract(Event("KnockedOut",
            "One was KNOCKED OUT. A line. Cause: Captain's robot, Mk. II.", reason: "Captain's robot, Mk. II"), "one").Source);
    }

    [Fact]
    public void SharedAwardsRequireVisibleMatchingRecipientAndUnambiguousItem()
    {
        var evt = new RaidEvent(1, At, "SearchCompleted", ["one", "two"], Location: "Market",
            Awards: [new("id", "Widget's End.", "two", "Two")],
            OriginalText: "Staycation locker search complete. Two recovered Widget's End..");
        Assert.Null(DiarySlotExtractor.Extract(evt, "one").Item);
        Assert.Equal("Widget's End.", DiarySlotExtractor.Extract(evt, "two").Item);
        Assert.Null(DiarySlotExtractor.Extract(evt with { Awards = null }, "two").Item);
        Assert.Null(DiarySlotExtractor.Extract(evt with { OriginalText = "No awards." }, "two").Item);
    }

    [Fact]
    public void ParsesExactConditionRobotAndActivityReceipts()
    {
        var hazard = Event("HazardWarning", "Apology Weather: exposed footing at Market. Impact in 10s; 12 raw damage before resilience/shields.");
        Assert.Equal("Apology Weather", DiarySlotExtractor.Extract(hazard, "one").Condition);
        Assert.Null(DiarySlotExtractor.Extract(hazard with { Location = "Salvage Yard" }, "one").Condition);
        var robot = Event("RobotDefeated", "Roomba Prime is disabled. Its salvage cargo is claimed on the spot; the Service Depot locker has nothing further to offer.");
        Assert.Equal("Roomba Prime", DiarySlotExtractor.Extract(robot, "one").Robot);
        var encounter = Event("RobotCombatStarted", "One encounters Captain's Bot, Mk. II at Market. It beeps.");
        Assert.Equal("Captain's Bot, Mk. II", DiarySlotExtractor.Extract(encounter, "one").Robot);
        Assert.Null(DiarySlotExtractor.Extract(encounter with
        {
            OriginalText = "One encounters x encounters Bot at Market. It beeps."
        }, "one").Robot);
        Assert.Equal("Captain's Bot, Mk. II", DiarySlotExtractor.Extract(Event("RobotParticipantJoined",
            "One joins the fight against Captain's Bot, Mk. II. The shared health pool is 12/12."), "one").Robot);
        var interrupted = Event("ActivityInterrupted", "Rummaging interrupted for extraction; shared deadlines and other Raiders continue.", activity: "Rummaging");
        Assert.Equal("rummaging", DiarySlotExtractor.Extract(interrupted, "one").Activity);
        Assert.Equal("fighting a robot", DiarySlotExtractor.Extract(interrupted with
        {
            Activity = "FightingRobot",
            OriginalText = "FightingRobot interrupted for extraction; shared deadlines and other Raiders continue."
        }, "one").Activity);
        Assert.Equal("waiting for an exit decision", DiarySlotExtractor.Extract(interrupted with
        {
            Activity = "WaitingForExitDecision",
            OriginalText = "WaitingForExitDecision interrupted for extraction; shared deadlines and other Raiders continue."
        }, "one").Activity);
        Assert.Null(DiarySlotExtractor.Extract(interrupted with { Activity = "Ready" }, "one").Activity);
        Assert.Null(DiarySlotExtractor.Extract(interrupted with { OriginalText = "not a receipt" }, "one").Activity);
        Assert.Equal("surveying", DiarySlotExtractor.Extract(Event("AreaDiary", "One watches the area.", activity: "Surveying"), "one").Activity);
    }

    [Fact]
    public void PersonalityDirectionsUseReceiptAndRequireUnequalValues()
    {
        var evt = Event("PersonalityChanged", "Completed searching: Greed 3 -> 4; Mood 2 -> 1; resilience 0.", reason: "Completed searching");
        var slots = DiarySlotExtractor.Extract(evt, "one");
        Assert.Equal("searching", slots.Activity);
        Assert.Equal(DiaryDirection.Increased, slots.GreedDirection);
        Assert.Equal(DiaryDirection.Decreased, slots.MoodDirection);
        var equal = evt with { OriginalText = "Completed searching: Greed 4 -> 4; Mood 1 -> 1; resilience 0." };
        Assert.Null(DiarySlotExtractor.Extract(equal, "one").GreedDirection);
        Assert.Null(DiarySlotExtractor.Extract(equal, "one").MoodDirection);
        Assert.Null(DiarySlotExtractor.Extract(evt with { Reason = "Staying deeper" }, "one").GreedDirection);
        Assert.Null(DiarySlotExtractor.Extract(evt with { OriginalText = "malformed" }, "one").Activity);
    }

    [Fact]
    public void NoMappingOrEmptyFactsNeverProduceGuessedSlotsAndShieldNeedsPositiveLoss()
    {
        var evt = new RaidEvent(1, At, "OpportunityExhausted", ["one"], OpportunityId: "market-locker");
        Assert.Null(DiarySlotExtractor.Extract(evt, "one").Opportunity);
        IReadOnlyDictionary<string, string> fixtureNames = new Dictionary<string, string>
        {
            ["market-locker"] = "Staycation Locker",
            ["raw"] = "raw"
        };
        Assert.Equal("Staycation Locker", DiarySlotExtractor.Extract(evt, "one", fixtureNames).Opportunity);
        Assert.Null(DiarySlotExtractor.Extract(evt with { OpportunityId = "raw" }, "one", fixtureNames).Opportunity);
        Assert.Null(DiarySlotExtractor.Extract(evt with { OpportunityId = "unknown" }, "one", fixtureNames).Opportunity);
        Assert.Equal(new DiarySlots(), DiarySlotExtractor.Extract(evt with { OpportunityId = "unknown" }, "one"));
        var shield = Event("ShieldAbsorbed", "Shield lost 0 charge, 0 HP got through. Raider called that 'a learning invoice.'");
        Assert.False(DiarySlotExtractor.Extract(shield, "one").PositiveShieldLoss);
        Assert.True(DiarySlotExtractor.Extract(shield with { OriginalText = "Shield lost 2 charge, 0 HP got through. Raider called that 'a learning invoice.'" }, "one").PositiveShieldLoss);
        Assert.False(DiarySlotExtractor.Extract(shield with { OriginalText = "Shield lost 2 charge." }, "one").PositiveShieldLoss);
    }

    [Fact]
    public void PartBSlotsUseCommittedNamesAndRecognizeHubAndRaidActivities()
    {
        var noLocation = new RaidEvent(1, At, "Arrived", ["one"], OriginalText: "One arrives.");
        Assert.Null(DiarySlotExtractor.Extract(noLocation, "one").Location);
        Assert.Equal("Market", DiarySlotExtractor.Extract(Event("Arrived", "One arrives."), "one").Location);

        var interrupted = Event("ActivityInterrupted",
            "Rummaging interrupted for extraction; shared deadlines and other Raiders continue.",
            activity: "Rummaging");
        Assert.Equal("rummaging", DiarySlotExtractor.Extract(interrupted, "one").Activity);
        Assert.Equal("hanging out", DiarySlotExtractor.Extract(interrupted with
        {
            Location = "Desperanza", Activity = "HangingOut",
            OriginalText = "HangingOut interrupted for extraction; shared deadlines and other Raiders continue."
        }, "one").Activity);
        Assert.Null(DiarySlotExtractor.Extract(interrupted with { Activity = "Ready" }, "one").Activity);

        var search = Event("Search",
            "One begins Staycation Locker at Market. Searches the fittings without changing the deadline.",
            activity: "Searching");
        Assert.Equal("Staycation Locker", DiarySlotExtractor.Extract(search, "one").Source);
        var completed = Event("SearchCompleted",
            "Staycation locker search complete. One recovered Widget (+3 value).");
        Assert.Equal("Staycation locker", DiarySlotExtractor.Extract(completed, "one").Source);
        Assert.Null(DiarySlotExtractor.Extract(search with { OriginalText = "One searches vaguely." }, "one").Source);
    }

    [Fact]
    public void PartBSelectionGatesAcceptPresentFactsAndRejectMissingOrSharedFacts()
    {
        var scenarios = new[]
        {
            CreateScenario(
                "location", "Arrived", "default",
                new RaidEvent(1, At, "Arrived", ["one"], Location: "Market"),
                "TEST Market.",
                requiredSlot: "location"),
            CreateScenario(
                "activity", "ActivityInterrupted", "default",
                new RaidEvent(1, At, "ActivityInterrupted", ["one"], Location: "Market",
                    Activity: "Rummaging",
                    OriginalText: "Rummaging interrupted for extraction; shared deadlines and other Raiders continue."),
                "TEST rummaging.",
                requiredSlot: "activity"),
            CreateScenario(
                "source", "UnmitigatedDamage", "default",
                new RaidEvent(1, At, "UnmitigatedDamage", ["one"], Location: "Market",
                    OriginalText: "Shield depleted! Chassis takes 4 unmitigated kinetic damage from Captain's robot, Mk. II."),
                "TEST Captain's robot, Mk. II.",
                requiredSlot: "source"),
            CreateScenario(
                "heading", "ExtractionDecision", "heading",
                new RaidEvent(1, At, "ExtractionDecision", ["one"], Location: "Market",
                    OriginalText: "Greed Check: 25% exit chance; heading for extraction. Greed 40."),
                "TEST outcome.",
                gateType: "outcome", gateValue: "heading"),
            CreateScenario(
                "staying", "ExtractionDecision", "staying",
                new RaidEvent(1, At, "ExtractionDecision", ["one"], Location: "Market",
                    OriginalText: "Deadline urgency: 100% exit chance; staying for now. Greed 40."),
                "TEST outcome.",
                gateType: "outcome", gateValue: "staying"),
            CreateScenario(
                "shield", "ShieldAbsorbed", "default",
                new RaidEvent(1, At, "ShieldAbsorbed", ["one"], Location: "Market",
                    OriginalText: "Shield lost 2 charge, 1 HP got through. Raider called that 'a learning invoice.'"),
                "TEST outcome.",
                gateType: "positiveShieldLoss", gateValue: "true")
        };

        foreach (var scenario in scenarios)
        {
            Assert.Equal(scenario.Expected, scenario.Selector.TrySelect(
                scenario.Event, "one", "Brawler", [new NarrationSelectionMemory()]));
            var missing = scenario.Event with
            {
                OriginalText = scenario.Id is "location"
                    ? scenario.Event.OriginalText
                    : "uncommitted or malformed receipt",
                Location = scenario.Id == "location" ? null : scenario.Event.Location,
                Activity = scenario.Id == "activity" ? null : scenario.Event.Activity
            };
            Assert.Null(scenario.Selector.TrySelect(
                missing, "one", "Brawler", [new NarrationSelectionMemory()]));
            Assert.Null(scenario.Selector.TrySelect(
                scenario.Event with { ParticipantIds = ["one", "two"] },
                "one", "Brawler", [new NarrationSelectionMemory(), new NarrationSelectionMemory()]));
        }
    }

    [Fact]
    public void PositiveShieldGateRejectsZeroAndMissingLoss()
    {
        var selector = Selector("ShieldAbsorbed", "default", gateType: "positiveShieldLoss",
            gateValue: "true");
        Assert.Null(selector.TrySelect(Event("ShieldAbsorbed",
            "Shield lost 0 charge, 1 HP got through. Raider called that 'a learning invoice.'"),
            "one", "Brawler", [new NarrationSelectionMemory()]));
        Assert.Null(selector.TrySelect(Event("ShieldAbsorbed", "Shield receipt missing loss."),
            "one", "Brawler", [new NarrationSelectionMemory()]));
    }

    [Theory]
    [InlineData("AreaDiary")]
    [InlineData("AreaActivityStarted")]
    [InlineData("AreaActivityCompleted")]
    public void ActivityGateRequiresTheExactCommittedAreaActivity(string eventKind)
    {
        var selector = Selector(eventKind, "default", gateType: "activity", gateValue: "Surveying");
        var memory = new NarrationSelectionMemory();
        var surveying = Event(eventKind, "One surveys the area.", activity: "Surveying");

        Assert.Equal("TEST outcome.", selector.TrySelect(surveying, "one", "Brawler", [memory]));
        Assert.Null(selector.TrySelect(surveying with { Activity = "surveying" }, "one", "Brawler", [memory]));
        Assert.Null(selector.TrySelect(surveying with { Activity = "Checking" }, "one", "Brawler", [memory]));
        Assert.Null(selector.TrySelect(surveying with { Activity = null }, "one", "Brawler", [memory]));
    }

    [Fact]
    public void KnockoutSentenceCauseIsIneligibleWhenTheTemplateNeedsANounPhrase()
    {
        var cause = "World deadline expired before extraction";
        var evt = new RaidEvent(1, At, "KnockedOut", ["one"], Location: "Market", Reason: cause,
            OriginalText: $"One was KNOCKED OUT. A line. Cause: {cause}.");
        var nounPhrase = Selector("KnockedOut", "default", "source",
            textOverride: "{source} ended my careful calculations.");
        var quoted = Selector("KnockedOut", "default", "source",
            textOverride: "The reason is '{source}'; the math remains impolite.");

        Assert.Null(nounPhrase.TrySelect(evt, "one", "Brawler", [new NarrationSelectionMemory()]));
        Assert.Equal($"The reason is '{cause}'; the math remains impolite.",
            quoted.TrySelect(evt, "one", "Brawler", [new NarrationSelectionMemory()]));
    }

    private static SelectionScenario CreateScenario(string id, string eventKind, string subFamily,
        RaidEvent evt, string expected, string? requiredSlot = null,
        string? gateType = null, string? gateValue = null) =>
        new(id, Selector(eventKind, subFamily, requiredSlot, gateType, gateValue), evt, expected);

    private static DiaryAsideSelector Selector(string eventKind, string subFamily,
        string? requiredSlot = null, string? gateType = null, string? gateValue = null,
        string? textOverride = null)
    {
        var requiredSlots = requiredSlot is null
            ? new Dictionary<string, string>()
            : new Dictionary<string, string>
            {
                [requiredSlot] = requiredSlot == "activity" ? "lowercase-gerund" : "exact"
            };
        var text = textOverride ?? (requiredSlot is null ? "TEST outcome." : $"TEST {{{requiredSlot}}}.");
        var gate = gateType is null ? null : new Dictionary<string, string>
        {
            ["type"] = gateType, ["value"] = gateValue ?? ""
        };
        var document = new
        {
            schemaVersion = 1,
            opportunityNames = new Dictionary<string, string>(),
            lines = new object[]
            {
                new
                {
                    id = $"test-{eventKind}-{subFamily}",
                    eventKind,
                    subFamily,
                    trait = "Brawler",
                    shape = "J",
                    requiredSlots,
                    gate,
                    mode = "Genre tension",
                    status = "approved",
                    selectionReady = true,
                    reviewer = "test reviewer",
                    approvalDate = "2026-11-29",
                    text
                }
            }
        };
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(document)));
        return new DiaryAsideSelector(true, AsidePoolContent.Read(stream));
    }

    private sealed record SelectionScenario(string Id, DiaryAsideSelector Selector,
        RaidEvent Event, string Expected);

    private static RaidEvent Event(string kind, string text, string? reason = null,
        string? activity = null, string? item = null) =>
        new(1, At, kind, ["one"], Location: "Market", Activity: activity,
            ItemName: item, Reason: reason, OriginalText: text);
}
