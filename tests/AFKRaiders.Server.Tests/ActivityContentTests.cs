using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using AFKRaiders.Server.Content;
using AFKRaiders.Server.Domain;

namespace AFKRaiders.Server.Tests;

public sealed class ActivityContentTests
{
    [Fact]
    public void HubActivityNarrationFingerprintIsPinned()
    {
        var content = ActivityContent.LoadBundled();
        var lines = content.Activities
            .SelectMany(activity => new[] { activity.Id }
                .Concat(activity.Stages.SelectMany(stage =>
                    new[] { stage.Id, stage.Caption }
                        .Concat(stage.Lines.Select(line => line.Text))))
                .Concat(activity.Outcomes.Completed.Lines.Select(line => line.Text))
                .Concat(activity.Outcomes.Interrupted.SelectMany(interruption =>
                    interruption.Outcome.Lines.Select(line => line.Text))))
            .ToArray();

        Assert.Equal(
            "297E2A2F8C8372AC3FA49FF3176E50F8D218B45D6D2F1036089E7380D66ECA01",
            Convert.ToHexString(SHA256.HashData(
                Encoding.UTF8.GetBytes(string.Join('\n', lines)))));
    }

    [Fact]
    public void BundledCatalogLoadsAndRemainsDisabledForSelection()
    {
        var content = ActivityContent.LoadBundled();
        Assert.Equal(9, content.Activities.Count);
        Assert.Equal("desperanza-activities-ko1-v1", content.ContentVersion);
        var activity = Assert.IsType<ActivityDefinition>(content.Find("hub-arc-paperwork"));
        Assert.Equal("hub-arc-paperwork", activity.Id);
        Assert.True(activity.IsFallback);
        Assert.NotNull(content.Find("hub-office-vending-argument"));
        Assert.NotNull(content.Find("hub-gear-locker-inspection"));
        Assert.All(activity.Stages, stage => Assert.Empty(stage.Effects));
        Assert.All(content.Activities, definition =>
            Assert.All(definition.Stages, stage => Assert.Empty(stage.Effects)));

        var selector = new ActivitySelector(content);
        Assert.Null(selector.TrySelect(Request("disabled")));

        var enabled = new ActivitySelector(content, enabled: true);
        var first = enabled.TrySelect(Request("enabled", stageId: "taking-a-number"));
        Assert.NotNull(first);
        Assert.Equal(activity.Id, first.Activity.Id);
        Assert.Equal("taking-a-number", first.Stage.Id);
    }

    [Fact]
    public void KnockedOutMedicalWingSelectionUsesBundledFallback()
    {
        var selector = new ActivitySelector(
            ActivityContent.LoadBundled(),
            enabled: true);
        var selected = selector.TrySelect(new ActivitySelectionRequest(
            "ko-wing-test",
            "KNOCKED_OUT",
            Subphase: "medical-wing",
            PrimaryTrait: "Cautious",
            RemainingSeconds: 3600,
            StageId: "medical-wing-check-in"));

        Assert.NotNull(selected);
        Assert.Equal("ko-medical-wing-recovery", selected.Activity.Id);
        Assert.Equal("medical-wing-check-in", selected.Stage.Id);
    }

    [Theory]
    [InlineData(
        "hub-office-vending-argument",
        "handler-certification-office",
        "Gadgeteer")]
    [InlineData(
        "hub-gear-locker-inspection",
        "gear-weirdos",
        "Brawler")]
    public void ContentKitActivitiesRemainEffectFreeAndSelectable(
        string activityId,
        string hubPlaceId,
        string primaryTrait)
    {
        var content = ActivityContent.LoadBundled();
        var activity = Assert.IsType<ActivityDefinition>(content.Find(activityId));
        Assert.All(activity.Stages, stage => Assert.Empty(stage.Effects));

        var selector = new ActivitySelector(content, enabled: true);
        var selected = selector.TrySelect(Request(
            $"content-kit:{activityId}",
            hubPlaceId: hubPlaceId,
            primaryTrait: primaryTrait));

        Assert.NotNull(selected);
        Assert.Equal(activityId, selected.Activity.Id);
    }

    [Theory]
    [InlineData("hub-arc-paperwork", "handler-certification-office")]
    [InlineData("hub-gear-tinkering", "gear-weirdos")]
    public void ExistingHubFallbackRemainsSelectable(
        string activityId,
        string hubPlaceId)
    {
        var selector = new ActivitySelector(
            ActivityContent.LoadBundled(),
            enabled: true);
        var selected = selector.TrySelect(Request(
            $"content-kit:fallback:{activityId}",
            hubPlaceId: hubPlaceId,
            primaryTrait: "Cautious"));

        Assert.NotNull(selected);
        Assert.Equal(activityId, selected.Activity.Id);
    }

    [Fact]
    public void StageSpecificSelectionFiltersCandidatesBeforeChoosingAnActivity()
    {
        var document = BundledDocument();
        var normal = Activity(document);
        normal["isFallback"] = false;
        var fallback = normal.DeepClone().AsObject();
        fallback["id"] = "hub-arc-paperwork-fallback";
        fallback["displayName"] = "A.R.C. paperwork fallback";
        fallback["isFallback"] = true;

        foreach (var stageNode in fallback["stages"]!.AsArray())
        {
            var stage = stageNode!.AsObject();
            stage["id"] = $"{stage["id"]!.GetValue<string>()}-fallback";
            MakeLinesUnique(stage["lines"]!.AsArray(), "fallback");
        }

        var outcomes = fallback["outcomes"]!.AsObject();
        MakeLinesUnique(outcomes["completed"]!["lines"]!.AsArray(), "fallback");
        foreach (var interruption in outcomes["interrupted"]!.AsArray())
            MakeLinesUnique(interruption!["outcome"]!["lines"]!.AsArray(), "fallback");
        document["activities"]!.AsArray().Add(fallback);

        var content = Read(document.ToJsonString(), gameplayEffectsEnabled: false);
        var selector = new ActivitySelector(content, enabled: true);
        var requestedStageId = fallback["stages"]![0]!["id"]!.GetValue<string>();

        var result = selector.TrySelect(Request(
            "stage-specific",
            requestedStageId,
            hubPlaceId: "medbay"));

        Assert.NotNull(result);
        Assert.Equal("hub-arc-paperwork-fallback", result.Activity.Id);
        Assert.Equal(requestedStageId, result.Stage.Id);
    }

    [Theory]
    [InlineData("{")]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("{\"schemaVersion\":1,\"schemaVersion\":1}")]
    public void StrictParsingRejectsMalformedNullMissingAndDuplicateProperties(string json)
    {
        var exception = Assert.Throws<InvalidDataException>(() => Read(json));
        Assert.Contains(ActivityContent.BundledCatalog, exception.Message);
    }

    [Theory]
    [InlineData("unknownProperty")]
    [InlineData("missingRequired")]
    [InlineData("duplicateText")]
    [InlineData("gap")]
    [InlineData("overlap")]
    [InlineData("missingEnd")]
    [InlineData("invertedCondition")]
    [InlineData("invertedDuration")]
    [InlineData("missingFallback")]
    [InlineData("gameplayEffect")]
    [InlineData("wrongPolicy")]
    [InlineData("invertedMagnitude")]
    [InlineData("effectAfterDuration")]
    [InlineData("effectContext")]
    [InlineData("effectTickCeiling")]
    [InlineData("effectActivityCeiling")]
    [InlineData("wrongTubeDuration")]
    [InlineData("rawArc")]
    [InlineData("longLine")]
    [InlineData("unknownSlot")]
    [InlineData("malformedSlot")]
    public void InvalidDefinitionsFailWithSourceContext(string mutation)
    {
        var document = BundledDocument();
        var activity = Activity(document);
        var firstStage = Stage(document, 0);
        var firstLine = firstStage["lines"]![0]!.AsObject();
        switch (mutation)
        {
            case "unknownProperty":
                firstLine["unknown"] = true;
                break;
            case "missingRequired":
                firstLine.Remove("family");
                break;
            case "duplicateText":
                firstStage["lines"]![1]!["text"] =
                    "  I TAKE A NUMBER. It is lower than the one called before mine. ";
                break;
            case "gap":
                firstStage["progressToPermille"] = 332;
                break;
            case "overlap":
                activity["stages"]![1]!["progressFromPermille"] = 332;
                break;
            case "missingEnd":
                activity["stages"]![2]!["progressToPermille"] = 999;
                break;
            case "invertedCondition":
                activity["eligibility"]!["minConditionPermille"] = 900;
                activity["eligibility"]!["maxConditionPermille"] = 100;
                break;
            case "invertedDuration":
                activity["duration"]!["minTicks"] = 4;
                activity["duration"]!["maxTicks"] = 3;
                break;
            case "missingFallback":
                activity["isFallback"] = false;
                break;
            case "gameplayEffect":
                firstStage["effects"]!.AsArray().Add(Effect());
                break;
            case "wrongPolicy":
                var wrongPolicy = Effect();
                wrongPolicy["serverPolicy"] = "existing-world-opportunity";
                firstStage["effects"]!.AsArray().Add(wrongPolicy);
                break;
            case "invertedMagnitude":
                var inverted = Effect();
                inverted["magnitudeBand"] = new JsonObject { ["min"] = 5, ["max"] = 1 };
                firstStage["effects"]!.AsArray().Add(inverted);
                break;
            case "effectAfterDuration":
                activity["duration"] = new JsonObject
                {
                    ["mode"] = "ticks",
                    ["tickSeconds"] = 1,
                    ["minTicks"] = 1,
                    ["maxTicks"] = 1
                };
                var late = Effect();
                late["atTick"] = 2;
                firstStage["effects"]!.AsArray().Add(late);
                break;
            case "effectContext":
                activity["context"] = new JsonObject
                {
                    ["kind"] = "KNOCKED_OUT",
                    ["subphase"] = "medical-wing"
                };
                var loot = Effect();
                loot["kind"] = "loot";
                loot["serverPolicy"] = "existing-world-opportunity";
                loot["magnitudeBand"] = new JsonObject { ["min"] = 1, ["max"] = 1 };
                firstStage["effects"]!.AsArray().Add(loot);
                break;
            case "effectTickCeiling":
                var tooLargeTick = Effect();
                tooLargeTick["magnitudeBand"] = new JsonObject { ["min"] = 1, ["max"] = 6 };
                firstStage["effects"]!.AsArray().Add(tooLargeTick);
                break;
            case "effectActivityCeiling":
                var firstRunEffect = Effect();
                firstRunEffect["id"] = "test-heal-one";
                firstRunEffect["magnitudeBand"] = new JsonObject { ["min"] = 4, ["max"] = 4 };
                var secondRunEffect = Effect();
                secondRunEffect["id"] = "test-heal-two";
                secondRunEffect["magnitudeBand"] = new JsonObject { ["min"] = 4, ["max"] = 4 };
                var thirdRunEffect = Effect();
                thirdRunEffect["id"] = "test-heal-three";
                thirdRunEffect["magnitudeBand"] = new JsonObject { ["min"] = 4, ["max"] = 4 };
                firstStage["effects"]!.AsArray().Add(firstRunEffect);
                Stage(document, 1)["effects"]!.AsArray().Add(secondRunEffect);
                Stage(document, 2)["effects"]!.AsArray().Add(thirdRunEffect);
                break;
            case "wrongTubeDuration":
                activity["context"] = new JsonObject
                {
                    ["kind"] = "EXTRACTING",
                    ["subphase"] = "tube"
                };
                activity["duration"] = new JsonObject
                {
                    ["mode"] = "ticks",
                    ["tickSeconds"] = 60,
                    ["minTicks"] = 2,
                    ["maxTicks"] = 2
                };
                break;
            case "rawArc":
                firstLine["text"] = "I file an ARC release form.";
                break;
            case "longLine":
                firstLine["text"] = $"I {new string('x', 175)} end.";
                break;
            case "unknownSlot":
                firstLine["text"] = "I inspect {unknownThing}.";
                break;
            case "malformedSlot":
                firstLine["text"] = "I inspect {zoneName.";
                break;
        }

        var allowEffects = mutation is "wrongPolicy" or "invertedMagnitude"
            or "effectAfterDuration" or "effectContext"
            or "effectTickCeiling" or "effectActivityCeiling";
        var exception = Assert.Throws<InvalidDataException>(() =>
            Read(document.ToJsonString(), allowEffects));
        Assert.Contains(ActivityContent.BundledCatalog, exception.Message);
    }

    [Theory]
    [InlineData("hub-medbay-patch-up")]
    [InlineData("hub-trader-haggling")]
    [InlineData("hub-gate-queue")]
    public void NamedHubActivitiesRequireEightLinesPerStage(string activityId)
    {
        var document = BundledDocument();
        var activity = Activity(document);
        activity["id"] = activityId;
        activity["stages"]![0]!["lines"]!.AsArray().RemoveAt(7);
        Assert.Throws<InvalidDataException>(() => Read(document.ToJsonString()));
    }

    [Fact]
    public void OptionalEffectFieldsUseTheDocumentedDefaultsWhenGameplayIsExplicitlyEnabled()
    {
        var document = BundledDocument();
        var effect = Effect();
        effect.Remove("atTick");
        effect.Remove("oncePerRun");
        Stage(document, 0)["effects"]!.AsArray().Add(effect);

        var content = Read(document.ToJsonString(), gameplayEffectsEnabled: true);
        var loaded = content.Activities[0].Stages[0].Effects.Single();
        Assert.True(loaded.OncePerRun);
        Assert.Null(loaded.AtTick);
    }

    [Fact]
    public void SamePresentationKeyProducesTheSamePickWithoutChangingGameplayRolls()
    {
        var content = ActivityContent.LoadBundled();
        var selector = new ActivitySelector(content, enabled: true);
        var gameplayBefore = RaidConditions.Roll(303, "activity-selection-separation");

        var first = selector.TrySelect(Request("stable-key", stageId: "proving-identity"));
        var second = selector.TrySelect(Request("stable-key", stageId: "proving-identity"));

        Assert.NotNull(first);
        Assert.NotNull(second);
        Assert.Equal(first.Activity.Id, second.Activity.Id);
        Assert.Equal(first.Stage.Id, second.Stage.Id);
        Assert.Equal(first.Line.Id, second.Line.Id);
        Assert.Equal(gameplayBefore,
            RaidConditions.Roll(303, "activity-selection-separation"));
        Assert.Equal(
            ActivitySelector.PresentationRoll("activity-v1:stable-key:activity"),
            ActivitySelector.PresentationRoll("activity-v1:stable-key:activity"));
    }

    [Fact]
    public void SelectionNeverFallsBackAcrossContextAndHonorsCooldown()
    {
        var selector = new ActivitySelector(
            ActivityContent.LoadBundled(),
            enabled: true);

        Assert.Null(selector.TrySelect(new ActivitySelectionRequest(
            "wrong-context",
            "RAID",
            MapId: "desperanza-surface-route-v1",
            ZoneId: "damp_battlegrounds",
            LocationId: "market")));
        Assert.Null(selector.TrySelect(Request(
            "cooled",
            cooledDownActivityIds: [
                "hub-arc-paperwork",
                "hub-office-vending-argument"
            ])));
    }

    [Fact]
    public void SelectionRequiresTheMinimumDurationToFitBeforeTheDeadline()
    {
        var document = BundledDocument();
        Activity(document)["duration"] = new JsonObject
        {
            ["mode"] = "ticks",
            ["tickSeconds"] = 60,
            ["minTicks"] = 3,
            ["maxTicks"] = 3
        };
        var selector = new ActivitySelector(
            Read(document.ToJsonString(), gameplayEffectsEnabled: false),
            enabled: true);

        Assert.Null(selector.TrySelect(Request(
            "too-late",
            remainingSeconds: 179,
            hubPlaceId: "medbay")));
        Assert.NotNull(selector.TrySelect(Request(
            "fits",
            remainingSeconds: 180,
            hubPlaceId: "medbay")));
    }

    [Fact]
    public void LastThirtyExactLinesAndLastFiveFamiliesAreExcluded()
    {
        var recent = Enumerable.Range(0, 29)
            .Select(index => new ActivitySelectionHistoryEntry($"Other line {index}.", $"other-{index}"))
            .ToList();
        var target = Line("target", "I keep the target line.", "target-family", 1000);
        var eligible = Line("eligible", "I keep the eligible line.", "eligible-family", 1);
        recent.Insert(29, new ActivitySelectionHistoryEntry(target.Text, target.Family));
        var excludedKey = "recency:excluded";
        Assert.Equal("eligible", ActivitySelector.SelectLine(
            [target, eligible], recent, [], excludedKey).Id);

        var outsideWindow = recent.ToList();
        outsideWindow.Insert(0, new ActivitySelectionHistoryEntry("Newest filler.", "newest-family"));
        outsideWindow.Add(new ActivitySelectionHistoryEntry(target.Text, target.Family));
        var targetKey = Enumerable.Range(0, 1000)
            .Select(index => $"recency:{index}")
            .First(key =>
                ActivitySelector.PresentationRoll(key) < 1000.0 / 1001);
        Assert.Equal("target", ActivitySelector.SelectLine(
            [target, eligible], outsideWindow, [], targetKey).Id);

        var familyRecent = Enumerable.Range(0, 5)
            .Select(index => new ActivitySelectionHistoryEntry($"Recent line {index}.",
                index == 4 ? target.Family : $"family-{index}"))
            .ToArray();
        Assert.Equal("eligible", ActivitySelector.SelectLine(
            [target, eligible], familyRecent,
            familyRecent.Take(5).Select(entry => entry.Family).ToArray(),
            "family-recency").Id);
    }

    [Fact]
    public void ExhaustedRecencyPoolUsesTheLeastRecentEligibleLine()
    {
        var lines = Enumerable.Range(0, 5)
            .Select(index => Line($"line-{index}", $"I keep line {index}.", $"family-{index}", 1))
            .ToArray();
        var recent = lines.Select(line =>
            new ActivitySelectionHistoryEntry(line.Text, line.Family)).ToArray();

        var selected = ActivitySelector.SelectLine(
            lines,
            recent,
            recent.Take(5).Select(entry => entry.Family).ToArray(),
            "least-recent");

        Assert.Equal("line-4", selected.Id);
    }

    private static JsonObject BundledDocument()
    {
        using var stream = ActivityContent.OpenBundled(ActivityContent.BundledCatalog);
        return JsonNode.Parse(stream)!.AsObject();
    }

    private static JsonObject Activity(JsonObject document) =>
        document["activities"]![0]!.AsObject();

    private static JsonObject Stage(JsonObject document, int index) =>
        Activity(document)["stages"]![index]!.AsObject();

    private static JsonObject Effect() => new()
    {
        ["id"] = "test-heal",
        ["kind"] = "heal",
        ["atTick"] = 1,
        ["oncePerRun"] = true,
        ["chancePermille"] = 1000,
        ["magnitudeBand"] = new JsonObject { ["min"] = 1, ["max"] = 5 },
        ["serverPolicy"] = "existing-medical-consumption",
        ["guards"] = new JsonArray("active-owner", "current-context")
    };

    private static ActivityLineDefinition Line(
        string id,
        string text,
        string family,
        int weight) => new()
        {
            Id = id,
            Text = text,
            Family = family,
            Weight = weight,
            Tags = []
        };

    private static ActivitySelectionRequest Request(
        string key,
        string? stageId = null,
        IReadOnlyList<string>? cooledDownActivityIds = null,
        int? remainingSeconds = 600,
        string hubPlaceId = "handler-certification-office",
        string primaryTrait = "Cautious") => new(
            key,
            "HUB",
            HubPlaceId: hubPlaceId,
            PrimaryTrait: primaryTrait,
            GearNeeds: ["any"],
            CooledDownActivityIds: cooledDownActivityIds,
            RemainingSeconds: remainingSeconds,
            StageId: stageId);

    private static void MakeLinesUnique(JsonArray lines, string suffix)
    {
        foreach (var node in lines)
        {
            var line = node!.AsObject();
            line["id"] = $"{line["id"]!.GetValue<string>()}-{suffix}";
            line["family"] = $"{line["family"]!.GetValue<string>()}-{suffix}";
            var text = line["text"]!.GetValue<string>();
            line["text"] = text.EndsWith(".", StringComparison.Ordinal)
                ? $"{text[..^1]} again."
                : $"{text} again";
        }
    }

    private static void Read(string json)
    {
        Read(json, gameplayEffectsEnabled: false);
    }

    private static ActivityContent Read(string json, bool gameplayEffectsEnabled)
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json));
        return ActivityContent.Read(
            stream,
            ActivityContent.BundledCatalog,
            gameplayEffectsEnabled);
    }
}
