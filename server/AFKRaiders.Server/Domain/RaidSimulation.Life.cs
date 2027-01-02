using AFKRaiders.Server.Content;

namespace AFKRaiders.Server.Domain;

internal sealed record LifeDecisionTickDiagnostic(
    DateTimeOffset At,
    string Slot,
    string Location,
    string Activity,
    int AreaBeat,
    bool SearchEligible,
    int SearchScore,
    string Reason);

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
            ObserveLifeDecisionTick(raider, at);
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

            if (raider.Location == "Entry Tunnel" &&
                raider.AreaVisit == 0 &&
                raider.Activity == "Ready")
            {
                raider.Route.Clear();
                raider.Route.Enqueue("Market");
                ContinueJourney(raider, at);
                continue;
            }

            if (raider.Activity != "Ready")
            {
                if (raider.Activity == "WaitingForExitDecision")
                    raider.ActivityEndsAt = nextDecisionAt;
                TryProbabilisticExtraction(
                    raider, at, ExtractionReasons(raider, at), "g6");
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

            var activeSearch = ActiveLifeSearch(raider);
            var action = activeSearch is null
                ? ChooseReadyAction(raider, at)
                : new LifeActionCandidate(
                    "search_here",
                    SearchHereScore(raider, at),
                    null);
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
        RecordLifeDecision(
            raider, action.Choice, action.Destination, at);
        switch (action.Choice)
        {
            case "search_here":
                BeginSearch(raider, at, reasons);
                break;
            case "join_nearby":
                CommitLifeDecision(
                    raider, action.Choice, action.Destination, at,
                    reasons, $"ready_{action.Choice}");
                EngageRobot(raider, at);
                break;
            case "move_adjacent":
                if (action.Destination is null)
                    throw new InvalidOperationException(
                        "LIFE movement requires an adjacent destination.");
                raider.Route.Clear();
                raider.Route.Enqueue(action.Destination);
                CommitLifeDecision(
                    raider, action.Choice, action.Destination, at,
                    reasons, $"ready_{action.Choice}");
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
            var line = SelectLifeLine(
                raider,
                "stay_after_failed_extraction",
                reasons,
                at,
                $"{RaidId}:{raider.Slot}:{at.ToUnixTimeSeconds()}:" +
                $"{source}:failed",
                new Dictionary<string, string>(StringComparer.Ordinal)
                {
                    ["location"] = raider.Location,
                    ["origin"] = raider.Location,
                    ["destination"] = raider.Location,
                    ["timestamp"] = at.ToString(
                        "HH:mm:ss",
                        System.Globalization.CultureInfo.InvariantCulture)
                });
            Emit(
                at, "ExtractionAttemptFailed", [raider.PlayerId], line.Text,
                location: raider.Location,
                reason: source,
                authoredLine: line.Text,
                choiceOrOutcomeToken: "stay_after_failed_extraction",
                reasonTokens: reasons.ToArray());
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
        EmitActiveLifeSearchInterruption(
            raider, at, "the below-10 condition line");
        LeaveSearch(raider);
        raider.Route.Clear();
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
        var line = SelectLifeLine(
            raider,
            choice,
            committedReasons,
            at,
            $"{RaidId}:{raider.Slot}:{at.ToUnixTimeSeconds()}:{source}:" +
            $"{destination ?? raider.Location}",
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["location"] = raider.Location,
                ["origin"] = raider.Location,
                ["destination"] = destination ?? raider.Location,
                ["timestamp"] = at.ToString(
                    "HH:mm:ss",
                    System.Globalization.CultureInfo.InvariantCulture)
            });
        RecordLifeDecision(raider, choice, destination, at);
        Emit(
            at, "LifeDecision", [raider.PlayerId], line.Text,
            location: raider.Location,
            destination: destination,
            reason: source,
            authoredLine: line.Text,
            choiceOrOutcomeToken: choice,
            reasonTokens: committedReasons.ToArray());
    }

    private static void RecordLifeDecision(
        SimRaider raider,
        string choice,
        string? destination,
        DateTimeOffset at)
    {
        raider.LastLifeDecision = choice;
        raider.LastLifeDecisionAt = at;
        raider.LastLifeDecisionEvent =
            $"{choice}:{destination ?? raider.Location}:{at.ToUnixTimeSeconds()}";
    }

    private Opportunity? ActiveLifeSearch(SimRaider raider) =>
        opportunities.SingleOrDefault(opportunity =>
            !opportunity.Resolved &&
            opportunity.Location == raider.Location &&
            opportunity.ParticipantIds.Contains(raider.PlayerId));

    private int LifeSearchTotalSeconds(SimRaider raider) =>
        Enumerable.Range(0, 3)
            .Select(beat => LifeSearchBeatSeconds(
                raider,
                beat == 0 ? "Surveying" :
                beat == 1 ? "Checking" : "Rummaging"))
            .Sum();

    private int LifeSearchBeatSeconds(
        SimRaider raider,
        string activity) =>
        60 + Factor(
            raider.Slot,
            $"area:{raider.AreaVisit}:{activity}") % 6;

    private void StartLifeSearchBeat(
        SimRaider raider,
        Opportunity opportunity,
        DateTimeOffset at,
        IReadOnlyList<string>? reasons)
    {
        if (opportunity.ClosesAt is not { } closesAt ||
            closesAt <= at)
            return;
        var activity = Math.Min(raider.AreaBeat, 2) switch
        {
            0 => "Surveying",
            1 => "Checking",
            _ => "Rummaging"
        };
        raider.AreaBeat++;
        var endsAt = at.AddSeconds(LifeSearchBeatSeconds(raider, activity));
        if (endsAt > closesAt)
            endsAt = closesAt;
        SetActivity(raider, activity, null, endsAt, at);
        raider.NextDiaryAt = null;
        var committedReasons = reasons?.ToArray() ??
            raider.ActiveLifeSearchReasons.ToArray();
        RecordLifeDecision(
            raider, "search_here", null, at);
        Emit(
            at,
            "Search",
            [raider.PlayerId],
            $"{raider.Name} is {activity.ToLowerInvariant()} at " +
            $"{raider.Location} as part of the committed search.",
            location: raider.Location,
            activity: activity,
            durationSeconds: (int)(endsAt - at).TotalSeconds,
            opportunityId: opportunity.Id,
            reason: $"ready_search_segment_{raider.AreaBeat}",
            threadId: $"search:{opportunity.Id}",
            channel: "Details",
            authoredLine:
                $"I am {activity.ToLowerInvariant()} at {raider.Location} " +
                "as part of this search.",
            choiceOrOutcomeToken: "search_here",
            reasonTokens: committedReasons);
    }

    private LifeDecisionLine SelectLifeLine(
        SimRaider raider,
        string choiceOrOutcomeToken,
        IReadOnlyCollection<string> committedReasons,
        DateTimeOffset at,
        string stableKey,
        IReadOnlyDictionary<string, string> values)
    {
        var selected = (lifeDecisionContent ??
            throw new InvalidOperationException(
                "LIFE decision content is unavailable while LIFE is disabled."))
            .Select(
                choiceOrOutcomeToken,
                committedReasons,
                stableKey,
                at,
                raider.LifeLineUses);
        raider.LifeLineUses[selected.Id] = at;
        return selected.Render(values);
    }

    private void EmitLifeSearchOutcome(
        SimRaider raider,
        DateTimeOffset at,
        string kind,
        Opportunity opportunity,
        IReadOnlyList<ItemAwardView> awards,
        string facts,
        string? reason = null,
        string? resultOverride = null,
        IReadOnlyList<string>? committedReasons = null)
    {
        var ownAwards = awards
            .Where(award => award.RecipientId == raider.PlayerId)
            .Select(award => award.ItemName)
            .ToArray();
        var result = resultOverride ?? ownAwards.Length switch
        {
            0 => "nothing",
            1 => ownAwards[0],
            _ => string.Join(" and ", ownAwards)
        };
        var reasons = committedReasons?.ToArray() ??
            (raider.ActiveLifeSearchReasons.Count > 0
                ? raider.ActiveLifeSearchReasons.ToArray()
                : ["route"]);
        var line = SelectLifeLine(
            raider,
            "search_here",
            reasons,
            at,
            $"{RaidId}:{raider.Slot}:{at.ToUnixTimeSeconds()}:" +
            $"{opportunity.Id}:result",
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["location"] = opportunity.Location,
                ["result"] = result,
                ["origin"] = opportunity.Location,
                ["destination"] = opportunity.Location,
                ["timestamp"] = at.ToString(
                    "HH:mm:ss",
                    System.Globalization.CultureInfo.InvariantCulture)
            });
        Emit(
            at,
            kind,
            [raider.PlayerId],
            facts,
            location: opportunity.Location,
            opportunityId: opportunity.Id,
            reason: reason ?? "search_result",
            threadId: $"search:{opportunity.Id}",
            authoredLine: line.Text,
            choiceOrOutcomeToken: "search_here",
            reasonTokens: reasons);
        raider.ActiveLifeSearchReasons.Clear();
    }

    private void EmitActiveLifeSearchInterruption(
        SimRaider raider,
        DateTimeOffset at,
        string interruption)
    {
        if (ActiveLifeSearch(raider) is not { } opportunity)
            return;
        EmitLifeSearchOutcome(
            raider,
            at,
            "ActivityInterrupted",
            opportunity,
            [],
            $"The search at {opportunity.Location} was interrupted by {interruption}.",
            "search_interrupted",
            $"an interruption by {interruption}");
    }

    private LifeActionCandidate? ChooseReadyAction(
        SimRaider raider,
        DateTimeOffset at)
    {
        if (CanSearchHere(raider, at))
            return new(
                "search_here",
                SearchHereScore(raider, at),
                null);
        var candidates = new List<LifeActionCandidate>();
        if (CanJoinNearby(raider))
            candidates.Add(new(
                "join_nearby",
                JoinNearbyScore(raider),
                null));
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
            25 * MarginalLootNorm(raider.Location, raider) +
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
        raider.Activity == "Ready" &&
        opportunities.Any(opportunity =>
            opportunity.Location == raider.Location &&
            !opportunity.Resolved &&
            (!opportunity.ClosesAt.HasValue || at <= opportunity.ClosesAt.Value) &&
            (opportunity.ParticipantIds.Contains(raider.PlayerId) ||
             !raider.Visited.Contains(opportunity.Id)));

    private void ObserveLifeDecisionTick(SimRaider raider, DateTimeOffset at)
    {
        if (lifeDecisionObserver is null)
            return;
        var legalAtDecision = raider.Activity == "Ready";
        var eligible = legalAtDecision && CanSearchHere(raider, at);
        var opportunity = opportunities.SingleOrDefault(candidate =>
            candidate.Location == raider.Location);
        string reason;
        if (eligible)
            reason = ActiveLifeSearch(raider) is not null
                ? "eligible_search_continuation"
                : "eligible_unsearched_opportunity";
        else if (raider.Activity is "Extracted" or "KnockedOut" or "Downed")
            reason = "terminal";
        else if (raider.EmergencyExtract)
            reason = "emergency_extraction";
        else if (!legalAtDecision)
            reason = raider.Activity is "Surveying" or "Checking" or
                    "Rummaging" or "Searching" or "Recovering" or
                    "Salvaging" or "Dismantling"
                ? "search_in_progress"
                : "non_ready_state";
        else if (opportunity is null)
            reason = "no_exact_location_opportunity";
        else if (robot.Location == raider.Location &&
            robot.Status is "Dormant" or "Active")
            reason = "robot_exact_location";
        else if (opportunity.Resolved)
            reason = "opportunity_resolved";
        else if (raider.Visited.Contains(opportunity.Id))
            reason = "opportunity_already_started_by_raider";
        else if (opportunity.ClosesAt is { } closesAt && at > closesAt)
            reason = "opportunity_closed";
        else
            reason = "unclassified";
        lifeDecisionObserver(new LifeDecisionTickDiagnostic(
            at,
            raider.Slot,
            raider.Location,
            raider.Activity,
            raider.AreaBeat,
            eligible,
            eligible ? SearchHereScore(raider, at) : 0,
            reason));
    }

    private bool CanJoinNearby(SimRaider raider) =>
        robot.Location == raider.Location &&
        robot.Status == "Active" &&
        robot.ParticipantIds.Any(participantId =>
            participantId != raider.PlayerId &&
            raiders.Any(candidate =>
                candidate.PlayerId == participantId &&
                candidate.Location == raider.Location &&
                candidate.Activity is not (
                    "Traveling" or "Extracted" or "KnockedOut" or "Downed"))) &&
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

    private double MarginalLootNorm(
        string location,
        SimRaider? raider = null)
    {
        var opportunity = opportunities.SingleOrDefault(candidate =>
            candidate.Location == location && !candidate.Resolved);
        if (opportunity is null)
            return 0;
        if (opportunity.ParticipantIds.Contains(
                raider?.PlayerId ?? string.Empty) ||
            raider is not null &&
                !raider.Visited.Contains(opportunity.Id) &&
                RemainingItemCount(opportunity) > 0)
            return 1;
        return Clamp01(items
            .Where(item =>
                item.Opportunity == opportunity.Id &&
                item.OwnerId is null &&
                !item.Lost)
            .Sum(item => item.Item.Value) / 500.0);
    }

    private int SearchHereScore(SimRaider raider, DateTimeOffset at) =>
        RoundScore(
            30 * MarginalLootNorm(raider.Location, raider) +
            20 * (1 - BagFullness(raider)) +
            15 * TimeInZoneNorm(raider, at) +
            10 * GreedNorm(raider) +
            10 * HealthNorm(raider) +
            15 * TraitPreferences(raider.PrimaryTrait).Search);

    private int MoveAdjacentScore(
        SimRaider raider,
        string destination,
        DateTimeOffset at)
    {
        var score = RoundScore(
            25 * MovementLootNorm(raider, destination) +
            20 * (1 - BagFullness(raider)) +
            15 * HealthNorm(raider) +
            15 * TimeInZoneNorm(raider, at) +
            15 * NukeSafeSlack(raider, at) +
            10 * TraitPreferences(raider.PrimaryTrait).Move);
        return RoundScore(score * (1 - RecentSearchPenaltyNorm(
            raider, destination, at)));
    }

    private int JoinNearbyScore(SimRaider raider) =>
        RoundScore(
            40 * Clamp01(robot.ParticipantIds.Count / 3.0) +
            25 * HealthNorm(raider) +
            15 * ShieldSafetyNorm(raider) +
            10 * GreedNorm(raider) +
            10 * TraitPreferences(raider.PrimaryTrait).Join);

    private IReadOnlyList<string> AdjacentDestinations(SimRaider raider)
    {
        var candidates = locations
            .Single(location => location.Name == raider.Location)
            .Neighbors
            .Where(destination =>
                destination != "Entry Tunnel" ||
                raider.AreaVisit == 0)
            .ToArray();
        var anyUnsearched = opportunities.Any(opportunity =>
            !opportunity.Resolved &&
            !raider.Visited.Contains(opportunity.Id) &&
            RemainingItemCount(opportunity) > 0);
        if (!anyUnsearched)
            return [];
        return candidates
            .Where(destination =>
                MovementLootNorm(raider, destination) > 0)
            .ToArray();
    }

    private double MovementLootNorm(
        SimRaider raider,
        string destination)
    {
        if (HasUnsearchedLootFor(raider, destination))
            return 1;
        return locations
            .Single(location => location.Name == destination)
            .Neighbors
            .Any(location => HasUnsearchedLootFor(raider, location))
                ? 0.5
                : 0;
    }

    private bool HasUnsearchedLootFor(
        SimRaider raider,
        string location) =>
        opportunities.Any(opportunity =>
            opportunity.Location == location &&
            !opportunity.Resolved &&
            !raider.Visited.Contains(opportunity.Id) &&
            RemainingItemCount(opportunity) > 0);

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
            var opportunity = opportunities.SingleOrDefault(candidate =>
                candidate.Location == raider.Location &&
                !candidate.Resolved);
            if (opportunity is not null &&
                OrderedRaiders().Any(candidate =>
                    candidate.PlayerId != raider.PlayerId &&
                    candidate.Location == raider.Location &&
                    opportunity.ParticipantIds.Contains(candidate.PlayerId) &&
                    candidate.Activity is not (
                        "Traveling" or "Extracted" or "KnockedOut" or "Downed")))
                reasons.Add("nearby");
            return reasons;
        }
        if (action.Choice == "move_adjacent")
        {
            if (action.Destination is not null &&
                MarginalLootNorm(action.Destination, raider) > 0 &&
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
            if (CanJoinNearby(raider))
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

    private static double RecentSearchPenaltyNorm(
        SimRaider raider,
        string location,
        DateTimeOffset at)
    {
        if (!raider.LastSearchedAt.TryGetValue(location, out var searchedAt))
            return 0;
        const double RecentSearchWindowSeconds = 15 * 60;
        var elapsed = (at - searchedAt).TotalSeconds;
        return elapsed < 0
            ? 1
            : Clamp01((RecentSearchWindowSeconds - elapsed) /
                RecentSearchWindowSeconds);
    }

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
