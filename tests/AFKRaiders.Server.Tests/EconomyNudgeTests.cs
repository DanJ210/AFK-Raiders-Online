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
        coordinator.SetSignalForTesting(enrolled.AccessToken, 9);

        var first = coordinator.ExecuteSupportAction(enrolled.AccessToken,
            new("same-request", firstAction));
        var retry = coordinator.ExecuteSupportAction(enrolled.AccessToken,
            new("same-request", secondAction));
        var rejected = coordinator.ExecuteSupportAction(enrolled.AccessToken,
            new("different-request", secondAction));
        var projection = coordinator.GetHandlerProjection(enrolled.AccessToken);

        Assert.True(first.Success);
        Assert.Equal("pending", first.Outcome);
        Assert.Equal(6, first.RemainingSignal);
        Assert.Equal(first, retry);
        Assert.False(rejected.Success);
        Assert.Equal("rejected: nudge already pending", rejected.Outcome);
        Assert.Equal(first.RemainingSignal, rejected.RemainingSignal);
        Assert.Equal(firstAction, projection.PendingEconomyNudge);
        Assert.Contains(projection.FullJournal!, entry =>
            entry.SourceEventId == "hub:economy-nudge:different-request:rejected"
            && entry.FactsText == "rejected: nudge already pending"
            && entry.CorrelationId == "different-request"
            && entry.ActionType == secondAction
            && entry.ReceiptOutcome == "rejected"
            && entry.Text.Contains("did not clear Signal", StringComparison.Ordinal));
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
        Assert.Contains(journal, entry => entry.FactsText?.Contains(
            "reserve shifted 20 percentage points", StringComparison.Ordinal) == true);
        var journalLines = journal.ToList();
        var accepted = Assert.Single(journalLines, entry =>
            entry.SourceEventId.EndsWith(":pending", StringComparison.Ordinal));
        var applied = Assert.Single(journalLines, entry =>
            entry.SourceEventId.EndsWith(":applied", StringComparison.Ordinal));
        Assert.Equal(accepted.CorrelationId, applied.CorrelationId);
        Assert.Equal("Save", accepted.ActionType);
        Assert.Equal("pending", accepted.ReceiptOutcome);
        Assert.Equal(accepted.CorrelationId, applied.CorrelationId);
        Assert.Equal("Save", applied.ActionType);
        Assert.Equal("applied", applied.ReceiptOutcome);
        Assert.NotEqual(accepted.Text, applied.Text);
        Assert.True(journalLines.FindIndex(entry =>
                entry.SourceEventId.EndsWith(":pending", StringComparison.Ordinal))
            < journalLines.FindIndex(entry =>
                entry.SourceEventId.EndsWith(":applied", StringComparison.Ordinal)));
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
        coordinator.SetSignalForTesting(enrolled.AccessToken, 9);

        var accepted = coordinator.ExecuteSupportAction(enrolled.AccessToken, new("refund-id", "Spend"));
        Assert.Equal(6, accepted.RemainingSignal);
        var readied = coordinator.ReadyUp(enrolled.AccessToken, new("ready"));
        Assert.Equal(4, readied.SignalCurrent);

        time.Now += TimeSpan.FromSeconds(30);
        coordinator.AdvanceRaids();
        var admitted = coordinator.GetHandlerProjection(enrolled.AccessToken);
        Assert.NotNull(admitted.CurrentRaidId);
        Assert.Null(admitted.PendingEconomyNudge);
        Assert.Equal(7, admitted.SignalCurrent);
        Assert.Single(admitted.FullJournal!, entry =>
            entry.FactsText == "expired: no decision before raid. Refunded 3 Signal." &&
            entry.CorrelationId == "refund-id" &&
            entry.ActionType == "Spend" &&
            entry.ReceiptOutcome == "expired");
        Assert.Single(coordinator.GetEconomyNudgeTelemetry(enrolled.AccessToken),
            outcome => outcome.Outcome == "expired: no decision before raid");

        coordinator.AdvanceRaids();
        var retry = coordinator.ExecuteSupportAction(enrolled.AccessToken, new("refund-id", "Save"));
        Assert.Equal(accepted, retry);
        Assert.Equal(7, coordinator.GetHandlerProjection(enrolled.AccessToken).SignalCurrent);
        Assert.Single(coordinator.GetEconomyNudgeTelemetry(enrolled.AccessToken));
        Assert.Single(coordinator.GetHandlerProjection(enrolled.AccessToken).FullJournal!,
            entry => entry.FactsText == "expired: no decision before raid. Refunded 3 Signal.");
    }

    [Fact]
    public void AdmissionRefundJournalsOnlyTheSignalCreditedBelowTheCap()
    {
        var time = new ManualTime();
        var coordinator = new RaidCoordinator(time, nextSeed: () => 0);
        var enrolled = coordinator.EnrollHandler("raider-one", "nudge-capped-refund");
        coordinator.SetSignalForTesting(enrolled.AccessToken, 9);

        var accepted = coordinator.ExecuteSupportAction(enrolled.AccessToken,
            new("capped-refund-id", "Spend"));
        Assert.Equal(6, accepted.RemainingSignal);
        coordinator.SetSignalForTesting(enrolled.AccessToken, 9);
        Assert.Equal(7, coordinator.ReadyUp(enrolled.AccessToken, new("ready")).SignalCurrent);

        time.Now += TimeSpan.FromSeconds(30);
        coordinator.AdvanceRaids();

        var admitted = coordinator.GetHandlerProjection(enrolled.AccessToken);
        Assert.Equal(9, admitted.SignalCurrent);
        Assert.Single(admitted.FullJournal!, entry =>
            entry.FactsText == "expired: no decision before raid. Refunded 2 Signal.");
    }

    [Fact]
    public void UnaffordableNudgeIsIdempotentlyRejectedWithoutChargeOrPendingSlot()
    {
        var time = new ManualTime();
        var coordinator = new RaidCoordinator(time, nextSeed: () => 0);
        var enrolled = coordinator.EnrollHandler("raider-one", "nudge-insufficient");
        coordinator.SetSignalForTesting(enrolled.AccessToken, 2);

        var rejected = coordinator.ExecuteSupportAction(enrolled.AccessToken,
            new("insufficient-id", "Spend"));

        Assert.False(rejected.Success);
        Assert.Equal("insufficient_signal", rejected.Outcome);
        Assert.Equal(2, rejected.RemainingSignal);
        Assert.Null(coordinator.GetHandlerProjection(enrolled.AccessToken).PendingEconomyNudge);

        coordinator.SetSignalForTesting(enrolled.AccessToken, 3);
        var retry = coordinator.ExecuteSupportAction(enrolled.AccessToken,
            new("insufficient-id", "Spend"));
        Assert.Equal(rejected, retry);

        var accepted = coordinator.ExecuteSupportAction(enrolled.AccessToken,
            new("affordable-id", "Save"));
        Assert.True(accepted.Success);
        Assert.Equal(0, accepted.RemainingSignal);
        Assert.Single(coordinator.GetEconomyNudgeTelemetry(enrolled.AccessToken),
            outcome => outcome.Outcome == "insufficient_signal");
        var safeComms = RaidCoordinator.ProjectCommsForTransport(
            coordinator.GetHandlerComms(enrolled.AccessToken),
            includeTechnicalDiagnostics: false);
        var insufficient = Assert.Single(
            safeComms.Entries,
            entry => entry.CorrelationId == "insufficient-id");
        Assert.Equal("Spend", insufficient.ActionType);
        Assert.Equal("insufficient_signal", insufficient.ReceiptOutcome);
        Assert.DoesNotContain("insufficient-id", insufficient.SourceEventId);
    }

    [Fact]
    public void SignalRegeneratesHourlyAndCapsAtNine()
    {
        var time = new ManualTime();
        var coordinator = new RaidCoordinator(time, nextSeed: () => 0);
        var enrolled = coordinator.EnrollHandler("raider-one", "signal-hourly");

        time.Now = Start.AddMinutes(59);
        Assert.Equal(3, coordinator.GetHandlerProjection(enrolled.AccessToken).SignalCurrent);
        time.Now = Start.AddMinutes(60);
        Assert.Equal(4, coordinator.GetHandlerProjection(enrolled.AccessToken).SignalCurrent);
        time.Now = Start.AddHours(20);
        var capped = coordinator.GetHandlerProjection(enrolled.AccessToken);
        Assert.Equal(9, capped.SignalCurrent);
        Assert.Equal(9, capped.SignalMax);
    }
}
