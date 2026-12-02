using AFKRaiders.Server.Domain;

namespace AFKRaiders.Server.Tests;

public sealed class EconomyNudgeTests
{
    private static readonly DateTimeOffset Start = DateTimeOffset.Parse("2026-12-01T12:00:00Z");

    private sealed class ManualTime : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = Start;
        public override DateTimeOffset GetUtcNow() => Now;
    }

    [Theory]
    [InlineData("Spend", "Spend")]
    [InlineData("Spend", "Save")]
    [InlineData("Save", "Save")]
    [InlineData("Save", "Spend")]
    public void NudgeRetryIsIdempotentAndNewNudgeIsRejectedWithoutCharge(
        string firstAction,
        string secondAction)
    {
        var time = new ManualTime();
        var coordinator = new RaidCoordinator(time, nextSeed: () => 0);
        var enrolled = coordinator.EnrollHandler("raider-one", $"nudge-{firstAction}-{secondAction}");
        coordinator.SetSignalForTesting(enrolled.AccessToken, 3);

        var first = coordinator.ExecuteSupportAction(enrolled.AccessToken,
            new("same-request", firstAction));
        var retry = coordinator.ExecuteSupportAction(enrolled.AccessToken,
            new("same-request", secondAction));
        var rejected = coordinator.ExecuteSupportAction(enrolled.AccessToken,
            new("different-request", secondAction));
        var projection = coordinator.GetHandlerProjection(enrolled.AccessToken);

        Assert.True(first.Success);
        Assert.Equal("pending", first.Outcome);
        Assert.Equal(first, retry);
        Assert.False(rejected.Success);
        Assert.Equal("rejected: nudge already pending", rejected.Outcome);
        Assert.Equal(first.RemainingSignal, rejected.RemainingSignal);
        Assert.Equal(firstAction, projection.PendingEconomyNudge);
        Assert.Contains(projection.FullJournal!, entry =>
            entry.SourceEventId == "hub:economy-nudge:different-request:rejected"
            && entry.Text == "rejected: nudge already pending");
        Assert.Single(coordinator.GetEconomyNudgeTelemetry(enrolled.AccessToken),
            outcome => outcome.Outcome == "rejected: nudge already pending");
    }

    [Fact]
    public void NudgeAppliesOnceBeforeTheNextEconomyDecisionPass()
    {
        var time = new ManualTime();
        RaidCoordinator? coordinator = null;
        coordinator = new RaidCoordinator(
            time, null, null, null, false, () => 0, 0, null,
            BalanceExperimentArm.Arm3Baseline,
            beforeAutonomousEconomyDecision: (token, _, playerId, homeStayIndex, _) =>
            {
                var response = coordinator!.ExecuteSupportAction(token,
                    new($"econ3:{playerId}:{homeStayIndex}", "Save"));
                Assert.True(response.Success);
            });

        var enrolled = coordinator.EnrollHandler("raider-one", "nudge-applied");
        var outcomes = coordinator.GetEconomyNudgeTelemetry(enrolled.AccessToken);
        var journal = coordinator.GetHandlerProjection(enrolled.AccessToken).FullJournal!;

        Assert.Single(outcomes);
        Assert.Equal("applied", outcomes[0].Outcome);
        Assert.Contains(journal, entry => entry.Text.Contains(
            "reserve shifted 20 percentage points", StringComparison.Ordinal));
        var journalLines = journal.ToList();
        Assert.True(journalLines.FindIndex(entry => entry.Text.Contains("Save accepted", StringComparison.Ordinal))
            < journalLines.FindIndex(entry => entry.Text.Contains("Save nudge applied", StringComparison.Ordinal)));
        Assert.Null(coordinator.GetHandlerProjection(enrolled.AccessToken).PendingEconomyNudge);

        coordinator.AdvanceRaids();
        Assert.Single(coordinator.GetEconomyNudgeTelemetry(enrolled.AccessToken));
    }

    [Fact]
    public void AdmissionExpiresAndRefundsAnUnusedNudgeExactlyOnce()
    {
        var time = new ManualTime();
        var coordinator = new RaidCoordinator(time, nextSeed: () => 0);
        var enrolled = coordinator.EnrollHandler("raider-one", "nudge-refund");
        coordinator.SetSignalForTesting(enrolled.AccessToken, 5);

        var accepted = coordinator.ExecuteSupportAction(enrolled.AccessToken, new("refund-id", "Spend"));
        Assert.Equal(4, accepted.RemainingSignal);
        var readied = coordinator.ReadyUp(enrolled.AccessToken, new("ready"));
        Assert.Equal(2, readied.SignalCurrent);

        time.Now += TimeSpan.FromSeconds(30);
        coordinator.AdvanceRaids();
        var admitted = coordinator.GetHandlerProjection(enrolled.AccessToken);
        Assert.NotNull(admitted.CurrentRaidId);
        Assert.Null(admitted.PendingEconomyNudge);
        Assert.Equal(4, admitted.SignalCurrent);
        Assert.Single(admitted.FullJournal!, entry =>
            entry.Text == "expired: no decision before raid. Refunded 1 Signal.");
        Assert.Single(coordinator.GetEconomyNudgeTelemetry(enrolled.AccessToken),
            outcome => outcome.Outcome == "expired: no decision before raid");

        coordinator.AdvanceRaids();
        var retry = coordinator.ExecuteSupportAction(enrolled.AccessToken, new("refund-id", "Save"));
        Assert.Equal(accepted, retry);
        Assert.Equal(4, coordinator.GetHandlerProjection(enrolled.AccessToken).SignalCurrent);
        Assert.Single(coordinator.GetEconomyNudgeTelemetry(enrolled.AccessToken));
        Assert.Single(coordinator.GetHandlerProjection(enrolled.AccessToken).FullJournal!,
            entry => entry.Text == "expired: no decision before raid. Refunded 1 Signal.");
    }
}
