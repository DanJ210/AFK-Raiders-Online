import assert from "node:assert/strict";
import fs from "node:fs";
import os from "node:os";
import path from "node:path";
import test from "node:test";

import {
  compareExports,
  renderComparison,
  runComparison,
  supportedPolicies,
  supportedRulesVersion,
} from "./compare-s61-details.mjs";

const start = "2026-10-14T12:00:00.000+00:00";

function danger(extractions = 1, knockouts = 0, securedValue = 100) {
  const value = {
    Danger: "High",
    Raids: extractions + knockouts,
    Extractions: extractions,
    KnockOuts: knockouts,
    HpLostToRobot: 0,
    HpLostToHazards: 0,
    MedicalUsed: 0,
    RevivesUsed: 0,
    ShieldRechargersUsed: 0,
    MedicalCarried: 0,
    RobotFights: 0,
    RobotsDefeated: 0,
    RobotsEscaped: 0,
    RobotFightsUnresolved: 0,
    RobotDamageDealt: 0,
    SharedRobotFights: 0,
    CrossedPaths: 0,
    SharedSearches: 0,
    ContestsWon: 0,
    ContestsLost: 0,
    ItemsSecured: extractions,
    ValueSecured: securedValue,
    ItemsLost: 0,
    ValueLost: 0,
    WeaponsFound: 0,
    WeaponsLost: 0,
    ShieldDurabilityLostCenti: 0,
    UnshieldedRaids: extractions + knockouts,
    LightShieldRaids: 0,
    MediumShieldRaids: 0,
    HeavyShieldRaids: 0,
    WeakShieldRaids: 0,
    BrokenShieldRaids: 0,
    ShieldsLost: 0,
  };
  return value;
}

function economy() {
  return {
    WeaponsBought: 0,
    CoinsOnWeapons: 0,
    Repairs: 0,
    CoinsOnRepairs: 0,
    LoanerKettles: 0,
    SuppliesBought: 0,
    CoinsOnSupplies: 0,
    ItemsSold: 0,
    CoinsFromSales: 0,
    LightShieldsBought: 0,
    MediumShieldsBought: 0,
    HeavyShieldsBought: 0,
    EmergencyShieldsBought: 0,
    ShieldUpgrades: 0,
    CoinsOnShields: 0,
    ShieldRepairs: 0,
    CoinsOnShieldRepairs: 0,
    ShieldPointsRepaired: 0,
    UnshieldedDeployDecisions: 0,
    WeaponInstancesLiquidated: 0,
    CoinsFromWeaponLiquidations: 0,
    FailedWeaponPurchases: 0,
    FailedSupplyPurchases: 0,
    FailedRepairs: 0,
    ReserveViolations: 0,
  };
}

function sample() {
  return {
    Danger: "High",
    KnockedOut: false,
    HpLostToRobot: 0,
    HpLostToHazards: 0,
    MedicalUsed: 0,
    RevivesUsed: 0,
    ShieldRechargersUsed: 0,
    MedicalCarried: 0,
    RobotFought: false,
    RobotResolution: null,
    RobotDamageDealt: 0,
    SharedRobotFight: false,
    CrossedPaths: 0,
    SharedSearches: 0,
    ContestsWon: 0,
    ContestsLost: 0,
    ItemsSecured: 1,
    ValueSecured: 100,
    ItemsLost: 0,
    ValueLost: 0,
    WeaponsFound: 0,
    WeaponLost: false,
    DeployShieldTier: "None",
    DeployShieldDurabilityCenti: 0,
    ShieldDurabilityLostCenti: 0,
    ShieldLost: false,
    RobotCargoSecured: 0,
    RobotCargoValueSecured: 0,
    RobotCargoAllocated: 0,
    RobotCargoValueAllocated: 0,
    RobotWeaponsAllocated: 0,
    RobotWeaponsSecured: 0,
    RobotWeaponsLost: 0,
    RobotRoundsResolved: 0,
    KnockOutCause: null,
    TimeToTerminalSeconds: 600,
    MedicalHpRestored: 0,
    MedicalHpWasted: 0,
    RobotJackpotSecured: false,
    RobotJackpotAwarded: false,
  };
}

function settledRecord(seed, slot) {
  return {
    RaidId: `id${seed}:${slot}:0001`,
    SettledAt: "2026-10-14T12:10:00.000+00:00",
    PrimaryTrait: "Cautious",
    Sample: sample(),
    CoinsAfter: 100,
    AssetValueAfter: 200,
    StashValueAfter: 100,
    SuppliesValueAfter: 0,
    OwnedWeaponCatalogValue: 0,
    OwnedWeaponDurabilityCenti: 0,
    OwnedShieldDurabilityCenti: 0,
    UsableWeaponsOwned: 0,
    BrokenWeaponsOwned: 0,
    OwnedWeaponsAfter: 0,
    OwnedShieldTierAfter: "None",
    DeployedWeaponCatalogId: "loaner_kettle",
    WeaponsBoughtCumulative: 0,
    LoanerKettlesCumulative: 0,
    WeaponsLostCumulative: 0,
    EconomyAfter: economy(),
    AdmittedAt: start,
  };
}

function stats() {
  const byDanger = danger();
  return {
    Scope: "ServerSession",
    Since: start,
    Total: { ...structuredClone(byDanger), Danger: "All" },
    ByDanger: [byDanger],
    Economy: economy(),
    ShieldStreaks: null,
  };
}

function telemetry(seed, slot) {
  return {
    Seed: seed,
    Slot: slot,
    Run: {
      Records: [settledRecord(seed, slot)],
      InitialAssetValue: 0,
      InitialWeaponCount: 0,
      FinalAssetValue: 200,
      FinalWeaponCount: 0,
      FinalCoins: seed * 100,
      FinalShieldTier: "None",
      EnrolledAt: start,
      HighWorldsOffered: 0,
      HighAdmissionsStarted: 0,
      HighGateBlocks: 0,
      HighAgeBlocks: 0,
      HighAdmissionEvents: [],
    },
  };
}

function cohort(seed, policy) {
  return {
    Seed: seed,
    Stats: [stats(), stats()],
    Telemetry: [telemetry(seed, "raider-one"), telemetry(seed, "raider-two")],
    NudgeOutcomes: policy === "None" ? [] : [
      {
        CommandId: `econ3:${seed}:raider-one:1`,
        ActionType: policy === "Alternate" ? "Spend" : policy === "AlwaysSave" ? "Save" : "Spend",
        Outcome: "applied",
        At: "2026-10-14T12:00:01.000+00:00",
      },
    ],
  };
}

function exportMatrix(policies = supportedPolicies, seeds = Array.from({ length: 8 }, (_, index) => index + 1)) {
  return policies.map(policy => ({
    Policy: policy,
    Cohorts: seeds.map(seed => cohort(seed, policy)),
  }));
}

function declaration(policies = supportedPolicies, seeds = Array.from({ length: 8 }, (_, index) => index + 1)) {
  return {
    seedText: `${seeds[0]}-${seeds.at(-1)}`,
    seeds,
    hours: 24,
    arm: "Arm3Baseline",
    rulesVersion: supportedRulesVersion,
    policies: [...policies],
  };
}

function options(compareDeclaration = declaration()) {
  return {
    leftLabel: "before.json",
    rightLabel: "after.json",
    declaration: compareDeclaration,
  };
}

function smallExport() {
  return exportMatrix(["AlwaysSpend"], [1]);
}

function mutateFinalCoins(matrix, policy, seed, slot, delta) {
  const telemetryEntry = matrix
    .find(entry => entry.Policy === policy)
    .Cohorts.find(value => value.Seed === seed)
    .Telemetry.find(value => value.Slot === slot);
  telemetryEntry.Run.FinalCoins += delta;
}

test("identical complete matrix has no measured differences", () => {
  const result = compareExports(exportMatrix(), exportMatrix(), declaration());
  assert.equal(result.result, "no-measured-differences");
  assert.equal(result.measured.length, 0);
  assert.equal(result.labels.length, 0);
});

test("policy, cohort, Raider and danger ordering are canonicalized", () => {
  const left = exportMatrix(["None", "AlwaysSpend"], [1, 2]);
  const right = structuredClone(left);
  right.reverse();
  for (const policy of right) {
    policy.Cohorts.reverse();
    for (const cohort of policy.Cohorts) {
      cohort.Telemetry.reverse();
      for (const stats of cohort.Stats) stats.ByDanger.reverse();
    }
  }
  const result = compareExports(left, right, declaration(["None", "AlwaysSpend"], [1, 2]));
  assert.equal(result.result, "no-measured-differences");
});

test("slot-less statistics retain export position as Raider identity", () => {
  const left = smallExport();
  left[0].Cohorts[0].Stats[0].Economy.WeaponsBought = 1;
  const right = structuredClone(left);
  right[0].Cohorts[0].Stats.reverse();
  const result = compareExports(left, right, declaration(["AlwaysSpend"], [1]));
  assert.equal(result.result, "differences-found");
  assert.ok(result.measured.some(change =>
    change.scope.endsWith("raider-one") && change.path === "Stats.Economy.WeaponsBought"));
  assert.ok(result.measured.some(change =>
    change.scope.endsWith("raider-two") && change.path === "Stats.Economy.WeaponsBought"));
});

test("KnockOutCause-only drift is label-only", () => {
  const left = smallExport();
  const right = structuredClone(left);
  right[0].Cohorts[0].Telemetry[0].Run.Records[0].Sample.KnockOutCause = "The Courtesy Flash";
  const result = compareExports(left, right, declaration(["AlwaysSpend"], [1]));
  assert.equal(result.result, "no-measured-differences");
  assert.equal(result.measured.length, 0);
  assert.equal(result.labels.length, 1);
  assert.match(result.labels[0].path, /KnockOutCause$/u);
});

test("final coin changes remain visible when aggregate totals cancel", () => {
  const left = exportMatrix(["AlwaysSpend"], [1, 2]);
  const right = structuredClone(left);
  mutateFinalCoins(right, "AlwaysSpend", 1, "raider-one", 50);
  mutateFinalCoins(right, "AlwaysSpend", 2, "raider-one", -50);
  const result = compareExports(left, right, declaration(["AlwaysSpend"], [1, 2]));
  assert.equal(result.result, "differences-found");
  assert.equal(result.measured.length, 2);
  const output = renderComparison(result, options(declaration(["AlwaysSpend"], [1, 2])));
  assert.match(output, /\[AlwaysSpend \/ seed 1 \/ raider-one\]/u);
  assert.match(output, /\[AlwaysSpend \/ seed 2 \/ raider-one\]/u);
  assert.match(output, /FinalCoins: 200 -> 150/u);
  assert.match(output, /FinalCoins: 600 -> 600/u);
});

test("extraction, knockout and secured value changes are measured", () => {
  const left = smallExport();
  const right = structuredClone(left);
  const rightCohort = right[0].Cohorts[0];
  const record = rightCohort.Telemetry[0].Run.Records[0];
  record.Sample.KnockedOut = true;
  record.Sample.KnockOutCause = "hazard";
  record.Sample.ValueSecured = 75;
  for (const stats of rightCohort.Stats.slice(0, 1)) {
    stats.Total.Extractions = 0;
    stats.Total.KnockOuts = 1;
    stats.Total.ItemsSecured = 0;
    stats.Total.ValueSecured = 75;
    stats.ByDanger[0].Extractions = 0;
    stats.ByDanger[0].KnockOuts = 1;
    stats.ByDanger[0].ItemsSecured = 0;
    stats.ByDanger[0].ValueSecured = 75;
  }
  const result = compareExports(left, right, declaration(["AlwaysSpend"], [1]));
  assert.equal(result.result, "differences-found");
  assert.ok(result.measured.some(change => change.path.endsWith(".Sample.KnockedOut")));
  assert.ok(result.measured.some(change => change.path.endsWith(".Sample.ValueSecured")));
  assert.equal(result.labels.length, 1);
});

test("unexpected fields make a comparison incomplete", () => {
  const left = smallExport();
  const right = structuredClone(left);
  right[0].Cohorts[0].Telemetry[0].Run.FutureMetric = 1;
  assert.throws(
    () => compareExports(left, right, declaration(["AlwaysSpend"], [1])),
    /FutureMetric.*not a supported field/u,
  );
});

test("stats and telemetry inconsistencies make a comparison incomplete", () => {
  const left = smallExport();
  left[0].Cohorts[0].Stats[0].Total.ValueSecured += 1;
  left[0].Cohorts[0].Stats[0].ByDanger[0].ValueSecured += 1;
  assert.throws(
    () => compareExports(left, structuredClone(left), declaration(["AlwaysSpend"], [1])),
    /does not agree with raider-one telemetry/u,
  );
});

test("identity drift is incomplete rather than measured", () => {
  const left = smallExport();
  const right = structuredClone(left);
  right[0].Cohorts[0].Telemetry[0].Run.Records[0].RaidId = "different-raid";
  const result = compareExports(left, right, declaration(["AlwaysSpend"], [1]));
  assert.equal(result.result, "comparison-incomplete");
  assert.match(result.incomplete.join("\n"), /RaidId differs/u);
});

test("non-KnockOutCause string drift is measured", () => {
  const left = smallExport();
  const right = structuredClone(left);
  right[0].Cohorts[0].Telemetry[0].Run.Records[0].Sample.Danger = "Extreme";
  const result = compareExports(left, right, declaration(["AlwaysSpend"], [1]));
  assert.equal(result.result, "differences-found");
  assert.ok(result.measured.some(change => change.path.endsWith(".Danger")));
});

test("added array entries are expanded to measured leaf fields", () => {
  const left = smallExport();
  const right = structuredClone(left);
  right[0].Cohorts[0].Telemetry[0].Run.HighAdmissionEvents.push({
    At: "2026-10-14T12:05:00.000+00:00",
    RaidId: "id1:raider-one:0002",
    Kind: "Offered",
  });
  const result = compareExports(left, right, declaration(["AlwaysSpend"], [1]));
  assert.equal(result.result, "differences-found");
  const output = renderComparison(result, options(declaration(["AlwaysSpend"], [1])));
  assert.match(output, /HighAdmissionEvents\[0\]\.Kind/u);
  assert.match(output, /HighAdmissionEvents\[0\]\.RaidId/u);
  assert.doesNotMatch(output, /\[object Object\]/u);
});

test("CLI reports malformed, incompatible and missing-declaration inputs with exit 2", () => {
  const directory = fs.mkdtempSync(path.join(os.tmpdir(), "afk-s61-compare-"));
  try {
    const valid = path.join(directory, "valid.json");
    const malformed = path.join(directory, "malformed.json");
    fs.writeFileSync(valid, JSON.stringify(smallExport()));
    fs.writeFileSync(malformed, "{");
    const errors = [];
    const code = runComparison([
      valid,
      malformed,
      "--seeds", "1-1",
      "--hours", "24",
      "--arm", "Arm3Baseline",
      "--rules-version", supportedRulesVersion,
      "--policies", "AlwaysSpend",
    ], { log: () => {}, error: value => errors.push(value) });
    assert.equal(code, 2);
    assert.match(errors.join("\n"), /result: comparison-incomplete/u);
    assert.match(errors.join("\n"), /invalid JSON/u);

    const missingDeclaration = [];
    const missingCode = runComparison([valid, valid], {
      log: () => {},
      error: value => missingDeclaration.push(value),
    });
    assert.equal(missingCode, 2);
    assert.match(missingDeclaration.join("\n"), /--seeds is required/u);
  } finally {
    fs.rmSync(directory, { recursive: true, force: true });
  }
});

test("oversized seed declarations fail closed with exit 2", () => {
  const errors = [];
  const code = runComparison([
    "left.json",
    "right.json",
    "--seeds", "1-10001",
    "--hours", "24",
    "--arm", "Arm3Baseline",
    "--rules-version", supportedRulesVersion,
    "--policies", "AlwaysSpend",
  ], { log: () => {}, error: value => errors.push(value) });
  assert.equal(code, 2);
  assert.match(errors.join("\n"), /result: comparison-incomplete/u);
  assert.match(errors.join("\n"), /at most 10000 seeds/u);
});

test("CLI emits the three exit-code classes", () => {
  const directory = fs.mkdtempSync(path.join(os.tmpdir(), "afk-s61-cli-"));
  try {
    const leftPath = path.join(directory, "left.json");
    const rightPath = path.join(directory, "right.json");
    const left = smallExport();
    fs.writeFileSync(leftPath, JSON.stringify(left));
    fs.writeFileSync(rightPath, JSON.stringify(left));
    const arguments_ = [
      leftPath,
      rightPath,
      "--seeds", "1-1",
      "--hours", "24",
      "--arm", "Arm3Baseline",
      "--rules-version", supportedRulesVersion,
      "--policies", "AlwaysSpend",
    ];
    assert.equal(runComparison(arguments_, { log: () => {}, error: () => {} }), 0);

    mutateFinalCoins(left, "AlwaysSpend", 1, "raider-one", 1);
    fs.writeFileSync(rightPath, JSON.stringify(left));
    fs.writeFileSync(leftPath, JSON.stringify(smallExport()));
    assert.equal(runComparison(arguments_, { log: () => {}, error: () => {} }), 1);

    rightPath && fs.writeFileSync(rightPath, "[]");
    assert.equal(runComparison(arguments_, { log: () => {}, error: () => {} }), 2);
  } finally {
    fs.rmSync(directory, { recursive: true, force: true });
  }
});
