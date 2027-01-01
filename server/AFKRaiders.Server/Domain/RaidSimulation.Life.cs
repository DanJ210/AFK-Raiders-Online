using AFKRaiders.Server.Content;

namespace AFKRaiders.Server.Domain;

public sealed partial class RaidSimulation
{
    private void ProcessLifeDecisions(DateTimeOffset at)
    {
        foreach (var raider in OrderedRaiders().Where(raider =>
            raider.Activity is not ("Extracted" or "KnockedOut" or "Downed") &&
            !raider.EmergencyExtract))
        {
            if (raider.LastLifeDecisionAt == at)
                continue;
            if (raider.Activity == "Ready")
                raider.ActivityEndsAt = nextDecisionAt;

            if ((at - StartsAt).TotalSeconds % 60 == 0 &&
                !raider.EmergencyExtract &&
                raider.Activity != "Extracting")
                ChangePersonality(raider, 1, 0, at, "Staying deeper");

            if (NukeReserveAt(raider, at) <= 0)
            {
                CommitBeginExtraction(
                    raider, at, ["nuke", "route"], "nuke_guard");
                continue;
            }

            if (lifeOptions.Below10Retreat &&
                raider.Health * 10 < raider.MaxHealth)
            {
                AbandonTaskForBelow10Attempt(raider, at);
                TryProbabilisticExtraction(
                    raider, at, ["health", "route"], "below_10_guard");
                continue;
            }

            if (raider.Activity != "Ready")
            {
                TryProbabilisticExtraction(
                    raider, at, ExtractionReasons(raider, at), "g6");
                continue;
            }
            if (!fastPacing &&
                !raider.EmergencyExtract &&
                raider.Location != "Entry Tunnel" &&
                raider.AreaBeat < 3)
            {
                raider.LastLifeDecisionAt = at;
                ContinueJourney(raider, at);
                continue;
            }

            var (stayScore, goScore) = LifeStayAndGoScores(raider, at);
            var go = GoWinsHysteresis(
                goScore, stayScore, raider.LastStayGoDecision);
            raider.LastStayGoDecision = go ? "Go" : "Stay";
            raider.LastLifeDecisionAt = at;
            if (go && CanChooseBeginExtraction(raider, at))
            {
                var reasons = ExtractionReasons(raider, at);
                TryProbabilisticExtraction(raider, at, reasons, "stay_go");
                continue;
            }

            if (TryProbabilisticExtraction(
                raider, at, ExtractionReasons(raider, at), "g6"))
                continue;

            var action = ChooseReadyAction(raider, at);
            if (action is not null)
                CommitReadyAction(raider, at, action.Value);
        }
    }

    internal static bool GoWinsHysteresis(
        int goScore,
        int stayScore,
        string? previousStayGoDecision)
    {
        const int Hysteresis = 8;
        return previousStayGoDecision == "Go"
            ? goScore + Hysteresis >= stayScore
            : goScore >= stayScore + Hysteresis;
    }

    private void CommitReadyAction(
        SimRaider raider,
        DateTimeOffset at,
        LifeActionCandidate action)
    {
        var reasons = LifeReasons(raider, at, action);
        CommitLifeDecision(
            raider, action.Choice, action.Destination, at,
            reasons, $"ready_{action.Choice}");
        switch (action.Choice)
        {
            case "search_here":
                BeginSearch(raider, at);
                break;
            case "join_nearby":
                EngageRobot(raider, at);
                break;
            case "move_adjacent":
                if (action.Destination is null)
                    throw new InvalidOperationException(
                        "LIFE movement requires an adjacent destination.");
                raider.Route.Clear();
                raider.Route.Enqueue(action.Destination);
                ContinueJourney(raider, at);
                break;
            default:
                throw new InvalidOperationException(
                    $"Unknown LIFE option '{action.Choice}'.");
        }
    }

    private bool TryProbabilisticExtraction(
        SimRaider raider,
        DateTimeOffset at,
        IReadOnlyList<string> reasons,
        string source)
    {
        var chance = CurrentExtractChance(raider, at);
        if (chance <= 0)
            return false;
        var exits = RaidConditions.Roll(
            seed,
            $"life-exit:{raider.Slot}:{at.ToUnixTimeSeconds()}:{source}") < chance;
        if (!exits)
        {
            var line = (lifeDecisionContent ??
                throw new InvalidOperationException(
                    "LIFE decision content is unavailable while LIFE is disabled."))
                .Select(
                    "stay_after_failed_extraction",
                    reasons,
                    $"{RaidId}:{raider.Slot}:{at.ToUnixTimeSeconds()}:{source}:failed");
            Emit(
                at, "ExtractionAttemptFailed", [raider.PlayerId], line.Text,
                location: raider.Location,
                reason: source,
                authoredLine: line.Text,
                choiceOrOutcomeToken: "stay_after_failed_extraction",
                reasonTokens: line.ReasonTokens);
            raider.LastLifeDecisionAt = at;
            return false;
        }
        CommitBeginExtraction(raider, at, reasons, source);
        return true;
    }

    private void AbandonTaskForBelow10Attempt(
        SimRaider raider,
        DateTimeOffset at)
    {
        if (raider.Activity == "Ready" || raider.EmergencyExtract)
            return;
        LeaveSearch(raider);
        if (BuildActiveThread(raider, at) is { } thread)
            CompleteThread(
                raider,
                thread.ThreadId,
                "Abandoned below the emergency condition line.");
        Emit(
            at, "ActivityInterrupted", [raider.PlayerId],
            "I abandoned the active task below the emergency condition line.",
            location: raider.Location,
            activity: raider.Activity);
        raider.ActivityEndsAt = nextDecisionAt;
        raider.ActivityStartedAt = at;
        SetActivity(raider, "Ready", null, nextDecisionAt, at);
    }

    private void CommitBeginExtraction(
        SimRaider raider,
        DateTimeOffset at,
        IReadOnlyList<string> reasons,
        string source)
    {
        if (raider.Activity is "Extracted" or "KnockedOut" or "Downed" ||
            raider.EmergencyExtract)
            return;
        CommitLifeDecision(
            raider, "begin_extraction", null, at, reasons, source);
        raider.EmergencyExtract = true;
        InterruptForExit(raider, at);
    }

    private void CommitLifeDecision(
        SimRaider raider,
        string choice,
        string? destination,
        DateTimeOffset at,
        IReadOnlyList<string> committedReasons,
        string source)
    {
        var line = (lifeDecisionContent ??
            throw new InvalidOperationException(
                "LIFE decision content is unavailable while LIFE is disabled."))
            .Select(
            choice,
            committedReasons,
            $"{RaidId}:{raider.Slot}:{at.ToUnixTimeSeconds()}:{source}:" +
            $"{destination ?? raider.Location}");
        raider.LastLifeDecision = choice;
        raider.LastLifeDecisionAt = at;
        raider.LastLifeDecisionEvent =
            $"{choice}:{destination ?? raider.Location}:{at.ToUnixTimeSeconds()}";
        Emit(
            at, "LifeDecision", [raider.PlayerId], line.Text,
            location: raider.Location,
            destination: destination,
            reason: source,
            authoredLine: line.Text,
            choiceOrOutcomeToken: choice,
            reasonTokens: line.ReasonTokens);
    }

    private LifeActionCandidate? ChooseReadyAction(
        SimRaider raider,
        DateTimeOffset at)
    {
        var candidates = new List<LifeActionCandidate>();
        if (CanSearchHere(raider, at))
            candidates.Add(new(
                "search_here", SearchHereScore(raider, at), null));
        if (CanJoinNearby(raider))
            candidates.Add(new(
                "join_nearby", JoinNearbyScore(raider), null));
        foreach (var destination in AdjacentDestinations(raider))
            candidates.Add(new(
                "move_adjacent",
                MoveAdjacentScore(raider, destination, at),
                destination));
        return candidates
            .OrderByDescending(candidate => candidate.Score)
            .ThenByDescending(candidate => RaidConditions.Roll(
                seed,
                $"life-tie:{raider.Slot}:{at.ToUnixTimeSeconds()}:" +
                $"{candidate.Choice}:{candidate.Destination ?? "here"}"))
            .ThenBy(candidate => candidate.Choice, StringComparer.Ordinal)
            .ThenBy(candidate => candidate.Destination, StringComparer.Ordinal)
            .Cast<LifeActionCandidate?>()
            .FirstOrDefault();
    }

    private (int StayScore, int GoScore) LifeStayAndGoScores(
        SimRaider raider,
        DateTimeOffset at)
    {
        var health = Clamp01((double)raider.Health / raider.MaxHealth);
        var bagFull = BagFullness(raider);
        var trait = TraitPreferences(raider.PrimaryTrait);
        var stay = RoundScore(
            30 * GreedNorm(raider) +
            25 * MarginalLootNorm(raider.Location) +
            15 * (1 - bagFull) +
            12 * DangerChallengeNorm() +
            10 * TimeInZoneNorm(raider, at) +
            8 * trait.Greed);
        var go = RoundScore(
            30 * (1 - health) +
            20 * CarriedLootNorm(raider) +
            15 * NukeUrgency(raider, at) +
            10 * bagFull +
            10 * ShieldSafetyNorm(raider) +
            10 * (raider.Health <= 18 && raider.Backpack.Count > 0 ? 1 : 0) +
            5 * trait.Extraction);
        return (stay, go);
    }

    private bool CanSearchHere(SimRaider raider, DateTimeOffset at) =>
        raider.Location != robot.Location &&
        opportunities.Any(opportunity =>
            opportunity.Location == raider.Location &&
            !opportunity.Resolved &&
            (!opportunity.ClosesAt.HasValue || at <= opportunity.ClosesAt.Value) &&
            !raider.Visited.Contains(opportunity.Id));

    private bool CanJoinNearby(SimRaider raider) =>
        robot.Location == raider.Location &&
        robot.Status is "Dormant" or "Active" &&
        !robot.ParticipantIds.Contains(raider.PlayerId);

    private bool CanChooseBeginExtraction(SimRaider raider, DateTimeOffset at) =>
        !raider.EmergencyExtract &&
        ((at - raider.AdmittedAt).TotalSeconds >=
            dangerProfile.MinimumExtractSeconds ||
         NukeReserveAt(raider, at) <= 180);

    private static double BagFullness(SimRaider raider) =>
        Clamp01(raider.Backpack.Sum(item => item.Value) / 1200.0);

    private static double CarriedLootNorm(SimRaider raider) =>
        Clamp01(raider.Backpack.Sum(item => item.Value) / 1000.0);

    private double MarginalLootNorm(string location)
    {
        var opportunity = opportunities.SingleOrDefault(candidate =>
            candidate.Location == location && !candidate.Resolved);
        if (opportunity is null)
            return 0;
        return Clamp01(items
            .Where(item =>
                item.Opportunity == opportunity.Id &&
                item.OwnerId is null &&
                !item.Lost)
            .Sum(item => item.Item.Value) / 500.0);
    }

    private int SearchHereScore(SimRaider raider, DateTimeOffset at) =>
        RoundScore(
            30 * MarginalLootNorm(raider.Location) +
            20 * (1 - BagFullness(raider)) +
            15 * TimeInZoneNorm(raider, at) +
            10 * GreedNorm(raider) +
            10 * HealthNorm(raider) +
            15 * TraitPreferences(raider.PrimaryTrait).Search);

    private int MoveAdjacentScore(
        SimRaider raider,
        string destination,
        DateTimeOffset at) =>
        RoundScore(
            25 * MarginalLootNorm(destination) +
            20 * (1 - BagFullness(raider)) +
            15 * HealthNorm(raider) +
            15 * TimeInZoneNorm(raider, at) +
            15 * NukeSafeSlack(raider, at) +
            10 * TraitPreferences(raider.PrimaryTrait).Move);

    private int JoinNearbyScore(SimRaider raider) =>
        RoundScore(
            40 * Clamp01(robot.ParticipantIds.Count / 3.0) +
            25 * HealthNorm(raider) +
            15 * ShieldSafetyNorm(raider) +
            10 * GreedNorm(raider) +
            10 * TraitPreferences(raider.PrimaryTrait).Join);

    private IReadOnlyList<string> AdjacentDestinations(SimRaider raider) =>
        locations.Single(location => location.Name == raider.Location)
            .Neighbors
            .Where(destination =>
                destination != "Entry Tunnel" ||
                raider.AreaVisit == 0)
            .ToArray();

    private IReadOnlyList<string> LifeReasons(
        SimRaider raider,
        DateTimeOffset at,
        LifeActionCandidate action)
    {
        var reasons = new List<string> { "route" };
        var hasBagRoom = BagFullness(raider) < 1;
        var healthy = HealthNorm(raider) >= 0.55;
        var safeTimeMargin = NukeReserveAt(raider, at) >
            DecisionIntervalSeconds;
        if (hasBagRoom)
            reasons.Add("bag");
        if (GreedNorm(raider) >= 0.4)
            reasons.Add("greed");
        if (healthy)
            reasons.Add("health");
        if (safeTimeMargin)
            reasons.Add("time");

        if (action.Choice == "search_here")
        {
            if (hasBagRoom && robot.Location != raider.Location)
                reasons.Add("nearby");
            return reasons;
        }
        if (action.Choice == "move_adjacent")
        {
            if (action.Destination is not null &&
                MarginalLootNorm(action.Destination) > 0 &&
                !reasons.Contains("greed"))
                reasons.Add("greed");
            if (NukeSafeSlack(raider, at) >= 0.5)
                reasons.Add("nuke");
            if (ShieldSafetyNorm(raider) > 0)
                reasons.Add("shield");
            return reasons;
        }
        if (action.Choice == "join_nearby")
        {
            reasons.Add("nearby");
            if (ShieldSafetyNorm(raider) > 0)
                reasons.Add("shield");
            return reasons;
        }
        throw new ArgumentException(
            $"No reason set exists for '{action.Choice}'.", nameof(action));
    }

    private IReadOnlyList<string> ExtractionReasons(
        SimRaider raider,
        DateTimeOffset at)
    {
        var reasons = new List<string>();
        if (raider.Health <= 18 && raider.Backpack.Count > 0)
            reasons.Add("health");
        if (raider.Backpack.Count > 0)
            reasons.Add("bag");
        if (NukeUrgency(raider, at) >= 0.6)
            reasons.Add("nuke");
        if (reasons.Count == 0)
            reasons.AddRange(["time", "greed"]);
        return reasons;
    }

    private double NukeUrgency(SimRaider raider, DateTimeOffset at) =>
        1 - NukeSafeSlack(raider, at);

    private double NukeSafeSlack(SimRaider raider, DateTimeOffset at) =>
        Clamp01((NukeReserveAt(raider, at)) / 600);

    private double NukeReserveAt(SimRaider raider, DateTimeOffset at) =>
        (DeadlineAt - at).TotalSeconds - NukeSafetyReserve(raider);

    private static double NukeSafetyReserve(SimRaider raider) =>
        ExtractionVehicleArrivalSeconds +
        ExtractionBoardingWindowSeconds +
        GetPathToExtraction(raider.Destination ?? raider.Location).Length * 12 +
        DecisionIntervalSeconds +
        (raider.Activity == "Traveling" ? 12 : 0) +
        (raider.AreaVisit == 0 && raider.Location == "Entry Tunnel"
            ? PodDeploymentSeconds
            : 0);

    private double DangerChallengeNorm() =>
        Condition.Danger switch
        {
            "Low" => 0.25,
            "Medium" => 0.55,
            "High" => 0.85,
            _ => 0.5
        };

    private static double TimeInZoneNorm(
        SimRaider raider,
        DateTimeOffset at) =>
        Clamp01((at - raider.AdmittedAt).TotalSeconds / 900);

    private static double HealthNorm(SimRaider raider) =>
        Clamp01((double)raider.Health / raider.MaxHealth);

    private static double GreedNorm(SimRaider raider) =>
        Clamp01(raider.Greed / 100.0);

    private static double ShieldSafetyNorm(SimRaider raider)
    {
        var charge = raider.ShieldMaxCharge <= 0
            ? 0
            : (double)raider.ShieldCharge / raider.ShieldMaxCharge;
        var durability = raider.ShieldDurabilityCenti / 10000.0;
        return Clamp01(charge * (0.5 + durability * 0.5));
    }

    private static LifeTraitPreferences TraitPreferences(string trait) =>
        trait switch
        {
            "Cautious" => new(0.35, 0.30, 0.25, 0.50, 0.90),
            "Brawler" => new(0.40, 0.70, 0.50, 0.80, 0.60),
            "Hoarder" => new(0.60, 0.80, 0.60, 0.40, 0.30),
            "Gadgeteer" => new(0.45, 0.60, 0.55, 0.65, 0.55),
            _ => throw new ArgumentException(
                $"Unknown Raider trait '{trait}'.", nameof(trait))
        };

    private static int RoundScore(double score) =>
        Math.Clamp(
            (int)Math.Round(score, MidpointRounding.AwayFromZero),
            0,
            100);

    private static double Clamp01(double value) =>
        Math.Clamp(value, 0, 1);

    private readonly record struct LifeActionCandidate(
        string Choice,
        int Score,
        string? Destination);

    private readonly record struct LifeTraitPreferences(
        double Greed,
        double Search,
        double Move,
        double Join,
        double Extraction);
}
