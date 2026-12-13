using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using AFKRaiders.Server.Content;
using AFKRaiders.Server.Domain;

namespace AFKRaiders.Server.Tests;

public sealed class RobotAttackTests
{
    private static readonly DateTimeOffset Start =
        DateTimeOffset.Parse("2026-12-12T00:00:00Z");

    [Fact]
    public void CurrentRobotsHaveReviewedFixedEquivalentProfiles()
    {
        var catalog = RobotAttackCatalog.Default;
        var expected = new Dictionary<string, (string Id, string Name)[]>(
            StringComparer.Ordinal)
        {
            ["anxietick"] =
            [
                ("nervous_lunge", "Nervous Lunge"),
                ("metronome_misstep", "Metronome Misstep"),
                ("leg_bureaucracy_barrage", "Leg Bureaucracy Barrage")
            ],
            ["passive_aggressor"] =
            [
                ("disappointed_volley", "Disappointed Volley"),
                ("performance_review_pulse", "Performance Review Pulse"),
                ("courtesy_warning_burst", "Courtesy Warning Burst")
            ],
            ["roomba_prime"] =
            [
                ("aggressive_cleanup_sweep", "Aggressive Cleanup Sweep"),
                ("prime_directive_bump", "Prime Directive Bump"),
                ("workplace_grievance_burst", "Workplace Grievance Burst")
            ]
        };

        Assert.Equal("desperanza-robot-attacks-v1", catalog.ContentVersion);
        Assert.Equal(expected.Count, catalog.Profiles.Count);
        foreach (var profile in catalog.Profiles)
        {
            var attacks = expected[profile.RobotId];
            Assert.Equal(
                attacks,
                profile.Attacks.Select(attack => (
                    attack.Id,
                    attack.Name)).ToArray());
            Assert.All(profile.Attacks, attack =>
            {
                Assert.Equal(1, attack.Weight);
            });
            Assert.Equal(
                profile.RobotId == "anxietick"
                    ? 8
                    : profile.RobotId == "passive_aggressor" ? 12 : 18,
                profile.Attacks
                    .DistinctBy(attack => attack.RawDamage)
                    .Single().RawDamage);
        }
    }

    [Fact]
    public void SelectionUsesStableSharedRoundKeysWithoutParticipantInput()
    {
        var catalog = RobotAttackCatalog.Default;
        var golden = new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            ["anxietick"] =
            [
                "metronome_misstep",
                "leg_bureaucracy_barrage",
                "leg_bureaucracy_barrage",
                "metronome_misstep",
                "nervous_lunge",
                "leg_bureaucracy_barrage"
            ],
            ["passive_aggressor"] =
            [
                "courtesy_warning_burst",
                "disappointed_volley",
                "courtesy_warning_burst",
                "courtesy_warning_burst",
                "courtesy_warning_burst",
                "disappointed_volley"
            ],
            ["roomba_prime"] =
            [
                "aggressive_cleanup_sweep",
                "workplace_grievance_burst",
                "aggressive_cleanup_sweep",
                "prime_directive_bump",
                "workplace_grievance_burst",
                "prime_directive_bump"
            ]
        };

        foreach (var robotId in golden.Keys)
        {
            Assert.Equal(
                golden[robotId],
                Enumerable.Range(1, 6)
                    .Select(round => catalog.Select(
                        101,
                        "attack-selection",
                        robotId,
                        round).AttackId)
                    .ToArray());
            var expected = Enumerable.Range(1, 96)
                .Select(round => catalog.Select(
                    101,
                    "attack-selection",
                    robotId,
                    round))
                .Select(attack => (attack.AttackId, attack.Name, attack.RawDamage))
                .ToArray();
            var repeated = Enumerable.Range(1, 96)
                .Select(round => catalog.Select(
                    101,
                    "attack-selection",
                    robotId,
                    round))
                .Select(attack => (attack.AttackId, attack.Name, attack.RawDamage))
                .ToArray();

            Assert.Equal(expected, repeated);
            Assert.Equal(3, expected.Select(attack => attack.AttackId)
                .Distinct(StringComparer.Ordinal)
                .Count());
        }
    }

    [Theory]
    [InlineData("Low")]
    [InlineData("Medium")]
    [InlineData("High")]
    public void CombatRoundsShareOneNamedAttackAndPreserveRawDamage(string danger)
    {
        var seed = FindRoundSeed(danger);
        var simulation = new RaidSimulation(
            $"attack-{danger}-{seed}",
            Start,
            seed,
            danger: danger);
        simulation.AddAutonomousRaider(
            "one",
            "raider-one",
            Start);
        simulation.AddAutonomousRaider(
            "two",
            "raider-two",
            Start);

        for (var second = 5; second <= 1500; second += 5)
            simulation.Advance(Start.AddSeconds(second));

        var one = simulation.Project("one", Start.AddSeconds(1500));
        var two = simulation.Project("two", Start.AddSeconds(1500));
        var rounds = one.Events
            .Where(evt => evt.Kind == "RobotRound" &&
                evt.ParticipantIds.Count == 2)
            .Concat(two.Events.Where(evt => evt.Kind == "RobotRound" &&
                evt.ParticipantIds.Count == 2))
            .DistinctBy(evt => evt.Sequence)
            .ToArray();
        Assert.NotEmpty(rounds);
        Assert.All(rounds, round =>
        {
            Assert.False(string.IsNullOrWhiteSpace(round.RobotAttackName));
            Assert.Equal(
                RaidConditions.Profile(danger).RobotDamage,
                round.RobotAttackRawDamage);
            Assert.Equal(round.RobotAttackRawDamage, round.RobotDamageTaken);
        });
    }

    [Fact]
    public void KillingRoundRecordsAttackWithoutApplyingRetaliation()
    {
        var temptrest = ShopCatalog.Weapons.Single(
            weapon => weapon.Id == "temptrest_ar");
        RaidProjection? projection = null;
        for (var seed = 0; seed < 256 && projection is null; seed++)
        {
            var simulation = new RaidSimulation(
                $"attack-killing-{seed}",
                Start,
                seed,
                danger: "High");
            simulation.AddAutonomousRaider(
                "one",
                "raider-one",
                Start,
                equippedWeapon: temptrest,
                shield: new ShieldLoadout(
                    ShieldTier.Heavy,
                    ShieldRules.MaxDurabilityCenti));
            for (var second = 5;
                 second <= 1500 && !simulation.Completed;
                 second += 5)
                simulation.Advance(Start.AddSeconds(second));
            var candidate = simulation.Project("one", Start.AddSeconds(1500));
            if (candidate.RobotEncounter?.Resolution == "Defeated")
                projection = candidate;
        }

        Assert.NotNull(projection);
        var finalRound = projection.RobotEncounter!
            .FinalRound!;
        Assert.False(string.IsNullOrWhiteSpace(finalRound.AttackName));
        Assert.Equal(18, finalRound.AttackRawDamage);
        Assert.Equal(0, finalRound.RetaliationRawDamage);
        Assert.Equal(0, finalRound.RemainingHealth);
        var terminal = Assert.Single(
            projection.Events,
            evt => evt.Kind == "RobotDefeated");
        Assert.Equal(finalRound.AttackName, terminal.RobotAttackName);
        Assert.Equal(
            finalRound.AttackRawDamage,
            terminal.RobotAttackRawDamage);
        Assert.Equal(0, terminal.RobotDamageTaken);
        Assert.Equal(0, terminal.RobotRemainingHealth);
    }

    [Fact]
    public void OwnerPrivateDamageUsesTheCommittedAttackIdentity()
    {
        var seed = FindRoundSeed("High");
        var simulation = new RaidSimulation(
            $"attack-High-{seed}",
            Start,
            seed,
            danger: "High");
        simulation.AddAutonomousRaider(
            "one",
            "raider-one",
            Start);
        simulation.AddAutonomousRaider(
            "two",
            "raider-two",
            Start);

        DateTimeOffset? scheduledRoundAt = null;
        for (var second = 5; second <= 1500; second += 5)
        {
            simulation.Advance(Start.AddSeconds(second));
            var progress = simulation.Project(
                "one",
                Start.AddSeconds(second));
            if (progress.Robot.Status == "Active" &&
                progress.Robot.NextRoundAt is not null)
            {
                scheduledRoundAt = progress.Robot.NextRoundAt;
                break;
            }
        }

        var roundAt = scheduledRoundAt ??
            throw new InvalidOperationException(
                "No scheduled robot round was found.");
        var checkpoint = JsonNode.Parse(
            simulation.CaptureDurableState())!;
        var raider = checkpoint["Raiders"]!.AsArray()
            .Single(candidate =>
                candidate!["PlayerId"]!.GetValue<string>() == "one")!
            .AsObject();
        raider["Health"] = 1;
        raider["ShieldCharge"] = 0;
        raider["FieldSupplies"] = new JsonArray();
        simulation.RestoreDurableState(checkpoint.ToJsonString());
        simulation.Advance(roundAt);
        var projection = simulation.Project(
            "one",
            roundAt);
        var round = Assert.Single(
            projection.Events,
            evt => evt.Kind == "RobotRound");
        var downed = Assert.Single(
            projection.Events,
            evt => evt.Kind == "Downed" &&
                evt.At == round.At);
        var expectedCause =
            $"Roomba Prime {round.RobotAttackName}";
        Assert.Equal(expectedCause, downed.Reason);
        Assert.Equal(expectedCause, projection.MyCauseOfDefeat);
    }

    [Fact]
    public void DurableRecoveryPinsAttackProfileAndSelection()
    {
        var simulation = new RaidSimulation(
            "attack-recovery",
            Start,
            101,
            danger: "Low");
        simulation.AddAutonomousRaider(
            "one",
            "raider-one",
            Start,
            shield: new ShieldLoadout(
                ShieldTier.Heavy,
                ShieldRules.MaxDurabilityCenti));

        DateTimeOffset? scheduledRoundAt = null;
        for (var second = 5; second <= 1500; second += 5)
        {
            simulation.Advance(Start.AddSeconds(second));
            var progress = simulation.Project(
                "one",
                Start.AddSeconds(second));
            if (progress.Robot.Status == "Active" &&
                progress.Robot.NextRoundAt is not null)
            {
                scheduledRoundAt = progress.Robot.NextRoundAt;
                break;
            }
        }

        var nextRoundAt = scheduledRoundAt ??
            throw new InvalidOperationException(
                "No scheduled robot round was found.");
        var checkpoint = JsonNode.Parse(
            simulation.CaptureDurableState())!;
        var robot = checkpoint["Robot"]!.AsObject();
        var nextRound = robot["RoundsResolved"]!.GetValue<int>() + 1;
        foreach (var attack in robot["AttackProfile"]!.AsArray())
            attack!["Name"] = "Pinned Recovery Attack";
        var pinnedCheckpoint = checkpoint.ToJsonString();

        simulation.RestoreDurableState(pinnedCheckpoint);
        var restoredProfile = JsonNode.Parse(
            simulation.CaptureDurableState())!["Robot"]![
                "AttackProfile"]!.AsArray();
        Assert.All(restoredProfile, attack =>
            Assert.Equal(
                "Pinned Recovery Attack",
                attack!["Name"]!.GetValue<string>()));
        simulation.Advance(nextRoundAt);
        var restored = simulation.Project("one", nextRoundAt);
        Assert.Equal(nextRound, restored.Robot.RoundsResolved);
        var restoredRound = restored
            .Events
            .Last(evt => evt.Kind == "RobotRound");
        var completedSelections = JsonNode.Parse(
            simulation.CaptureDurableState())!["Robot"]![
                "AttackSelections"]!.AsObject();
        Assert.Equal(
            "Pinned Recovery Attack",
            completedSelections[nextRound.ToString()]!["Name"]!
                .GetValue<string>());

        simulation.RestoreDurableState(pinnedCheckpoint);
        simulation.Advance(nextRoundAt);
        var retriedRound = simulation
            .Project("one", nextRoundAt)
            .Events
            .Last(evt => evt.Kind == "RobotRound");

        Assert.Equal("Pinned Recovery Attack",
            restoredRound.RobotAttackName);
        Assert.Equal(
            (restoredRound.RobotAttackName,
                restoredRound.RobotAttackRawDamage),
            (retriedRound.RobotAttackName,
                retriedRound.RobotAttackRawDamage));
    }

    [Theory]
    [InlineData("missingVersion")]
    [InlineData("wrongRawDamage")]
    [InlineData("selectionMismatch")]
    public void CorruptPinnedAttackStateIsRejected(string mutation)
    {
        var simulation = new RaidSimulation(
            $"attack-corrupt-{mutation}",
            Start,
            202,
            danger: "Low");
        simulation.AddAutonomousRaider(
            "one",
            "raider-one",
            Start);

        for (var second = 5; second <= 1500; second += 5)
        {
            simulation.Advance(Start.AddSeconds(second));
            if (simulation.Project("one", Start.AddSeconds(second))
                .Events.Any(evt => evt.Kind == "RobotRound"))
                break;
        }

        var checkpoint = JsonNode.Parse(
            simulation.CaptureDurableState())!;
        var robot = checkpoint["Robot"]!.AsObject();
        switch (mutation)
        {
            case "missingVersion":
                robot["AttackCatalogVersion"] = null;
                break;
            case "wrongRawDamage":
                robot["AttackProfile"]![0]!["RawDamage"] = 99;
                break;
            case "selectionMismatch":
                robot["AttackSelections"]!.AsObject()
                    .First().Value!["Name"] = "Wrong Pinned Attack";
                break;
        }

        var exception = Assert.Throws<JsonException>(() =>
            simulation.RestoreDurableState(checkpoint.ToJsonString()));
        Assert.Contains("robot attack checkpoint", exception.Message);
    }

    [Fact]
    public void OldDurableRobotCheckpointWithoutAttackFieldsStillRestores()
    {
        var simulation = new RaidSimulation(
            "attack-legacy-recovery",
            Start,
            202,
            danger: "Low");
        simulation.AddAutonomousRaider(
            "one",
            "raider-one",
            Start);
        simulation.Advance(Start.AddSeconds(120));
        var node = JsonNode.Parse(simulation.CaptureDurableState())!;
        var robot = node["Robot"]!.AsObject();
        robot.Remove("AttackCatalogVersion");
        robot.Remove("AttackProfile");
        robot.Remove("AttackSelections");

        simulation.RestoreDurableState(node.ToJsonString());

        for (var second = 125;
             second <= 1500 && !simulation.Completed;
             second += 5)
            simulation.Advance(Start.AddSeconds(second));
        Assert.Contains(
            simulation.Project("one", Start.AddSeconds(1500)).Events,
            evt => evt.Kind == "RobotRound" &&
                !string.IsNullOrWhiteSpace(evt.RobotAttackName));
    }

    [Theory]
    [InlineData("missingProfile")]
    [InlineData("duplicateAttack")]
    [InlineData("wrongRawDamage")]
    [InlineData("zeroWeight")]
    public void InvalidRobotAttackCatalogsAreRejected(string mutation)
    {
        using var stream = CatalogContent.OpenBundled(
            "robot-attack-catalog.json");
        var document = JsonNode.Parse(stream)!.AsObject();
        var profiles = document["profiles"]!.AsArray();
        var low = profiles[0]!.AsObject();
        var attacks = low["attacks"]!.AsArray();
        switch (mutation)
        {
            case "missingProfile":
                profiles.RemoveAt(2);
                break;
            case "duplicateAttack":
                attacks[1]!["id"] = attacks[0]!["id"]!
                    .GetValue<string>();
                break;
            case "wrongRawDamage":
                attacks[0]!["rawDamage"] = 9;
                break;
            case "zeroWeight":
                attacks[0]!["weight"] = 0;
                break;
        }

        var exception = Assert.Throws<InvalidDataException>(() =>
        {
            using var mutated = new MemoryStream(
                Encoding.UTF8.GetBytes(document.ToJsonString()));
            CatalogContent.ReadRobotAttacks(mutated);
        });
        Assert.Contains("robot-attack-catalog.json", exception.Message);
    }

    private static int FindRoundSeed(string danger)
    {
        for (var seed = 1; seed <= 128; seed++)
        {
            var simulation = new RaidSimulation(
                $"attack-{danger}-{seed}",
                Start,
                seed,
                danger: danger);
            simulation.AddAutonomousRaider(
                "one",
                "raider-one",
                Start);
            simulation.AddAutonomousRaider(
                "two",
                "raider-two",
                Start);
            for (var second = 5; second <= 1500; second += 5)
            {
                simulation.Advance(Start.AddSeconds(second));
                var projection = simulation.Project(
                    "one",
                    Start.AddSeconds(second));
                if (projection.Events.Any(evt =>
                    evt.Kind == "RobotRound" &&
                    evt.ParticipantIds.Count == 2))
                    return seed;
            }
        }
        throw new InvalidOperationException(
            $"No shared two-Raider round found for {danger}.");
    }
}
