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
        Assert.Equal("FB7C5B58C24E87743E0F8DC47FBF9070C07492D9F97C5ACCDCE98D3DB1D6B229",
            fingerprints[BalanceExperimentArm.Arm3Baseline]);
        Assert.Equal("101EAFF7FC3B6C2FC861A261B0A66EC71DF5AA7A8542B047F68CBB5CF917A013",
            fingerprints[BalanceExperimentArm.Arm4A]);
        Assert.Equal("DC55A2784165237719625DA8554ECC7AF067594A9820FA826B46A5012E306045",
            fingerprints[BalanceExperimentArm.Arm4B]);
        Assert.Equal("5E60A9D07EB6271C924CD78C69659B9AB668EAABC646FE86A7E9C34434BDA6CF",
            fingerprints[BalanceExperimentArm.Arm5]);
        Assert.Equal("80A598DF96972BAA6CE4D788623FEC9C02409B7898AAD6816440B18024AAB103",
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
