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
}
