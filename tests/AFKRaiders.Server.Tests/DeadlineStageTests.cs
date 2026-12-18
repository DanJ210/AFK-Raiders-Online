using System.Text.Json;
using System.Text.RegularExpressions;
using AFKRaiders.Server.AI;
using AFKRaiders.Server.Content;
using AFKRaiders.Server.Domain;
using Xunit.Abstractions;

namespace AFKRaiders.Server.Tests;

public sealed class DeadlineStageTests(ITestOutputHelper output)
{
    private static readonly DateTimeOffset Start = DateTimeOffset.Parse("2026-12-14T12:00:00Z");
    private static readonly string[] StageIds = ["siren_testing", "warheads_warming", "inbound"];
    private static readonly Regex BannedSystemWord = new(
        @"\b(?:event|tick|roll|status|loot table|success|HP|health|ETA|round report|resolved|variable|numbers|committed|scoring rules|value|Raider is)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly Regex RawArc = new(@"\bARC\b", RegexOptions.CultureInvariant);
    private static readonly Regex FirstPerson = new(
        @"\b(?:I|I'm|I'd|I'll|I've|my|me|mine)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    private static readonly Regex Words = new(@"\b[\p{L}\p{N}]+(?:'[\p{L}]+)?\b", RegexOptions.CultureInvariant);
    private static readonly Regex RealGameTerm = new(
        @"\b(?:Speranza|Topside|Embark|ARC Raiders|Stella Montis|Raider Tokens?|lift|nuke|nuclear)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    [Fact]
    public void StageStartsAreSchedulerTicksInsideTheRaid()
    {
        var starts = RaidConditions.DeadlineStages.Skip(1).Select(stage => stage.StartsAtSeconds).ToArray();
        Assert.Equal([720, 990, 1140], starts);
        Assert.All(starts, seconds =>
        {
            Assert.Equal(0, seconds % 30);
            Assert.InRange(seconds, 1, RaidConditions.DeadlineSeconds - 1);
        });
        Assert.Equal(StageIds, RaidConditions.DeadlineStages.Skip(1).Select(stage => stage.Id));
    }

    [Theory]
    [InlineData(-30, 0, "Sky clear", 0)]
    [InlineData(0, 0, "Sky clear", 0)]
    [InlineData(719, 0, "Sky clear", 50)]
    [InlineData(720, 1, "Siren testing", 50)]
    [InlineData(989, 1, "Siren testing", 70)]
    [InlineData(990, 2, "Warheads warming", 75)]
    [InlineData(1139, 2, "Warheads warming", 85)]
    [InlineData(1140, 3, "Inbound", 85)]
    [InlineData(1319, 3, "Inbound", 95)]
    [InlineData(1320, 3, "Inbound", 100)]
    [InlineData(5000, 3, "Inbound", 100)]
    public void StageProjectionIsWordsAndAQuantizedBar(int elapsed, int stage, string label, int bar)
    {
        var view = RaidConditions.DeadlineStage(Start, Start.AddSeconds(elapsed));

        Assert.Equal(new DeadlineStageView(stage, label, bar), view);
        var json = JsonSerializer.Serialize(view);
        Assert.DoesNotContain("seconds", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("deadlineAt", json, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("exposure", json, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void BarNeverMovesBackwardsAndStaysOnFivePercentSteps()
    {
        var previous = -1;
        for (var seconds = 0; seconds <= RaidConditions.DeadlineSeconds + 60; seconds++)
        {
            var view = RaidConditions.DeadlineStage(Start, Start.AddSeconds(seconds));
            Assert.Equal(0, view.BarPercent % 5);
            Assert.InRange(view.BarPercent, 0, 100);
            Assert.True(view.BarPercent >= previous);
            previous = view.BarPercent;
        }
    }

    [Fact]
    public void EachStageBeatIsEmittedOncePerDeployedRaiderAndRepeatedAdvanceIsIdempotent()
    {
        var beats = new Dictionary<string, int>();
        var landed = 0;
        foreach (var seed in Enumerable.Range(1, 40))
        {
            var sim = NewWorld(seed, "one", "two");
            sim.Advance(Start.AddSeconds(1500));
            sim.Advance(Start.AddSeconds(1500));
            sim.Advance(Start.AddSeconds(1500));
            foreach (var playerId in new[] { "one", "two" })
            {
                var events = sim.Project(playerId, Start.AddSeconds(1500)).Events;
                var stages = events.Where(e => e.Kind == "DeadlineStage").ToArray();
                Assert.Equal(stages.Length, stages.Select(e => e.Reason).Distinct().Count());
                Assert.All(stages, e =>
                {
                    Assert.Equal(
                        Start.AddSeconds(RaidConditions.DeadlineStages.Single(s => s.Id == e.Reason).StartsAtSeconds),
                        e.At);
                    Assert.Equal([playerId], e.ParticipantIds);
                    beats[e.Reason!] = beats.GetValueOrDefault(e.Reason!) + 1;
                });
                Assert.Equal(StageIds.Where(id => stages.Any(e => e.Reason == id)),
                    stages.OrderBy(e => e.At).Select(e => e.Reason!));
                landed += events.Count(e => e.Kind == "DeadlineExpired");
            }
        }
        output.WriteLine($"Stage beats over 40 seeds x 2 Raiders: {string.Join(", ", beats.OrderBy(b => b.Key).Select(b => $"{b.Key}={b.Value}"))}; landed={landed}.");
        Assert.All(StageIds, id => Assert.True(beats.GetValueOrDefault(id) > 0, id));
        Assert.True(landed > 0);
    }

    [Fact]
    public void BeatsAreNotEmittedForRaidersWhoAreAlreadyOutOfTheRaid()
    {
        var checkedRaiders = 0;
        foreach (var seed in Enumerable.Range(1, 40))
        {
            var sim = NewWorld(seed, "one", "two");
            sim.Advance(Start.AddSeconds(1500));
            foreach (var playerId in new[] { "one", "two" })
            {
                var events = sim.Project(playerId, Start.AddSeconds(1500)).Events;
                var exit = events.FirstOrDefault(e => e.Kind is "Extracted" or "KnockedOut" or "Downed");
                if (exit is null) continue;
                checkedRaiders++;
                Assert.DoesNotContain(events, e => e.Kind == "DeadlineStage" && e.At > exit.At);
            }
        }
        Assert.True(checkedRaiders > 0);
    }

    [Fact]
    public void AdvancingInPiecesOrAcrossARestoreMatchesAnUninterruptedAdvance()
    {
        foreach (var seed in new[] { 3, 11, 24 })
        {
            var whole = NewWorld(seed, "one", "two");
            whole.Advance(Start.AddSeconds(1500));

            var pieces = NewWorld(seed, "one", "two");
            var restored = NewWorld(seed, "one", "two");
            for (var seconds = 7; seconds <= 1500; seconds += 7)
            {
                pieces.Advance(Start.AddSeconds(seconds));
                // Restore into a fresh aggregate around the first stage crossing and the deadline itself.
                if (seconds is >= 714 and <= 721 or >= 1316 and <= 1323)
                {
                    var rebuilt = NewWorld(seed, "one", "two");
                    ((ITransactionalAggregate)rebuilt).RestoreState(((ITransactionalAggregate)pieces).SnapshotState());
                    pieces = rebuilt;
                }
            }
            pieces.Advance(Start.AddSeconds(1500));
            restored.Advance(Start.AddSeconds(720));
            var checkpoint = ((ITransactionalAggregate)restored).SnapshotState();
            restored = NewWorld(seed, "one", "two");
            ((ITransactionalAggregate)restored).RestoreState(checkpoint);
            restored.Advance(Start.AddSeconds(1500));

            foreach (var playerId in new[] { "one", "two" })
            {
                var expected = Facts(whole.Project(playerId, Start.AddSeconds(1500)));
                Assert.Equal(expected, Facts(pieces.Project(playerId, Start.AddSeconds(1500))));
                Assert.Equal(expected, Facts(restored.Project(playerId, Start.AddSeconds(1500))));
            }
        }

        static string[] Facts(RaidProjection projection) => projection.Events
            .Where(e => e.Kind is "DeadlineStage" or "DeadlineExpired")
            .Select(e => $"{e.Sequence}|{e.At:O}|{e.Kind}|{e.Reason}|{e.Text}")
            .ToArray();
    }

    [Fact]
    public void DeadlineLandingKeepsTheSimulationFactAndAddsOnlyAnAuthoredLine()
    {
        var checkedRaiders = 0;
        foreach (var seed in Enumerable.Range(1, 40))
        {
            var sim = NewWorld(seed, "one");
            sim.Advance(Start.AddSeconds(1500));
            var projection = sim.Project("one", Start.AddSeconds(1500));
            var expired = projection.Events.SingleOrDefault(e => e.Kind == "DeadlineExpired");
            if (expired is null) continue;
            checkedRaiders++;
            Assert.Equal(Start.AddSeconds(RaidConditions.DeadlineSeconds), expired.At);
            Assert.Equal("World deadline expired before extraction completed", expired.FactsText);
            Assert.Contains("World deadline", projection.MyCauseOfDefeat);
            var aside = expired.Text.Split("\nRaider: ").Last();
            Assert.Contains(aside, DeadlineBeatCatalog.Default.LandedLines);
            Assert.Equal("KnockedOut", projection.Players.Single().Activity);
        }
        Assert.True(checkedRaiders > 0);
    }

    [Fact]
    public void DeadlineLandingCatalogIncludesTheRetiredApprovedAsideText()
    {
        var lines = DeadlineBeatCatalog.Default.LandedLines;
        Assert.Contains("That expired deadline earned the stopwatch in my head a glare.", lines);
        Assert.Contains("The deadline arrived. I let Medbay inherit the remaining paperwork.", lines);
        Assert.DoesNotContain(lines, line => line.Contains("empty-handed", StringComparison.OrdinalIgnoreCase));
        Assert.True(lines.Count >= 15);
    }

    [Fact]
    public void LoadedRaiderNeverReceivesAnEmptyHandedLandingLine()
    {
        var deadline = Start.AddSeconds(RaidConditions.DeadlineSeconds);
        var sim = NewWorld(1, "one");
        sim.Advance(deadline.AddSeconds(-1));

        var roster = (System.Collections.IList)typeof(RaidSimulation)
            .GetField("raiders", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
            .GetValue(sim)!;
        var raider = roster[0]!;
        var backpack = raider.GetType().GetProperty("Backpack")!.GetValue(raider)!;
        var backpackItems = (System.Collections.IList)backpack;
        backpackItems.Add(new ItemView("loaded-item", "loaded-catalog", "Loaded Mug", 35, "Loaded cargo"));

        sim.Advance(deadline.AddSeconds(60));
        var projection = sim.Project("one", deadline.AddSeconds(60));
        var expired = projection.Events.SingleOrDefault(e => e.Kind == "DeadlineExpired");
        if (expired is null) return;
        Assert.DoesNotContain(expired.Text, "empty-handed");
        Assert.DoesNotContain(DeadlineBeatCatalog.Default.LandedLines,
            line => line.Contains("empty-handed", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void ARaiderAlreadyDownedWhenTheDeadlineLandsIsNotToldItWasStillDeployed()
    {
        var deadline = Start.AddSeconds(RaidConditions.DeadlineSeconds);
        var covered = 0;
        foreach (var seed in Enumerable.Range(1, 40))
        {
            var sim = NewWorld(seed, "one");
            sim.Advance(deadline.AddSeconds(-1));
            if (sim.Project("one", deadline.AddSeconds(-1)).Players.Single().Activity is "Extracted" or "KnockedOut") continue;

            // No public seam produces a Downed Raider on demand, so place one on the private roster.
            var roster = (System.Collections.IList)typeof(RaidSimulation)
                .GetField("raiders", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
                .GetValue(sim)!;
            var raider = roster[0]!;
            raider.GetType().GetProperty("Activity")!.SetValue(raider, "Downed");
            raider.GetType().GetProperty("ActivityEndsAt")!.SetValue(raider, (DateTimeOffset?)deadline.AddSeconds(30));
            raider.GetType().GetProperty("CauseOfDefeat")!.SetValue(raider, "Combat trauma");

            sim.Advance(deadline.AddSeconds(60));
            var projection = sim.Project("one", deadline.AddSeconds(60));
            Assert.DoesNotContain(projection.Events, e => e.Kind == "DeadlineExpired");
            Assert.Contains("Combat trauma", projection.MyCauseOfDefeat);
            covered++;
        }
        Assert.True(covered > 0, "No seed had a Raider still deployed at the deadline.");
    }

    [Fact]
    public void SharedExitLineRequiresAnotherRaiderActuallyAtTheExtractionPlatform()
    {
        var shared = 0;
        var solo = 0;
        foreach (var seed in Enumerable.Range(1, 60))
        {
            var sim = NewWorld(seed, "one", "two");
            sim.Advance(Start.AddSeconds(660));
            sim.QueueHandlerAction($"exit-one-{seed}", "CallExtract", "one", Start.AddSeconds(660));
            sim.QueueHandlerAction($"exit-two-{seed}", "CallExtract", "two", Start.AddSeconds(660));
            foreach (var stageSeconds in new[] { 720, 990, 1140 })
            {
                var at = Start.AddSeconds(stageSeconds);
                sim.Advance(at);
                foreach (var playerId in new[] { "one", "two" })
                {
                    var projection = sim.Project(playerId, at);
                    var beat = projection.Events.SingleOrDefault(e => e.Kind == "DeadlineStage" && e.At == at);
                    if (beat is null) continue;
                    var stage = DeadlineBeatCatalog.Default.Stage(beat.Reason!);
                    var line = beat.Text.Split("\nRaider: ").Last();
                    Assert.Equal(stage.Fact, beat.Text.Split("\nRaider: ").First());
                    var (activeAtBeat, extractionParticipants) =
                        ExtractionParticipantsAtSequence(sim, projection, beat);
                    var sharesActivePlatform = activeAtBeat &&
                        extractionParticipants
                        .Contains(playerId, StringComparer.Ordinal) &&
                        extractionParticipants.Count > 1;
                    if (stage.SharedExitLines.Contains(line))
                    {
                        shared++;
                        var eventDump = string.Join(
                            ';',
                            projection.Events
                                .Where(evt =>
                                    evt.Kind.Contains("Extraction", StringComparison.Ordinal) ||
                                    evt.At == beat.At)
                                .Select(evt =>
                                    $"{evt.Sequence}:{evt.Kind}:{evt.DurationSeconds}:" +
                                    $"{string.Join(',', evt.ParticipantIds)}"));
                        Assert.True(
                            sharesActivePlatform,
                            $"seed {seed} t={stageSeconds}: shared line without a committed platform participant; " +
                            $"active={activeAtBeat}; participants={string.Join(',', extractionParticipants)}; beat={beat.Sequence}; " +
                            $"events={eventDump}.");
                    }
                    else
                    {
                        Assert.Contains(line, stage.Lines);
                        solo++;
                        Assert.False(
                            sharesActivePlatform,
                            $"seed {seed} t={stageSeconds}: solo line while sharing the active platform window.");
                    }
                }
            }
        }
        output.WriteLine($"Shared-exit beats={shared}, solo beats={solo}.");
        Assert.True(shared > 0);
    }

    [Fact]
    public void BeatLineIgnoresTheOtherRaidersHiddenRouteAndIntent()
    {
        var compared = 0;
        foreach (var seed in Enumerable.Range(1, 60))
        {
            var quiet = NewWorld(seed, "one", "two");
            var intending = NewWorld(seed, "one", "two");
            quiet.Advance(Start.AddSeconds(1130));
            intending.Advance(Start.AddSeconds(1130));
            // The intending twin gives "two" an emergency route; "one"'s public view of "two" is unchanged.
            intending.QueueHandlerAction($"exit-two-{seed}", "CallExtract", "two", Start.AddSeconds(1130));
            quiet.Advance(Start.AddSeconds(1140));
            intending.Advance(Start.AddSeconds(1140));
            var at = Start.AddSeconds(1140);
            var quietView = quiet.Project("one", at);
            var intendingView = intending.Project("one", at);
            var quietBeat = quietView.Events.SingleOrDefault(e => e.Kind == "DeadlineStage" && e.At == at);
            var intendingBeat = intendingView.Events.SingleOrDefault(e => e.Kind == "DeadlineStage" && e.At == at);
            if (quietBeat is null || intendingBeat is null) continue;
            var quietTwo = quietView.Players.Single(p => p.PlayerId == "two");
            var intendingTwo = intendingView.Players.Single(p => p.PlayerId == "two");
            if (quietTwo.Location != intendingTwo.Location ||
                (quietTwo.Activity == "Traveling") != (intendingTwo.Activity == "Traveling"))
                continue;
            var quietExtraction =
                ExtractionParticipantsAtSequence(quiet, quietView, quietBeat);
            var intendingExtraction =
                ExtractionParticipantsAtSequence(intending, intendingView, intendingBeat);
            if (quietExtraction.Active != intendingExtraction.Active ||
                !quietExtraction.ParticipantIds.SequenceEqual(
                    intendingExtraction.ParticipantIds,
                    StringComparer.Ordinal))
                continue;
            compared++;
            Assert.Equal(quietBeat.Text, intendingBeat.Text);
        }
        output.WriteLine($"Compared {compared} hidden-intent twins.");
        Assert.True(compared > 0);
    }

    [Fact]
    public void SameTimestampJoinDoesNotChangeTheEarlierDeadlineBeat()
    {
        var sim = NewWorld(1, "one", "two");
        var callAt = Start.AddSeconds(719);
        sim.Advance(callAt);
        ArrangeRaiderAt(sim, "one", "Extraction Platform", "Ready", callAt, false);
        Assert.True(sim.QueueHandlerAction("tie-exit-one", "CallExtract", "one", callAt));
        sim.Advance(callAt);

        ArrangeRaiderAt(
            sim,
            "two",
            "Extraction Platform",
            "Ready",
            Start.AddSeconds(720),
            true);
        sim.Advance(Start.AddSeconds(720));

        var projection = sim.Project("one", Start.AddSeconds(720));
        var beat = Assert.Single(
            projection.Events,
            evt => evt.Kind == "DeadlineStage" &&
                evt.At == Start.AddSeconds(720));
        var join = Assert.Single(
            projection.Events,
            evt => evt.Kind == "ExtractionJoined" &&
                evt.At == Start.AddSeconds(720));
        Assert.True(beat.Sequence < join.Sequence);
        Assert.Equal(["one", "two"], projection.ActiveExtractionParticipantIds);

        var participants = ExtractionParticipantsAtSequence(sim, projection, beat);
        Assert.True(participants.Active);
        Assert.Equal(["one"], participants.ParticipantIds);
        var stage = DeadlineBeatCatalog.Default.Stage(beat.Reason!);
        var line = beat.Text.Split("\nRaider: ").Last();
        Assert.Contains(line, stage.Lines);
        Assert.DoesNotContain(line, stage.SharedExitLines);
    }

    [Fact]
    public void BeatSelectionIsStatelessAndDeterministic()
    {
        var catalog = DeadlineBeatCatalog.Default;
        foreach (var stage in StageIds)
        {
            var first = catalog.Line(stage, "raid-a", "one", false);
            Assert.Equal(first, catalog.Line(stage, "raid-a", "one", false));
            Assert.Contains(first, catalog.Stage(stage).Lines);
            var shared = catalog.Line(stage, "raid-a", "one", true);
            Assert.Contains(shared, catalog.Stage(stage).SharedExitLines);
        }
        Assert.Equal(catalog.LandedLine("raid-a", "one"), catalog.LandedLine("raid-a", "one"));
        Assert.True(Enumerable.Range(0, 200).Select(i => catalog.LandedLine("raid-a", $"p{i}")).Distinct().Count() > 3);
    }

    [Fact]
    public void BeatCatalogFollowsTheVoiceRules()
    {
        var catalog = DeadlineBeatCatalog.Default;
        Assert.Equal(StageIds, catalog.Stages.Select(stage => stage.Id));
        var all = new List<string>();
        foreach (var stage in catalog.Stages)
        {
            Assert.True(stage.Lines.Count >= 8, $"{stage.Id} needs 8+ lines.");
            Assert.True(stage.SharedExitLines.Count >= 4, $"{stage.Id} needs shared-exit lines.");
            all.Add(stage.Fact);
            all.AddRange(stage.Lines);
            all.AddRange(stage.SharedExitLines);
        }
        Assert.True(catalog.LandedLines.Count >= 8);
        all.AddRange(catalog.LandedLines);

        Assert.Equal(all.Count, all.Distinct(StringComparer.Ordinal).Count());
        foreach (var text in all)
        {
            Assert.DoesNotMatch(BannedSystemWord, text);
            Assert.DoesNotMatch(RawArc, text);
            Assert.DoesNotMatch(RealGameTerm, text);
            Assert.DoesNotContain("DESIGNER PICK", text, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain('{', text);
            Assert.DoesNotContain('}', text);
            Assert.DoesNotContain('\n', text);
            Assert.DoesNotMatch(new Regex(@"\d"), text);
            Assert.Matches(FirstPerson, text);
            Assert.InRange(Words.Matches(text).Count, 1, 25);
        }
        Assert.All(catalog.Stages.SelectMany(stage => stage.SharedExitLines), line =>
            Assert.Contains("Extraction Platform", line, StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("siren_testing", "Normal")]
    [InlineData("warheads_warming", "Normal")]
    [InlineData("inbound", "Fast")]
    public void StageBeatsAreRoutedToTheDiaryAndInboundUsesTheFastLane(string stage, string expectedTier)
    {
        var evt = new RaidEventView(
            1, Start.AddSeconds(720), "DeadlineStage", ["one"],
            "I hear the raid siren begin its test.\nRaider: A.R.C. has no comment.",
            Reason: stage, FactsText: "I hear the raid siren begin its test.");
        Assert.Equal(DiaryEventTier.Diary, DiaryEventRouting.Raid(evt, true, true, true));
        Assert.Contains("DeadlineStage", DiaryEventRouting.RaidKinds);
        var presentation = DiaryEventRouting.Presentation("DeadlineStage", "Diary", 1);
        Assert.Equal("Activity", presentation.EventClass);
        Assert.Equal("Owner", presentation.Scope);
        Assert.True(presentation.DiarySummaryAllowed);
        Assert.Equal("danger", PlayerPresentation.DiaryDisplay("DeadlineStage").Category);

        var pacing = new DiaryPacingState("deadline-tier");
        pacing.TouchJournal(Start);
        pacing.Observe(evt, "raid-one", 1);
        pacing.ProcessDue(Start.AddSeconds(721), 1);
        pacing.ProcessDue(Start.AddSeconds(900), 1);
        var release = Assert.Single(pacing.Telemetry().Releases, r => r.Kind == "DeadlineStage");
        Assert.Equal(Enum.Parse<DiaryPriorityTier>(expectedTier), release.Tier);
    }

    [Fact]
    public void AuthoredStageLinesReachTheHandlerDiaryOncePerStageInFirstPerson()
    {
        var clock = new ManualClock();
        var nextSeed = 0;
        var nextId = 0;
        var coordinator = new RaidCoordinator(
            clock,
            new TemplateRaidNarrator(),
            null,
            new TemplateNarrativeGenerator(),
            false,
            () => nextSeed++ == 0 ? (int)RaiderPrimaryTrait.Cautious : 7000 + nextSeed,
            7,
            () => $"deadline-{nextId++:D4}",
            BalanceExperimentArm.Arm3Baseline,
            new DiaryAsideSelector(false),
            true);
        var handler = coordinator.EnrollHandler("raider-one", "deadline-diary");
        coordinator.SetSignalForTesting(handler.AccessToken, 9);
        coordinator.ReadyUp(handler.AccessToken, new("deadline-diary-ready"));
        var projection = coordinator.GetHandlerProjection(handler.AccessToken);
        for (var seconds = 5; seconds <= 2 * 3600; seconds += 5)
        {
            clock.Now = Start.AddSeconds(seconds);
            coordinator.AdvanceRaids();
            projection = coordinator.GetHandlerProjection(handler.AccessToken);
        }

        var entries = projection.FullJournal!
            .Where(entry => entry.Kind is "DeadlineStage" or "DeadlineExpired")
            .ToArray();
        Assert.Contains(entries, entry => entry.Kind == "DeadlineStage");
        Assert.Equal(entries.Length, entries.Select(entry => (entry.RaidId, entry.Kind, entry.Reason)).Distinct().Count());
        Assert.All(entries, entry =>
        {
            Assert.Matches(FirstPerson, entry.Text);
            Assert.DoesNotContain("Raider is", entry.Text);
            Assert.DoesNotContain("DESIGNER PICK", entry.Text);
        });
    }

    [Fact]
    public void ProductionProjectionCarriesStageWordsAndBarButNoTimingOrExposure()
    {
        var clock = new ManualClock();
        var coordinator = new RaidCoordinator(clock, nextSeed: () => 0);
        var first = coordinator.EnrollHandler("raider-one", "deadline-production-first");
        var second = coordinator.EnrollHandler("raider-two", "deadline-production-second");
        coordinator.SetSignalForTesting(first.AccessToken, 9);
        coordinator.SetSignalForTesting(second.AccessToken, 9);
        coordinator.ReadyUp(first.AccessToken, new("deadline-production-ready-first"));
        coordinator.ReadyUp(second.AccessToken, new("deadline-production-ready-second"));

        var labels = new List<string>();
        var sawAttackName = false;
        for (var seconds = 30; seconds <= 1500; seconds += 30)
        {
            clock.Now = Start.AddSeconds(seconds);
            coordinator.AdvanceRaids();
            var json = RaidCoordinator.ProjectHandlerForJsonTransport(
                coordinator.GetHandlerProjection(first.AccessToken),
                includeTechnicalDiagnostics: false);
            if (!json.TryGetProperty("raid", out var raid) || raid.ValueKind != JsonValueKind.Object) continue;
            foreach (var hidden in new[] { "deadlineAt", "exposure", "departsAt", "nextActivityAt" })
                Assert.False(raid.TryGetProperty(hidden, out _), hidden);
            if (raid.GetProperty("robot").TryGetProperty("attackName", out var attack))
            {
                sawAttackName = true;
                Assert.False(raid.GetProperty("robot").TryGetProperty("rawDamage", out _));
                Assert.Equal(JsonValueKind.String, attack.ValueKind);
            }
            if (!raid.TryGetProperty("deadlineStage", out var stage)) continue;
            Assert.Equal(["barPercent", "label", "stage"],
                stage.EnumerateObject().Select(property => property.Name).Order(StringComparer.Ordinal));
            Assert.DoesNotMatch(new Regex(@"\d+\s*(?:s|sec|seconds|m|min|minutes)\b", RegexOptions.IgnoreCase),
                stage.GetProperty("label").GetString()!);
            labels.Add(stage.GetProperty("label").GetString()!);
        }
        output.WriteLine($"Stage labels seen: {string.Join(" > ", labels.Distinct())}; robot attack name seen={sawAttackName}.");
        Assert.Contains("Sky clear", labels);
        Assert.Equal(labels.Distinct().ToArray(),
            RaidConditions.DeadlineStages.Select(stage => stage.Label).Where(labels.Contains).ToArray());
    }

    [Fact]
    public void RobotAttackNameIsExposedOnlyForAnActiveFightAndNeverCarriesDamage()
    {
        var seenActive = 0;
        foreach (var seed in Enumerable.Range(1, 40))
        {
            var sim = NewWorld(seed, "one");
            for (var seconds = 5; seconds <= 1500; seconds += 5)
            {
                sim.Advance(Start.AddSeconds(seconds));
                var robot = sim.Project("one", Start.AddSeconds(seconds)).Robot;
                if (robot.Status == "Active" && robot.RoundsResolved > 0)
                {
                    seenActive++;
                    Assert.False(string.IsNullOrWhiteSpace(robot.AttackName));
                    Assert.DoesNotMatch(new Regex(@"\d"), robot.AttackName!);
                }
                else
                    Assert.Null(robot.AttackName);
            }
        }
        output.WriteLine($"Active robot samples with an attack name: {seenActive}.");
        Assert.True(seenActive > 0);
    }

    private static RaidSimulation NewWorld(int seed, params string[] playerIds)
    {
        var sim = new RaidSimulation("deadline-stage", Start, seed, danger: "Low");
        var slots = new[] { "raider-one", "raider-two" };
        for (var index = 0; index < playerIds.Length; index++)
            sim.AddAutonomousRaider(playerIds[index], slots[index], Start, personality: new(100, 10));
        return sim;
    }

    private static (bool Active, IReadOnlyList<string> ParticipantIds)
        ExtractionParticipantsAtSequence(
            RaidSimulation simulation,
            RaidProjection projection,
            RaidEventView beat)
    {
        var extraction = projection.Players
            .SelectMany(player =>
                simulation.Project(player.PlayerId, beat.At).Events)
            .DistinctBy(evt => evt.Sequence)
            .Where(evt =>
                evt.Sequence <= beat.Sequence &&
                evt.Kind is
                    "SharedExtractionCalled" or
                    "ExtractionVehicleArrived" or
                    "ExtractionJoined")
            .OrderBy(evt => evt.Sequence)
            .ToArray();
        var call = extraction.LastOrDefault(evt => evt.Kind == "SharedExtractionCalled");
        if (call?.DurationSeconds is not { } callSeconds)
            return (false, []);

        var arrival = extraction
            .Where(evt => evt.Sequence > call.Sequence)
            .LastOrDefault(evt => evt.Kind == "ExtractionVehicleArrived");
        var active = arrival?.DurationSeconds is { } boardingSeconds
            ? beat.At < arrival.At.AddSeconds(boardingSeconds)
            : beat.At <= call.At.AddSeconds(callSeconds);
        var participants = extraction
            .LastOrDefault(evt => evt.Sequence >= call.Sequence)!
            .ParticipantIds;
        return (active, participants);
    }

    private static void ArrangeRaiderAt(
        RaidSimulation sim,
        string playerId,
        string location,
        string activity,
        DateTimeOffset activityEndsAt,
        bool emergencyExtract)
    {
        var roster = (System.Collections.IList)typeof(RaidSimulation)
            .GetField(
                "raiders",
                System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic)!
            .GetValue(sim)!;
        var raider = roster.Cast<object>().Single(candidate =>
            candidate.GetType().GetProperty("PlayerId")!.GetValue(candidate)!.Equals(playerId));
        var type = raider.GetType();
        type.GetProperty("Location")!.SetValue(raider, location);
        type.GetProperty("Activity")!.SetValue(raider, activity);
        type.GetProperty("Destination")!.SetValue(raider, null);
        type.GetProperty("ActivityEndsAt")!.SetValue(raider, activityEndsAt);
        type.GetProperty("ActivityStartedAt")!.SetValue(raider, activityEndsAt);
        type.GetProperty("NextDiaryAt")!.SetValue(raider, null);
        type.GetProperty("EmergencyExtract")!.SetValue(raider, emergencyExtract);
        ((Queue<string>)type.GetProperty("Route")!.GetValue(raider)!).Clear();
    }

    private sealed class ManualClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = Start;
        public override DateTimeOffset GetUtcNow() => Now;
    }
}
