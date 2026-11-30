using System.Text;
using System.Text.Json.Nodes;
using AFKRaiders.Server.Content;
using AFKRaiders.Server.Domain;

namespace AFKRaiders.Server.Tests;

public sealed class AsidePoolContentTests
{
    [Fact]
    public void FixtureLoadsOnlyApprovedLinesAndDefaultsRarity()
    {
        var content = Read(Fixture());
        var approvedIds = content.ApprovedLines.Select(line => line.Id).ToArray();
        Assert.Equal([
            "test-item-approved", "test-item-approved-a", "test-item-approved-b",
            "test-shield-positive", "test-exit-heading", "test-exit-staying",
            "test-opportunity-missing"
        ], approvedIds);
        var line = content.ApprovedLines[0];
        Assert.Equal("test-item-approved", line.Id);
        Assert.Equal("common", line.Rarity);
        Assert.Equal("exact", line.RequiredSlots["item"]);
        Assert.Equal(new AsideGate("itemName", "Single Sock"), line.Gate);
        Assert.Empty(content.OpportunityNames);
    }

    [Fact]
    public void EmptyCatalogAndValidGateAreAccepted()
    {
        var empty = Read(new JsonObject
        {
            ["schemaVersion"] = 1, ["opportunityNames"] = new JsonObject(), ["lines"] = new JsonArray()
        });
        Assert.Empty(empty.ApprovedLines);
        var document = Fixture();
        document["lines"]![0]!["gate"] = new JsonObject { ["type"] = "itemName", ["value"] = "Single Sock" };
        Assert.Equal(new AsideGate("itemName", "Single Sock"), Read(document).ApprovedLines[0].Gate);
    }

    [Fact]
    public void ActivityAndOpportunityRequireTheirSpecifiedForms()
    {
        var document = Fixture();
        var first = document["lines"]![0]!.AsObject();
        first["eventKind"] = "OpportunityExhausted";
        first["text"] = "TEST LINE {opportunity}.";
        first["requiredSlots"] = new JsonObject { ["opportunity"] = "lowercase-noun-phrase-with-article" };
        Assert.Contains(Read(document).ApprovedLines, line => line.Id == "test-item-approved");
        first["requiredSlots"]!["opportunity"] = "exact";
        Assert.Throws<InvalidDataException>(() => Read(document));
        first["eventKind"] = "ActivityInterrupted";
        first["text"] = "TEST LINE {activity}.";
        first["requiredSlots"] = new JsonObject { ["activity"] = "lowercase-gerund" };
        Assert.Contains(Read(document).ApprovedLines, line => line.Id == "test-item-approved");
        first["requiredSlots"]!["activity"] = "exact";
        Assert.Throws<InvalidDataException>(() => Read(document));
    }

    [Fact]
    public void MappingRequiresLowercaseNounPhrasesWithArticles()
    {
        var document = Fixture();
        document["opportunityNames"] = new JsonObject { ["market-lost-property"] = "the lost-and-found", ["depot-tool-rummage"] = "the tool cage" };
        var content = Read(document);
        Assert.Equal("the tool cage", content.OpportunityNames["depot-tool-rummage"]);
        foreach (var invalid in new[] { "market-locker", "Tool Cage", "tool cage", "the Tool Cage", "the tool cage." })
        {
            document["opportunityNames"]!["market-lost-property"] = invalid;
            Assert.Throws<InvalidDataException>(() => Read(document));
        }
    }

    [Theory]
    [InlineData("version")]
    [InlineData("missingLines")]
    [InlineData("unknownField")]
    [InlineData("duplicateId")]
    [InlineData("duplicateText")]
    [InlineData("unknownSlot")]
    [InlineData("undeclaredSlot")]
    [InlineData("unusedSlot")]
    [InlineData("wrongForm")]
    [InlineData("brokenSlot")]
    [InlineData("trait")]
    [InlineData("event")]
    [InlineData("subFamily")]
    [InlineData("shape")]
    [InlineData("mode")]
    [InlineData("rarity")]
    [InlineData("status")]
    [InlineData("reviewer")]
    [InlineData("date")]
    [InlineData("rawAcronym")]
    [InlineData("long")]
    [InlineData("blank")]
    [InlineData("multiline")]
    [InlineData("gate")]
    public void InvalidFixtureIsRejected(string mutation)
    {
        var document = Fixture();
        var lines = document["lines"]!.AsArray();
        var first = lines[0]!.AsObject();
        switch (mutation)
        {
            case "version": document["schemaVersion"] = 2; break;
            case "missingLines": document.Remove("lines"); break;
            case "unknownField": first["extra"] = true; break;
            case "duplicateId": lines[1]!["id"] = first["id"]!.DeepClone(); break;
            case "duplicateText": lines[1]!["text"] = "  test LINE APPROVED {item}. "; break;
            case "unknownSlot": first["requiredSlots"] = new JsonObject { ["unknown"] = "exact" }; first["text"] = "TEST LINE {unknown}."; break;
            case "undeclaredSlot": first["text"] = "TEST LINE {item} {location}."; break;
            case "unusedSlot": first["requiredSlots"]!["location"] = "exact"; break;
            case "wrongForm": first["requiredSlots"]!["item"] = "lowercase-gerund"; break;
            case "brokenSlot": first["text"] = "TEST LINE {item."; break;
            case "trait": first["trait"] = "Unknown"; break;
            case "event": first["eventKind"] = "Invented"; break;
            case "subFamily": first["subFamily"] = "staying"; break;
            case "shape": first["shape"] = "X"; break;
            case "mode": first["mode"] = "Risk-awareness"; break;
            case "rarity": first["rarity"] = "legendary"; break;
            case "status": first["status"] = "pending"; break;
            case "reviewer": first.Remove("reviewer"); break;
            case "date": first["approvalDate"] = "2026-02-30"; break;
            case "rawAcronym": first["text"] = "TEST LINE ARC {item}."; break;
            case "long": first["text"] = new string('x', 400) + "{item}"; break;
            case "blank": first["text"] = "        "; break;
            case "multiline": first["text"] = "TEST LINE\n{item}."; break;
            case "gate": first["gate"] = new JsonObject { ["type"] = "unknown", ["value"] = "item" }; break;
        }
        Assert.Throws<InvalidDataException>(() => Read(document));
    }

    [Fact]
    public void ProductionPoolIsLoadedSeparatelyAndNarrationCatalogIsUnchanged()
    {
        using var stream = CatalogContent.OpenBundled("narration-catalog.json");
        var production = JsonNode.Parse(stream)!.AsObject();
        Assert.False(production.ContainsKey("asidePools"));
        Assert.Equal(206, AsidePoolContent.Default.ApprovedLines.Count);
        Assert.Equal(141, AsidePoolContent.Default.ApprovedLines.Count(line => line.SelectionReady));
        Assert.Empty(AsidePoolContent.Default.OpportunityNames);
        Assert.Empty(AsidePoolContent.Empty.ApprovedLines);
        Assert.Empty(AsidePoolContent.Empty.OpportunityNames);
        var narrator = new TemplateRaidNarrator();
        var at = DateTimeOffset.Parse("2026-11-08T00:00:00Z");
        var events = Enumerable.Range(0, 16).Select(sequence =>
            new RaidEvent(sequence, at, "ItemAllocated", ["one"], Location: "Market",
                ItemName: "Single Sock", OriginalText: "One recovered Single Sock (+1 value). Securing cargo with industrial tape.")).ToArray();
        var raider = new RaiderProjection("one", "one", "One", "Brawler", 10, 10, 0, 0, 0, 0);
        var before = events.Select(evt => narrator.FormatEvent(evt, raider)).ToArray();
        Assert.Equal("One recovered Single Sock (+1 value). Securing cargo with industrial tape.\n" +
            "Raider: I call it strategic infrastructure. Don't ask.", before[0]);
        _ = Read(Fixture());
        var after = events.Select(evt => narrator.FormatEvent(evt, raider)).ToArray();
        Assert.Equal(before, after);
    }

    [Fact]
    public void ProductionPoolKeepsApprovedDependencyBlockedLinesIneligible()
    {
        var production = AsidePoolContent.Default;
        Assert.All(production.ApprovedLines, line => Assert.Equal("approved", line.Status));
        Assert.False(production.ApprovedLines.Single(line => line.Id == "SX-C-01").SelectionReady);
        Assert.True(production.ApprovedLines.Single(line => line.Id == "AI-C-08").SelectionReady);
    }

    [Fact]
    public void ProductionPoolLoadsOnlyTheFiftyFourApprovedF3Rows()
    {
        var f3 = AsidePoolContent.Default.ApprovedLines
            .Where(line => line.Id.StartsWith("AD2-", StringComparison.Ordinal)
                || line.Id.StartsWith("PC2-", StringComparison.Ordinal)
                || line.Id.StartsWith("AS-", StringComparison.Ordinal)
                || line.Id.StartsWith("AC-", StringComparison.Ordinal))
            .ToArray();

        Assert.Equal(54, f3.Length);
        Assert.All(f3, line => Assert.True(line.SelectionReady));
        Assert.DoesNotContain(f3, line => line.Id == "AD2-B-05" || line.Id == "AD2-B-02");
        Assert.Equal(14, f3.Count(line =>
            line.Reviewer == "Human review 2026-11-30; designer rewrite"
            && line.Shape == "O" && line.RequiredSlots.Count == 0));
        Assert.Equal(new AsideGate("activity", "Surveying"),
            f3.Single(line => line.Id == "AD2-B-01").Gate);
    }

    private static JsonObject Fixture() =>
        JsonNode.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "aside-pool.fixture.json")))!.AsObject();

    private static AsidePoolContent Read(JsonObject document)
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(document.ToJsonString()));
        return AsidePoolContent.Read(stream);
    }
}
