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

        // Narration fingerprints change only with designer-approved text slices (latest: VOICE-1).
        Assert.Equal("D8F600F2642AE2350BFF7D3A2218B26DA7229B5C1FBCF949384BC82E178E391A",
            fingerprints[BalanceExperimentArm.Arm3Baseline]);
        Assert.Equal("2A9B65E3E3BD831D981C9F663FEA74AA2808D149C7193B183748EA3B86AEBD8B",
            fingerprints[BalanceExperimentArm.Arm4A]);
        Assert.Equal("4E8128CEE9A49348FC46C809A5FC5E6F890953E2632FF1A51B75C9332EEE62F0",
            fingerprints[BalanceExperimentArm.Arm4B]);
        Assert.Equal("3D2B7F08EA0DFDB51BD4FBD63312048025A1B7F9FAB8AFCAFD4ACF3F00016BAF",
            fingerprints[BalanceExperimentArm.Arm5]);
        Assert.Equal("0B46023DE87B190C480A4F6E32FBE6286210529D707B3A836FB04BEBD55FCF3E",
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
                lines.Add(JsonSerializer.Serialize(sim.Project("one", start.AddHours(1))));
                lines.Add(JsonSerializer.Serialize(sim.Project("two", start.AddHours(1))));
            }
            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join("\n", lines))));
        }
    }
}
