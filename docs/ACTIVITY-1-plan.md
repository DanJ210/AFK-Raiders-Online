# ACTIVITY-1 - staged, data-driven activity plan

Status: **partially approved plan; ACTIVITY-1a/1b and ACTIVITY-KO-1 are
implemented, and the 2027-01-01 ruling accepts the replay-safe at-KO arm at 46
raids/day, matching KO-0b and 4.2% below control**. This document does not by
itself implement or authorize
other runtime, gameplay, content, migration or rules changes.

> **Supersession note (2026-12-19):** the staged-activity architecture and
> display-only Hub implementation are approved/implemented; remaining
> contexts remain separately gated. ACTIVITY-KO-1 is implemented with a 1-hour
> timeout and a 3-Signal **Discharge**; Revive is reserved for a possible
> future in-raid Downed rescue. ACTIVITY-KO-0b remains the historical
> 30m/1h/2h/4h measurement. Historical `Revive`
> labels retained below refer to the
> ACTIVITY-KO-0 measurement arm for what is now Discharge; they are not current
> runtime terminology.

Original implementation branch: `activity-ko-1`
Original implementation baseline: rules
`desperanza-bal-4-arm3-econ3b-v1`; S6-1 parity
`520134135BB01B42CA6597C3F106EC36FA7B467232033CD4A13AD671DA62EA74`.

## Decision summary

- ACTIVITY-1 is a presentation/content adapter around existing authoritative
  state, not a second simulation or timer. **Approved.**
- Every activity belongs to exactly one context: `HUB`, `RAID`, `EXTRACTING` or
  `KNOCKED_OUT`. Selection never falls back across contexts. Exact
  `LocationId` controls RAID participation. `ZoneId` is presentation and
  authored-copy metadata only. **Approved.**
- ACTIVITY-1a-c are display-only unless explicitly identified as **GAMEPLAY**.
  They preserve timing, outcomes, ownership and the S6-1 parity hash.
- JSON may request only whitelisted server-side policies. It cannot create
  items, mint Credits, choose a purchase target, change HP directly or bypass
  settlement.
- The one-minute tube ride describes the first minute after an existing
  successful extraction settlement. It does not add time to the current
  ten-minute Home interval. **Approved.**
- ACTIVITY-KO-1 implements the **GAMEPLAY** Medical Wing and **Discharge**:
  1 hour, cost 3 Signal, timeout and discharge replay, and restart persistence.
  The 2027-01-01 ruling accepts the replay-safe at-KO Discharge result at 46
  raids/day, matching KO-0b and 4.2% below the 48-raid control.
- The approved Medical Wing Diary cadence is 6-9 minutes within the general
  6-10 minute activity silence rule.
- The section 2.3 per-tick and per-activity limits are the approved
  **ACTIVITY-1d ceiling**, not targets. The Medbay healing ruling is conditional:
  Home healing is blocked pending a separately approved gameplay design.
- The six proposed starter names are approved. Medbay, trader and gate-queue
  activities require at least 8 lines per stage; other starter activities
  require at least 5.
- `EXTRACT-RECIPIENT-1` merged through PR #59. It corrected extraction
  recipient/co-presence narration and projections without borrowing
  ACTIVITY-1c's display-only scope; the historical prerequisite is satisfied.
- A future ACTIVITY-1e may add only designer-approved, hard-bounded and
  sim-measured small effect policies. JSON remains unable to invent an effect.

## Designer rulings recorded 2026-12-17

1. The wrap/adapter architecture is approved.
2. The one-minute tube mapping is approved as the existing first post-return
   minute, with no lifecycle extension.
3. Extraction platform copy may be interrupted only by an encounter current
   rules already allow.
4. The historical ACTIVITY-KO-0 matrix measured 4h/8h/24h. 24h/8h are
   rejected. ACTIVITY-KO-0b measured 30m/1h/2h/4h; ACTIVITY-KO-1 implements
   the 1-hour timeout. The 2027-01-01 ruling accepts replay-safe at-KO
   Discharge at 46 raids/day, matching KO-0b and 4.2% below the 48-raid
   control.
5. The historical ACTIVITY-KO-0 matrix measured both 3 and 5 Signal. Current
   direction and ACTIVITY-KO-1 implementation use 3-Signal Discharge.
6. Section 2.3 is the approved ACTIVITY-1d ceiling.
7. The Medbay healing ruling allowed only existing medical consumption, with
   the same bounds and guards. Since that policy has no Home healing target,
   Home healing remains blocked pending the separate design in section 2.3.
8. Exact `LocationId` eligibility is approved; `ZoneId` is not co-presence.
9. `EXTRACT-RECIPIENT-1` merged through PR #59, satisfying the historical
   ACTIVITY-1c prerequisite without authorizing that slice.
10. Starter names are approved, with 8-line minimums for Medbay, trader and
    gate-queue stages.

## Context state machine

```mermaid
stateDiagram-v2
    [*] --> HUB
    HUB --> RAID: authoritative admission
    HUB --> HUB: preparation or Hub visit completes

    RAID --> RAID: existing travel/search/encounter
    RAID --> EXTRACTING_PLATFORM: existing extraction intent reaches platform
    EXTRACTING_PLATFORM --> EXTRACTING_TUBE: existing vehicle settles extraction
    EXTRACTING_TUBE --> HUB: one minute, display and narration only
    EXTRACTING_TUBE --> RAID: earlier authoritative admission interrupts presentation
    note right of EXTRACTING_TUBE
        Underlying Home and Ready Up eligibility remain unchanged.
        Admission takes precedence over tube completion at a timing tie.
        Persist interruption and admission atomically, as for a Hub run.
        Restart must not resume or complete the interrupted tube.
    end note

    RAID --> KO_CARRIED: existing terminal KO settles
    KO_CARRIED --> MEDICAL_WING: short carried-home activity completes
    MEDICAL_WING --> HUB: Discharge succeeds or recovery timeout expires
```

Context variants are:

- `HUB`: one canonical Hub place;
- `RAID`: one map, allowed `ZoneId` values and exact `LocationId` values;
- `EXTRACTING`: `platform` or `tube`;
- `KNOCKED_OUT`: `carried` or `medical-wing`.

`ZoneId` and zone display name may choose authored copy. They never broaden
shared-event participation beyond exact `LocationId`.

### Persistence and restart recovery

| Context or transition | Persistent fields | Restart rule |
|---|---|---|
| Every run | `runId`, `activityId`, `contentVersion`, `context`, `subphase`, `stageId`, `startedAt`, `expectedEndAt`, `tickOrdinal`, `lastSettledTick`, `nextTickAt`, stable seed key, interruption reason | Start, stage, tick, interruption and completion each have a stable source key. Recover overdue persisted deadlines in coordinator order; never reroll or repeat a settled tick. |
| `HUB` | place ID, existing visit/errand identity, line/family recency, cooldown, preparation visit reference | Wrap the existing visit or errand deadline. Admission atomically interrupts the run; a committed Canteen or economy transaction is never undone or refunded by interruption. Preserve FIX-1b complete-as-is preparation recovery and the gate watchdog. |
| `HUB -> RAID` | interrupted run ID, admission identity, Raider/world revision | Commit either the old Home snapshot or the admitted raid snapshot, plus the interruption receipt, in one transaction. Restart cannot observe a half-transition. |
| `RAID` | world, map, zone, exact location, authoritative activity/encounter identity, deadline stage, line recency | Derive stage/progress from existing simulation deadlines. Do not choose routes, opportunities, robots, rewards or encounters. |
| `RAID -> EXTRACTING/platform` | existing vehicle identity, call/arrival/boarding deadlines, terminal flag | Resume the existing 60-second arrival and 30-second boarding window from persisted world state. A robot interruption is included only if current rules produce one. |
| platform -> `EXTRACTING/tube` | `departureAt`, settlement ID, tube start/end | Start the tube in the same commit as existing extraction settlement. Recovery cannot settle Backpack, Credits or items again. |
| tube -> `HUB` | existing `HomeAvailableAt`, optional projection subphase | Reclassify the first minute of the existing Home return as the tube ride. Keep the original Home deadline. If implementation would extend the lifecycle, stop and reclassify the slice as GAMEPLAY. |
| `RAID -> KO/carried` | existing raid settlement ID, KO time, recovery ID, carry end | Existing KO loss/pocket/weapon/shield settlement commits first and once. Carry-home is display/narration over that result. |
| carried -> Medical Wing | recovery timeout, next Diary deadline, content version | The recovery clock starts at the KO commit; carry time is inside it. Startup uses persisted wall-clock deadlines, not browser catch-up. |
| Medical Wing Discharge | recovery ID, command ID, action receipt, Signal charge marker, recovered-at | Owner, state and Signal validation plus the debit, receipt and transition share one coordinator/store transaction. Same command ID replays; a later second command reports `already_recovered`; neither spends twice. |

ACTIVITY-1a-c should add only optional, backward-compatible fields to existing
JSON snapshots, so no SQL migration is expected. ACTIVITY-KO may still use
`RaiderStates.StateJson`, but a later design must add indexed due-recovery
columns or a due-work table if startup cannot efficiently find Medical Wing
deadlines. A rules-version bump requires an explicit active-checkpoint
void/migration policy because current world restore rejects a rules mismatch.

## 1. Current-code map and replacement boundary

### 1.1 `RaidSimulation`

`server/AFKRaiders.Server/Domain/RaidSimulation.cs` owns the authoritative raid
timeline, including:

- queued intents and deterministic same-time ordering;
- travel, arrivals, searches, robot rounds and Raider completions;
- the existing 60-second vehicle arrival and 30-second boarding window;
- the 1,320-second world deadline and Deadline Stage/The Courtesy Flash;
- unique item ownership, robot state, opportunities and extraction/KO settlement.

ACTIVITY-1 wraps existing activity IDs and deadlines. It does not replace
`SimRaider.Activity`, add a second `Advance`, or let a browser-computed bar
complete a phase.

### 1.2 `RaidCoordinator` and Home state

`server/AFKRaiders.Server/Domain/RaidCoordinator.cs` owns:

- the ten-minute Home interval and 30-second admission pulse;
- durable preparation planning and paced sale/repair/purchase/staging errands;
- Ready Up's once-only hurry of remaining required errands;
- `HubActivityThreadState`;
- the 5-credit paused-duty Canteen charge;
- the admission watchdog and FIX-1b orphaned-visit recovery.

ACTIVITY-1 may replace hard-coded Hub presentation definitions, but it wraps
existing deadlines and commits. It cannot delay admission, rerun a sale, refund
an already committed Canteen charge, or create a parallel Hub timer.

### 1.3 `DiaryEventRouting`

`server/AFKRaiders.Server/Domain/DiaryEventRouting.cs` assigns each committed
event a tier, class, scope and privacy policy. The coordinator then source-ID
upserts the private journal.

Proposed activity event kinds are:

- `ActivityStarted`;
- `ActivityStageChanged`;
- `ActivityTick`;
- `ActivityCompleted`;
- `ActivityInterrupted`;
- `MedicalWingStarted`;
- `MedicalWingDischargeApplied`.

Each kind must be registered in routing, `PresentationViews`, server filter
buckets and `web/src/journal.ts`. A stage line does not replace its committed
receipt, especially for damage, healing, trade or loot.

### 1.4 `PresentationViews` and the web client

Current presentation flows through:

- `HandlerProjection.CurrentThread`;
- `ProjectNow` and `NowView`;
- `web/src/components/NowStrip.vue`;
- `web/src/components/ActivitiesEventsPanel.vue`;
- `web/src/journal.ts`;
- `web/tests/ui-surface-manifest.json` and Playwright fixtures.

ACTIVITY-1 adds an owner-safe `ActivityView` and reuses the Now strip. Existing
raid, settlement and receipt views remain the source of committed facts.

### 1.5 Wrap versus replace

| Surface | Decision |
|---|---|
| Hub stage/caption/line definitions | Replace hard-coded presentation data with JSON |
| `HubActivityThreadState` deadlines | Wrap |
| Preparation errand commits | Wrap; never duplicate |
| `RaidSimulation` events/state/settlement | Keep |
| World loot, inventory, trader stock and ledger | Keep |
| `BuildActiveThread`/`ProjectNow` | Extend with server-derived activity fields |
| Client progress | Animate between confirmed values only |
| Handler economy controls | Do not add |

## 2. Final proposed JSON contract

### 2.1 Authoring and trust boundary

JSON may contain:

- IDs, display name, context and tags;
- eligibility and selection weight/cooldown;
- duration references, ordered stages and captions;
- factual line pools and narrative families;
- bounded requests for whitelisted existing effect policies;
- completion/interruption copy.

JSON may not:

- create or name a guaranteed item instance;
- mint or grant Credits;
- select an item, route, opportunity, robot, target or winner;
- bypass trader stock, ownership, Condition, inventory or ledger paths;
- expose odds, chance, magnitude or selection weights in normal UI;
- name arbitrary code or a Handler command;
- override raid, extraction or KO deadlines.

Every effect is a server policy request. A server guard revalidates the
context, bounds, current owner state and authoritative target immediately
before commit. Failure emits an explicit details reason; it never falls back
to prose that claims success.

### 2.2 Draft JSON Schema

The proposed runtime schema file is
`server/AFKRaiders.Server/Content/Activities/activity-definition.schema.json`.
The example below is JSON Schema 2020-12.

```json
{
  "$schema": "https://json-schema.org/draft/2020-12/schema",
  "$id": "https://afk-raiders.local/schemas/activity-definition.schema.json",
  "title": "AFK Raiders staged activity definition catalog",
  "type": "object",
  "additionalProperties": false,
  "required": ["schemaVersion", "contentVersion", "activities"],
  "properties": {
    "schemaVersion": { "const": 1 },
    "contentVersion": {
      "type": "string",
      "pattern": "^[a-z0-9]+(?:-[a-z0-9]+)*$"
    },
    "activities": {
      "type": "array",
      "minItems": 1,
      "items": { "$ref": "#/$defs/activity" }
    }
  },
  "$defs": {
    "id": {
      "type": "string",
      "pattern": "^[a-z0-9]+(?:[._-][a-z0-9]+)*$",
      "maxLength": 96
    },
    "line": {
      "type": "object",
      "additionalProperties": false,
      "required": ["id", "text", "family", "weight", "tags"],
      "properties": {
        "id": { "$ref": "#/$defs/id" },
        "text": { "type": "string", "minLength": 8, "maxLength": 180 },
        "family": { "$ref": "#/$defs/id" },
        "weight": { "type": "integer", "minimum": 1, "maximum": 1000 },
        "tags": {
          "type": "array",
          "uniqueItems": true,
          "items": {
            "type": "string",
            "pattern": "^[a-z0-9]+(?:-[a-z0-9]+)*$"
          }
        }
      }
    },
    "lines": {
      "type": "array",
      "minItems": 5,
      "items": { "$ref": "#/$defs/line" }
    },
    "eligibility": {
      "type": "object",
      "additionalProperties": false,
      "properties": {
        "minConditionPermille": { "type": "integer", "minimum": 0, "maximum": 1000 },
        "maxConditionPermille": { "type": "integer", "minimum": 0, "maximum": 1000 },
        "minCredits": { "type": "integer", "minimum": 0 },
        "maxCredits": { "type": "integer", "minimum": 0 },
        "traits": {
          "type": "array",
          "uniqueItems": true,
          "items": { "enum": ["Brawler", "Cautious", "Gadgeteer", "Hoarder"] }
        },
        "gearNeeds": {
          "type": "array",
          "uniqueItems": true,
          "items": {
            "enum": [
              "any",
              "pending-repair",
              "pending-purchase",
              "missing-shield",
              "worn-weapon",
              "carried-supplies"
            ]
          }
        },
        "deadlineStageMin": { "type": "integer", "minimum": 0, "maximum": 3 },
        "deadlineStageMax": { "type": "integer", "minimum": 0, "maximum": 3 }
      }
    },
    "context": {
      "oneOf": [
        {
          "type": "object",
          "additionalProperties": false,
          "required": ["kind", "hubPlaceId"],
          "properties": {
            "kind": { "const": "HUB" },
            "hubPlaceId": { "$ref": "#/$defs/id" }
          }
        },
        {
          "type": "object",
          "additionalProperties": false,
          "required": ["kind", "mapId", "zoneIds", "locationIds"],
          "properties": {
            "kind": { "const": "RAID" },
            "mapId": { "$ref": "#/$defs/id" },
            "zoneIds": {
              "type": "array",
              "minItems": 1,
              "uniqueItems": true,
              "items": { "$ref": "#/$defs/id" }
            },
            "locationIds": {
              "type": "array",
              "minItems": 1,
              "uniqueItems": true,
              "items": { "$ref": "#/$defs/id" }
            }
          }
        },
        {
          "type": "object",
          "additionalProperties": false,
          "required": ["kind", "subphase"],
          "properties": {
            "kind": { "const": "EXTRACTING" },
            "subphase": { "enum": ["platform", "tube"] }
          }
        },
        {
          "type": "object",
          "additionalProperties": false,
          "required": ["kind", "subphase"],
          "properties": {
            "kind": { "const": "KNOCKED_OUT" },
            "subphase": { "enum": ["carried", "medical-wing"] }
          }
        }
      ]
    },
    "duration": {
      "oneOf": [
        {
          "type": "object",
          "additionalProperties": false,
          "required": ["mode", "tickSeconds", "minTicks", "maxTicks"],
          "properties": {
            "mode": { "const": "ticks" },
            "tickSeconds": { "type": "integer", "minimum": 5, "maximum": 600 },
            "minTicks": { "type": "integer", "minimum": 1 },
            "maxTicks": { "type": "integer", "minimum": 1 }
          }
        },
        {
          "type": "object",
          "additionalProperties": false,
          "required": ["mode", "deadline"],
          "properties": {
            "mode": { "const": "server-owned" },
            "deadline": {
              "enum": [
                "current-activity",
                "preparation-errand",
                "world-deadline",
                "extraction-vehicle",
                "robot-round-set",
                "medical-wing-recovery"
              ]
            }
          }
        }
      ]
    },
    "effect": {
      "type": "object",
      "additionalProperties": false,
      "required": ["id", "kind", "oncePerRun", "chancePermille", "serverPolicy", "guards"],
      "properties": {
        "id": { "$ref": "#/$defs/id" },
        "kind": {
          "enum": [
            "damage",
            "heal",
            "loot",
            "creditsSpend",
            "purchase",
            "signalHook",
            "none"
          ]
        },
        "atTick": { "type": "integer", "minimum": 1 },
        "oncePerRun": { "type": "boolean" },
        "chancePermille": { "type": "integer", "minimum": 0, "maximum": 1000 },
        "magnitudeBand": {
          "type": "object",
          "additionalProperties": false,
          "required": ["min", "max"],
          "properties": {
            "min": { "type": "integer", "minimum": 0 },
            "max": { "type": "integer", "minimum": 0 }
          }
        },
        "serverPolicy": {
          "enum": [
            "existing-hazard-damage",
            "existing-medical-consumption",
            "existing-world-opportunity",
            "existing-autonomous-trader-purchase",
            "existing-autonomous-trader-sale",
            "existing-handler-signal-hook",
            "none"
          ]
        },
        "guards": {
          "type": "array",
          "uniqueItems": true,
          "items": {
            "enum": [
              "active-owner",
              "current-context",
              "not-terminal",
              "sufficient-credits",
              "trader-stock-available",
              "item-owned",
              "existing-settlement-open",
              "handler-present"
            ]
          }
        }
      }
    },
    "stage": {
      "type": "object",
      "additionalProperties": false,
      "required": [
        "id",
        "caption",
        "progressFromPermille",
        "progressToPermille",
        "lines",
        "effects"
      ],
      "properties": {
        "id": { "$ref": "#/$defs/id" },
        "caption": { "type": "string", "minLength": 4, "maxLength": 52 },
        "progressFromPermille": {
          "type": "integer",
          "minimum": 0,
          "maximum": 999
        },
        "progressToPermille": {
          "type": "integer",
          "minimum": 1,
          "maximum": 1000
        },
        "lines": { "$ref": "#/$defs/lines" },
        "effects": {
          "type": "array",
          "items": { "$ref": "#/$defs/effect" }
        }
      }
    },
    "outcome": {
      "type": "object",
      "additionalProperties": false,
      "required": ["lines", "transitionPolicy"],
      "properties": {
        "lines": { "$ref": "#/$defs/lines" },
        "transitionPolicy": {
          "enum": [
            "presentation-only-complete",
            "existing-economy-commit",
            "existing-extraction-settlement",
            "existing-ko-settlement",
            "medical-recovery-complete",
            "none"
          ]
        }
      }
    },
    "activity": {
      "type": "object",
      "additionalProperties": false,
      "required": [
        "id",
        "displayName",
        "context",
        "eligibility",
        "duration",
        "weight",
        "cooldownTicks",
        "isFallback",
        "stages",
        "outcomes"
      ],
      "properties": {
        "id": { "$ref": "#/$defs/id" },
        "displayName": { "type": "string", "minLength": 4, "maxLength": 36 },
        "context": { "$ref": "#/$defs/context" },
        "eligibility": { "$ref": "#/$defs/eligibility" },
        "duration": { "$ref": "#/$defs/duration" },
        "weight": { "type": "integer", "minimum": 1, "maximum": 1000 },
        "cooldownTicks": { "type": "integer", "minimum": 0, "maximum": 10000 },
        "isFallback": { "type": "boolean" },
        "stages": {
          "type": "array",
          "minItems": 1,
          "maxItems": 8,
          "items": { "$ref": "#/$defs/stage" }
        },
        "outcomes": {
          "type": "object",
          "additionalProperties": false,
          "required": ["completed", "interrupted"],
          "properties": {
            "completed": { "$ref": "#/$defs/outcome" },
            "interrupted": {
              "type": "array",
              "minItems": 1,
              "items": {
                "type": "object",
                "additionalProperties": false,
                "required": ["reason", "outcome"],
                "properties": {
                  "reason": {
                    "enum": [
                      "raid-admission",
                      "deadline",
                      "the-courtesy-flash",
                      "knocked-out",
                      "robot-encounter",
                      "discharge",
                      "invalidated"
                    ]
                  },
                  "outcome": { "$ref": "#/$defs/outcome" }
                }
              }
            }
          }
        }
      }
    }
  }
}
```

Semantic validation beyond JSON Schema must reject:

- duplicate IDs or normalized text;
- overlapping, missing or unordered stage spans;
- `minTicks > maxTicks` or ordered bands with reversed bounds;
- `magnitudeBand.min > max`;
- zero or multiple fallbacks in one selectable context key;
- incompatible effect kind/server policy/context;
- a `tube` activity whose duration is not exactly one minute;
- effect-bearing definitions unless an approved GAMEPLAY feature gate is on.

Every effect must explicitly specify `oncePerRun`; the loader rejects omission
rather than relying on a JSON Schema `default` annotation. Loader tests must
cover omitted, `true` and `false` values.

### 2.3 Effect whitelist and hard server bounds

These server constants are the approved ACTIVITY-1d ceiling. Content cannot
raise them. ACTIVITY-1d may invoke only an existing policy through these
limits; changing a limit or adding a policy requires a new GAMEPLAY review and
parity/balance measurement.

| Kind | Server policy | Maximum per tick | Maximum per activity/run | Additional hard guard |
|---|---|---:|---:|---|
| `none` | `none` | 0 | 0 | No state mutation |
| `damage` | existing hazard/encounter damage pipeline | 5 Condition | 10 Condition | Must use existing shield, Condition, Downed and KO paths; never set HP/Condition directly |
| `heal` | existing medical consumption/policy | 5 Condition | 10 Condition | Cannot exceed max Condition; must pass existing supply/ledger rules |
| `loot` | existing finite world opportunity | 1 item instance | 2 item instances | Must reference an already open authoritative opportunity whose whole settlement fits the remaining bounds; JSON cannot create or choose an item |
| `creditsSpend` | existing autonomous trader/service cost | 5 cr | 10 cr | Existing affordability and exactly-once ledger rules; no debt and no direct balance write |
| `purchase` | existing autonomous trader policy | 1 unit; up to 300 cr | 1 unit; up to 300 cr | Catalog/server policy selects the legal item and price; finite stock and reserve rules remain authoritative |
| `signalHook` | existing Handler Signal eligibility hook | 0 Signal granted; 1 hook attempt | 0 Signal granted; 1 applied hook | Cannot grant Signal, bypass cost, repeat an action or name a target |

`purchase` must not be combined with a separate `creditsSpend` request in the
same transaction. `loot` is not a reusable source of free draws: if the current
opportunity would award more than one item, it is ineligible for the activity
loot policy. Its normal settlement still awards the entire bundle atomically on
the existing schedule; it is never suppressed, partially awarded or split
across ticks. Recheck the whole settlement against both bounds before invoking
the policy. Test single-item eligibility, two-item exclusion, interruption and
retry without duplicate allocation.

The Medbay ruling permits healing only through existing medical consumption,
but that policy acts on an in-raid `SimRaider` and its `FieldSupplies`.
Home's retained terminal Condition is historical, not a live healing target.
Therefore Hub Medbay healing is excluded from ACTIVITY-1d unless a separate
GAMEPLAY design is approved. That design must define an authoritative Home
Condition target, medical supply ownership and atomic consumption, persistence
and restart recovery, admission and raid initialization, and tests for those
boundaries. It must not mutate a settled raid or grant free healing or supplies.
The existing 5-per-tick and 10-per-run ceilings remain limits, not permission
to invent that target or a new policy.

### 2.4 Loader and content lint

The future C# loader should use strict `System.Text.Json` options:
camel-case naming, required members, duplicate-property rejection, nullable
validation and `UnmappedMemberHandling.Disallow`.

The catalog is embedded in the server assembly and loaded by `Program` before
requests are accepted. An invalid file fails build/startup; it is never a live
fallback.

A `tools/validate-activity-content.mjs` check should:

- validate every file and the schema shape;
- reject duplicate normalized IDs/text;
- enforce first-person deadpan voice, one beat, at most 25 words and 180
  characters;
- reject raw `ARC` and require `A.R.C.` for the AFK-original acronym;
- enforce display-name 36 characters, caption 52 characters and 390 px fit;
- reject control characters, malformed/unknown slots and multiline prose;
- reject forbidden fields such as `itemId`, `creditGrant`, `absoluteCredits`,
  `absoluteCondition`, `routeId` and `handlerCommand`;
- verify map/zone/location/place references;
- verify stage ordering and fixed tube timing;
- reject any two-minute-or-shorter Hub definition with more than one possible
  committed effect event, because the cadence contract allows at most start,
  one effect and completion/interruption in that window;
- include a server/presentation test that advances a two-minute Hub activity
  with stage changes every tick and proves the private/Diary stream contains at
  most three rows: start, at most one committed effect and
  completion/interruption;
- report file, activity, stage and field for every error.

The verifier runs this linter for content/schema changes. Server content and
selection changes select the Full tier; `ACTIVITY-1a` can begin Fast while
tooling is feature-off. UI presentation also runs the web build and surface
guard.

### 2.5 Complete example activity file

Proposed file:
`server/AFKRaiders.Server/Content/Activities/hub/hub-arc-paperwork.json`.
All three stages contain five lines; completion and interruption each contain
five lines. Every line is original and follows the voice guide.

```json
{
  "schemaVersion": 1,
  "contentVersion": "desperanza-activities-v0",
  "activities": [
    {
      "id": "hub-arc-paperwork",
      "displayName": "A.R.C. paperwork queue",
      "context": {
        "kind": "HUB",
        "hubPlaceId": "handler-certification-office"
      },
      "eligibility": {
        "traits": ["Brawler", "Cautious", "Gadgeteer", "Hoarder"],
        "gearNeeds": ["any"]
      },
      "duration": {
        "mode": "ticks",
        "tickSeconds": 60,
        "minTicks": 3,
        "maxTicks": 3
      },
      "weight": 12,
      "cooldownTicks": 6,
      "isFallback": false,
      "stages": [
        {
          "id": "taking-a-number",
          "caption": "Taking a number from the wrong wall",
          "progressFromPermille": 0,
          "progressToPermille": 333,
          "lines": [
            {
              "id": "paperwork-number-lower",
              "text": "I take a number. It is lower than the one called before mine.",
              "family": "paperwork-number",
              "weight": 10,
              "tags": ["bureaucracy", "queue"]
            },
            {
              "id": "paperwork-filing-cabinet",
              "text": "The queue moves once. The filing cabinet moves twice.",
              "family": "paperwork-motion",
              "weight": 10,
              "tags": ["bureaucracy", "queue"]
            },
            {
              "id": "paperwork-unit-form",
              "text": "My A.R.C. release form asks which A.R.C. unit. That seems like its department.",
              "family": "paperwork-form",
              "weight": 10,
              "tags": ["arc-acronym", "bureaucracy"]
            },
            {
              "id": "paperwork-clipboard",
              "text": "I wait behind a clipboard with seniority over everyone present.",
              "family": "paperwork-object",
              "weight": 10,
              "tags": ["bureaucracy", "queue"]
            },
            {
              "id": "paperwork-future-condition",
              "text": "The hatch clerk staples a future condition to my present paperwork.",
              "family": "paperwork-form",
              "weight": 10,
              "tags": ["bureaucracy", "hatch"]
            }
          ],
          "effects": []
        },
        {
          "id": "proving-identity",
          "caption": "Proving the Raider is the Raider",
          "progressFromPermille": 333,
          "progressToPermille": 667,
          "lines": [
            {
              "id": "paperwork-thumbprint",
              "text": "The thumbprint scanner recognizes the dust on my thumb. Identity work is becoming specific.",
              "family": "paperwork-identity",
              "weight": 10,
              "tags": ["bureaucracy", "equipment"]
            },
            {
              "id": "paperwork-callsign",
              "text": "My callsign passes review. My handwriting is referred to committee.",
              "family": "paperwork-identity",
              "weight": 10,
              "tags": ["bureaucracy", "identity"]
            },
            {
              "id": "paperwork-return-box",
              "text": "I check the box for expected return. The clerk circles the word as a hopeful act.",
              "family": "paperwork-form",
              "weight": 10,
              "tags": ["bureaucracy", "extraction"]
            },
            {
              "id": "paperwork-backpack-question",
              "text": "The form asks what my Backpack contains. I request a narrower definition of today.",
              "family": "paperwork-backpack",
              "weight": 10,
              "tags": ["bureaucracy", "backpack"]
            },
            {
              "id": "paperwork-signature",
              "text": "I sign the liability paragraph. My signature looks less liable than I expected.",
              "family": "paperwork-form",
              "weight": 10,
              "tags": ["bureaucracy", "signature"]
            }
          ],
          "effects": []
        },
        {
          "id": "receiving-stamp",
          "caption": "Receiving a stamp with conditions",
          "progressFromPermille": 667,
          "progressToPermille": 1000,
          "lines": [
            {
              "id": "paperwork-final-stamp",
              "text": "I receive the final stamp. It says approved in a tone that expects a correction.",
              "family": "paperwork-stamp",
              "weight": 10,
              "tags": ["bureaucracy", "stamp"]
            },
            {
              "id": "paperwork-carbon-copy",
              "text": "The clerk keeps the carbon copy. The carbon appears to have drafted a complaint.",
              "family": "paperwork-object",
              "weight": 10,
              "tags": ["bureaucracy", "paper"]
            },
            {
              "id": "paperwork-window-closes",
              "text": "The claims window closes for maintenance while holding my completed form.",
              "family": "paperwork-window",
              "weight": 10,
              "tags": ["bureaucracy", "window"]
            },
            {
              "id": "paperwork-arc-initials",
              "text": "The last initials belong to an A.R.C. unit. Administration has diversified.",
              "family": "paperwork-arc",
              "weight": 10,
              "tags": ["arc-acronym", "bureaucracy"]
            },
            {
              "id": "paperwork-outcome-pending",
              "text": "My form is finished. The process has asked me not to describe that as resolved.",
              "family": "paperwork-form",
              "weight": 10,
              "tags": ["bureaucracy", "queue"]
            }
          ],
          "effects": []
        }
      ],
      "outcomes": {
        "completed": {
          "lines": [
            {
              "id": "paperwork-complete-stamp",
              "text": "The queue releases me with a stamped form and no confidence boost.",
              "family": "paperwork-complete",
              "weight": 10,
              "tags": ["bureaucracy", "completion"]
            },
            {
              "id": "paperwork-complete-folder",
              "text": "I leave the queue with one folder. The folder looks more qualified.",
              "family": "paperwork-complete",
              "weight": 10,
              "tags": ["bureaucracy", "paper"]
            },
            {
              "id": "paperwork-complete-copy",
              "text": "The clerk gives me a copy. The copy is clearly the preferred person.",
              "family": "paperwork-complete",
              "weight": 10,
              "tags": ["bureaucracy", "paper"]
            },
            {
              "id": "paperwork-complete-window",
              "text": "The next window accepts my form. The first window retains the memory.",
              "family": "paperwork-complete",
              "weight": 10,
              "tags": ["bureaucracy", "window"]
            },
            {
              "id": "paperwork-complete-queue",
              "text": "I finish the queue. The queue files a request to remain open.",
              "family": "paperwork-complete",
              "weight": 10,
              "tags": ["bureaucracy", "queue"]
            }
          ],
          "transitionPolicy": "presentation-only-complete"
        },
        "interrupted": [
          {
            "reason": "raid-admission",
            "outcome": {
              "lines": [
                {
                  "id": "paperwork-interrupted-pod",
                  "text": "The gate calls my pod. The paperwork and I agree to separate.",
                  "family": "paperwork-interrupted",
                  "weight": 10,
                  "tags": ["admission", "bureaucracy"]
                },
                {
                  "id": "paperwork-interrupted-stamp",
                  "text": "Admission interrupts the queue. The stamp remains confident.",
                  "family": "paperwork-interrupted",
                  "weight": 10,
                  "tags": ["admission", "stamp"]
                },
                {
                  "id": "paperwork-interrupted-folder",
                  "text": "I leave the folder mid-signature. It is now the most organized loose end.",
                  "family": "paperwork-interrupted",
                  "weight": 10,
                  "tags": ["admission", "paper"]
                },
                {
                  "id": "paperwork-interrupted-clerk",
                  "text": "The clerk marks me deployed. The pen does not endorse the schedule.",
                  "family": "paperwork-interrupted",
                  "weight": 10,
                  "tags": ["admission", "bureaucracy"]
                },
                {
                  "id": "paperwork-interrupted-gate",
                  "text": "The gate wins the argument with the queue. This is its established process.",
                  "family": "paperwork-interrupted",
                  "weight": 10,
                  "tags": ["admission", "gate"]
                }
              ],
              "transitionPolicy": "none"
            }
          }
        ]
      }
    }
  ]
}
```

## 3. Selection model

### 3.1 Eligibility order

Build one immutable snapshot with the Raider's:

- exact context and subphase;
- Hub place or `WorldId`/`MapId`/`ZoneId`/`LocationId`;
- committed trait, Condition/Credits bands and gear needs;
- current authoritative activity/errand identity;
- deadline stage and remaining authoritative time;
- recent line and family history.

Selection proceeds in this exact order:

1. filter the exact context;
2. filter map/zone/location/place tags;
3. filter phase, Condition, Credits, gear and deadline bands;
4. apply cooldown and minimum remaining-time guards;
5. exclude lines used in the last 30 visible entries;
6. exclude families used in the last 5 selected lines;
7. make the stable weighted choice;
8. use the pinned fallback for only that context if no normal candidate
   remains.

If a context has no legal fallback, fail content validation/startup rather
than draw from another context.

### 3.2 Deterministic stream

The presentation roll uses a stable key:

```text
activity-v1:{hub-stay-or-world}:{raider}:{run-ordinal}:{choice-kind}
```

Display-only selection must use a presentation stream and never consume
gameplay RNG. An effect-bearing run must persist its policy/roll result before
commit and use a separate gameplay stream. Reconnect, polling and retry never
reroll.

Weights, chance and magnitude bands remain server-only authoring data. None is
projected to players.

### 3.3 No-repeat and cooldowns

- Exact normalized line: excluded for the last 30 visible Diary entries.
- Narrative family: excluded for the last 5 selected lines.
- If the line pool is exhausted, reuse the least-recent eligible line; never
  invent a line or switch context.
- Activity and place cooldowns are persisted from committed
  completion/interruption, not browser state.
- All activity families participate in the same per-Raider repetition
  governor.

### 3.4 Deadline-aware copy

Raid activities may use `deadlineStageMin`/`deadlineStageMax` to prefer
ordinary, cautious or urgent presentation. Sky clear -> Siren testing ->
Warheads warming -> Inbound can bias staged copy, but ACTIVITY-1c cannot change
route, extraction intent, encounter, deadline or settlement.

## 4. Effect execution and exactly-once settlement

### 4.1 Commit pipeline

```text
due server deadline
  -> transition/terminal guard
  -> persisted activity run
  -> lastSettledTick check
  -> JSON policy/bounds validation
  -> existing Condition/economy/opportunity/ledger path
  -> source-keyed event and tick marker
  -> factual line
  -> one transaction
```

The tick key is:

```text
activity-tick:{runId}:{tickOrdinal}
```

Repeated scheduler, retry or startup recovery returns the committed marker
instead of invoking the policy again.

Effects call only existing owners:

- damage/heal -> existing in-raid Condition, shield and supply pipeline;
  Hub healing remains blocked as described in section 2.3;
- loot -> finite opportunity/reward allocation;
- Credits spend/purchase -> autonomous economy, finite stock and ledger;
- signalHook -> existing Signal eligibility/action path.

No success line is emitted before the effect transaction commits.

### 4.2 Interruption precedence

At one timestamp, process:

1. existing successful extraction terminal transition;
2. existing KO/Downed terminal transition;
3. The Courtesy Flash/world deadline;
4. raid admission ending a Hub run;
5. an encounter interruption only if current rules already create one;
6. normal completion.

An effect due at or after terminal settlement is skipped with an explicit
interruption fact. It cannot damage, heal, spend or award after settlement.

### 4.3 Migration and parity

| Slice | S6-1 hash | Narration fingerprints | Rules version |
|---|---|---|---|
| ACTIVITY-1a schema/loader off | unchanged | unchanged | unchanged |
| ACTIVITY-1b display-only Hub | unchanged | intentional change after approved content | unchanged |
| ACTIVITY-1c display-only RAID/EXTRACTING | unchanged if all outputs stay byte-identical | intentional change | unchanged |
| ACTIVITY-1d effect-bearing, **GAMEPLAY** | old/new hash and byte size disclosed | intentional change | new rules version |
| ACTIVITY-1e new approved small effects, **GAMEPLAY** | matched comparison and hash disclosure | intentional change | new rules version |
| ACTIVITY-KO, **GAMEPLAY** | old/new hash and byte size disclosed | intentional change | new rules version |

## 5. Presentation plan

### 5.1 `ActivityView`

Extend `Now` with an owner-safe view:

```text
header
stageCaption
contextLabel
progressPercent       // floor-quantized to a multiple of 5
stageIndex
stageCount
startedAt
endsAt
```

Normal UI omits run/thread/item IDs, weights, chance, raw magnitudes, hidden
eligibility, exact server ticks and private cooldown history.

The strip order is:

1. `Now`;
2. activity header;
3. changing stage caption;
4. 5%-step progress bar;
5. plain phase elapsed/remaining copy.

The browser may animate only from accepted server value A to B. It never
advances the underlying percentage from local time.

Stage captions may change on every server-confirmed activity tick. Those
caption updates are visible only in Now; they do not create one Diary row per
tick.

### 5.2 Activity Diary cadence

The existing `MaybeQuietCap` path uses a 180-second Home cap and a 240-second
non-Home hard cap, followed by 360-600 seconds between filler lines. The
staged-activity Diary cadence deliberately replaces that filler owner while a
staged activity is active; it does not run beside it.

An activity start line is committed immediately, so it satisfies the initial
silence need. While that activity remains active, `MaybeQuietCap` must yield no
row for the same Handler: the activity pacing owner alone schedules the next
ordinary Diary line 6-10 minutes after the previous visible activity line.
Committed effects, completion and interruption are immediate exceptions that
reset the activity pacing clock. Stage-caption changes are presentation-only
and do not create Diary rows or reset that clock. Medical Wing uses the narrower
approved 6-9 minute window with a 10-minute safety deadline.

When an activity completes or is interrupted, its final line becomes the
`lastVisibleAt` value used by the next owner. The previous `nextQuietAt`
deadline is discarded; ordinary quiet filler may resume only after the
configured 360-600 second gap from that final line. There must be no stale
pre-activity timer, duplicate quiet row or competing Home/raid filler row.
ACTIVITY-1b/c tests must cover a Hub start, an in-progress 3-minute/5-minute
check, a committed-effect exception, completion, interruption and a
post-activity resume. They must also verify the Medical Wing 10-minute safety
deadline. This is an explicit presentation cadence/fingerprint change, not a
change to gameplay timing or outcomes.

In addition to the scheduled 6-10 minute release, one line is emitted for:

- activity start;
- every committed effect;
- completion or interruption.

Stage changes alone produce no Diary row. If a long line or thread update
changes in Now before the silence window, the current caption still updates
server-side without flooding Diary.

The 2-minute Hub guard is the deterministic boundary test for this rule: its
stage captions may change every tick, but the visible Diary gets at most three
entries (start, no more than one committed effect and completion or
interruption). The catalog linter rejects a two-minute-or-shorter Hub
definition that declares more than one possible committed effect.

### 5.3 Medical Wing UI

Home and Now show:

- `Carried to the Medical Wing`;
- `Desperanza Medical Wing`;
- the approved recovery timeout bar in 5% steps;
- `Discharge · [provisional 3 Signal]`;
- available/insufficient/inapplicable/already-recovered states.

During recovery there is no raid, trader, repair or loadout decision. The
Diary continues on the approved 6-9 minute cadence, within the 6-10 minute
activity rule, and all lines reflect being too weak to leave: IV drips, A.R.C.
forms, the ceiling and overheard Raiders. It has no mechanical effect.

### 5.4 Diary bucket mapping

| Context/effect | Bucket |
|---|---|
| Hub preparation/leisure | Hub |
| Raid ordinary/zone/extraction | Raids |
| Existing robot encounter | Fights |
| Existing committed loot outcome | Loot |
| Carried/Medical Wing | Hub |
| Discharge command receipt | Handler |

Bucket labels do not turn presentation lines into receipts. A failed effect
cannot appear as a successful loot, damage, heal or purchase story.

### 5.5 UI manifest and Playwright

Add fixtures at 390 and 1280 px for:

- short and long Hub header/caption;
- every extraction platform/tube stage;
- RAID zone caption with all four deadline labels;
- Medical Wing at 0%, 5%, 50% and 95%;
- Discharge available, insufficient, duplicate/pending and completed;
- expanded/collapsed panels and short/long Diary text.

Guards assert:

- no clipping or overlap;
- 52-character longest caption fits;
- hidden fields are absent from DOM text;
- progress changes only after a server revision;
- a tick can change the Now caption without adding a Diary row;
- a two-minute Hub fixture cannot exceed three Diary entries;
- reduced-motion and normal-motion consume the same value;
- a countdown-only update never completes an activity.

## 6. Starter Hub content

The six approved display-only Hub activity names are:

| Activity | Stage line counts | Phase A effect | Later GAMEPLAY scope |
|---|---:|---|---|
| Patching up at the Hub Medbay | 3 stages x 8 lines | none | Home healing blocked pending separate GAMEPLAY design and approval |
| Haggling at Coupon Barons | 4 x 8 lines | none | narrate one existing autonomous trade; no JSON item choice |
| Tinkering at Gear Weirdos | 4 x 5 lines | none | narrate one existing repair/equip; no free durability |
| A.R.C. paperwork queue | 3 x 5 lines; complete example above | none | none planned |
| Reading the rumor board | 3 x 5 lines | none | none planned |
| Waiting in the gate queue | 4 x 8 lines | none | none; admission/watchdog unchanged |

The content linter treats the 8-line minimum as a named approval for the
Medbay, Coupon Barons trader and gate-queue definitions; it is not an optional
style target. The complete five-line paperwork example remains valid because
that activity is covered by the ordinary 5-line schema minimum.

All content must:

- use A.R.C. with periods;
- be original, deadpan and concrete;
- use first-person Raider voice, usually present tense;
- stay at one beat and no more than about 25 words;
- use `Credits (cr)`, `Condition`, `Backpack`, `Stash`, `Knocked out`,
  `Extraction` and `A.R.C. unit`;
- avoid claiming an item, heal, repair, transaction, rescue or other Raider
  without the corresponding committed fact;
- pass legal/tone review and the raw-`ARC`/duplicate/length lints.

The draft takes only concepts from the read-only AFK-original content at
revision `f62d088a41da951a1fbe9ed7215d2957a933ce50`, specifically
`src/content/hub_events.json`, `prep_events.json` and
`knocked_out_events.json`. It imports no legacy line, effect, weight,
condition, tick or balance.

### RAID and EXTRACTING starters

- RAID definitions are tagged to `desperanza-surface-route-v1`, zone and exact
  location, and use `{zoneName}`/`{locationName}` only when validated.
- Examples: a Market stall sweep, Salvage Yard shelter check and Service Depot
  ridge scout; each is display-only unless separately approved.
- Extraction `platform` has tense, deadline-aware stages tied to current
  60-second arrival and 30-second boarding state.
- Extraction `tube` has a fixed one-minute display/narration run, no effects,
  then starts normal Hub presentation without changing settlement or timing.

## 7. Robot encounter readiness

A later robot encounter fits the schema without moving combat authority into
JSON:

1. The existing server opens shared robot HP and participant state.
2. The adapter selects one RAID definition matching map, zone and exact
   location.
3. Each authoritative five-second round advances the display stage.
4. The existing pinned attack catalog chooses the attack and value.
5. Existing shield/Condition/supply and contribution paths commit damage.
6. A round receipt records attack name, capped contributions, owner-private
   effect, robot HP transition and participants.
7. JSON supplies only approved captions/lines.

Example stages:

- `Contact`: `Roomba Prime files an objection.`
- `Exchange`: `Trading arguments at five-second intervals.`
- `Receipt`: `The robot and the paperwork disagree with measurable force.`

An encounter's progress denominator is `server-owned` and resolves from round
state, not a guessed duration. The schema cannot set robot HP, attack damage,
rounds, participants, target, cargo or outcome. No encounter implementation is
part of ACTIVITY-1.

## 8. Slice breakdown and verification

| Slice | Scope | Label | Test tier | Expected impact |
|---|---|---|---|---|
| `ACTIVITY-1a` | strict schema, loader, content linter, verifier hook, feature off | Infrastructure | Fast first, Full if verifier classification requires | no gameplay, hash or fingerprint change |
| `ACTIVITY-1b` | staged display-only Hub preparation/leisure | Presentation | Full + web | S6-1 unchanged; intentional narration fingerprint change |
| `EXTRACT-RECIPIENT-1` | fix extraction recipient/co-presence truth and projections before any ACTIVITY-1c copy treats recipients as platform participants | Contract correction | Full + shared-world projection tests | disclose any changed event/projection fingerprints; verify before 1c |
| `ACTIVITY-1c` | staged display-only RAID, platform and tube | Presentation | Full + 390/1280 Playwright | S6-1 unchanged only if timing/outcomes stay byte-identical; narration fingerprints change |
| `ACTIVITY-1d` | bounded existing server effects behind feature gate; Hub Medbay healing excluded pending separate design and approval | **GAMEPLAY** | Full + SQL crash/retry + balance | hash, rules version and narration fingerprints change with disclosure |
| `ACTIVITY-1e` | designer-approved list of small new effect policies, for example found Credits or minor state bumps, each hard-bounded and separately sim-measured | **GAMEPLAY** | Full + policy-by-policy matched sim | no runtime JSON invention; hash/rules/fingerprint impact disclosed per approved policy |
| `ACTIVITY-KO-0` | simulation and decision gate | **GAMEPLAY MEASUREMENT** | Full measurement | no served change |
| `ACTIVITY-KO-1` | carry, Medical Wing, timeout, UI and Discharge | **GAMEPLAY** | Full + SQL integration + two sessions | hash, rules version and narration fingerprints change; migration/recovery documented |

`EXTRACT-RECIPIENT-1` merged through PR #59, so the old ACTIVITY-1c block no
longer applies. Any ACTIVITY-1c implementation still requires its own slice
authorization.

ACTIVITY-1e is not a generic effect escape hatch. A policy must be named by the
designer, implemented in server C#, assigned its own per-tick/per-run ceilings,
and approved after a matched simulation before JSON may reference it. The JSON
effect-policy enum remains a whitelist; authors cannot add `foundCredits`,
`minorBump` or any other policy by editing data alone.

### 8.1 ACTIVITY-KO simulator matrix

Before `ACTIVITY-KO-1`, run a matched 24-hour simulation for all nine core arms
and record cumulative measurements at exactly 4h, 8h and 24h. All arms use:

- fixed seed set 1-64;
- two Raiders per seed, for 128 Raider runs per arm, profile and horizon;
- one world and pinned identities/trader seed/IDs per seed, five-second
  scheduling and the current recurring autonomous economy;
- `TraitSeed = seed` for `raider-one` and `seed + 1` for `raider-two`; this
  gives 32 Raider runs of each Cautious, Hoarder, Brawler and Gadgeteer trait
  per arm/profile;
- the current served Arm 3 rules, no Signal economy nudge other than the
  named historical Revive/Discharge action, and the same unattended baseline inputs;
- fresh deterministic state for each profile, not a continuation of another
  arm.

Each matched 24h run supplies the 4h and 8h cumulative frames; the harness must
also emit the separate `[0,4)`, `[4,8)` and `[8,24)` windows so the 4h lockout
is not compared only through a 24h extrapolation. For rates such as raids/day
and Credits/day, report both raw totals and the normalized per-24h value at
every cumulative checkpoint. The 4h, 8h and 24h timeout values are therefore
compared on the same seed, trait, starting-state and scheduler protocol.

| Timeout | Historical Revive policy (future name: Discharge) | Notes |
|---:|---|---|
| 24 h | no Revive | unattended natural timeout |
| 24 h | 3 Signal when affordable | lower-cost Revive arm |
| 24 h | 5 Signal when affordable | higher-cost Revive arm |
| 8 h | no Revive | unattended natural timeout |
| 8 h | 3 Signal when affordable | lower-cost Revive arm |
| 8 h | 5 Signal when affordable | higher-cost Revive arm |
| 4 h | no Revive | unattended natural timeout |
| 4 h | 3 Signal when affordable | lower-cost Revive arm |
| 4 h | 5 Signal when affordable | higher-cost Revive arm |

For each 3-Signal and 5-Signal historical Revive arm, rerun the full 64-seed/128-Raider
cohort for five Handler request profiles: one attempt at KO, or at 2h, 6h or
12h after KO, or never. A request is a single explicit attempt in that profile:
insufficient Signal is rejected, is not debt and does not implicitly retry.
This preserves the nine core timeout/cost arms while adding a reproducible
timing sensitivity check. The no-Revive arm supplies the unattended control
for the `never` profile.

Required report:

- raids/day, with raw raids and normalized rates at 4h, 8h and 24h;
- Credits/day and net assets/day at the same checkpoints;
- idle hours/day, separated into Home, Medical Wing and raid-free time;
- Signal balance immediately before and after a successful historical Revive/Discharge;
- successful historical Revive/Discharge rate, insufficient-Signal rate and time to affordability;
- KO-to-next-raid delay;
- trades, repairs and supplies used per day;
- extraction/KO rates by danger and trait;
- 5%/50%/95% distributions, not means alone.

The result must retain per-seed, per-trait, per-profile and per-checkpoint
values as simulation evidence. Aggregate comparisons alone are insufficient to
hide a trait-specific or request-timing regression.

Use an overlay against identical authoritative gameplay for the first
comparison, then rerun the actual KO implementation against the baseline if
approved. The timeout and cost remain undecided until all timeout/cost results
are reviewed.

### 8.2 Discharge proposal and Signal economics

- Historical cost candidates: **3 Signal or 5 Signal**, measured by the
  nine-arm sim. Current approved direction is a provisional **3 Signal**
  Discharge.
- Regeneration: the implemented rate is 1 Signal per 60 minutes.
- Recovery cost: 3 and 5 Signal equal three and five hours of natural
  regeneration, subject to the current 9-Signal cap and balance at KO time.
- No Credit cost and no item consumption.
- Availability: owner, gameplay-authorized account, `KNOCKED_OUT/medical-wing`,
  the approved cost and not already discharged/recovered.
- Cooldown: none beyond one completed action per recovery instance.
- Same `commandId`: replay original result.
- Different command after apply: `already_recovered`.
- Insufficient Signal: reject before debit or transition.
- Insufficient and timeout replay: replay the original bounded rejection reason without
  debit or a second transition.
- Transaction: Signal debit, command receipt, recovery transition and journal
  fact commit together and are restart-safe.

At 5 Signal, an unattended Handler may be unable to Discharge when the current
3-Signal starting balance is unchanged; at 3 Signal the immediate affordability
is materially different. The sim must report actual affordability, balance
immediately before/after Discharge, throughput and Signal recovery across both
cost candidates rather than assume the Raider starts with 5 or 9 Signal.

### 8.3 Medical Wing cadence and effects

The 6-9 minute Medical Wing Diary cadence is approved for planning. The lines:

- never claim the Raider leaves the wing;
- stay on IV drips, A.R.C. get-well forms, staring at the ceiling and
  overhearing other Raiders;
- have no Credits, inventory, HP, Mood, trader or readiness effect;
- continue through an absent Handler;
- remain exclusively owned by the staged-activity pacing lane until recovery
  completes, so the legacy Home quiet cap cannot emit competing medical
  filler;
- use the normal 10-minute hard-silence safeguard only if the selected
  6-9 minute line is delayed, then resume Hub pacing from the recovery line.

## 9. Risks and designer decisions

### Risks

1. The authoritative adapter must not become a second activity engine.
2. Current raid, preparation and Home visit states differ and must share one
   transaction boundary rather than one composite timer.
3. The original design describes Downed + Extracting overlap, while current
   runtime uses one terminal activity. ACTIVITY-1 must not silently implement
   the overlap.
4. Existing extraction-recipient projection can be broader than exact
   co-presence. A world-visible recipient must not be narrated as an
   extraction-platform participant. `EXTRACT-RECIPIENT-1` merged through PR
   #59 and satisfied that prerequisite.
5. Data-driven effects can become an economy or balance channel unless every
   policy is whitelisted and hard-bounded.
6. Narration can become stale between selection and delivery; success copy must
   revalidate the committed source.
7. Content enablement can change narration fingerprints while gameplay parity
   remains unchanged. Disclose and approve it.
8. Historical simulation showed that a 24-hour KO lockout drastically reduced
   raids and Credits. ACTIVITY-KO-1 implements the 1-hour arm; the
   2027-01-01 ruling accepts its replay-safe 46-raids/day at-KO result,
   matching KO-0b.
9. Active runs need stable content-version references. Removing an ID or
   changing fixed tube duration is not a harmless edit.
10. ACTIVITY-1e could become an unreviewed effect channel unless each new
    policy has its own designer approval, server implementation, ceiling and
    matched simulation.
11. A.R.C. spelling and legal/tone requirements need automated lint plus human
    review; schema alone cannot enforce them.

### Decision status after designer review

| Decision | Status |
|---|---|
| Wrap/adapter architecture | Approved for ACTIVITY-1a-c |
| One-minute tube mapping, no added duration | Approved |
| Platform interruption only by currently legal encounter | Approved |
| Section 2.3 ACTIVITY-1d effect ceiling | Approved |
| Medbay healing only through existing medical consumption | Conditional ruling; Home healing blocked pending separate GAMEPLAY design and approval |
| Exact `LocationId` eligibility; `ZoneId` copy-only | Approved |
| Six starter names and 8-line Medbay/trader/gate quotas | Approved |
| `EXTRACT-RECIPIENT-1` before ACTIVITY-1c | Historical prerequisite satisfied through PR #59 |
| Medical Wing timeout | 1-hour implementation; natural timeout wins exact ties |
| Discharge cost | 3 Signal, implemented once per recovery |
| ACTIVITY-1e policy list and individual ceilings | Deferred to a future GAMEPLAY design decision |

## Documentation validation and stop

This plan document is the stop point. After review, the first implementation
plan must create:

- an embedded schema and strict loader;
- a build-time/startup linter;
- deterministic selection and replay tests;
- owner-safe presentation fixtures;
- the 390/1280 UI guard;
- the ACTIVITY-KO overlay simulation before any Medical Wing runtime work.

No commit, push, migration, deployment or service restart is implied by the
design content.
