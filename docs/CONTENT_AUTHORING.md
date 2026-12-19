# Activity content authoring

This guide is the safe path for adding effect-free staged activities. It covers
the JSON that `/afk-content` may author; gameplay, timing, loader, selector,
schema and presentation code remain separate implementation work.

## Where content lives

The checked-in activity schema is
[`server/AFKRaiders.Server/Content/Activities/activity-definition.schema.json`](../server/AFKRaiders.Server/Content/Activities/activity-definition.schema.json).
The Hub catalog currently loaded by the server is
[`server/AFKRaiders.Server/Content/Activities/hub/hub-arc-paperwork.json`](../server/AFKRaiders.Server/Content/Activities/hub/hub-arc-paperwork.json).

Add new Hub activity definitions to that catalog unless a separately approved
loader slice says otherwise. The linter validates every JSON catalog under
`Content/Activities`, but the current server loads only the bundled catalog
above. A lint-pass alone does not mean a standalone file is live.

All IDs use lowercase kebab-case with optional dot separators. Keep a stable
prefix for the activity, then reuse it for its stages and lines.

## The catalog in plain words

The root object has exactly these fields:

| Field | Meaning |
| --- | --- |
| `schemaVersion` | Fixed at `1`; it is the JSON contract version. |
| `contentVersion` | A lowercase hyphenated version for the whole bundled catalog. Bump it when runtime activity text or selection choices intentionally change. |
| `activities` | One or more complete activity definitions. |

Each activity has:

| Field | Meaning |
| --- | --- |
| `id` | Stable unique key used by deterministic selection and saved runs. |
| `displayName` | The 4-36 character header shown in `Now`. |
| `context` | Exact eligibility scope. Use existing values; do not invent a place, map, zone, location or subphase. |
| `eligibility` | Optional Condition, Credits, trait, gear-need and deadline-stage filters. Use `{"gearNeeds":["any"]}` for general effect-free Hub content. |
| `duration` | For current Hub content, `{"mode":"server-owned","deadline":"current-activity"}`. JSON never creates another timer. |
| `weight` | Relative activity selection weight, from 1 to 1000. It changes selection, not gameplay outcomes. |
| `cooldownTicks` | A 0-10000 presentation-only cooldown key. |
| `isFallback` | Reserve this for the one fallback required for an exact context. A normal additional activity is `false` if that context already has a fallback. |
| `stages` | Ordered 0-1000 progress spans with captions and line pools. |
| `outcomes.completed` | One completion line pool and `presentation-only-complete`. |
| `outcomes.interrupted` | At least one interruption line pool. Hub content uses `raid-admission` and transition policy `none`. |

Each stage contains:

- `id`: a unique stable stage ID;
- `caption`: the changing `Now` caption, 4-52 characters;
- `progressFromPermille` and `progressToPermille`: contiguous integer spans
  starting at 0 and ending at 1000;
- `lines`: at least five alternatives, or eight for the named Medbay, trader and
  gate-queue starter activities;
- `effects`: always `[]` for content-kit authoring.

Each line contains a unique `id`, player-facing `text`, reusable `family`,
numeric `weight`, and descriptive `tags`. Families help recency avoid returning
the same joke shape; tags are metadata only and do not select a zone or grant an
ability.

## Limits enforced by the linter

- Activity names: 4-36 single-line characters.
- Stage captions: 4-52 single-line characters and the 390px width estimate.
- Line text: 8-180 characters, one line, at most 25 words, one or two
  sentences.
- Pools: at least five lines per stage and outcome. The existing
  `hub-medbay-patch-up`, `hub-trader-haggling` and `hub-gate-queue`
  definitions require eight per pool.
- IDs: unique, lowercase and no more than 96 characters.
- Line text: globally unique within the loaded catalog after whitespace,
  case and Unicode normalization.
- First-person: every line must contain Raider first-person wording such as
  `I`, `I'm`, `my`, `me` or `mine`.
- `A.R.C.`: use the periods. Raw `ARC` is rejected.
- Slots: only RAID copy may use `{zoneName}` or `{locationName}`; Hub copy uses
  no slots.
- Effects: authoring content must keep every stage's `effects` empty.
- Fallbacks: exactly one fallback must exist for each exact selectable
  context in the bundled catalog.

The linter also rejects system wording that sounds like implementation
reporting, including `event`, `tick`, `roll`, `status`, `HP`, `ETA`, `numbers`,
`committed`, `resolved`, `loot table`, `success` and similar terms.

## Voice and factual rules

- Write deadpan, absurd and affectionate first-person Raider copy.
- Keep consequence before joke. The stage is presentation; it must not promise
  a trade, repair, heal, item, Credit, Signal, Condition or readiness change.
- Use one physical joke or bureaucratic contrast rather than stacking clauses.
- Do not imply another actual Raider, a repair, treatment or vending purchase
  unless an existing committed event records it.
- Use approved Desperanza/AFK names. Do not copy exact source prose, source
  factions, branding, screenshots or source-wiki text.
- Keep `A.R.C.` distinct from the AFK activity: `Aggressively Roaming Chassis`.
- Zone tags are authored presentation metadata, not participation. Exact
  location, ownership and shared-event recipients remain server facts.

Read the [lore index](lore/README.md), [legal guardrails](lore/content-guidelines/LEGAL_GUARDRAILS.md),
[tone guide](lore/content-guidelines/TONE_VOICE.md) and relevant entity pages
before drafting recurring names or themes.

## Context and tag choices

Use exactly one context per activity:

| Context | Fields |
| --- | --- |
| Hub | `{"kind":"HUB","hubPlaceId":"<existing Hub place>"}` |
| Raid | `{"kind":"RAID","mapId":"...","zoneIds":[...],"locationIds":[...]}` |
| Extracting | `{"kind":"EXTRACTING","subphase":"platform"}` or `"tube"` |
| Knocked out | `{"kind":"KNOCKED_OUT","subphase":"carried"}` or `"medical-wing"` |

Current `/afk-content` work is Hub-only. A Hub theme may use these existing
place IDs, but the place must match how the coordinator maps the existing Hub
visit:

`medbay`, `coupon-barons`, `gear-weirdos`,
`handler-certification-office`, `rumor-board` and `gate-queue`.

Use `tags` for descriptive line retrieval such as `vending`, `locker`,
`inspection`, `paperwork` or `no-effect`. Tags use lowercase hyphenated words;
they do not override `context`.

## Worked minimal example

This effect-free activity is structurally complete with the minimum pools. It
would use `isFallback: false` when another fallback already exists at
`gear-weirdos`.

```json
{
  "id": "hub-gear-locker-example",
  "displayName": "Locker inspection",
  "context": { "kind": "HUB", "hubPlaceId": "gear-weirdos" },
  "eligibility": { "gearNeeds": ["any"] },
  "duration": { "mode": "server-owned", "deadline": "current-activity" },
  "weight": 10,
  "cooldownTicks": 6,
  "isFallback": false,
  "stages": [
    {
      "id": "example-locker-open",
      "caption": "Inspecting the locker label",
      "progressFromPermille": 0,
      "progressToPermille": 1000,
      "lines": [
        { "id": "example-label-1", "text": "I read the locker label. The label has revised its account of my belongings.", "family": "example-locker-label", "weight": 10, "tags": ["locker", "label"] },
        { "id": "example-label-2", "text": "I inspect the hinge before the hinge requests formal notice.", "family": "example-locker-hinge", "weight": 10, "tags": ["locker", "hinge"] },
        { "id": "example-label-3", "text": "I count the empty hooks. Each hook claims independent storage.", "family": "example-locker-count", "weight": 10, "tags": ["locker", "inventory"] },
        { "id": "example-label-4", "text": "I check the latch. It remains undecided about access.", "family": "example-locker-latch", "weight": 10, "tags": ["locker", "latch"] },
        { "id": "example-label-5", "text": "I face the shelf. The shelf offers no new custody opinion.", "family": "example-locker-shelf", "weight": 10, "tags": ["locker", "no-effect"] }
      ],
      "effects": []
    }
  ],
  "outcomes": {
    "completed": {
      "lines": [
        { "id": "example-complete-1", "text": "I finish the inspection with the contents unchanged.", "family": "example-locker-complete", "weight": 10, "tags": ["locker", "completion"] },
        { "id": "example-complete-2", "text": "I close the locker. The label remains open to interpretation.", "family": "example-locker-complete", "weight": 10, "tags": ["locker", "label"] },
        { "id": "example-complete-3", "text": "I leave the latch where I found it. This is a complete result.", "family": "example-locker-complete", "weight": 10, "tags": ["locker", "no-effect"] },
        { "id": "example-complete-4", "text": "I end the check without moving, finding or claiming anything.", "family": "example-locker-complete", "weight": 10, "tags": ["locker", "no-effect"] },
        { "id": "example-complete-5", "text": "I step away from the locker with the inspection concluded.", "family": "example-locker-complete", "weight": 10, "tags": ["locker", "completion"] }
      ],
      "transitionPolicy": "presentation-only-complete"
    },
    "interrupted": [
      {
        "reason": "raid-admission",
        "outcome": {
          "lines": [
            { "id": "example-interrupt-1", "text": "I leave the locker check when admission begins. The latch stays unresolved.", "family": "example-locker-interrupted", "weight": 10, "tags": ["locker", "admission"] },
            { "id": "example-interrupt-2", "text": "I close the door for departure. The shelf records no custody change.", "family": "example-locker-interrupted", "weight": 10, "tags": ["locker", "admission"] },
            { "id": "example-interrupt-3", "text": "I abandon the inspection at the gate call. Nothing follows me out.", "family": "example-locker-interrupted", "weight": 10, "tags": ["locker", "admission"] },
            { "id": "example-interrupt-4", "text": "I return the label to its hook before deployment.", "family": "example-locker-interrupted", "weight": 10, "tags": ["locker", "label"] },
            { "id": "example-interrupt-5", "text": "I stop the inspection. The locker keeps its existing account.", "family": "example-locker-interrupted", "weight": 10, "tags": ["locker", "no-effect"] }
          ],
          "transitionPolicy": "none"
        }
      }
    ]
  }
}
```

## Common lint errors and fixes

| Linter message | Fix |
| --- | --- |
| `duplicates ID` | Prefix every activity/stage/line ID; never reuse an ID from another line or file. |
| `duplicates normalized line text` | Rewrite the sentence; changing case, punctuation or leading spaces does not make it unique. |
| `must use first-person Raider voice` | Add a truthful `I` or `my` observation without inventing an outcome. |
| `contains forbidden system wording` | Replace implementation language with in-world physical or procedural copy. |
| `one or two sentences` | Remove an extra sentence or split an overstuffed line into another alternative. |
| `exceeds 25 words` / `text must be 8-180 characters` | Shorten to one strong observation and one contrast. |
| `does not fit the 390px Now-strip width` | Shorten the caption or replace wide capital-heavy words. |
| `progress spans must be ordered and contiguous` | Start at 0, make each new stage begin at the prior end, and finish at 1000. |
| `requires exactly one fallback activity` | Mark the existing context's established fallback true and all alternatives false. |
| `is effect-bearing while the GAMEPLAY gate is off` | Replace the effect object with `[]`; do not invent a `none` gameplay effect. |
| `invalid HUB reference` | Use an existing Hub place ID from this guide; do not create a place in content. |
| `RAID slots outside RAID context` | Remove `{zoneName}` or `{locationName}` from Hub copy. |
| unknown field or missing field | Match the closed schema exactly; do not add hidden metadata. |

## Validation loop

From the repository root, the JSON-only skill runs:

```powershell
node tools\validate-activity-content.mjs
```

The enclosing implementation slice then updates the bundled activity-count and
fingerprint expectations and runs the coordinated checks:

```powershell
node --test tools\validate-activity-content.test.mjs
node tools\copilot\verify-change-set.mjs
```

For a pure catalog JSON change, the verifier selects Fast. Fast still runs the
activity linter and its fixture suite, plus the pinned Hub narration fingerprint
test and the narration compatibility test. Schema, loader, selector, domain or
other server-code changes are not content-only and select the broader checks.

When a normal non-fallback activity shares a context with an existing fallback,
give the new activity route-safe trait eligibility. The selector intentionally
prefers eligible normal candidates over fallbacks, so an always-eligible
addition would hide the old activity. Current Hub requests provide a primary
trait, `gearNeeds: ["any"]` and a remaining duration, but no Condition, Credits
or deadline stage. Keep `gearNeeds` at `any`; use only traits that actually
reach the chosen Hub place; and leave another routed trait eligible for the
fallback. Other filters require a separate runtime slice.

Current route boundaries are:

| Hub place | Traits that can reach the context |
| --- | --- |
| `handler-certification-office` | Any trait through settling coverage |
| `gear-weirdos` | Gadgeteer through trader upkeep or gear upkeep; Brawler through gear upkeep |
| `coupon-barons` | Hoarder through trader browsing |
| `medbay` | A trait meeting the conditional Rest candidate |
| `rumor-board` | Any trait through the departure-board visit |
| `gate-queue` | Any trait waiting for duty admission |

Keep selection tests for both old and new activities without forcing a
`StageId`, and include coordinator-level proof that real Hub routing supplies
the expected trait/context pair.
