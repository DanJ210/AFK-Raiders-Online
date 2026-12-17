import fs from "node:fs";
import path from "node:path";
import { fileURLToPath, pathToFileURL } from "node:url";

const scriptPath = fileURLToPath(import.meta.url);
export const repositoryRoot = path.resolve(path.dirname(scriptPath), "..");
export const activityContentDirectory = path.join(
  repositoryRoot,
  "server",
  "AFKRaiders.Server",
  "Content",
  "Activities",
);

const idPattern = /^[a-z0-9]+(?:[._-][a-z0-9]+)*$/u;
const tagPattern = /^[a-z0-9]+(?:-[a-z0-9]+)*$/u;
const firstPersonPattern = /\b(?:I|I'm|I'd|I'll|I've|my|me|mine)\b/iu;
const rawArcPattern = /\bARC\b/u;
const forbiddenSystemWord = /\b(?:event|tick|roll|status|loot table|success|HP|health x\/y|ETA|round report|resolved|variable|numbers|committed|scoring rules|raw value)\b/iu;
const slotPattern = /\{([A-Za-z]+)\}/gu;
const traits = new Set(["Brawler", "Cautious", "Gadgeteer", "Hoarder"]);
const gearNeeds = new Set([
  "any",
  "pending-repair",
  "pending-purchase",
  "missing-shield",
  "worn-weapon",
  "carried-supplies",
]);
const hubPlaces = new Set([
  "coupon-barons",
  "field-depot-counter",
  "gate-queue",
  "gear-weirdos",
  "handler-certification-office",
  "hatch-outpost",
  "hydroponic-arguments",
  "last-call-canteen",
  "medbay",
  "oopsall-claims-window",
  "pawn-desk",
  "rumor-board",
  "stitch-it-aid-window",
  "water-ration-desk",
]);
const mapIds = new Set(["desperanza-surface-route-v1"]);
const zoneIds = new Set(["damp_battlegrounds", "arc_ruins", "stella"]);
const locationIds = new Set([
  "entry_tunnel",
  "market",
  "salvage_yard",
  "service_depot",
  "extraction_platform",
]);
const deadlines = new Set([
  "current-activity",
  "preparation-errand",
  "world-deadline",
  "extraction-vehicle",
  "robot-round-set",
  "medical-wing-recovery",
]);
const effectGuards = new Set([
  "active-owner",
  "current-context",
  "not-terminal",
  "sufficient-credits",
  "trader-stock-available",
  "item-owned",
  "existing-settlement-open",
  "handler-present",
]);
const effectPolicies = new Map([
  ["damage", "existing-hazard-damage"],
  ["heal", "existing-medical-consumption"],
  ["loot", "existing-world-opportunity"],
  ["creditsSpend", "existing-autonomous-trader-sale"],
  ["purchase", "existing-autonomous-trader-purchase"],
  ["signalHook", "existing-handler-signal-hook"],
  ["none", "none"],
]);
const featureOffTransitions = new Set(["presentation-only-complete", "none"]);
const transitionPolicies = new Set([
  "presentation-only-complete",
  "existing-economy-commit",
  "existing-extraction-settlement",
  "existing-ko-settlement",
  "medical-recovery-complete",
  "none",
]);
const eightLineActivities = new Set([
  "hub-medbay-patch-up",
  "hub-trader-haggling",
  "hub-gate-queue",
]);
const forbiddenFields = new Set([
  "itemId",
  "itemIds",
  "creditGrant",
  "absoluteCredits",
  "absoluteCondition",
  "routeId",
  "handlerCommand",
]);

export class ActivityContentLintError extends Error {
  constructor(message) {
    super(message);
    this.name = "ActivityContentLintError";
  }
}

function fail(scope, message) {
  throw new ActivityContentLintError(`${scope}: ${message}`);
}

function normalizeText(text) {
  return text.normalize("NFKC").trim().replace(/\s+/gu, " ").toLocaleLowerCase("en-US");
}

function isObject(value) {
  return value !== null && typeof value === "object" && !Array.isArray(value);
}

function assertKeys(value, required, allowed, scope) {
  if (!isObject(value)) fail(scope, "must be an object");
  for (const key of Object.keys(value)) {
    if (forbiddenFields.has(key))
      fail(`${scope}.${key}`, "is a forbidden direct-effect field");
    if (!allowed.has(key))
      fail(`${scope}.${key}`, "is an unknown field");
  }
  for (const key of required) {
    if (!Object.hasOwn(value, key))
      fail(scope, `is missing required field '${key}'`);
  }
}

function parseJsonStrict(input, source) {
  let position = 0;
  const skipWhitespace = () => {
    while (/\s/u.test(input[position] ?? "") ) position += 1;
  };
  const parseStringToken = () => {
    const start = position;
    position += 1;
    let escaped = false;
    while (position < input.length) {
      const character = input[position];
      position += 1;
      if (escaped) {
        escaped = false;
      } else if (character === "\\") {
        escaped = true;
      } else if (character === "\"") {
        const raw = input.slice(start, position);
        return JSON.parse(raw);
      }
    }
    fail(source, "contains an unterminated string");
  };
  const parseValue = () => {
    skipWhitespace();
    const character = input[position];
    if (character === "{") {
      position += 1;
      skipWhitespace();
      const keys = new Set();
      if (input[position] === "}") {
        position += 1;
        return;
      }
      while (position < input.length) {
        skipWhitespace();
        const key = parseStringToken();
        if (keys.has(key)) fail(source, `contains duplicate property '${key}'`);
        keys.add(key);
        skipWhitespace();
        if (input[position] !== ":") fail(source, `is missing ':' after '${key}'`);
        position += 1;
        parseValue();
        skipWhitespace();
        if (input[position] === "}") {
          position += 1;
          return;
        }
        if (input[position] !== ",") fail(source, "is missing ',' between object properties");
        position += 1;
      }
      fail(source, "contains an unterminated object");
    }
    if (character === "[") {
      position += 1;
      skipWhitespace();
      if (input[position] === "]") {
        position += 1;
        return;
      }
      while (position < input.length) {
        parseValue();
        skipWhitespace();
        if (input[position] === "]") {
          position += 1;
          return;
        }
        if (input[position] !== ",") fail(source, "is missing ',' between array values");
        position += 1;
      }
      fail(source, "contains an unterminated array");
    }
    if (character === "\"") {
      parseStringToken();
      return;
    }
    const start = position;
    while (position < input.length && !/[\s,\]}]/u.test(input[position])) position += 1;
    const token = input.slice(start, position);
    if (!/^(?:null|true|false|-?(?:0|[1-9]\d*)(?:\.\d+)?(?:[eE][+-]?\d+)?)$/u.test(token))
      fail(source, `contains invalid JSON token '${token}'`);
  };

  parseValue();
  skipWhitespace();
  if (position !== input.length) fail(source, "contains trailing content");
  return JSON.parse(input);
}

function validateId(value, scope) {
  if (typeof value !== "string" || value.length > 96 || !idPattern.test(value))
    fail(scope, `has invalid ID '${String(value)}'`);
}

function validateIntRange(value, minimum, maximum, scope) {
  if (!Number.isInteger(value) || value < minimum || value > maximum)
    fail(scope, `must be an integer from ${minimum} to ${maximum}`);
}

function validateList(value, minimum, scope) {
  if (!Array.isArray(value) || value.length < minimum)
    fail(scope, `must contain at least ${minimum} entries`);
}

function validateOptionalRange(
  values,
  minimumField,
  maximumField,
  floor,
  ceiling,
  scope,
) {
  const minimum = values[minimumField];
  const maximum = values[maximumField];
  if (minimum !== undefined)
    validateIntRange(minimum, floor, ceiling, `${scope}.${minimumField}`);
  if (maximum !== undefined)
    validateIntRange(maximum, floor, ceiling, `${scope}.${maximumField}`);
  if (minimum !== undefined && maximum !== undefined && minimum > maximum)
    fail(scope, `${minimumField} cannot exceed ${maximumField}`);
}

function estimatedCaptionWidth(caption) {
  return [...caption].reduce((total, character) => {
    if (character === " ") return total + 4;
    if (/[ilI.,'!:;]/u.test(character)) return total + 3.5;
    if (/[MW@#%&]/u.test(character)) return total + 9.5;
    if (/[A-Z]/u.test(character)) return total + 8;
    return total + 6.5;
  }, 0);
}

export function validateActivitySchema(schema, source = "activity-definition.schema.json") {
  assertKeys(schema, ["$schema", "$id", "title", "type", "additionalProperties", "required", "properties", "$defs"],
    new Set(["$schema", "$id", "title", "type", "additionalProperties", "required", "properties", "$defs"]), source);
  if (schema.$schema !== "https://json-schema.org/draft/2020-12/schema")
    fail(source, "must use JSON Schema 2020-12");
  if (schema.type !== "object" || schema.additionalProperties !== false)
    fail(source, "must be a closed root object");
  if (schema.properties?.schemaVersion?.const !== 1)
    fail(source, "must pin schemaVersion 1");
  if (schema.properties?.activities?.items?.$ref !== "#/$defs/activity")
    fail(source, "must reference the activity definition");
  for (const definition of ["id", "line", "lines", "eligibility", "context", "duration", "effect", "stage", "outcome", "activity"]) {
    if (!isObject(schema.$defs?.[definition]))
      fail(source, `is missing $defs.${definition}`);
  }

  const expectClosedObject = (name, required, properties) => {
    const definition = schema.$defs[name];
    if (definition.type !== "object" || definition.additionalProperties !== false)
      fail(source, `$defs.${name} must be a closed object`);
    if (JSON.stringify([...(definition.required ?? [])].sort())
        !== JSON.stringify([...required].sort()))
      fail(source, `$defs.${name} has changed required members`);
    if (JSON.stringify(Object.keys(definition.properties).sort())
        !== JSON.stringify([...properties].sort()))
      fail(source, `$defs.${name} has changed property members`);
  };
  const expectEqual = (actual, expected, scope) => {
    if (JSON.stringify(actual) !== JSON.stringify(expected))
      fail(source, `${scope} changed`);
  };
  const expectSetEqual = (actual, expected, scope) => {
    if (JSON.stringify([...new Set(actual)].sort())
        !== JSON.stringify([...new Set(expected)].sort()))
      fail(source, `${scope} changed`);
  };

  if (schema.$defs.id.type !== "string"
      || schema.$defs.id.maxLength !== 96
      || schema.$defs.id.pattern !== "^[a-z0-9]+(?:[._-][a-z0-9]+)*$")
    fail(source, "$defs.id changed");
  expectClosedObject("line",
    ["id", "text", "family", "weight", "tags"],
    ["id", "text", "family", "weight", "tags"]);
  if (schema.$defs.line.properties.text.maxLength !== 180
      || schema.$defs.line.properties.weight.minimum !== 1
      || schema.$defs.line.properties.weight.maximum !== 1000)
    fail(source, "$defs.line bounds changed");
  if (schema.$defs.lines.type !== "array"
      || schema.$defs.lines.minItems !== 5
      || schema.$defs.lines.items?.$ref !== "#/$defs/line")
    fail(source, "$defs.lines changed");

  expectClosedObject("eligibility", [], [
    "minConditionPermille", "maxConditionPermille", "minCredits", "maxCredits",
    "traits", "gearNeeds", "deadlineStageMin", "deadlineStageMax",
  ]);
  expectEqual(schema.$defs.eligibility.properties.traits.items.enum,
    ["Brawler", "Cautious", "Gadgeteer", "Hoarder"],
    "$defs.eligibility traits");
  expectEqual(schema.$defs.eligibility.properties.gearNeeds.items.enum,
    [...gearNeeds], "$defs.eligibility gearNeeds");

  if (schema.$defs.context.oneOf?.length !== 4)
    fail(source, "$defs.context must contain exactly four contexts");
  expectEqual(schema.$defs.context.oneOf.map(branch => branch.required),
    [
      ["kind", "hubPlaceId"],
      ["kind", "mapId", "zoneIds", "locationIds"],
      ["kind", "subphase"],
      ["kind", "subphase"],
    ], "$defs.context required members");
  expectEqual(schema.$defs.context.oneOf.map(branch => branch.properties.kind.const),
    ["HUB", "RAID", "EXTRACTING", "KNOCKED_OUT"],
    "$defs.context kinds");
  expectEqual(schema.$defs.context.oneOf[2].properties.subphase.enum,
    ["platform", "tube"], "$defs.context EXTRACTING subphases");
  expectEqual(schema.$defs.context.oneOf[3].properties.subphase.enum,
    ["carried", "medical-wing"], "$defs.context KNOCKED_OUT subphases");

  if (schema.$defs.duration.oneOf?.length !== 2)
    fail(source, "$defs.duration must contain exactly two duration modes");
  expectEqual(schema.$defs.duration.oneOf.map(branch => branch.properties.mode.const),
    ["ticks", "server-owned"], "$defs.duration modes");
  expectEqual(schema.$defs.duration.oneOf[0].required,
    ["mode", "tickSeconds", "minTicks", "maxTicks"],
    "$defs.duration tick members");
  expectEqual(schema.$defs.duration.oneOf[1].required,
    ["mode", "deadline"], "$defs.duration server members");
  expectEqual(schema.$defs.duration.oneOf[1].properties.deadline.enum,
    [...deadlines], "$defs.duration deadlines");

  expectClosedObject("effect",
    ["id", "kind", "chancePermille", "serverPolicy", "guards"],
    ["id", "kind", "atTick", "oncePerRun", "chancePermille",
      "magnitudeBand", "serverPolicy", "guards"]);
  expectEqual(schema.$defs.effect.properties.kind.enum,
    [...effectPolicies.keys()], "$defs.effect kinds");
  expectSetEqual(schema.$defs.effect.properties.serverPolicy.enum,
    [...new Set(effectPolicies.values())],
    "$defs.effect policies");
  expectSetEqual(schema.$defs.effect.properties.guards.items.enum,
    [...effectGuards], "$defs.effect guards");
  if (schema.$defs.effect.properties.chancePermille.maximum !== 1000
      || schema.$defs.effect.properties.magnitudeBand.required?.join(",") !== "min,max")
    fail(source, "$defs.effect bounds changed");

  expectClosedObject("stage",
    ["id", "caption", "progressFromPermille", "progressToPermille", "lines", "effects"],
    ["id", "caption", "progressFromPermille", "progressToPermille", "lines", "effects"]);
  if (schema.$defs.stage.properties.caption.maxLength !== 52
      || schema.$defs.stage.properties.progressToPermille.maximum !== 1000
      || schema.$defs.stage.properties.lines?.$ref !== "#/$defs/lines")
    fail(source, "$defs.stage bounds changed");

  expectClosedObject("outcome",
    ["lines", "transitionPolicy"],
    ["lines", "transitionPolicy"]);
  expectSetEqual(schema.$defs.outcome.properties.transitionPolicy.enum,
    [...transitionPolicies], "$defs.outcome transitions");

  expectClosedObject("activity",
    ["id", "displayName", "context", "eligibility", "duration", "weight",
      "cooldownTicks", "isFallback", "stages", "outcomes"],
    ["id", "displayName", "context", "eligibility", "duration", "weight",
      "cooldownTicks", "isFallback", "stages", "outcomes"]);
  if (schema.$defs.activity.properties.displayName.maxLength !== 36
      || schema.$defs.activity.properties.stages.maxItems !== 8
      || schema.$defs.activity.properties.weight.maximum !== 1000
      || schema.$defs.activity.properties.cooldownTicks.maximum !== 10000)
    fail(source, "$defs.activity bounds changed");
}

function contextKeys(context) {
  if (context.kind === "HUB")
    return [`HUB:${context.hubPlaceId}`];
  if (context.kind === "RAID") {
    return context.zoneIds.flatMap(zone =>
      context.locationIds.map(location =>
        `RAID:${context.mapId}:${zone}:${location}`));
  }
  return [`${context.kind}:${context.subphase}`];
}

function validateContext(context, scope) {
  assertKeys(context, ["kind"], new Set([
    "kind", "hubPlaceId", "mapId", "zoneIds", "locationIds", "subphase",
  ]), scope);
  switch (context.kind) {
    case "HUB":
      if (!hubPlaces.has(context.hubPlaceId)
          || context.mapId !== undefined
          || context.zoneIds !== undefined
          || context.locationIds !== undefined
          || context.subphase !== undefined)
        fail(scope, "has invalid HUB reference or fields");
      break;
    case "RAID":
      if (context.hubPlaceId !== undefined
          || context.subphase !== undefined
          || !mapIds.has(context.mapId)
          || !Array.isArray(context.zoneIds)
          || context.zoneIds.length === 0
          || !context.zoneIds.every(value => zoneIds.has(value))
          || new Set(context.zoneIds).size !== context.zoneIds.length
          || !Array.isArray(context.locationIds)
          || context.locationIds.length === 0
          || !context.locationIds.every(value => locationIds.has(value))
          || new Set(context.locationIds).size !== context.locationIds.length)
        fail(scope, "has invalid RAID map, zone or location references");
      break;
    case "EXTRACTING":
      if (!["platform", "tube"].includes(context.subphase)
          || context.hubPlaceId !== undefined
          || context.mapId !== undefined
          || context.zoneIds !== undefined
          || context.locationIds !== undefined)
        fail(scope, "has invalid EXTRACTING subphase or fields");
      break;
    case "KNOCKED_OUT":
      if (!["carried", "medical-wing"].includes(context.subphase)
          || context.hubPlaceId !== undefined
          || context.mapId !== undefined
          || context.zoneIds !== undefined
          || context.locationIds !== undefined)
        fail(scope, "has invalid KNOCKED_OUT subphase or fields");
      break;
    default:
      fail(scope, `has unsupported kind '${context.kind}'`);
  }
}

function validateEligibility(eligibility, scope) {
  assertKeys(eligibility, [], new Set([
    "minConditionPermille", "maxConditionPermille", "minCredits", "maxCredits",
    "traits", "gearNeeds", "deadlineStageMin", "deadlineStageMax",
  ]), scope);
  validateOptionalRange(eligibility, "minConditionPermille", "maxConditionPermille",
    0, 1000, scope);
  validateOptionalRange(eligibility, "minCredits", "maxCredits",
    0, Number.MAX_SAFE_INTEGER, scope);
  validateOptionalRange(eligibility, "deadlineStageMin", "deadlineStageMax",
    0, 3, scope);
  for (const [field, allowed] of [["traits", traits], ["gearNeeds", gearNeeds]]) {
    const values = eligibility[field];
    if (values === undefined) continue;
    validateList(values, 1, `${scope}.${field}`);
    if (!values.every(value => allowed.has(value)) || new Set(values).size !== values.length)
      fail(`${scope}.${field}`, "contains an unknown or duplicate value");
  }
}

function validateDuration(duration, context, scope) {
  assertKeys(duration, ["mode"], new Set([
    "mode", "tickSeconds", "minTicks", "maxTicks", "deadline",
  ]), scope);
  if (duration.mode === "ticks") {
    if (duration.deadline !== undefined)
      fail(scope, "cannot combine tick duration with deadline");
    validateIntRange(duration.tickSeconds, 5, 600, `${scope}.tickSeconds`);
    validateIntRange(duration.minTicks, 1, Number.MAX_SAFE_INTEGER, `${scope}.minTicks`);
    validateIntRange(duration.maxTicks, 1, Number.MAX_SAFE_INTEGER, `${scope}.maxTicks`);
    if (duration.minTicks > duration.maxTicks)
      fail(scope, "minTicks cannot exceed maxTicks");
  } else if (duration.mode === "server-owned") {
    if (duration.tickSeconds !== undefined || duration.minTicks !== undefined
        || duration.maxTicks !== undefined || !deadlines.has(duration.deadline))
      fail(scope, "has an invalid server-owned duration");
  } else {
    fail(scope, `has unsupported duration mode '${duration.mode}'`);
  }
  if (context.kind === "EXTRACTING" && context.subphase === "tube") {
    if (duration.mode !== "ticks"
        || duration.tickSeconds * duration.minTicks !== 60
        || duration.tickSeconds * duration.maxTicks !== 60)
      fail(scope, "tube duration must be exactly 60 seconds");
  }
}

function validateText(text, activity, ids, normalizedLines, scope) {
  if (typeof text.text !== "string" || text.text.length < 8 || text.text.length > 180)
    fail(scope, "text must be 8-180 characters");
  if (/[\r\n\u0000-\u001f\u007f]/u.test(text.text))
    fail(scope, "text must be single-line and control-character free");
  if (rawArcPattern.test(text.text))
    fail(scope, "contains raw ARC; use A.R.C.");
  if (!firstPersonPattern.test(text.text))
    fail(scope, "must use first-person Raider voice");
  if (forbiddenSystemWord.test(text.text))
    fail(scope, "contains forbidden system wording");
  const sentenceText = text.text.replaceAll("A.R.C.", "ARC");
  const sentences = [...sentenceText.matchAll(/[.!?](?:\s|$)/gu)].length;
  if (sentences < 1 || sentences > 2)
    fail(scope, "must contain one or two sentences");
  if (text.text.trim().split(/\s+/u).length > 25)
    fail(scope, "exceeds 25 words");

  const usedSlots = new Set();
  const remainder = text.text.replace(slotPattern, (_, slot) => {
    usedSlots.add(slot);
    return "";
  });
  if (/[{}]/u.test(remainder))
    fail(scope, "contains malformed slots");
  if ([...usedSlots].some(slot => !["zoneName", "locationName"].includes(slot)))
    fail(scope, "contains an unknown slot");
  if (usedSlots.size > 0 && activity.context.kind !== "RAID")
    fail(scope, "uses RAID slots outside RAID context");
  if (usedSlots.has("zoneName") && !Array.isArray(activity.context.zoneIds))
    fail(scope, "zoneName requires zone references");
  if (usedSlots.has("locationName") && !Array.isArray(activity.context.locationIds))
    fail(scope, "locationName requires location references");

  const normalized = normalizeText(text.text);
  if (normalizedLines.has(normalized))
    fail(scope, "duplicates normalized line text");
  normalizedLines.add(normalized);
}

function validateLines(lines, minimum, activity, state, scope) {
  validateList(lines, minimum, scope);
  for (let index = 0; index < lines.length; index += 1) {
    const line = lines[index];
    const lineScope = `${scope}[${index}]`;
    assertKeys(line, ["id", "text", "family", "weight", "tags"],
      new Set(["id", "text", "family", "weight", "tags"]), lineScope);
    validateId(line.id, `${lineScope}.id`);
    validateId(line.family, `${lineScope}.family`);
    if (state.ids.has(line.id.toLocaleLowerCase("en-US")))
      fail(`${lineScope}.id`, `duplicates ID '${line.id}'`);
    state.ids.add(line.id.toLocaleLowerCase("en-US"));
    validateIntRange(line.weight, 1, 1000, `${lineScope}.weight`);
    validateList(line.tags, 0, `${lineScope}.tags`);
    if (!line.tags.every(tag => typeof tag === "string" && tagPattern.test(tag))
        || new Set(line.tags).size !== line.tags.length)
      fail(`${lineScope}.tags`, "contains an unknown or duplicate tag");
    validateText(line, activity, state.ids, state.normalizedLines, lineScope);
  }
}

function validateEffect(effect, activity, duration, state, scope, options) {
  assertKeys(effect, ["id", "kind", "chancePermille", "serverPolicy", "guards"],
    new Set(["id", "kind", "atTick", "oncePerRun", "chancePermille", "magnitudeBand", "serverPolicy", "guards"]),
    scope);
  validateId(effect.id, `${scope}.id`);
  const lowerId = effect.id.toLocaleLowerCase("en-US");
  if (state.ids.has(lowerId)) fail(`${scope}.id`, `duplicates ID '${effect.id}'`);
  state.ids.add(lowerId);
  if (!effectPolicies.has(effect.kind)
      || effect.serverPolicy !== effectPolicies.get(effect.kind))
    fail(scope, "has an invalid kind/serverPolicy pair");
  validateIntRange(effect.chancePermille, 0, 1000, `${scope}.chancePermille`);
  validateList(effect.guards, 0, `${scope}.guards`);
  if (!effect.guards.every(guard => effectGuards.has(guard))
      || new Set(effect.guards).size !== effect.guards.length)
    fail(`${scope}.guards`, "contains an unknown or duplicate guard");
  if (effect.atTick !== undefined) {
    validateIntRange(effect.atTick, 1, Number.MAX_SAFE_INTEGER, `${scope}.atTick`);
    if (duration.mode === "ticks" && effect.atTick > duration.maxTicks)
      fail(`${scope}.atTick`, "exceeds the activity duration");
  }
  if (effect.oncePerRun !== undefined && typeof effect.oncePerRun !== "boolean")
    fail(`${scope}.oncePerRun`, "must be boolean");
  if (effect.magnitudeBand !== undefined) {
    assertKeys(effect.magnitudeBand, ["min", "max"], new Set(["min", "max"]),
      `${scope}.magnitudeBand`);
    validateIntRange(effect.magnitudeBand.min, 0, Number.MAX_SAFE_INTEGER,
      `${scope}.magnitudeBand.min`);
    validateIntRange(effect.magnitudeBand.max, 0, Number.MAX_SAFE_INTEGER,
      `${scope}.magnitudeBand.max`);
    if (effect.magnitudeBand.min > effect.magnitudeBand.max)
      fail(`${scope}.magnitudeBand`, "min cannot exceed max");
  }
  const perTickCeilings = new Map([
    ["damage", 5],
    ["heal", 5],
    ["loot", 1],
    ["creditsSpend", 5],
    ["purchase", 1],
    ["signalHook", 1],
    ["none", 0],
  ]);
  const perActivityCeilings = new Map([
    ["damage", 10],
    ["heal", 10],
    ["loot", 2],
    ["creditsSpend", 10],
    ["purchase", 1],
    ["signalHook", 1],
    ["none", 0],
  ]);
  if (effect.magnitudeBand !== undefined) {
    if (effect.magnitudeBand.max > perTickCeilings.get(effect.kind))
      fail(scope, `exceeds the ${effect.kind} per-tick ceiling`);
    const total = (state.effectTotals.get(effect.kind) ?? 0) + effect.magnitudeBand.max;
    state.effectTotals.set(effect.kind, total);
    if (total > perActivityCeilings.get(effect.kind))
      fail(scope, `exceeds the ${effect.kind} per-activity ceiling`);
  }
  const contextAllowed =
    effect.kind === "none"
    || effect.kind === "damage"
      && (activity.context.kind === "RAID"
        || activity.context.kind === "EXTRACTING"
          && activity.context.subphase === "platform")
    || effect.kind === "heal"
      && (activity.context.kind === "HUB"
        || activity.context.kind === "RAID"
        || activity.context.kind === "EXTRACTING"
          && activity.context.subphase === "platform")
    || effect.kind === "loot" && activity.context.kind === "RAID"
    || (effect.kind === "creditsSpend" || effect.kind === "purchase")
      && activity.context.kind === "HUB"
    || effect.kind === "signalHook"
      && (activity.context.kind === "HUB"
        || activity.context.kind === "RAID"
        || activity.context.kind === "EXTRACTING"
          && activity.context.subphase === "platform");
  if (!contextAllowed)
    fail(scope, `kind '${effect.kind}' is incompatible with `
      + `${activity.context.kind}/${activity.context.subphase ?? activity.context.hubPlaceId}`);
  if (effect.kind === "none") {
    if (effect.chancePermille !== 0 || effect.atTick !== undefined
        || effect.magnitudeBand !== undefined)
      fail(scope, "a none effect cannot request a roll, tick or magnitude");
  }
  if (!options.gameplayEffectsEnabled && effect.kind !== "none")
    fail(scope, "is effect-bearing while the GAMEPLAY gate is off");
}

function validateOutcome(outcome, minimumLines, activity, state, scope, options) {
  assertKeys(outcome, ["lines", "transitionPolicy"],
    new Set(["lines", "transitionPolicy"]), scope);
  validateLines(outcome.lines, minimumLines, activity, state, `${scope}.lines`);
  if (!transitionPolicies.has(outcome.transitionPolicy))
    fail(`${scope}.transitionPolicy`, "is unsupported");
  if (!options.gameplayEffectsEnabled
      && !featureOffTransitions.has(outcome.transitionPolicy))
    fail(`${scope}.transitionPolicy`, "is effect-bearing while the GAMEPLAY gate is off");
}

export function validateActivityDocument(
  document,
  {
    source = "activity-catalog.json",
    gameplayEffectsEnabled = false,
  } = {},
) {
  assertKeys(document, ["schemaVersion", "contentVersion", "activities"],
    new Set(["schemaVersion", "contentVersion", "activities"]), source);
  if (document.schemaVersion !== 1)
    fail(`${source}.schemaVersion`, "must equal 1");
  if (typeof document.contentVersion !== "string"
      || !/^[a-z0-9]+(?:-[a-z0-9]+)*$/u.test(document.contentVersion))
    fail(`${source}.contentVersion`, "must be a lowercase hyphenated ID");
  validateList(document.activities, 1, `${source}.activities`);

  const state = { ids: new Set(), normalizedLines: new Set() };
  const fallbackGroups = new Map();
  for (let activityIndex = 0; activityIndex < document.activities.length; activityIndex += 1) {
    const activity = document.activities[activityIndex];
    const activityScope = `${source}.activities[${activityIndex}]`;
    assertKeys(activity, [
      "id", "displayName", "context", "eligibility", "duration",
      "weight", "cooldownTicks", "isFallback", "stages", "outcomes",
    ], new Set([
      "id", "displayName", "context", "eligibility", "duration",
      "weight", "cooldownTicks", "isFallback", "stages", "outcomes",
    ]), activityScope);
    validateId(activity.id, `${activityScope}.id`);
    const lowerActivityId = activity.id.toLocaleLowerCase("en-US");
    if (state.ids.has(lowerActivityId))
      fail(`${activityScope}.id`, `duplicates ID '${activity.id}'`);
    state.ids.add(lowerActivityId);
    if (typeof activity.displayName !== "string"
        || activity.displayName.length < 4
        || activity.displayName.length > 36
        || /[\r\n\u0000-\u001f\u007f]/u.test(activity.displayName))
      fail(`${activityScope}.displayName`, "must be 4-36 single-line characters");
    validateIntRange(activity.weight, 1, 1000, `${activityScope}.weight`);
    validateIntRange(activity.cooldownTicks, 0, 10000, `${activityScope}.cooldownTicks`);
    if (typeof activity.isFallback !== "boolean")
      fail(`${activityScope}.isFallback`, "must be boolean");

    validateContext(activity.context, `${activityScope}.context`);
    validateEligibility(activity.eligibility, `${activityScope}.eligibility`);
    validateDuration(activity.duration, activity.context, `${activityScope}.duration`);
    validateList(activity.stages, 1, `${activityScope}.stages`);
    if (activity.stages.length > 8)
      fail(`${activityScope}.stages`, "cannot exceed 8 stages");
    const minimumLines = eightLineActivities.has(activity.id) ? 8 : 5;
    let expectedFrom = 0;
    let effectCount = 0;
    state.effectTotals = new Map();
    for (let stageIndex = 0; stageIndex < activity.stages.length; stageIndex += 1) {
      const stage = activity.stages[stageIndex];
      const stageScope = `${activityScope}.stages[${stageIndex}]`;
      assertKeys(stage, [
        "id", "caption", "progressFromPermille", "progressToPermille", "lines", "effects",
      ], new Set([
        "id", "caption", "progressFromPermille", "progressToPermille", "lines", "effects",
      ]), stageScope);
      validateId(stage.id, `${stageScope}.id`);
      const lowerStageId = stage.id.toLocaleLowerCase("en-US");
      if (state.ids.has(lowerStageId))
        fail(`${stageScope}.id`, `duplicates ID '${stage.id}'`);
      state.ids.add(lowerStageId);
      if (typeof stage.caption !== "string" || stage.caption.length < 4
          || stage.caption.length > 52 || /[\r\n\u0000-\u001f\u007f]/u.test(stage.caption))
        fail(`${stageScope}.caption`, "must be 4-52 single-line characters");
      if (estimatedCaptionWidth(stage.caption) > 342)
        fail(`${stageScope}.caption`, "does not fit the 390px Now-strip width");
      if (stage.progressFromPermille !== expectedFrom
          || stage.progressFromPermille >= stage.progressToPermille)
        fail(stageScope, "progress spans must be ordered and contiguous");
      validateIntRange(stage.progressFromPermille, 0, 999,
        `${stageScope}.progressFromPermille`);
      validateIntRange(stage.progressToPermille, 1, 1000,
        `${stageScope}.progressToPermille`);
      expectedFrom = stage.progressToPermille;
      validateLines(stage.lines, minimumLines, activity, state, `${stageScope}.lines`);
      validateList(stage.effects, 0, `${stageScope}.effects`);
      for (let effectIndex = 0; effectIndex < stage.effects.length; effectIndex += 1) {
        validateEffect(stage.effects[effectIndex], activity, activity.duration, state,
          `${stageScope}.effects[${effectIndex}]`,
          { gameplayEffectsEnabled });
        if (stage.effects[effectIndex].kind !== "none") effectCount += 1;
      }
    }
    if (expectedFrom !== 1000)
      fail(`${activityScope}.stages`, "must end at progress 1000");

    assertKeys(activity.outcomes, ["completed", "interrupted"],
      new Set(["completed", "interrupted"]), `${activityScope}.outcomes`);
    validateOutcome(activity.outcomes.completed, minimumLines, activity, state,
      `${activityScope}.outcomes.completed`, { gameplayEffectsEnabled });
    validateList(activity.outcomes.interrupted, 1, `${activityScope}.outcomes.interrupted`);
    const interruptionReasons = new Set();
    for (let index = 0; index < activity.outcomes.interrupted.length; index += 1) {
      const interruption = activity.outcomes.interrupted[index];
      const interruptionScope = `${activityScope}.outcomes.interrupted[${index}]`;
      assertKeys(interruption, ["reason", "outcome"],
        new Set(["reason", "outcome"]), interruptionScope);
      if (![
        "raid-admission", "deadline", "the-courtesy-flash", "knocked-out",
        "robot-encounter", "revive", "invalidated",
      ].includes(interruption.reason) || interruptionReasons.has(interruption.reason))
        fail(`${interruptionScope}.reason`, "is unknown or duplicated");
      interruptionReasons.add(interruption.reason);
      validateOutcome(interruption.outcome, minimumLines, activity, state,
        `${interruptionScope}.outcome`, { gameplayEffectsEnabled });
    }

    if (activity.context.kind === "HUB"
        && activity.duration.mode === "ticks"
        && activity.duration.tickSeconds * activity.duration.maxTicks <= 120
        && effectCount > 1)
      fail(activityScope, "a two-minute-or-shorter Hub activity cannot declare more than one effect");

    for (const key of contextKeys(activity.context)) {
      const entries = fallbackGroups.get(key) ?? [];
      entries.push(activity);
      fallbackGroups.set(key, entries);
    }
  }

  for (const [key, activities] of fallbackGroups) {
    if (activities.filter(activity => activity.isFallback).length !== 1)
      fail(source, `context '${key}' requires exactly one fallback activity`);
  }
  return document;
}

export function validateActivityContentFile(file, options = {}) {
  const json = fs.readFileSync(file, "utf8");
  const document = parseJsonStrict(json, file);
  return validateActivityDocument(document, { source: file, ...options });
}

export function validateActivityContentDirectory(
  directory = activityContentDirectory,
  options = {},
) {
  const schemaFile = path.join(directory, "activity-definition.schema.json");
  if (!fs.existsSync(schemaFile)) fail(directory, "is missing activity-definition.schema.json");
  const schema = parseJsonStrict(fs.readFileSync(schemaFile, "utf8"), schemaFile);
  validateActivitySchema(schema, schemaFile);

  const files = [];
  const visit = current => {
    for (const entry of fs.readdirSync(current, { withFileTypes: true })) {
      const full = path.join(current, entry.name);
      if (entry.isDirectory()) visit(full);
      else if (entry.isFile() && entry.name.endsWith(".json")
          && full !== schemaFile) files.push(full);
    }
  };
  visit(directory);
  if (files.length === 0) fail(directory, "contains no activity catalog files");
  for (const file of files.sort()) validateActivityContentFile(file, options);
  return files;
}

function run() {
  const files = validateActivityContentDirectory();
  console.log(`PASS activity content (${files.length} catalog file${files.length === 1 ? "" : "s"})`);
}

if (process.argv[1] && import.meta.url === pathToFileURL(process.argv[1]).href)
  run();
