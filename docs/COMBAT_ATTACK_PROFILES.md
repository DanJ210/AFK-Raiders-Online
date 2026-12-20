# Seeded robot attack profiles

Status: **COMBAT-ATTACK-1A implemented and fixed-equivalent (2026-12-12).**

Current rules version: `desperanza-bal-4-arm3-econ3b-ko1-v1`.

The systems-alignment decision was clarified on 2026-12-12: reviewed
deterministic attack identity is approved for the three robots currently
served by the normal online world. This slice changes the selected and
reported attack name, not its raw damage or combat result.

The runtime catalog is
[robot-attack-catalog.json](../server/AFKRaiders.Server/Content/robot-attack-catalog.json).
Robot identity and tone come from [robots.md](lore/entities/robots.md), the
reviewed AFK-original `src/content/robots.json`, and the online legal/tone
guides. The ARC wiki was used only as broad attack-function intake; no source
robot names, prose, exact damage values, or loot balance are runtime content.

## Frozen 1A boundaries

- Outgoing damage remains weapon-only:
  weapon roll -> weapon multiplier -> deterministic rounding -> cap to shared
  remaining robot HP.
- Raider Level and future stats do not add outgoing raw damage.
- Low, Medium and High incoming raw damage remains exactly 8, 12 and 18.
- One attack is selected for the shared robot round and applied to every
  active participant at that due round. Packet order, Handler state and Raider
  identity do not select it.
- Selection is deterministic C# server logic. AI, live model output and
  browser time cannot select an attack.
- Existing HP, round limits, shields, supplies, Downed/KO, extraction, BAL-2
  two-slot defeat rewards, ownership and settlement remain unchanged.
- The robot attacks only if it survives the Raiders' current round. A killing
  round records its selected attack with zero retaliation.
- The separate selection key does not advance or alter weapon, loot, condition
  or narration randomness.
- Test-only fast-pacing fixtures retain their pre-BAL-2 8/10/10 raw-damage
  profile and generic fallback. Normal Development and Production worlds use
  the profiles below.

## Implemented catalog

Content version: `desperanza-robot-attacks-v1`.

| Robot | Robot ID | Runtime attacks | Raw damage |
|---|---|---|---:|
| Anxietick | `anxietick` | Nervous Lunge; Metronome Misstep; Leg Bureaucracy Barrage | 8 |
| Passive-Aggressor Drone | `passive_aggressor` | Disappointed Volley; Performance Review Pulse; Courtesy Warning Burst | 12 |
| Roomba Prime | `roomba_prime` | Aggressive Cleanup Sweep; Prime Directive Bump; Workplace Grievance Burst | 18 |

Schema version 1 uses one profile per served robot. Each attack contains:

- `id`: stable internal attack identity;
- `name`: reviewed player-facing AFK-original name;
- `weight`: positive integer selection weight;
- `rawDamage`: authoritative fixed-equivalent raw damage before defenses.

Startup rejects missing or duplicate profiles/attacks, unsupported robot IDs,
empty names/IDs, nonpositive weights and any raw value other than 8/12/18.

## Selection and replay

For each resolved shared combat round:

1. Use the robot profile pinned into that world's durable robot checkpoint.
2. Build the stable deterministic key:

   ```text
   robot-attack-v1
   + length-delimited RaidId
   + length-delimited robot instance ID
   + round number
   ```

3. Apply the separate keyed weighted roll to that profile's catalog order.
4. Record the exact selected `attackId`, reviewed name and raw damage for the
   round before mutating any Raider.
5. Apply the same raw damage to every active participant at the due deadline.
6. On retry or restore, read the stored profile/selection rather than selecting
   from a later catalog version.

1A has fixed raw damage, so it does not add a second raw-damage roll. A later
value-varying arm may add that as a separately measured rule change.

Old checkpoints without attack fields restore with the current fixed-equivalent
profile for the checkpoint's robot. Checkpoints created after 1A retain their
profile, content version and completed selections in the durable snapshot.
Restore rejects incomplete versions, invalid profiles/raw values or selections
that do not match every completed round.

## Incoming damage and receipts

The selected attack replaces only the incoming raw-damage source:

```text
selected attack raw damage
  -> currently approved resilience/pre-shield modifiers
  -> shield mitigation, charge consumption and durability wear
  -> remaining damage to Condition
  -> autonomous healing/revive/Downed/KO rules
  -> owner-private factual receipts
```

Shared events retain:

- robot/raid/round identity;
- reviewed attack name and raw damage;
- actual active participants;
- shared remaining robot HP;
- zero retaliation on the killing round.

Terminal `RobotDefeated`/`RobotEscaped` events commit the same fields, so the
selected attack survives the active-world return into owner history and
subsequent reconnects. Owner-private damage/KO causes use the selected attack
name rather than a generic kinetic-swipe label.

Owner-private events retain the existing shield/durability, raw-to-Condition,
supply and Downed/KO facts. Narration follows the committed event and must not
claim targeting, dodging, a new vulnerability, rescue, defeat or loot that did
not occur.

Production projections expose the reviewed attack name and actual raw damage.
They do not expose attack IDs, selection rolls, weights, seeds or profile keys.

## Implementation evidence

Focused coverage verifies:

- strict embedded-catalog validation and the three 8/12/18 profiles;
- deterministic repeat selection across 96 rounds per robot, with all three
  names reachable;
- two actual same-location participants receiving one shared named attack;
- Low/Medium/High values matching the previous robot damage;
- one-participant killing rounds with a selected attack and no retaliation;
- terminal journal receipt after world return and owner-private KO cause;
- owner-private events without a Handler;
- fixed profile/selection replay and corrupt-checkpoint rejection;
- old checkpoints without attack fields;
- Production receipt privacy and normal/final-round UI at 390/1280 px;
- unchanged frozen eight-hour gameplay hashes;
- intentional RobotRound narration-fingerprint changes.

Existing combat suites continue to cover weapon-only damage, shield/supply
behavior, BAL-2 ownership, once-only settlement, ordering, retry and absent
Handlers. Stronger robots, per-robot loot and variable attack damage remain
outside 1A.

## Later arms

### COMBAT-ATTACK-1B — One-lever damage distribution

Proposed after 1A:

- vary only the approved attack values/weights for one danger tier;
- report mean, minimum and maximum raw damage;
- compare matched seeds against the current served baseline;
- do not simultaneously add stronger robots, new round limits, shields,
  weapons, supplies, loot/reward changes or routes.

### COMBAT-ATTACK-2 and later

Additional danger tiers, stronger robots, special attacks, status effects,
multi-target selection, or altered round limits require a separate proposal,
exact content decision and balance evidence.

## Versioning

A change to attack damage, timing, eligibility or defensive order is a gameplay
change and requires:

1. a dated decision authorizing the exact catalog and balance arm;
2. a deliberate `RaidSimulation.RulesVersion` advance;
3. matching README and `web/src/App.vue` expected versions;
4. refreshed gameplay evidence and synchronized narration fingerprints;
5. an updated progress-ledger scope, evidence and limitation record.

1A did not advance the rules version because raw damage and gameplay outcomes
remained byte-identical. Its reviewed narration copy intentionally changed the
five narration compatibility fingerprints.
