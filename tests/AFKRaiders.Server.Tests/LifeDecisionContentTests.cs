using System.Text;
using System.Text.Json;

using AFKRaiders.Server.Content;

namespace AFKRaiders.Server.Tests;

[Trait("Category", "Fast")]
public sealed class LifeDecisionContentTests
{
    [Fact]
    public void CatalogHasEightNaturalLinesPerDecisionFamily()
    {
        foreach (var family in LifeDecisionContent.Default.Families)
        {
            Assert.True(family.Lines.Count >= 8);
            Assert.All(family.Lines, line =>
            {
                Assert.NotEmpty(line.ReasonTokens);
                Assert.DoesNotContain(
                    "I chose this because",
                    line.Text);
            });
        }
    }

    [Fact]
    public void CatalogRejectsDuplicateFamiliesWithDistinctLines()
    {
        var document = new LifeDecisionDocument(
            1,
            LifeDecisionContent.Default.ContentVersion,
            "raid",
            [
                .. LifeDecisionContent.Default.Families,
                LifeDecisionContent.Default.Families[0]
            ]);
        var json = JsonSerializer.Serialize(
            document,
            new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            });

        using var stream = new MemoryStream(
            Encoding.UTF8.GetBytes(json));
        Assert.Throws<InvalidDataException>(
            () => LifeDecisionContent.Read(stream));
    }

    [Fact]
    public void SelectionIsStableAndReasonGrounded()
    {
        var first = LifeDecisionContent.Default.Select(
            "begin_extraction",
            ["nuke", "route"],
            "seed:one");
        var second = LifeDecisionContent.Default.Select(
            "begin_extraction",
            ["nuke", "route"],
            "seed:one");
        Assert.Same(first, second);
        Assert.Contains(
            first.ReasonTokens,
            token => token is "nuke" or "route");
    }

    [Fact]
    public void FailedExtractionLineUsesOnlyCommittedReasons()
    {
        var line = LifeDecisionContent.Default.Select(
            "stay_after_failed_extraction",
            ["nuke"],
            "seed:failed");
        Assert.All(
            line.ReasonTokens,
            token => Assert.Equal("nuke", token));
    }

    [Fact]
    public void SelectionAvoidsLinesUsedWithinThirtyMinutes()
    {
        var uses = new Dictionary<string, DateTimeOffset>(
            StringComparer.Ordinal);
        var at = new DateTimeOffset(
            2027, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var first = LifeDecisionContent.Default.Select(
            "move_adjacent",
            ["route", "bag", "greed", "health", "time", "nuke", "shield"],
            "seed:recent",
            at,
            uses);
        uses[first.Id] = at;
        var repeated = LifeDecisionContent.Default.Select(
            "move_adjacent",
            ["route", "bag", "greed", "health", "time", "nuke", "shield"],
            "seed:recent",
            at.AddMinutes(29),
            uses);
        Assert.NotEqual(first.Id, repeated.Id);
        var atBoundary = LifeDecisionContent.Default.Select(
            "move_adjacent",
            ["route", "bag", "greed", "health", "time", "nuke", "shield"],
            "seed:recent",
            at.AddMinutes(30),
            uses);
        Assert.Equal(first.Id, atBoundary.Id);
    }

    [Fact]
    public void RenderedDecisionLinesContainRealPlacesAndNoTokens()
    {
        var line = LifeDecisionContent.Default.Select(
            "move_adjacent",
            ["route", "bag"],
            "seed:places");
        var rendered = line.Render(new Dictionary<string, string>(
            StringComparer.Ordinal)
        {
            ["origin"] = "Market",
            ["destination"] = "Salvage Yard"
        });
        Assert.Contains("Market", rendered.Text, StringComparison.Ordinal);
        Assert.Contains("Salvage Yard", rendered.Text, StringComparison.Ordinal);
        Assert.DoesNotContain("{", rendered.Text, StringComparison.Ordinal);
        Assert.DoesNotContain(
            "short route",
            rendered.Text,
            StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(
            "long route",
            rendered.Text,
            StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ExhaustedReasonSubsetStillAvoidsExactTextWithinThirtyMinutes()
    {
        var uses = new Dictionary<string, DateTimeOffset>(
            StringComparer.Ordinal);
        var at = new DateTimeOffset(
            2027, 1, 1, 0, 0, 0, TimeSpan.Zero);
        var first = LifeDecisionContent.Default.Select(
            "stay_after_failed_extraction",
            ["bag"],
            "seed:singleton",
            at,
            uses);
        uses[first.Id] = at;
        var second = LifeDecisionContent.Default.Select(
            "stay_after_failed_extraction",
            ["bag"],
            "seed:singleton",
            at.AddSeconds(30),
            uses);
        var values = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["location"] = "Market",
            ["timestamp"] = at.AddSeconds(30).ToString(
                "HH:mm:ss",
                System.Globalization.CultureInfo.InvariantCulture)
        };

        Assert.NotEqual(
            first.Render(new Dictionary<string, string>(
                values,
                StringComparer.Ordinal)
            {
                ["timestamp"] = at.ToString(
                    "HH:mm:ss",
                    System.Globalization.CultureInfo.InvariantCulture)
            }).Text,
            second.Render(values).Text);
    }
}
