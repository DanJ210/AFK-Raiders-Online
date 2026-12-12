# Seeded robot attack profiles — design only

Status: **proposal for review; no implementation is authorized**.

Current rules version: `desperanza-bal-4-arm3-econ3b-v1`.

The systems-alignment decision (2026-12-11) makes deterministic server-owned
robot attack selection the target direction for future incoming combat. Current
robots still use their fixed danger-profile raw damage per round. This
document defines the contract and measurement plan for a separately approved
implementation.

It does not add robot canon or runtime attacks. Existing AFK-original robot
identity comes from [robots.md](lore/entities/robots.md) and the reviewed
legacy `src/content/robots.json` reference. New player-facing attack names must
follow [LEGAL_GUARDRAILS.md](lore/content-guidelines/LEGAL_GUARDRAILS.md) and
[TONE_VOICE.md](lore/content-guidelines/TONE_VOICE.md), be added to versioned
content, and pass human review before loading.

## Frozen boundaries

- Outgoing damage remains weapon-only:
  weapon roll -> weapon multiplier -> deterministic rounding -> cap to shared
  remaining robot HP.
- Raider Level and future stats do not add outgoing raw damage.
- The current fixed incoming damage remains live until a separate rules slice
  is approved.
- One attack is selected for the shared robot round and then applied to every
  currently active participant. A per-participant target-selection, friendly
  fire, rescue, PvP, or stealth bonus is outside this proposal.
- Selection is deterministic C# server logic. AI, Handler intent, packet
  arrival, live model output, and browser time cannot select an attack.
- Existing shield, supply, Downed/KO, extraction, reward, and ownership rules do
  not move.
- The robot still attacks only if it survives the Raiders' current round.
  Killing damage has no retaliation.
- Exact one-round attack selection must not consume the gameplay stream in a
  way that changes other raid rolls.

## Conceptual profile

```json
{
  "schemaVersion": 1,
  "profileId": "robot-attack-profile-id",
  "robotId": "anxietick",
  "contentVersion": "reviewed-content-version",
  "attacks": [
    {
      "attackId": "reviewed-attack-id",
      "nameKey": "reviewed-narration-key",
      "weight": 1,
      "damageMin": 0,
      "damageMax": 0,
      "minimumRound": 1,
      "maximumRound": null,
      "minimumRemainingHealthPermille": 0,
      "maximumRemainingHealthPermille": 1000,
      "cooldownRounds": 0
    }
  ]
}
```

Field semantics:

- `weight`: an integer relative selection weight, not a public probability.
- `damageMin`/`damageMax`: authoritative raw damage before the existing
  defensive pipeline; equal values preserve a fixed attack.
- round/health filters define only eligibility for the committed shared round.
- `cooldownRounds` is profile metadata. If omitted from the first implementation,
  every legal attack remains independently eligible.
- `nameKey` must resolve through reviewed authored content. A missing key is a
  startup/validation failure, not a runtime fallback.

Zero is shown only to explain the schema. No current or future damage value is
approved by this document.

## Selection and replay

For each resolved combat round:

1. Build the legal attack list from one versioned profile.
2. Stable-order the list by reviewed catalog order, then `attackId`.
3. Select by a separate deterministic key:

   ```text
   robot-attack-v1
   + length-delimited RaidId
   + robot instance ID
   + round number
   ```

4. Roll the inclusive raw-damage value for the selected attack using a separate
   keyed roll. A weighted attack selection must not reuse or advance the weapon
   damage roll stream.
5. Validate the selected attack and record the exact `attackId`, selected
   weight-stream result, damage roll, raw damage, and profile/content version
   before mutating any Raider state.
6. Apply the same selected attack to every active participant at that due
   round. A retry or replay reads the recorded choice/roll instead of selecting
   again.

Late Raiders join the existing encounter and use its next due round. Raiders
Downed, KnockedOut, extracted, outside the location, or no longer in
`FightingRobot` are not attacked.

## Incoming damage pipeline

The selected attack replaces only the current fixed raw-damage source:

```text
selected attack -> rolled raw damage
  -> currently approved resilience/pre-shield modifiers
  -> shield mitigation, charge consumption and durability wear
  -> remaining damage to Condition
  -> autonomous healing/revive/Downed/KO rules
  -> owner-private factual receipts
```

The shared world event retains:

- robot/raid/round identity;
- attack ID and reviewed name;
- selected raw damage;
- actual active participants;
- shared remaining robot HP;
- no final retaliation on the killing round.

The owner-private event retains:

- charge/durability spent;
- shielded/raw Condition damage;
- supply use;
- revived/Downed/terminal state.

Narration must not claim dodging, targeting, a new vulnerability, rescue, or
an outcome that is not committed.

## First implementation ordering

### COMBAT-ATTACK-1A — Fixed-equivalent proof

Use one or more reviewed attack names per existing robot, but set each
attack's damage profile to the currently served fixed raw value.

Expected:

- combat selection and event receipt are proven;
- gameplay state, KO, healing, shield wear and outcomes remain byte-identical;
- narration/content versions may change only if reviewed copy actually changes;
- current rules version may remain unchanged if there is no gameplay rule or
  value change.

This arm proves selection/replay/receipt plumbing. It does not establish that
varied attacks are balanced.

### COMBAT-ATTACK-1B — One-lever damage distribution

After 1A:

- vary only the approved attack values/weights for one danger tier;
- record the mean, minimum and maximum raw damage;
- compare matched seeds and the existing served baseline;
- do not simultaneously add stronger robots, new round limits, shields,
  weapons, supplies, loot/reward changes, or route changes.

### COMBAT-ATTACK-2 and later

Additional danger tiers, stronger robots, special attacks, status effects,
multi-target selection, or altered round limits require their own proposal and
one-lever evidence.

## Measurement contract

For every profile candidate, report:

- selected attack count and selection by danger/robot/round;
- mean and distribution of raw damage;
- KO/Downed rate by onboarding and mature windows;
- medical and recharger use;
- shield charge/durability loss;
- robot defeat/escape rate and rounds;
- secured/lost loot and credits/assets;
- normal raid duration and extraction path;
- repeat/retry/restart equality;
- source/event/narration validation failures.

Keep the primary matched cohort at the current served Arm 3/ECON-3b baseline.
Do not silently compare against Arm 4B+Arm 5 candidate reports.

## Deterministic test matrix

The approved implementation must cover:

- one and two actual Raiders;
- exact same-location participation and late arrival on the next due round;
- Low/Medium/High robots and every profile attack;
- zero, positive and capped overkill weapon contribution;
- killing round with selected attack roll but zero retaliation;
- every attack at minimum and maximum damage;
- depleted/broken shield and available charge;
- autonomous medical/recharger save;
- all fighters Downed and escape;
- exact simultaneous extraction interrupt;
- duplicate tick, reconnect, transaction rollback and restart replay;
- absent Handler;
- no extra gameplay randomness or outcome from narration/presentation.

## Versioning

Any change to selected attacks, attack damage, timing, eligibility, or
defensive order is a gameplay change. It requires:

1. a dated decision authorizing the exact catalog and balance arm;
2. a deliberate `RaidSimulation.RulesVersion` advance;
3. matching README and `web/src/App.vue` expected versions;
4. synchronized gameplay/narration fingerprints or explained intentional
   changes;
5. an updated progress-ledger scope, evidence and limitation record.

Presentation-only attack names are not a substitute for this process when the
underlying damage changes.

## Review decisions still required

Before COMBAT-ATTACK-1:

- approve the exact robot/attack catalog and reviewed player text;
- approve 1A versus jumping directly to a value-changing 1B arm;
- approve the allowed attack-selection and damage variance per danger;
- confirm whether named attacks apply identically to every active Raider in a
  round (recommended for the first slice);
- approve the KO/healing/shield balance bands and the measurement cohort;
- choose the stronger robot/content slate for a later slice rather than
  bundling it into attack-profile infrastructure.

No item in this section is authorized by this design document.
