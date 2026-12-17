import test from "node:test";
import assert from "node:assert/strict";
import fs from "node:fs";
import os from "node:os";
import path from "node:path";

import {
  ActivityContentLintError,
  activityContentDirectory,
  validateActivityContentFile,
  validateActivityDocument,
  validateActivitySchema,
} from "./validate-activity-content.mjs";

const sampleFile = path.join(activityContentDirectory, "hub", "hub-arc-paperwork.json");
const sample = JSON.parse(fs.readFileSync(sampleFile, "utf8"));
const clone = value => structuredClone(value);
const sampleActivity = document => document.activities[0];
const firstStage = document => sampleActivity(document).stages[0];
const firstLine = document => firstStage(document).lines[0];
const makeRaid = document => {
  sampleActivity(document).context = {
    kind: "RAID",
    mapId: "desperanza-surface-route-v1",
    zoneIds: ["damp_battlegrounds"],
    locationIds: ["market"],
  };
};

function assertInvalid(label, mutate, expected, options = {}) {
  test(`${label} failing fixture is rejected`, () => {
    const document = clone(sample);
    mutate(document);
    assert.throws(
      () => validateActivityDocument(document, {
        source: `${label}.json`,
        ...options,
      }),
      error => error instanceof ActivityContentLintError
        && expected.test(error.message),
    );
  });
}

function validEffect(overrides = {}) {
  return {
    id: "test-effect",
    kind: "heal",
    atTick: 1,
    oncePerRun: true,
    chancePermille: 1000,
    magnitudeBand: { min: 1, max: 5 },
    serverPolicy: "existing-medical-consumption",
    guards: ["active-owner", "current-context"],
    ...overrides,
  };
}

function uniquifyActivity(activity, suffix) {
  const updateLine = line => {
    line.id = `${line.id}-${suffix}`;
    line.family = `${line.family}-${suffix}`;
    line.text = `I note ${line.text}`;
  };
  activity.id = `${activity.id}-${suffix}`;
  activity.displayName = `${activity.displayName.slice(0, 32)} ${suffix}`;
  for (const stage of activity.stages) {
    stage.id = `${stage.id}-${suffix}`;
    for (const line of stage.lines) updateLine(line);
  }
  for (const line of activity.outcomes.completed.lines) updateLine(line);
  for (const interruption of activity.outcomes.interrupted) {
    for (const line of interruption.outcome.lines) updateLine(line);
  }
  return activity;
}

test("production sample catalog passes content lint", () => {
  assert.equal(validateActivityContentFile(sampleFile).activities.length, 1);
});

test("schema is pinned and closes every required definition", () => {
  const schema = JSON.parse(fs.readFileSync(
    path.join(activityContentDirectory, "activity-definition.schema.json"),
    "utf8",
  ));
  assert.equal(validateActivitySchema(schema), undefined);
  schema.properties.schemaVersion.const = 2;
  assert.throws(() => validateActivitySchema(schema), /schemaVersion 1/u);
});

test("schema contract rejects weakened line fields", () => {
  const schema = JSON.parse(fs.readFileSync(
    path.join(activityContentDirectory, "activity-definition.schema.json"),
    "utf8",
  ));
  delete schema.$defs.line.additionalProperties;
  assert.throws(() => validateActivitySchema(schema), /closed object/u);

  const maximumRemoved = JSON.parse(fs.readFileSync(
    path.join(activityContentDirectory, "activity-definition.schema.json"),
    "utf8",
  ));
  delete maximumRemoved.$defs.line.properties.weight.maximum;
  assert.throws(() => validateActivitySchema(maximumRemoved), /bounds changed/u);
});

test("duplicate-property failing fixture is rejected", () => {
  const directory = fs.mkdtempSync(path.join(os.tmpdir(), "afk-activity-lint-"));
  try {
    const file = path.join(directory, "duplicate.json");
    fs.writeFileSync(file, JSON.stringify(sample).replace(
      '"schemaVersion":1',
      '"schemaVersion":1,"schemaVersion":1',
    ));
    assert.throws(
      () => validateActivityContentFile(file),
      /duplicate property 'schemaVersion'/u,
    );
  } finally {
    fs.rmSync(directory, { recursive: true, force: true });
  }
});

assertInvalid(
  "unknown root field",
  document => { document.inventory = true; },
  /unknown field/u,
);
assertInvalid(
  "forbidden direct-effect field",
  document => { firstLine(document).creditGrant = 5; },
  /forbidden direct-effect field/u,
);
assertInvalid(
  "missing required field",
  document => { delete firstLine(document).family; },
  /missing required field 'family'/u,
);
assertInvalid(
  "unsupported schema version",
  document => { document.schemaVersion = 2; },
  /schemaVersion.*must equal 1/u,
);
assertInvalid(
  "invalid content version",
  document => { document.contentVersion = "Activity_V1"; },
  /contentVersion.*lowercase/u,
);
assertInvalid(
  "duplicate activity ID",
  document => {
    document.activities.push(uniquifyActivity(clone(sampleActivity(document)), "copy"));
    document.activities[1].id = document.activities[0].id;
  },
  /duplicates ID/u,
);
assertInvalid(
  "duplicate line ID",
  document => {
    firstStage(document).lines[1].id = firstStage(document).lines[0].id;
  },
  /duplicates ID/u,
);
assertInvalid(
  "duplicate normalized line text",
  document => {
    firstStage(document).lines[1].text = "  I TAKE A NUMBER. It is lower than the one called before mine. ";
  },
  /duplicates normalized line text/u,
);
assertInvalid(
  "third-person voice",
  document => { firstLine(document).text = "The queue takes the number and files it." ; },
  /first-person/u,
);
assertInvalid(
  "three-sentence line",
  document => { firstLine(document).text = "I take a number. It is lower. I wait." ; },
  /one or two sentences/u,
);
assertInvalid(
  "long word-count line",
  document => { firstLine(document).text = `I ${"wait ".repeat(26)}here.`; },
  /25 words/u,
);
assertInvalid(
  "long character-count line",
  document => { firstLine(document).text = `I ${"x".repeat(175)} end.`; },
  /8-180/u,
);
assertInvalid(
  "raw ARC",
  document => { firstLine(document).text = "I file an ARC release form."; },
  /raw ARC/u,
);
assertInvalid(
  "forbidden system wording",
  document => { firstLine(document).text = "I await the event status."; },
  /forbidden system wording/u,
);
assertInvalid(
  "multiline and control text",
  document => { firstLine(document).text = "I wait here.\nI keep the number."; },
  /single-line and control-character/u,
);
assertInvalid(
  "long display name",
  document => { sampleActivity(document).displayName = "A".repeat(37); },
  /displayName/u,
);
assertInvalid(
  "long caption",
  document => { firstStage(document).caption = "W".repeat(53); },
  /caption/u,
);
assertInvalid(
  "390px caption estimate",
  document => { firstStage(document).caption = "W".repeat(37); },
  /390px/u,
);
assertInvalid(
  "unknown slot",
  document => { firstLine(document).text = "I inspect {unknownThing}."; },
  /unknown slot/u,
);
assertInvalid(
  "malformed slot",
  document => { firstLine(document).text = "I inspect {zoneName."; },
  /malformed slots/u,
);
assertInvalid(
  "RAID slot in Hub",
  document => { firstLine(document).text = "I inspect {zoneName}."; },
  /RAID slots outside RAID/u,
);
assertInvalid(
  "unknown Hub place",
  document => { sampleActivity(document).context.hubPlaceId = "unknown-window"; },
  /invalid HUB reference/u,
);
assertInvalid(
  "unknown RAID map",
  document => {
    Object.assign(sampleActivity(document).context, {
      kind: "RAID",
      mapId: "unknown-map",
      zoneIds: ["damp_battlegrounds"],
      locationIds: ["market"],
    });
    delete sampleActivity(document).context.hubPlaceId;
  },
  /invalid RAID/u,
);
assertInvalid(
  "gapped stage spans",
  document => { firstStage(document).progressToPermille = 332; },
  /progress spans/u,
);
assertInvalid(
  "incomplete final stage span",
  document => {
    sampleActivity(document).stages.at(-1).progressToPermille = 999;
  },
  /end at progress 1000/u,
);
assertInvalid(
  "reversed condition range",
  document => {
    sampleActivity(document).eligibility.minConditionPermille = 800;
    sampleActivity(document).eligibility.maxConditionPermille = 200;
  },
  /minConditionPermille/u,
);
assertInvalid(
  "reversed tick duration",
  document => {
    sampleActivity(document).duration.minTicks = 4;
    sampleActivity(document).duration.maxTicks = 3;
  },
  /minTicks cannot exceed maxTicks/u,
);
assertInvalid(
  "tube duration not 60 seconds",
  document => {
    const activity = sampleActivity(document);
    activity.context = { kind: "EXTRACTING", subphase: "tube" };
    activity.duration = {
      mode: "ticks",
      tickSeconds: 60,
      minTicks: 2,
      maxTicks: 2,
    };
  },
  /tube duration must be exactly 60 seconds/u,
);
assertInvalid(
  "missing fallback",
  document => { sampleActivity(document).isFallback = false; },
  /exactly one fallback/u,
);
assertInvalid(
  "multiple fallbacks",
  document => {
    document.activities.push(uniquifyActivity(
      clone(sampleActivity(document)),
      "second",
    ));
  },
  /exactly one fallback/u,
);
assertInvalid(
  "Medbay eight-line stage quota",
  document => { sampleActivity(document).id = "hub-medbay-patch-up"; },
  /at least 8 entries/u,
);
assertInvalid(
  "trader eight-line stage quota",
  document => { sampleActivity(document).id = "hub-trader-haggling"; },
  /at least 8 entries/u,
);
assertInvalid(
  "gate queue eight-line stage quota",
  document => { sampleActivity(document).id = "hub-gate-queue"; },
  /at least 8 entries/u,
);
assertInvalid(
  "effect-bearing while feature off",
  document => {
    makeRaid(document);
    firstStage(document).effects.push(validEffect());
  },
  /GAMEPLAY gate is off/u,
);
assertInvalid(
  "effect oncePerRun required",
  document => {
    const effect = validEffect();
    delete effect.oncePerRun;
    firstStage(document).effects.push(effect);
  },
  /missing required field 'oncePerRun'/u,
  { gameplayEffectsEnabled: true },
);
assertInvalid(
  "Home heal context",
  document => {
    firstStage(document).effects.push(validEffect());
  },
  /incompatible with HUB/u,
  { gameplayEffectsEnabled: true },
);
assertInvalid(
  "effect policy mismatch",
  document => {
    firstStage(document).effects.push(validEffect({
      serverPolicy: "existing-world-opportunity",
    }));
  },
  /kind\/serverPolicy/u,
  { gameplayEffectsEnabled: true },
);
assertInvalid(
  "inverted effect magnitude",
  document => {
    makeRaid(document);
    firstStage(document).effects.push(validEffect({
      magnitudeBand: { min: 5, max: 1 },
    }));
  },
  /min cannot exceed max/u,
  { gameplayEffectsEnabled: true },
);
assertInvalid(
  "effect tick beyond duration",
  document => {
    makeRaid(document);
    firstStage(document).effects.push(validEffect({ atTick: 4 }));
  },
  /exceeds the activity duration/u,
  { gameplayEffectsEnabled: true },
);
assertInvalid(
  "effect tick ceiling",
  document => {
    makeRaid(document);
    firstStage(document).effects.push(validEffect({
      magnitudeBand: { min: 1, max: 6 },
    }));
  },
  /per-tick ceiling/u,
  { gameplayEffectsEnabled: true },
);
assertInvalid(
  "effect activity ceiling",
  document => {
    makeRaid(document);
    const stages = sampleActivity(document).stages;
    for (let index = 0; index < 3; index += 1) {
      stages[index].effects.push(validEffect({
        id: `test-heal-${index}`,
        magnitudeBand: { min: 4, max: 4 },
      }));
    }
  },
  /per-activity ceiling/u,
  { gameplayEffectsEnabled: true },
);
assertInvalid(
  "effect context compatibility",
  document => {
    const activity = sampleActivity(document);
    activity.context = { kind: "KNOCKED_OUT", subphase: "medical-wing" };
    firstStage(document).effects.push(validEffect({
      kind: "loot",
      serverPolicy: "existing-world-opportunity",
      magnitudeBand: { min: 1, max: 1 },
    }));
  },
  /incompatible with KNOCKED_OUT/u,
  { gameplayEffectsEnabled: true },
);
assertInvalid(
  "more than one effect in two-minute Hub",
  document => {
    const activity = sampleActivity(document);
    activity.duration.minTicks = 2;
    activity.duration.maxTicks = 2;
    firstStage(document).effects.push(
      validEffect({
        id: "test-effect-one",
        kind: "creditsSpend",
        serverPolicy: "existing-autonomous-trader-sale",
        magnitudeBand: { min: 1, max: 1 },
      }),
      validEffect({
        id: "test-effect-two",
        kind: "creditsSpend",
        serverPolicy: "existing-autonomous-trader-sale",
        magnitudeBand: { min: 1, max: 1 },
      }),
    );
  },
  /two-minute-or-shorter Hub activity/u,
  { gameplayEffectsEnabled: true },
);
assertInvalid(
  "feature-off effect transition",
  document => {
    sampleActivity(document).outcomes.completed.transitionPolicy =
      "existing-economy-commit";
  },
  /GAMEPLAY gate is off/u,
);
assertInvalid(
  "unsupported transition policy",
  document => {
    sampleActivity(document).outcomes.completed.transitionPolicy =
      "invented-transition";
  },
  /unsupported/u,
  { gameplayEffectsEnabled: true },
);
