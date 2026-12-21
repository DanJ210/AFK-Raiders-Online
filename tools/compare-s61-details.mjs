import fs from "node:fs";
import path from "node:path";
import { fileURLToPath, pathToFileURL } from "node:url";

export const supportedRulesVersion = "desperanza-bal-4-arm3-econ3b-ko1-v1";
export const supportedArm = "Arm3Baseline";
export const supportedPolicies = [
  "None",
  "AlwaysSpend",
  "AlwaysSave",
  "Alternate",
];
export const supportedSlots = ["raider-one", "raider-two"];
const maximumDeclaredSeeds = 10_000;

const dangerIntegerFields = [
  "Raids",
  "Extractions",
  "KnockOuts",
  "HpLostToRobot",
  "HpLostToHazards",
  "MedicalUsed",
  "RevivesUsed",
  "ShieldRechargersUsed",
  "MedicalCarried",
  "RobotFights",
  "RobotsDefeated",
  "RobotsEscaped",
  "RobotFightsUnresolved",
  "RobotDamageDealt",
  "SharedRobotFights",
  "CrossedPaths",
  "SharedSearches",
  "ContestsWon",
  "ContestsLost",
  "ItemsSecured",
  "ValueSecured",
  "ItemsLost",
  "ValueLost",
  "WeaponsFound",
  "WeaponsLost",
  "ShieldDurabilityLostCenti",
  "UnshieldedRaids",
  "LightShieldRaids",
  "MediumShieldRaids",
  "HeavyShieldRaids",
  "WeakShieldRaids",
  "BrokenShieldRaids",
  "ShieldsLost",
];

const economyIntegerFields = [
  "WeaponsBought",
  "CoinsOnWeapons",
  "Repairs",
  "CoinsOnRepairs",
  "LoanerKettles",
  "SuppliesBought",
  "CoinsOnSupplies",
  "ItemsSold",
  "CoinsFromSales",
  "LightShieldsBought",
  "MediumShieldsBought",
  "HeavyShieldsBought",
  "EmergencyShieldsBought",
  "ShieldUpgrades",
  "CoinsOnShields",
  "ShieldRepairs",
  "CoinsOnShieldRepairs",
  "ShieldPointsRepaired",
  "UnshieldedDeployDecisions",
  "WeaponInstancesLiquidated",
  "CoinsFromWeaponLiquidations",
  "FailedWeaponPurchases",
  "FailedSupplyPurchases",
  "FailedRepairs",
  "ReserveViolations",
];

const raidSampleFields = {
  Danger: "string",
  KnockedOut: "boolean",
  HpLostToRobot: "integer",
  HpLostToHazards: "integer",
  MedicalUsed: "integer",
  RevivesUsed: "integer",
  ShieldRechargersUsed: "integer",
  MedicalCarried: "integer",
  RobotFought: "boolean",
  RobotResolution: "nullable-string",
  RobotDamageDealt: "integer",
  SharedRobotFight: "boolean",
  CrossedPaths: "integer",
  SharedSearches: "integer",
  ContestsWon: "integer",
  ContestsLost: "integer",
  ItemsSecured: "integer",
  ValueSecured: "integer",
  ItemsLost: "integer",
  ValueLost: "integer",
  WeaponsFound: "integer",
  WeaponLost: "boolean",
  DeployShieldTier: "nullable-string",
  DeployShieldDurabilityCenti: "integer",
  ShieldDurabilityLostCenti: "integer",
  ShieldLost: "boolean",
  RobotCargoSecured: "integer",
  RobotCargoValueSecured: "integer",
  RobotCargoAllocated: "integer",
  RobotCargoValueAllocated: "integer",
  RobotWeaponsAllocated: "integer",
  RobotWeaponsSecured: "integer",
  RobotWeaponsLost: "integer",
  RobotRoundsResolved: "integer",
  KnockOutCause: "nullable-string",
  TimeToTerminalSeconds: "nullable-number",
  MedicalHpRestored: "integer",
  MedicalHpWasted: "integer",
  RobotJackpotSecured: "boolean",
  RobotJackpotAwarded: "boolean",
};

const settledRecordFields = {
  RaidId: "string",
  SettledAt: "date",
  PrimaryTrait: "string",
  Sample: "raid-sample",
  CoinsAfter: "integer",
  AssetValueAfter: "integer",
  StashValueAfter: "integer",
  SuppliesValueAfter: "integer",
  OwnedWeaponCatalogValue: "integer",
  OwnedWeaponDurabilityCenti: "integer",
  OwnedShieldDurabilityCenti: "integer",
  UsableWeaponsOwned: "integer",
  BrokenWeaponsOwned: "integer",
  OwnedWeaponsAfter: "integer",
  OwnedShieldTierAfter: "string",
  DeployedWeaponCatalogId: "string",
  WeaponsBoughtCumulative: "integer",
  LoanerKettlesCumulative: "integer",
  WeaponsLostCumulative: "integer",
  EconomyAfter: "economy",
  AdmittedAt: "nullable-date",
};

const runFields = {
  Records: "records",
  InitialAssetValue: "integer",
  InitialWeaponCount: "integer",
  FinalAssetValue: "integer",
  FinalWeaponCount: "integer",
  FinalCoins: "integer",
  FinalShieldTier: "string",
  EnrolledAt: "nullable-date",
  HighWorldsOffered: "integer",
  HighAdmissionsStarted: "integer",
  HighGateBlocks: "integer",
  HighAgeBlocks: "integer",
  HighAdmissionEvents: "nullable-events",
};

class ComparisonIncompleteError extends Error {
  constructor(message) {
    super(message);
    this.name = "ComparisonIncompleteError";
  }
}

function fail(scope, message) {
  throw new ComparisonIncompleteError(`${scope}: ${message}`);
}

function isObject(value) {
  return value !== null && typeof value === "object" && !Array.isArray(value);
}

function validateClosedObject(value, fields, scope) {
  if (!isObject(value)) fail(scope, "must be an object");
  const expected = Object.keys(fields);
  for (const key of expected) {
    if (!Object.hasOwn(value, key)) fail(scope, `is missing required field '${key}'`);
  }
  for (const key of Object.keys(value)) {
    if (!Object.hasOwn(fields, key)) fail(`${scope}.${key}`, "is not a supported field");
  }
}

function validateDate(value, scope, nullable = false) {
  if (nullable && value === null) return;
  if (typeof value !== "string" || !Number.isFinite(Date.parse(value)))
    fail(scope, "must be an ISO date-time string");
}

function validateType(value, type, scope) {
  switch (type) {
    case "integer":
      if (!Number.isSafeInteger(value)) fail(scope, "must be a safe integer");
      return;
    case "nonnegative-integer":
      if (!Number.isSafeInteger(value) || value < 0)
        fail(scope, "must be a nonnegative safe integer");
      return;
    case "number":
      if (typeof value !== "number" || !Number.isFinite(value)) fail(scope, "must be a finite number");
      return;
    case "nullable-number":
      if (value !== null) validateType(value, "number", scope);
      return;
    case "string":
      if (typeof value !== "string") fail(scope, "must be a string");
      return;
    case "nullable-string":
      if (value !== null) validateType(value, "string", scope);
      return;
    case "boolean":
      if (typeof value !== "boolean") fail(scope, "must be a boolean");
      return;
    case "date":
      validateDate(value, scope);
      return;
    case "nullable-date":
      validateDate(value, scope, true);
      return;
    case "economy":
      validateEconomy(value, scope);
      return;
    case "raid-sample":
      validateRaidSample(value, scope);
      return;
    case "records":
      validateArray(value, (record, index) => validateSettledRecord(record, `${scope}[${index}]`), scope);
      return;
    case "nullable-events":
      if (value === null) return;
      validateArray(value, (event, index) => validateAdmissionEvent(event, `${scope}[${index}]`), scope);
      return;
    default:
      fail(scope, `uses unsupported validator '${type}'`);
  }
}

function validateArray(value, validateItem, scope) {
  if (!Array.isArray(value)) fail(scope, "must be an array");
  value.forEach(validateItem);
}

function validateDanger(value, scope) {
  const fields = { Danger: "string" };
  for (const field of dangerIntegerFields) fields[field] = "nonnegative-integer";
  validateClosedObject(value, fields, scope);
  for (const [field, type] of Object.entries(fields)) validateType(value[field], type, `${scope}.${field}`);
}

function validateEconomy(value, scope) {
  const fields = {};
  for (const field of economyIntegerFields) fields[field] = "integer";
  validateClosedObject(value, fields, scope);
  for (const field of economyIntegerFields) validateType(value[field], "integer", `${scope}.${field}`);
}

function validateRaidSample(value, scope) {
  validateClosedObject(value, raidSampleFields, scope);
  for (const [field, type] of Object.entries(raidSampleFields))
    validateType(value[field],
      type === "integer" && dangerIntegerFields.includes(field) ? "nonnegative-integer" : type,
      `${scope}.${field}`);
}

function validateSettledRecord(value, scope) {
  validateClosedObject(value, settledRecordFields, scope);
  for (const [field, type] of Object.entries(settledRecordFields))
    validateType(value[field], type, `${scope}.${field}`);
  if (value.Sample.KnockedOut && value.Sample.KnockOutCause === null)
    fail(`${scope}.Sample.KnockOutCause`, "must be present for a knockout");
}

function validateAdmissionEvent(value, scope) {
  const fields = { At: "date", RaidId: "string", Kind: "string" };
  validateClosedObject(value, fields, scope);
  for (const [field, type] of Object.entries(fields)) validateType(value[field], type, `${scope}.${field}`);
}

function validateRun(value, scope) {
  validateClosedObject(value, runFields, scope);
  for (const [field, type] of Object.entries(runFields)) validateType(value[field], type, `${scope}.${field}`);
}

function validateStats(value, scope) {
  const fields = {
    Scope: "string",
    Since: "nullable-date",
    Total: "danger",
    ByDanger: "dangers",
    Economy: "economy",
    ShieldStreaks: "nullable-streaks",
  };
  validateClosedObject(value, fields, scope);
  validateType(value.Scope, "string", `${scope}.Scope`);
  validateType(value.Since, "nullable-date", `${scope}.Since`);
  validateDanger(value.Total, `${scope}.Total`);
  validateArray(value.ByDanger, (danger, index) => validateDanger(danger, `${scope}.ByDanger[${index}]`), `${scope}.ByDanger`);
  validateEconomy(value.Economy, `${scope}.Economy`);
  if (value.ShieldStreaks !== null) {
    const streakFields = { Current: "integer", Longest: "integer", Streaks: "integer" };
    validateClosedObject(value.ShieldStreaks, streakFields, `${scope}.ShieldStreaks`);
    for (const [field, type] of Object.entries(streakFields))
      validateType(value.ShieldStreaks[field], type, `${scope}.ShieldStreaks.${field}`);
  }
}

function validateTelemetry(value, scope, expectedSeed) {
  const fields = { Seed: "integer", Slot: "string", Run: "run" };
  validateClosedObject(value, fields, scope);
  validateType(value.Seed, "integer", `${scope}.Seed`);
  validateType(value.Slot, "string", `${scope}.Slot`);
  if (value.Seed !== expectedSeed)
    fail(`${scope}.Seed`, `must equal cohort seed ${expectedSeed}, got ${value.Seed}`);
  validateRun(value.Run, `${scope}.Run`);
}

function validateNudge(value, scope) {
  const fields = {
    CommandId: "string",
    ActionType: "string",
    Outcome: "string",
    At: "date",
  };
  validateClosedObject(value, fields, scope);
  for (const [field, type] of Object.entries(fields)) validateType(value[field], type, `${scope}.${field}`);
}

function sumDangerFields(total, byDanger, scope) {
  const grouped = new Set();
  for (const danger of byDanger) {
    if (grouped.has(danger.Danger)) fail(`${scope}.ByDanger`, `contains duplicate danger '${danger.Danger}'`);
    grouped.add(danger.Danger);
  }
  for (const field of dangerIntegerFields) {
    const actual = byDanger.reduce((sum, danger) => sum + danger[field], 0);
    if (actual !== total[field])
      fail(`${scope}.Total.${field}`, `is ${total[field]}, but ByDanger totals ${actual}`);
  }
  if (total.Extractions + total.KnockOuts !== total.Raids)
    fail(`${scope}.Total`, "extractions plus knockouts does not equal raids");
}

function validateInternalConsistency(cohort, scope) {
  if (cohort.Stats.length !== supportedSlots.length)
    fail(`${scope}.Stats`, `must contain ${supportedSlots.length} Raider statistics entries`);
  if (cohort.Telemetry.length !== supportedSlots.length)
    fail(`${scope}.Telemetry`, `must contain ${supportedSlots.length} Raider telemetry entries`);

  for (const stats of cohort.Stats) sumDangerFields(stats.Total, stats.ByDanger, `${scope}.Stats`);

  const slots = new Set();
  for (const telemetry of cohort.Telemetry) {
    if (slots.has(telemetry.Slot)) fail(`${scope}.Telemetry`, `contains duplicate slot '${telemetry.Slot}'`);
    slots.add(telemetry.Slot);
  }
  for (const slot of supportedSlots) {
    if (!slots.has(slot)) fail(`${scope}.Telemetry`, `is missing slot '${slot}'`);
  }
  for (const slot of slots) {
    if (!supportedSlots.includes(slot)) fail(`${scope}.Telemetry`, `contains unsupported slot '${slot}'`);
  }

  const telemetryBySlot = new Map(cohort.Telemetry.map(value => [value.Slot, value]));
  for (let index = 0; index < supportedSlots.length; index += 1) {
    const slot = supportedSlots[index];
    const records = telemetryBySlot.get(slot).Run.Records;
    const samples = records.map(record => record.Sample);
    const counters = samples.map(sample => {
      const shielded = sample.DeployShieldTier !== null && sample.DeployShieldTier !== "None";
      return {
        ...sample,
        Raids: 1,
        Extractions: Number(!sample.KnockedOut),
        KnockOuts: Number(sample.KnockedOut),
        RobotFights: Number(sample.RobotFought),
        RobotsDefeated: Number(sample.RobotResolution === "Defeated"),
        RobotsEscaped: Number(sample.RobotResolution === "Escaped"),
        RobotFightsUnresolved: Number(sample.RobotResolution === "Unresolved"),
        SharedRobotFights: Number(sample.SharedRobotFight),
        WeaponsLost: Number(sample.WeaponLost),
        UnshieldedRaids: Number(sample.DeployShieldTier === "None"),
        LightShieldRaids: Number(sample.DeployShieldTier === "Light"),
        MediumShieldRaids: Number(sample.DeployShieldTier === "Medium"),
        HeavyShieldRaids: Number(sample.DeployShieldTier === "Heavy"),
        // ShieldRules.WeakDurabilityCenti for the supported rules version.
        WeakShieldRaids: Number(shielded && sample.DeployShieldDurabilityCenti > 0
          && sample.DeployShieldDurabilityCenti <= 2_500),
        BrokenShieldRaids: Number(shielded && sample.DeployShieldDurabilityCenti <= 0),
        ShieldsLost: Number(sample.ShieldLost),
      };
    });
    const stats = cohort.Stats[index];
    const reconcile = (actual, rows, location) => {
      for (const field of dangerIntegerFields) {
        const expected = rows.reduce((sum, row) => sum + row[field], 0);
        if (actual[field] !== expected)
          fail(`${location}.${field}`,
            `does not agree with ${slot} telemetry: ${actual[field]} versus ${expected}`);
      }
    };
    reconcile(stats.Total, counters, `${scope}.Stats[${index}].Total`);
    const dangers = new Set(stats.ByDanger.map(value => value.Danger));
    for (const sample of samples) {
      if (!dangers.has(sample.Danger))
        fail(`${scope}.Stats[${index}].ByDanger`,
          `is missing telemetry danger '${sample.Danger}'`);
    }
    for (let dangerIndex = 0; dangerIndex < stats.ByDanger.length; dangerIndex += 1) {
      const danger = stats.ByDanger[dangerIndex];
      reconcile(danger, counters.filter(row => row.Danger === danger.Danger),
        `${scope}.Stats[${index}].ByDanger[${dangerIndex}]`);
    }
  }

  const commandIds = new Set();
  for (const outcome of cohort.NudgeOutcomes) {
    if (commandIds.has(outcome.CommandId))
      fail(`${scope}.NudgeOutcomes`, `contains duplicate CommandId '${outcome.CommandId}'`);
    commandIds.add(outcome.CommandId);
  }
}

function validatePolicy(policy, scope, expectedSeeds) {
  const fields = { Policy: "string", Cohorts: "array" };
  validateClosedObject(policy, fields, scope);
  validateType(policy.Policy, "string", `${scope}.Policy`);
  validateArray(policy.Cohorts, (cohort, index) => {
    const cohortScope = `${scope}.Cohorts[${index}]`;
    const cohortFields = {
      Seed: "integer",
      Stats: "array",
      Telemetry: "array",
      NudgeOutcomes: "array",
    };
    validateClosedObject(cohort, cohortFields, cohortScope);
    validateType(cohort.Seed, "integer", `${cohortScope}.Seed`);
    validateArray(cohort.Stats, (stats, statsIndex) =>
      validateStats(stats, `${cohortScope}.Stats[${statsIndex}]`), `${cohortScope}.Stats`);
    validateArray(cohort.Telemetry, (telemetry, telemetryIndex) =>
      validateTelemetry(telemetry, `${cohortScope}.Telemetry[${telemetryIndex}]`, cohort.Seed),
      `${cohortScope}.Telemetry`);
    validateArray(cohort.NudgeOutcomes, (nudge, nudgeIndex) =>
      validateNudge(nudge, `${cohortScope}.NudgeOutcomes[${nudgeIndex}]`),
    `${cohortScope}.NudgeOutcomes`);
    validateInternalConsistency(cohort, cohortScope);
  }, `${scope}.Cohorts`);

  const seeds = policy.Cohorts.map(cohort => cohort.Seed);
  if (new Set(seeds).size !== seeds.length) fail(`${scope}.Cohorts`, "contains duplicate seeds");
  if (!sameSet(seeds, expectedSeeds))
    fail(`${scope}.Cohorts`, `does not match declared seeds ${expectedSeeds.join(",")}`);
}

function sameSet(values, expected) {
  const left = [...new Set(values)].sort((a, b) => String(a).localeCompare(String(b)));
  const right = [...new Set(expected)].sort((a, b) => String(a).localeCompare(String(b)));
  return stableSerialize(left) === stableSerialize(right);
}

function stableSerialize(value) {
  if (Array.isArray(value)) return `[${value.map(stableSerialize).join(",")}]`;
  if (isObject(value)) {
    return `{${Object.keys(value).sort().map(key =>
      `${JSON.stringify(key)}:${stableSerialize(value[key])}`).join(",")}}`;
  }
  return JSON.stringify(value);
}

function canonicalizeStats(stats) {
  return stats
    .map(value => ({
      ...value,
      ByDanger: [...value.ByDanger].sort((a, b) => a.Danger.localeCompare(b.Danger)),
    }));
}

function canonicalizeCohort(cohort) {
  return {
    Seed: cohort.Seed,
    Stats: canonicalizeStats(cohort.Stats),
    Telemetry: [...cohort.Telemetry].sort((a, b) => a.Slot.localeCompare(b.Slot)),
    NudgeOutcomes: [...cohort.NudgeOutcomes].sort((a, b) =>
      a.CommandId.localeCompare(b.CommandId)),
  };
}

export function validateExport(value, declaration, source = "export") {
  validateArray(value, (_, index) => {
    validatePolicy(value[index], `${source}[${index}]`, declaration.seeds);
  }, source);
  const policies = value.map(entry => entry.Policy);
  if (new Set(policies).size !== policies.length) fail(source, "contains duplicate Policy entries");
  if (!sameSet(policies, declaration.policies))
    fail(source, `does not match declared policies ${declaration.policies.join(",")}`);

  return {
    cohorts: [...value]
      .sort((a, b) => a.Policy.localeCompare(b.Policy))
      .map(policy => ({
        policy: policy.Policy,
        cohorts: [...policy.Cohorts]
          .sort((a, b) => a.Seed - b.Seed)
          .map(cohort => canonicalizeCohort(cohort)),
      })),
  };
}

function formatValue(value) {
  if (typeof value === "string") return JSON.stringify(value);
  if (value === undefined) return "<missing>";
  if (value !== null && typeof value === "object") return JSON.stringify(value);
  return String(value);
}

function collectDifferences(left, right, path = "") {
  if (stableSerialize(left) === stableSerialize(right)) return [];
  if (left === undefined || right === undefined) {
    const present = left === undefined ? right : left;
    if (Array.isArray(present)) {
      return present.flatMap((value, index) =>
        collectDifferences(
          left === undefined ? undefined : value,
          right === undefined ? undefined : value,
          `${path}[${index}]`,
        ));
    }
    if (isObject(present)) {
      return Object.keys(present).sort().flatMap(key =>
        collectDifferences(
          left === undefined ? undefined : present[key],
          right === undefined ? undefined : present[key],
          path ? `${path}.${key}` : key,
        ));
    }
  }
  if (Array.isArray(left) && Array.isArray(right)) {
    const differences = [];
    const count = Math.max(left.length, right.length);
    for (let index = 0; index < count; index += 1) {
      differences.push(...collectDifferences(
        left[index],
        right[index],
        `${path}[${index}]`,
      ));
    }
    return differences;
  }
  if (isObject(left) && isObject(right)) {
    const keys = [...new Set([...Object.keys(left), ...Object.keys(right)])].sort();
    return keys.flatMap(key =>
      collectDifferences(left[key], right[key], path ? `${path}.${key}` : key));
  }
  return [{
    path: path || "<root>",
    left,
    right,
  }];
}

function findIdentityProblems(left, right, prefix) {
  const problems = [];
  if (left.Run.Records.length === right.Run.Records.length) {
    for (let index = 0; index < left.Run.Records.length; index += 1) {
      if (left.Run.Records[index].RaidId !== right.Run.Records[index].RaidId) {
        problems.push(`${prefix}.Records[${index}].RaidId differs`);
      }
    }
  }

  const leftEvents = left.Run.HighAdmissionEvents ?? [];
  const rightEvents = right.Run.HighAdmissionEvents ?? [];
  if (leftEvents.length === rightEvents.length) {
    for (let index = 0; index < leftEvents.length; index += 1) {
      if (leftEvents[index].RaidId !== rightEvents[index].RaidId)
        problems.push(`${prefix}.HighAdmissionEvents[${index}].RaidId differs`);
    }
  }
  return problems;
}

function cohortMap(canonical) {
  const result = new Map();
  for (const policy of canonical.cohorts) {
    for (const cohort of policy.cohorts)
      result.set(`${policy.policy}\0${cohort.Seed}`, { policy: policy.policy, cohort });
  }
  return result;
}

function slotMetrics(telemetry) {
  return {
    Extractions: telemetry.Run.Records.filter(record => !record.Sample.KnockedOut).length,
    Knockouts: telemetry.Run.Records.filter(record => record.Sample.KnockedOut).length,
    ValueSecured: telemetry.Run.Records.reduce(
      (sum, record) => sum + record.Sample.ValueSecured,
      0,
    ),
    FinalCoins: telemetry.Run.FinalCoins,
  };
}

export function compareExports(leftInput, rightInput, declaration) {
  const left = validateExport(leftInput, declaration, "left");
  const right = validateExport(rightInput, declaration, "right");
  const leftCohorts = cohortMap(left);
  const rightCohorts = cohortMap(right);
  const measured = [];
  const labels = [];
  const incomplete = [];

  for (const [key, { policy, cohort: leftCohort }] of leftCohorts) {
    const rightCohort = rightCohorts.get(key)?.cohort;
    if (!rightCohort) {
      incomplete.push(`${policy} seed ${leftCohort.Seed}: missing from right export`);
      continue;
    }
    const prefix = `${policy} / seed ${leftCohort.Seed}`;
    for (let index = 0; index < supportedSlots.length; index += 1) {
      const slot = supportedSlots[index];
      const statDifferences = collectDifferences(leftCohort.Stats[index], rightCohort.Stats[index], "Stats");
      for (const difference of statDifferences)
        measured.push({ ...difference, scope: `${prefix} / ${slot}`, category: "stats" });
    }

    const leftSlots = new Map(leftCohort.Telemetry.map(value => [value.Slot, value]));
    const rightSlots = new Map(rightCohort.Telemetry.map(value => [value.Slot, value]));
    for (const slot of supportedSlots) {
      const leftTelemetry = leftSlots.get(slot);
      const rightTelemetry = rightSlots.get(slot);
      if (!leftTelemetry || !rightTelemetry) {
        incomplete.push(`${prefix} / ${slot}: Raider telemetry is missing`);
        continue;
      }
      incomplete.push(...findIdentityProblems(leftTelemetry, rightTelemetry, `${prefix} / ${slot}`));
      const differences = collectDifferences(
        leftTelemetry.Run,
        rightTelemetry.Run,
        "Run",
      );
      for (const difference of differences) {
        const classified = {
          ...difference,
          scope: `${prefix} / ${slot}`,
          category: "telemetry",
        };
        if (/\.Records\[\d+\]\.Sample\.KnockOutCause$/u.test(difference.path))
          labels.push(classified);
        else if (/\.RaidId$/u.test(difference.path)
            && difference.left !== undefined
            && difference.right !== undefined)
          incomplete.push(`${classified.scope}.${difference.path} differs`);
        else
          measured.push(classified);
      }
    }

    const leftIds = leftCohort.NudgeOutcomes.map(outcome => outcome.CommandId);
    const rightIds = rightCohort.NudgeOutcomes.map(outcome => outcome.CommandId);
    if (leftIds.length === rightIds.length && !sameSet(leftIds, rightIds)) {
      incomplete.push(`${prefix}.NudgeOutcomes.CommandId differs`);
    } else {
      const leftById = new Map(leftCohort.NudgeOutcomes.map(outcome => [outcome.CommandId, outcome]));
      const rightById = new Map(rightCohort.NudgeOutcomes.map(outcome => [outcome.CommandId, outcome]));
      const outcomeDifferences = [...new Set([...leftIds, ...rightIds])]
        .sort((a, b) => a.localeCompare(b))
        .flatMap((id, index) => collectDifferences(
          leftById.get(id),
          rightById.get(id),
          `NudgeOutcomes[${index}]`,
        ));
      for (const difference of outcomeDifferences) {
        if (/\.CommandId$/u.test(difference.path)
            && difference.left !== undefined
            && difference.right !== undefined)
          incomplete.push(`${prefix}.${difference.path} differs`);
        else
          measured.push({ ...difference, scope: prefix, category: "nudges" });
      }
    }
  }

  if (incomplete.length > 0) {
    return { result: "comparison-incomplete", measured, labels, incomplete, left, right };
  }
  return {
    result: measured.length === 0 ? "no-measured-differences" : "differences-found",
    measured,
    labels,
    incomplete: [],
    left,
    right,
  };
}

function differenceText(difference) {
  const left = formatValue(difference.left);
  const right = formatValue(difference.right);
  const delta = typeof difference.left === "number"
    && typeof difference.right === "number"
    ? ` (${difference.right - difference.left >= 0 ? "+" : ""}${difference.right - difference.left})`
    : "";
  return `${difference.path}: ${left} -> ${right}${delta}`;
}

function totalsFor(canonical) {
  const totals = { Extractions: 0, Knockouts: 0, ValueSecured: 0, FinalCoins: 0 };
  for (const policy of canonical.cohorts) {
    for (const cohort of policy.cohorts) {
      for (const telemetry of cohort.Telemetry) {
        const metrics = slotMetrics(telemetry);
        for (const field of Object.keys(totals)) totals[field] += metrics[field];
      }
    }
  }
  return totals;
}

function metricDeltaLines(left, right) {
  const leftCohorts = cohortMap(left);
  const rightCohorts = cohortMap(right);
  const lines = [];
  let printed = false;
  for (const [key, { policy, cohort: leftCohort }] of leftCohorts) {
    const rightCohort = rightCohorts.get(key).cohort;
    const leftSlots = new Map(leftCohort.Telemetry.map(value => [value.Slot, value]));
    const rightSlots = new Map(rightCohort.Telemetry.map(value => [value.Slot, value]));
    for (const slot of supportedSlots) {
      const before = slotMetrics(leftSlots.get(slot));
      const after = slotMetrics(rightSlots.get(slot));
      const changes = Object.keys(before).filter(field => before[field] !== after[field]);
      if (changes.length === 0) continue;
      if (!printed) lines.push("", "Measured cohort deltas:");
      printed = true;
      lines.push(`[${policy} / seed ${leftCohort.Seed} / ${slot}]`);
      for (const field of changes) {
        const delta = after[field] - before[field];
        lines.push(`  ${field}: ${before[field]} -> ${after[field]} (${delta >= 0 ? "+" : ""}${delta})`);
      }
    }
  }
  const beforeTotals = totalsFor(left);
  const afterTotals = totalsFor(right);
  lines.push("", "Totals (advisory only; cohort rows remain authoritative):");
  for (const field of Object.keys(beforeTotals)) {
    const delta = afterTotals[field] - beforeTotals[field];
    lines.push(`  ${field}: ${beforeTotals[field]} -> ${afterTotals[field]} (${delta >= 0 ? "+" : ""}${delta})`);
  }
  return lines;
}

export function renderComparison(comparison, options) {
  const policyCount = comparison.left?.cohorts.length ?? 0;
  const cohortCount = comparison.left?.cohorts.reduce(
    (sum, policy) => sum + policy.cohorts.length,
    0,
  ) ?? 0;
  const raiderCount = comparison.left?.cohorts.reduce(
    (sum, policy) => sum + policy.cohorts.reduce(
      (cohortSum, cohort) => cohortSum + cohort.Telemetry.length,
      0,
    ),
    0,
  ) ?? 0;
  const lines = [
    `result: ${comparison.result}`,
    `left: ${options.leftLabel}`,
    `right: ${options.rightLabel}`,
    "declared run settings (not encoded by detail JSON): "
      + `seeds=${options.declaration.seedText}; hours=${options.declaration.hours}; `
      + `arm=${options.declaration.arm}; rules=${options.declaration.rulesVersion}; `
      + `policies=${options.declaration.policies.join(",")}`,
    `policies: ${policyCount}  cohorts: ${cohortCount}  raiders: ${raiderCount}`,
    `measured differences: ${comparison.measured.length}`,
    `label-only differences: ${comparison.labels.length}`,
    `incomplete reasons: ${comparison.incomplete.length}`,
  ];
  if (comparison.left && comparison.right)
    lines.push(...metricDeltaLines(comparison.left, comparison.right));
  if (comparison.measured.length > 0) {
    lines.push("", "Measured differences:");
    for (const difference of [...comparison.measured].sort((a, b) =>
      `${a.scope}\0${a.path}`.localeCompare(`${b.scope}\0${b.path}`)))
      lines.push(`[${difference.scope}] ${differenceText(difference)}`);
  }
  if (comparison.labels.length > 0) {
    lines.push("", "Label-only differences:");
    for (const difference of [...comparison.labels].sort((a, b) =>
      `${a.scope}\0${a.path}`.localeCompare(`${b.scope}\0${b.path}`)))
      lines.push(`[${difference.scope}] ${differenceText(difference)} (label-only)`);
  }
  if (comparison.incomplete.length > 0) {
    lines.push("", "Incomplete reasons:");
    for (const reason of [...comparison.incomplete].sort()) lines.push(`- ${reason}`);
  }
  return lines.join("\n");
}

function parseSeedRange(value) {
  const match = /^([1-9]\d*)-([1-9]\d*)$/u.exec(value);
  if (!match) throw new ComparisonIncompleteError(`--seeds '${value}' must use START-END`);
  const start = Number(match[1]);
  const end = Number(match[2]);
  if (!Number.isSafeInteger(start) || !Number.isSafeInteger(end))
    throw new ComparisonIncompleteError("--seeds endpoints must be safe integers");
  if (start > end) throw new ComparisonIncompleteError("--seeds START cannot exceed END");
  if (end - start + 1 > maximumDeclaredSeeds)
    throw new ComparisonIncompleteError(
      `--seeds may declare at most ${maximumDeclaredSeeds} seeds`,
    );
  return Array.from({ length: end - start + 1 }, (_, index) => start + index);
}

function parsePositiveInteger(value, option) {
  if (!/^[1-9]\d*$/u.test(value) || !Number.isSafeInteger(Number(value)))
    throw new ComparisonIncompleteError(`${option} must be a positive safe integer`);
  return Number(value);
}

export function parseArguments(arguments_) {
  const positional = [];
  const options = {};
  for (let index = 0; index < arguments_.length; index += 1) {
    const argument = arguments_[index];
    if (argument.startsWith("--")) {
      const equals = argument.indexOf("=");
      const name = argument.slice(2, equals === -1 ? undefined : equals);
      const inlineValue = equals === -1 ? undefined : argument.slice(equals + 1);
      const value = inlineValue ?? arguments_[++index];
      if (value === undefined || value.startsWith("--"))
        throw new ComparisonIncompleteError(`--${name} requires a value`);
      if (Object.hasOwn(options, name))
        throw new ComparisonIncompleteError(`--${name} was supplied more than once`);
      options[name] = value;
    } else {
      positional.push(argument);
    }
  }
  if (positional.length !== 2)
    throw new ComparisonIncompleteError("expected LEFT.json and RIGHT.json");

  const supportedOptions = new Set([
    "seeds",
    "hours",
    "arm",
    "rules-version",
    "policies",
    "left-label",
    "right-label",
  ]);
  for (const option of Object.keys(options)) {
    if (!supportedOptions.has(option))
      throw new ComparisonIncompleteError(`--${option} is not a supported option`);
  }
  for (const required of ["seeds", "hours", "arm", "rules-version", "policies"]) {
    if (!Object.hasOwn(options, required))
      throw new ComparisonIncompleteError(`--${required} is required`);
  }

  if (options.arm !== supportedArm)
    throw new ComparisonIncompleteError(`--arm must be ${supportedArm}`);
  if (options["rules-version"] !== supportedRulesVersion)
    throw new ComparisonIncompleteError(`--rules-version must be ${supportedRulesVersion}`);
  const policies = options.policies.split(",").map(value => value.trim());
  if (policies.some(value => !supportedPolicies.includes(value))
      || new Set(policies).size !== policies.length)
    throw new ComparisonIncompleteError(
      `--policies must be a comma-separated set from ${supportedPolicies.join(",")}`,
    );
  const seeds = parseSeedRange(options.seeds);
  return {
    leftPath: path.resolve(positional[0]),
    rightPath: path.resolve(positional[1]),
    leftLabel: options["left-label"] ?? positional[0],
    rightLabel: options["right-label"] ?? positional[1],
    declaration: {
      seeds,
      seedText: options.seeds,
      hours: parsePositiveInteger(options.hours, "--hours"),
      arm: options.arm,
      rulesVersion: options["rules-version"],
      policies: policies.sort((a, b) =>
        supportedPolicies.indexOf(a) - supportedPolicies.indexOf(b)),
    },
  };
}

function readJsonFile(filePath, side) {
  let text;
  try {
    text = fs.readFileSync(filePath, "utf8");
  } catch (error) {
    throw new ComparisonIncompleteError(`${side} file '${filePath}' could not be read: ${error.message}`);
  }
  try {
    return JSON.parse(text);
  } catch (error) {
    throw new ComparisonIncompleteError(`${side} file '${filePath}' is invalid JSON: ${error.message}`);
  }
}

export function runComparison(arguments_, io = { log: console.log, error: console.error }) {
  let options;
  try {
    options = parseArguments(arguments_);
    const comparison = compareExports(
      readJsonFile(options.leftPath, "left"),
      readJsonFile(options.rightPath, "right"),
      options.declaration,
    );
    io.log(renderComparison(comparison, options));
    return comparison.result === "no-measured-differences"
      ? 0
      : comparison.result === "differences-found"
        ? 1
        : 2;
  } catch (error) {
    if (!(error instanceof ComparisonIncompleteError)) throw error;
    options ??= {
      leftLabel: "<not parsed>",
      rightLabel: "<not parsed>",
      declaration: {
        seedText: "<not parsed>",
        hours: "<not parsed>",
        arm: "<not parsed>",
        rulesVersion: "<not parsed>",
        policies: [],
      },
    };
    io.error(renderComparison({
      result: "comparison-incomplete",
      measured: [],
      labels: [],
      incomplete: [error.message],
    }, options));
    return 2;
  }
}

const scriptPath = fileURLToPath(import.meta.url);
if (process.argv[1] && import.meta.url === pathToFileURL(path.resolve(process.argv[1])).href) {
  const arguments_ = process.argv.slice(2);
  if (arguments_.length === 1 && (arguments_[0] === "--help" || arguments_[0] === "-h")) {
    console.log(
      "Usage: node tools/compare-s61-details.mjs LEFT.json RIGHT.json "
      + "--seeds 1-8 --hours 24 --arm Arm3Baseline "
      + `--rules-version ${supportedRulesVersion} `
      + "--policies None,AlwaysSpend,AlwaysSave,Alternate "
      + "[--left-label LABEL] [--right-label LABEL]",
    );
    process.exitCode = 0;
  } else {
    process.exitCode = runComparison(arguments_);
  }
}
