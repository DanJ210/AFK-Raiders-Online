using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AFKRaiders.Server.Domain;
using Xunit.Abstractions;

namespace AFKRaiders.Server.Tests;

public sealed class NarrationCompatibilityTests(ITestOutputHelper output)
{
    [Fact]
    public void EachBalanceArmHasAStableCompatibilityFingerprint()
    {
        using var culture = new FingerprintCulture();
        var fingerprints = Enum.GetValues<BalanceExperimentArm>()
            .ToDictionary(arm => arm, ComputeFingerprint);
        foreach (var (arm, fingerprint) in fingerprints)
            output.WriteLine($"{arm} ({BalanceExperimentRules.RulesVersion(arm)}): {fingerprint}");

        // Narration fingerprints change only with designer-approved text slices (latest: UI-FIX-2 adds the DeadlineStage beats and the authored deadline landing line; previous values are in docs/UI-FIX-2-report.md).
        Assert.Equal("5035D95189C7B00B655C83FBB17997310BC2D6FFAD61E7B89B2DBB4B4E8287B7",
            fingerprints[BalanceExperimentArm.Arm3Baseline]);
        Assert.Equal("0B00ABA51434999BF478CC3F4A7CD38C2AF918BE728DAECE722DA2B090FC01DF",
            fingerprints[BalanceExperimentArm.Arm4A]);
        Assert.Equal("40BD6A6686874B00FE5201351396B07DC58991DE1A83C84EA46F71D5540D317D",
            fingerprints[BalanceExperimentArm.Arm4B]);
        Assert.Equal("BC491C46633792A995997CA384EC7A5568DAF02EEB7AEDCDBD1511A0ED1A35AD",
            fingerprints[BalanceExperimentArm.Arm5]);
        Assert.Equal("DCA55BD3A949FC50D967CA8256BE6F8B9F43167A5B4FD500CBAFC3151D33E25D",
            fingerprints[BalanceExperimentArm.Arm4BPlusArm5Measurement]);
        Assert.Equal(5, fingerprints.Values.Distinct(StringComparer.Ordinal).Count());

        string ComputeFingerprint(BalanceExperimentArm arm)
        {
        var kinds = new[] { "Deployment", "DutyAdmission", "Departure", "Travel", "Arrived", "Search",
            "SearchStarted", "CrossedPaths", "SearchJoined", "OpportunityExhausted", "SearchCompleted",
            "EncounterResolved", "ItemAllocated", "ItemAwarded", "PackingStarted", "PackingCompleted",
            "RecoveryStarted", "RecoveryCompleted", "RobotCombatStarted", "RobotJoined", "RobotParticipantJoined",
            "RobotRound", "RobotDefeated", "RobotEscaped", "ExtractionStarted", "ExtractionVehicleArrived", "Extracted", "ExtractionCompleted",
            "SharedExtractionCalled", "ExtractionJoined",
            "Downed", "KnockedOut", "HiddenPocketSalvaged", "HiddenPocketEmpty", "ConsumableUsed", "HandlerAction",
            "CallExtract", "Calm", "Pressure", "DutyEnabled", "DutyPaused", "ReturnedHome", "RaidWorldClosed",
            "AreaDiary", "AreaActivityStarted", "AreaActivityCompleted", "WorldCondition", "Unknown" };
        var activities = new[] { "Surveying", "Checking", "Rummaging", "Searching", "FightingRobot", "Extracting", "Hub", "Unknown" };
        var narrator = new TemplateRaidNarrator();
        var start = DateTimeOffset.Parse("2026-10-14T00:00:00Z");
        var lines = new List<string>();
        lines.AddRange(SurvivalCanonContent.DownedLines);
        lines.AddRange(SurvivalCanonContent.KnockedOutLines);
        lines.AddRange(SurvivalCanonContent.RobotCombatProgress);
        foreach (var activity in activities)
        {
            foreach (var location in new[] { "Market", "Service Depot" })
                lines.AddRange(RaiderCommsContent.ResidenceTasks(activity, location));
            for (var sequence = -8; sequence < 32; sequence++)
                lines.Add(RaiderCommsContent.StyleHint(activity, sequence));
        }
        foreach (var kind in kinds)
            foreach (var activity in activities)
                for (var sequence = -8; sequence < 32; sequence++)
                {
                    lines.Add(RaiderCommsContent.Line(kind, activity, sequence, "Hoarder"));
                    lines.Add(RaiderCommsContent.Line(kind, activity, sequence, rotate: true));
                }
        foreach (var kind in kinds)
            foreach (var opportunity in new[] { "market-locker", "humming-crate", "depot-locker", "unknown" })
                foreach (var resolution in new[] { "SoloSearch", "Cooperation", "Contest", "Unknown" })
                    lines.Add(narrator.FormatEvent(new(5, start, kind, ["one"], Location: "Market",
                        Destination: "Salvage Yard", DurationSeconds: 12, ItemName: "Basic Scrap",
                        ItemValue: 8, OpportunityId: opportunity, Resolution: resolution,
                        Awards: [new("item", "Basic Scrap", "one", "Raider One")]), null));
        foreach (var risk in new[] { false, true })
            for (var seed = 0; seed < 16; seed++)
            {
                // Freeze C4's original loot inputs; later loot expansions deliberately change outcomes.
                var sim = new RaidSimulation("compatibility", start, seed,
                    narrator: null,
                    catalog: CatalogCompatibilityTests.C3Baseline(),
                    useTableBackedLoot: false,
                    fastPacing: false,
                    riskReward: risk,
                    danger: null,
                    conditionMomentum: 0,
                    balanceExperimentArm: arm);
                sim.AddAutonomousRaider("one", "raider-one", start);
                sim.AddAutonomousRaider("two", "raider-two", start);
                sim.Advance(start.AddHours(1));
                lines.Add(CompatibilityJson(sim.Project("one", start.AddHours(1))));
                lines.Add(CompatibilityJson(sim.Project("two", start.AddHours(1))));
            }
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join("\n", lines))));
        }
    }

    private static string CompatibilityJson(RaidProjection projection)
    {
        // New presentation-only DTO fields must not change the frozen narration baseline.
        var compatible = projection with
        {
            MapId = null,
            ZoneId = null,
            ZoneName = null,
            ExactLocation = null,
            DeadlineStage = null,
            CombatReceipt = null,
            ThreadSummary = null,
            Robot = projection.Robot with { AttackName = null },
            Opportunities = projection.Opportunities
                .Select(opportunity => opportunity with { RecipientResults = null })
                .ToArray(),
            Encounters = projection.Encounters
                .Select(encounter => encounter with { RecipientResults = null })
                .ToArray(),
            RobotEncounter = projection.RobotEncounter is null
                ? null
                : projection.RobotEncounter with
                {
                    FinalRound = null,
                    CargoRecipients = null
                }
        };
        return JsonSerializer.Serialize(compatible);
    }
}
