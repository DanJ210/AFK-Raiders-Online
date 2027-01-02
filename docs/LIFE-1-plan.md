# LIFE-1 - Autonomous Raider life decision brain and one story stream

Status: **LIFE-1A authorized and locally verified on `life-1a` (2027-01-01);
implementation is stopped for PR review and remains default off.** The
remaining LIFE-1B/C and MAP-1 phases remain proposal-only.

Authority: [`SYSTEMS_CONTRACT.md`](SYSTEMS_CONTRACT.md),
[`IMPLEMENTATION_PROGRESS.md` Agent handoff checkpoint](IMPLEMENTATION_PROGRESS.md#agent-handoff-checkpoint),
[`ACTIVITY-KO-1-report.md`](ACTIVITY-KO-1-report.md) — implemented and merged
through PR #69 — and
[`COMBAT_ATTACK_PROFILES.md`](COMBAT_ATTACK_PROFILES.md).

Current feature-off authority:
`desperanza-bal-4-arm3-econ3b-ko1-v1`. LIFE-1A flag-on authority:
`desperanza-bal-4-arm3-econ3b-ko1-life1a-v1`. The synchronized README and
`App.vue` surfaces support both the pinned old world and the new LIFE world;
flag-off behavior preserves the current S6-1 parity hash.

The 2027-01-01 designer rulings approve §9.1, the 8-point hysteresis and a
separate default-off below-10%-health arm. The PR #72 correction further rules
that an unresolved exact-location opportunity is search-here eligible; the
existing Surveying/Checking/Rummaging beats are that search lifecycle; movement
waits for completion or an approved interrupt; a 15-minute recent-search penalty
discourages immediate revisit; reachable unsearched loot is preferred. They do
not authorize Hub behavior, topology, combat, loot, ownership or settlement
changes.

## 1. Honest current-state audit

### 1.1 How the Raider chooses today

#### Hub

The Hub has both economy decisions and presentation/life decisions.

- **Preparation economy:** the Raider uses the deterministic, server-owned
  ordered utility policy in
  [`RaiderEconomyPolicy.cs`](../server/AFKRaiders.Server/Domain/RaiderEconomyPolicy.cs):
  sell -> repair -> buy/equip weapon -> buy/stage supplies -> ready.
  Traits and the existing reserve/benefit/price policy alter candidate scores,
  while Spend/Save nudges only shift the economy reserve or a waiting economy
  pass. This is real choice, but it is not a general life brain.
- **Paced errands:** [`RaidCoordinator.cs`](../server/AFKRaiders.Server/Domain/RaidCoordinator.cs)
  schedules deterministic recovery, trade, repair, purchase and staging stops.
  These are fixed time-ordered errands, not utility-selected alternatives.
- **Current Home life:** [`ACTIVITY-LIFE-1-report.md`](ACTIVITY-LIFE-1-report.md)
  keeps a server-owned current Hub thread for display-only visits. A
  deterministic candidate list is influenced by trait, mood, greed, recent
  return outcome and weapon wear; a stable top-two selection and place/cost
  eligibility decide the visit. Paused-duty Canteen visits can charge exactly
  once; active-duty visits do not add gameplay effects.
- **Depart/readiness:** the coordinator owns the ten-minute Home interval,
  paced preparation deadline, 30-second admission pulse, Ready Up, and the
  recurring duty gate. A Raider must finish the preparation visit and be
  in a legal Home state before the existing duty window can admit it.

Current Hub choices are therefore **partially real**: the economy and a bounded
visit selector make actual choices, while errands and departures follow fixed
ordered deadlines.

#### Raid

The field path is mostly fixed today.

- A seeded Raider route is constructed in
  [`RaidSimulation.cs`](../server/AFKRaiders.Server/Domain/RaidSimulation.cs):
  `Entry Tunnel -> Market -> one branch -> Market -> the other branch ->
  Extraction Platform`.
- Each destination is queued before the raid. Travel duration is deterministic
  from Raider/route seed factors. Arrival calls `BeginSearch`.
- Arrival at Market or a Salvage Yard/Service Depot starts the existing
  opportunity or robot behavior. The Raider performs three 60-ish-second
  `Surveying`/`Checking`/`Rummaging` residence beats before leaving an area.
- Encounter and loot resolution are server-owned. There is no general option
  table for search-here, adjacent movement, high-danger push, hide/rest or
  join-nearby; those behaviors are consequences of the fixed route plus forced
  location opportunity/robot state.
- At `WaitingForExitDecision`, the Raider keeps a 30-second server decision
  pulse. Danger, elapsed age, health, greed, deadline margin and route reserve
  affect `CurrentExtractChance`, but the resulting choice is a seeded binary
  stay/try-extraction roll, not a general weighted action brain.

The raid is therefore **fixed sequence with a narrow probabilistic exit
decision**. There is no utility-selected movement or encounter approach.

#### Extraction

Ordinary natural extraction is normally locked until the danger profile's
minimum extraction age. The existing G6 contract allows two exceptions:

- deadline urgency when 180 seconds or less remain after the Raider's route
  reserve; and
- a Raider at `Health <= 18` with a non-empty Backpack, even before ordinary
  urgency.

`RaidConditions.ExtractChance` uses urgency and a greed/health adjustment.
`ProcessWorldTime` performs the deterministic 30-second roll and, on success,
interrupts the active task and queues the shortest path to extraction.
`CallExtract` is a separate spendable Handler Signal that enters the same
interrupt path. It cannot bypass a terminal state or choose a particular item.

The Raider does not currently weigh "stay for a valuable reward" against "go
with the secured haul" in an explicit score model. Greed, health, deadline
urgency and the minimum age act as a small chance calculation.

#### EXTRACTING, tube and Medical Wing

- **Extraction platform:** the existing vehicle arrives after 60 seconds and
  boarding remains open for 30 seconds. Departing is independent for each
  Raider, but no general life-brain options exist except the shared vehicle
  context and the existing Departure/boarding rules.
- **Tube:** the existing successful-return tube is a first-minute presentation
  over the existing Home return. It does not extend the lifecycle.
- **Medical Wing:** ACTIVITY-KO-1 was merged through PR #69 with a persisted
  1-hour recovery timeout and cost-3-Signal Discharge. The 2027-01-01 ruling
  accepts the replay-safe at-KO 46-raids/day arm, matching KO-0b and 4.2%
  below the 48-raid control.

### 1.2 Every current place that explains what is happening

| Current surface | What it owns | Problem/overlap |
|---|---|---|
| [`NowStrip.vue`](../web/src/components/NowStrip.vue) | One compact current-server activity, stage/progress, encounter vitals, and optional Around me | Combines current action with deadline/encounter context; it is the clearest "what is happening" box but is not the only stream surface. |
| [`Around me` projection](../web/src/ux3.ts) | Nearby Raiders, exact locations, opportunities, robot state and nuke deadline | Repeats location/status already visible in Now and also exists in `RaiderTab`; no independent server authority, but users can encounter it in several places. |
| [`HandlerCommsPanel.vue`](../web/src/components/HandlerCommsPanel.vue) | Switches between separate `Diary` and `Activities & Events` views | The split can make the same server fact appear as both personality and mechanics and requires viewers to switch tabs. |
| [`ActivitiesEventsPanel.vue`](../web/src/components/ActivitiesEventsPanel.vue) | Shared world state plus a 160-row "Current and recent" event list | It is an alternate chronological surface, not a second engine, but it duplicates committed journal facts and hides the actual life story in a second tab. |
| Diary in `HandlerCommsPanel.vue` | First-person authored/validated Raider moments and concise outcome summaries | It is the desired story surface, but routing, tiering and pacing can demote or suppress a real decision. |
| `RaiderTab.vue` | Raider now-sentence, nearby Raiders, Around me, raid summary and career totals | Repeats Now/current location and activity while exposing a separate summary model. |
| `RecordsTab.vue` | Lifetime and latest settlement evidence | It explains outcomes after the fact, not the live action. |
| `GearTab.vue` | Read-only equipped, field, stash and preparation evidence | It explains readiness and haul but is not a story stream. |

The server already has one committed-event authority:
[`DiaryEventRouting.cs`](../server/AFKRaiders.Server/Domain/DiaryEventRouting.cs)
classifies event tier/presentation, while
[`PresentationViews.cs`](../server/AFKRaiders.Server/Domain/PresentationViews.cs)
builds Now and journal presentation. These are reusable unchanged foundations.

The contradiction is primarily presentation, not physics: multiple surfaces
derive or repeat facts, and the event switch is a second way to read the same
story instead of a technical details layer.

### 1.3 Reusable unchanged

- The authoritative tick, active threads, deadlines and deterministic RNG in
  `RaidSimulation`.
- The coordinator transaction/ledger boundaries and idempotent source keys.
- The one committed journal and source-ID upsert delivery.
- `DiaryEventRouting`, pacing state and the existing factual/owner receipt
  model.
- Exact-location Raider co-presence and shared extraction/robot eligibility.
- The existing G6 low-health/urgency extraction interrupt seam.
- The existing utility economy and paced Hub errands.
- The existing ACTIVITY-1 staged-activity schema and trust boundary.
- Weapon-only outgoing damage, shields, supplies, unique loot, terminal
  settlement and the 1-hour Medical Wing.

## 2. Decision brain

LIFE-1 should add a **fixed server utility step**, not a model call inside
domain mutation. The proposed cadence is every 30 authoritative seconds. It
may be implemented as classical deterministic C# scoring first. AI may later
rank or voice approved choices only behind a replayed journal decision; it may
not become the replay authority.

Each tick creates:

```text
context + raider state + nearby/zone facts
  -> legal option set
  -> server-owned score per option
  -> deterministic tie order
  -> stable seeded weighted roll only if a policy chooses it
  -> validate and commit one transition/event
```

Replay must use the stable decision key and record the chosen option, or replay
must restore the same option state and never re-run a model. A repeated
scheduler pass cannot reroll or repeat a transition.

### 2.1 Proposed inputs

| Input | Proposed normalized source |
|---|---:|
| Health | `health / maxHealth`, stored/permitted as 0-1000 permille, normalized to 0-1 |
| Shield | charge and durability each 0-1000 permille, combined to one 0-1 value |
| Bag fullness | `backpackCount / capacity`, normalized to 0-1 |
| Carried loot value | `clamp01(carriedLoot / 1000)` |
| Marginal loot | `clamp01(knownOpportunityValue / 500)` |
| Greed | `existingGreed / 100`, normalized to 0-1 |
| Mood | `(mood + 10) / 20`, normalized to 0-1 |
| Time in zone | `clamp01(secondsInZone / 900)` |
| Zone danger | current profile mapped to 0.25/0.50/0.75/1.00 only inside a future balancing arm |
| Nuke safe slack | `clamp01(secondsAfterRouteReserve / 600)` |
| Nuke urgency | `1 - clamp01(secondsAfterRouteReserve / 600)` |
| Archetype/personality | one 0-1 trait modifier per legal option |
| Recent outcome | 0-1 failure/near-death/success modifiers |
| Nearby Raiders | `clamp01(actualExactLocationRaiderCount / 3)` |
| Medical/field supplies | `clamp01(carriedQuantity / categoryLimit)` |
| Weapon/gear | `1` usable/readiness passed, `0` not usable |
| Signal nudge | temporary 0-1 weight offset; never a route command |

Every decision input is normalized to `0.0-1.0`. Permille is an internal
integer-storage format, not a second normalization domain. The server applies
`clamp01(value)` to normalized inputs and `clamp100(score)` to final output.
Each weight family is listed in percentage points and sums to exactly `100`.
A final option score is an integer from `0` through `100`.

### 2.2 Hub options

The proposed Hub brain selects only from:

| Option | Eligible |
|---|---|
| Trader | window open, stock or appraisal opportunity exists, reserve permits it |
| Idle/social activity | preparation complete and no required errand blocks the window |
| Rest | mood low, health/gear recovery is relevant, or recent outcome warrants rest |
| Prepare | required sale/repair/buy/equip/stage errands remain |
| Depart | window open, readiness gate complete, required errands complete and gear/health/mood pass the proposed ready check |

Depart must remain a gate, not a probability:

```text
health >= proposed readiness floor
AND usable weapon or Kettle fallback
AND shield not missing when current onboarding gate requires it
AND carried medical capacity is legal
AND all required preparation errands are committed
AND DutyEnabled or an approved depart action
AND HomeAvailableAt <= current server time
AND no Medical Wing recovery
```

The first slice must keep the existing ordered economy. LIFE-1 may change only
the idle visit/rest choice and readiness timing; it must not replace or add
direct purchases or Handler staging controls.

### 2.3 Raid options

The proposed legal options are:

- **Search here:** an open exact-location opportunity is present.
- **Move adjacent:** a currently connected location is available.
- **Join nearby encounter:** only an actual exact-location shared encounter
  with current participants and existing eligibility.
- **Begin extraction:** route reserve passes and the nuke margin remains valid.

LIFE-1A preserves the current five-location graph and all existing edges:
`Entry Tunnel -> Market -> Salvage Yard/Service Depot -> Market ->
Salvage Yard/Service Depot -> Extraction Platform`. It may choose among eligible
existing adjacent locations and existing opportunity/encounter states. It does
not add zones, locations, danger tiers or route topology. That work belongs to
a separate future `MAP-1` slice.

### 2.4 EXTRACTING / tube / Medical Wing options

| Context | Proposed choices |
|---|---|
| EXTRACTING | No route or loot choice. The Raider waits for the existing vehicle/board result and retains only the existing independent Departure/boarding state. |
| TUBE | No gameplay choices. The life stream narrates the existing one-minute post-return ride. |
| MEDICAL WING | No Raider choices during recovery. Discharge remains a validated Handler Signal; timeout remains server-owned. |

This prevents LIFE-1 from becoming a control surface for the recovery lifecycle.

### 2.5 Example weighted choice model

The proposed raid-option score is a bounded integer:

```text
optionScore =
  round(
    sum(weightPercentage * normalizedInput)
  )

clamp100(optionScore)
```

The weight vector for each legal option sums to exactly `100`. The following
example vectors cover LIFE-1A:

| Option | Example weights, total 100 |
|---|---|
| Search here | 30 marginal loot + 20 bag room + 15 time in zone + 10 greed + 10 health + 15 trait search |
| Move adjacent | 25 marginal loot + 20 bag room + 15 health + 15 time in zone + 15 nuke safe slack + 10 trait move |
| Join nearby | 40 nearby Raiders + 25 health + 15 shield safety + 10 greed + 10 trait join |
| Begin extraction | 30 health risk + 20 carried loot + 15 nuke urgency + 10 bag fullness + 10 shield safety + 10 low-health/Backpack + 5 trait extraction |

The server chooses the highest eligible score, with stable seeded tie-breaking.
Hard guards may force one option to `100`; they do not replace the weight table.
Signal nudges alter weights only and must record the pending nudge and
expiration. A missing/absent Handler has no penalty.

### 2.6 Example score table: situation 1 - low health, valuable find

Assumptions: 18/40 Health (`health=0.45`, `healthRisk=0.55`,
`lowHealthBackpack=1.0`), 500-cr backpack (`carriedLoot=0.50`,
`bagFull=0.42`, `bagRoom=0.58`), an open 200-cr exact-location opportunity,
and a separate 200-cr adjacent opportunity (`marginalLoot=0.40`), 780 seconds
in zone (`time=0.87`), 420 seconds of nuke slack (`nukeSafeSlack=0.70`,
`nukeUrgency=0.30`), shield safety `0.75`, and no nearby Raider
(`nearby=0.00`). The score table covers only options that passed their
eligibility gates; marginal value does not make an ineligible Search here
option legal.

Trait values are Cautious search/move/join/extract `0.30/0.25/0.50/0.90`,
Brawler `0.70/0.50/0.80/0.60`, and Hoarder `0.80/0.60/0.40/0.30`. The
trait greed values for this situation are Cautious `0.35`, Brawler `0.40`, and
Hoarder `0.60`.

| Archetype | Search here | Move adjacent | Join nearby | Begin extraction |
|---|---:|---:|---:|---:|
| Cautious | 49 | 54 | — (ineligible) | 57 |
| Brawler | 56 | 57 | — (ineligible) | 56 |
| Hoarder | 59 | 58 | — (ineligible) | 54 |

The values are the rounded weight sums from the four vectors above. Cautious
chooses extraction at `57`, Brawler chooses adjacent movement at `57`, and
Hoarder chooses search at `59`.
The G6 probabilistic low-health attempt remains a separate roll and does not
turn the utility score into guaranteed success.

### 2.7 Example score table: situation 2 - open Hub window, good gear

Assumptions: preparation complete, duty enabled, 25 coins reserve, complete
weapon, 5-minute social horizon, Mood `2` (`mood=0.60`,
`moodDeficit=0.40`), social horizon `0.833`, coin room `0.50`, preparation
complete `1.00`, recent poor outcome `0.00`, health need `0.00`, recent
failure `0.00`, remaining errand `0.00`, gear need `0.00`, readiness gate
`1.00`, gear readiness `1.00`, window open `1.00`, health readiness `1.00`,
and cash reserve `1.00`. The Hub example uses separate vectors whose weights
sum to `100`:

| Option | Example weights, total 100 |
|---|---|
| Idle/social | 25 mood + 20 social horizon + 15 recent poor outcome + 15 trait social + 15 coin room + 10 preparation complete |
| Rest | 30 health need + 25 mood deficit + 20 recent failure + 15 trait rest + 10 coin room |
| Prepare | 30 remaining errands + 25 gear need + 20 coin room + 15 trait prepare + 10 cash reserve |
| Depart | 30 readiness gate + 20 gear readiness + 15 window open + 15 health readiness + 10 cash reserve + 10 trait depart |

Trait values are Cautious social/rest/prepare/depart
`0.60/0.70/0.40/0.80`, Brawler `0.50/0.20/0.30/0.90`, and Hoarder
`0.40/0.20/0.80/0.70`.

| Archetype | Idle/social | Rest | Prepare | Depart |
|---|---:|---:|---:|---:|
| Cautious | 58 | 26 | 26 | 98 |
| Brawler | 57 | 18 | 24 | 99 |
| Hoarder | 55 | 18 | 32 | 97 |

Depart wins only if every existing readiness gate passes. The archetype values
change preference, not eligibility or any economic control.

### 2.8 Example score table: situation 3 - extraction platform route near nuke

Assumptions: 31/40 Health (`health=0.775`, `healthRisk=0.225`), 620-cr
backpack (`carriedLoot=0.62`, `bagFull=0.62`, `bagRoom=0.38`), nuke safe
slack `0.15` and urgency `0.85`, shield safety `0.75`, one exact-location nearby Raider
(`nearby=0.333`), marginal loot `0.10`, time in zone `0.867`, greed
Cautious/Brawler/Hoarder `0.35/0.40/0.60`, and 90 seconds of route/vehicle/
boarding reserve. The nuke
margin is inside the hard safety reserve, so extraction is forced to `100`.
The nearby and route scores below are the unguarded utility values.

| Archetype | Search here | Move adjacent | Join nearby | Begin extraction |
|---|---:|---:|---:|---:|
| Cautious | 39 | 39 | 52 | 100 |
| Brawler | 46 | 42 | 56 | 100 |
| Hoarder | 49 | 43 | 54 | 100 |

The platform and nuke guards dominate. LIFE-1 must never use a search or nearby
encounter option to cancel a life-saving extraction decision in this state.

### 2.9 Trait modifiers

The values above are examples, not approved tuning.

| Trait | Prefer | Avoid |
|---|---|---|
| Cautious | rest, safety reserve, extraction, nearby shield/medical coverage | adjacent movement with low health |
| Brawler | fight/join, close searches | unnecessary movement while health and gear are good |
| Hoarder | valuable adjacent/known loot, finish bag, social/trader checks | immediate low-value extraction or giving away space |
| Gadgeteer | high-value/interesting opportunity, gear upkeep, shield/consumable options | unverified movement when supplies are depleted |

Trait identity must not imply direct target selection or guarantee a
participant. Nearby encounter join eligibility still requires actual presence,
open state and server eligibility.

## 3. Forced events

### 3.1 Proposed encounter and loot formula

LIFE-1 may raise or lower forced encounter pressure, but it must not bypass
the existing danger profile or force PvP.

For each future measurement arm only:

```text
encounterChance30s =
  clamp(
    (
      25 * dangerBaseNorm
      + 20 * timeInZoneNorm
      + 15 * greedNorm
      + 15 * dangerTierNorm
      + 10 * archetypeRiskNorm
      + 10 * recentOutcomeRiskNorm
      + 5 * signalRiskNorm
    ) / 100,
    0,
    0.35
  )
```

The seven weights sum to `100`; every input is 0-1, and the result is a
0-0.35 probability. The cap is proposed guidance for ordinary opportunities,
not an approved tuning value. Separate existing robot/hazard deadlines remain
authoritative. The world deadline, vehicle, boarding and robot state remain
higher precedence.

Loot quality may use an existing-separate roll:

```text
lootQualityScore =
  30 * dangerTierNorm
  + 25 * timeInZoneNorm
  + 20 * greedNorm
  + 15 * positiveMoodNorm
  + 10 * archetypeLootNorm
```

The five loot weights sum to `100`, and the final normalized score is clamped
to `0-100` before its existing or future catalog mapping. It does not create
loot or bypass finite ownership.

The proposal must keep finite world loot, unique ownership and once-only reward
allocation. It may change which weighted opportunity rolls, but it may not create
an extra item or reroll a resolved reward.

### 3.2 Existing combat remains unchanged

The life brain must reuse, not duplicate:

- existing weapon-only outgoing damage;
- 5-second shared robot rounds;
- fixed-equivalent/approved attack profiles;
- exact-location active participant eligibility;
- shields, consumables, Downed/KO, extraction and once-only cargo;
- stable participant/damage tie order.

ENCOUNTER-PLAN-1 is not a repository document today. A future shared-battle
plan must fit these contracts; LIFE-1 must not infer or implement it.

### 3.3 Low-health retreat

The existing G6 seam is the starting contract:

- normal extraction cannot roll before the danger profile's minimum age;
- urgency can bypass that age;
- `Health <= 18` plus a non-empty Backpack can attempt early;
- on success it interrupts active work, clears/creates the route and calls
  existing extraction travel/vehicle logic;
- success is not guaranteed.

LIFE-1A adds this eligibility to the extraction go-score as
`lowHealthBackpack=1` for `Health <= 18` with a non-empty Backpack. This is a
strong go input, not a guaranteed retreat: a failed existing G6 roll leaves
the Raider in the raid, and only a successful roll invokes
`EmergencyExtract` and `InterruptForExit`.

The 2027-01-01 ruling authorizes this as a separate measured **GAMEPLAY** arm:

```text
below10PercentHealth = health * 10 < maxHealth
```

When that strict threshold is true for an active, non-Downed, nonterminal
Raider, LIFE-1A abandons the current task and attempts extraction even if the
Backpack is empty. The attempt uses the existing interrupt/vehicle/boarding
route and remains probabilistic/failed unless the existing extraction success
logic commits it. It does not apply to Downed/terminal states, guarantee a
successful departure or bypass nuke settlement.

This below-10% rule is implemented behind `Life:Below10Retreat` and remains off
by default. Authorization to measure did not approve enablement: the 64-seed
arm failed the plan's broader activity guardrails and is stopped for review.

## 4. Extraction decision

### 4.1 Proposed stay and go formula

Every input is 0-1, the weights sum to `100`, and both outputs are clamped to
`0-100`.

```text
stayScore =
  round(
    30 * greedNorm
    + 25 * marginalLootNorm
    + 15 * bagRoomNorm
    + 12 * dangerChallengeNorm
    + 10 * timeInZoneNorm
    + 8 * archetypeGreedNorm
  )

goScore =
  round(
    30 * healthRiskNorm
    + 20 * carriedLootNorm
    + 15 * nukeUrgencyNorm
    + 10 * bagFullnessNorm
    + 10 * shieldSafetyNorm
    + 10 * lowHealthBackpackNorm
    + 5 * traitExtractionNorm
  )

goMargin = clamp(goScore - stayScore, -100, 100)
```

`healthRiskNorm` is `1 - health/maxHealth`: it increases as health falls.
`nukeUrgencyNorm` is `1 - clamp01(secondsAfterRouteReserve / 600)`: it increases
as the remaining route/vehicle/boarding slack falls. Neither value may use a
browser countdown.

A go decision is eligible if `goScore >= stayScore + hysteresis`. Hysteresis
prevents a Raider from oscillating between stay and go every tick. The
2027-01-01 ruling authorizes and LIFE-1A implements `8` score points on the
0-100 scale.

### 4.2 Hard guards

The brain must:

1. add `lowHealthBackpack=1` to the go-score under the existing G6
   `Health <= 18` and non-empty Backpack eligibility; preserve a failed
   probabilistic roll and invoke extraction only on success;
2. force go when nuke margin is less than shortest route/travel reserve plus
   vehicle arrival, 30-second boarding and one 30-second decision interval;
3. force abandon-and-attempt-extraction when `Life:Below10Retreat` is
   explicitly enabled and the Raider is active, non-Downed and nonterminal, and
   `health * 10 < maxHealth`, even with an empty bag;
4. skip brain decisions for Downed or terminal Raiders. Survival timers and
   settlement own those states; the extraction interrupt path is not called;
5. for an eligible, nonterminal active Raider, strongly prefer go if bag space
   is full and no higher-value marginal opportunity is
   known enough to justify the risk;
6. never choose movement or rest after the nuke margin reaches the safety
   reserve;
7. never promise arrival before the platform/vehicle deadline;
8. use the existing extraction interrupt path rather than a parallel timer.

### 4.3 Worked examples

**Example A - greedy but healthy**

- Health: `38/40`, healthRisk `0.05`
- Greed: `0.78`
- Carried loot: `0.70`
- Bag room/fullness: `0.4167/0.5833`
- Marginal known loot: `0.90`
- Danger/time: `0.50/0.533`
- Nuke safe slack/urgency: `0.55/0.45`
- Shield safety: `0.75`
- Hoarder trait greed/extraction: `0.90/0.30`
- Low-health/Backpack: `0.00`

Stay is `30*0.78 + 25*0.90 + 15*0.4167 + 12*0.50 + 10*0.533
+ 8*0.90 = 70.68`, rounded `71`.

Go is `30*0.05 + 20*0.70 + 15*0.45 + 10*0.5833 + 10*0.75
+ 10*0.00 + 5*0.30 = 37.08`, rounded `37`.

Stay wins; the Raider reevaluates every tick and applies the authorized
8-point hysteresis. The existing low-health and urgency rules remain separate.

**Example B - high haul, declining health**

- Health: `20/40`, healthRisk `0.50`
- Greed: `0.35`
- Carried loot: `1.00`
- Bag room/fullness: `0.0833/0.9167`
- Marginal loot: `0.16`
- Danger/time: `0.50/0.733`
- Nuke safe slack/urgency: `0.433/0.567`
- Shield safety: `0.25`
- Hoarder trait greed/extraction: `0.90/0.30`
- Low-health/Backpack: `0.00`

Stay is `30*0.35 + 25*0.16 + 15*0.0833 + 12*0.50 + 10*0.733
+ 8*0.90 = 36.28`, rounded `36`.

Go is `30*0.50 + 20*1.00 + 15*0.567 + 10*0.9167 + 10*0.25
+ 10*0.00 + 5*0.30 = 56.67`, rounded `57`.

Go wins. Bag fullness and declining health supersede the remaining small
loot appetite even for a Hoarder.

**Example C - low-health Backpack**

- Health: `16/40`, healthRisk `0.60`
- Greed: `0.15`
- Carried loot: `0.18`
- Bag room/fullness: `0.50/0.50`
- Marginal loot: `0.00`
- Danger/time: `0.50/0.333`
- Nuke safe slack/urgency: `1.00/0.00`
- Shield safety: `0.25`
- Cautious trait greed/extraction: `0.40/0.90`
- Low-health/Backpack: `1.00`

Stay is `30*0.15 + 25*0.00 + 15*0.50 + 12*0.50 + 10*0.333
+ 8*0.40 = 24.53`, rounded `25`.

Go is `30*0.60 + 20*0.18 + 15*0.00 + 10*0.50 + 10*0.25
+ 10*1.00 + 5*0.90 = 43.60`, rounded `44`.

The existing G6 rule remains probabilistic. Its successful roll invokes
extraction; failure leaves the Raider in the raid. The 44-point utility
strengthens the decision but does not replace the roll or guarantee success.

**Example D - urgent nuke**

- Health: `35/40`, healthRisk `0.125`
- Greed: `0.90`
- Carried loot: `0.90`
- Bag room/fullness: `0.10/0.90`
- Marginal loot: `0.00`
- Danger/time: `0.50/0.733`
- Nuke safe slack/urgency: `0.00/1.00`
- Shield safety: `0.25`
- Hoarder trait greed/extraction: `0.90/0.30`
- Low-health/Backpack: `0.00`

Stay is `30*0.90 + 25*0.00 + 15*0.10 + 12*0.50 + 10*0.733
+ 8*0.90 = 49.03`, rounded `49`.

Go is `30*0.125 + 20*0.90 + 15*1.00 + 10*0.90 + 10*0.25
+ 10*0.00 + 5*0.30 = 49.75`, rounded `50`.

The nuke hard guard overrides the utility and forces begin-extraction.
Greed cannot cancel the world deadline or extend the vehicle.

## 5. One story stream

### 5.1 Server event as the source of truth

The future target has one server-owned chronological event log. It contains
source identity, time, context, scope, participant IDs, structured facts,
private effects and presentation metadata.

That log derives two presentations:

1. **Current Action**, third person:
   `location › action › stage bar › participants`
2. **Diary**, first person:
   one concise line per real decision or outcome

The existing `NowView` and journal are projections of this stream. They must
not run clocks or manufacture facts. Browser timers may animate only confirmed
server deadlines.

LIFE-1A derives raid Current Action/Diary while retaining the authoritative
Activities & Events projection, including shared participants, hazard chains,
and owner-private technical receipts. Any later raid-side retirement belongs
to LIFE-1B or a dedicated display slice only after a separate approval and
equivalent player-visible source details exist. This separation does not add a
second simulation authority.

### 5.2 Current Action format

```text
HUB · Desperanza › A.R.C. paperwork › Stage 2 of 5 › rest of world
RAID · The surface route › Market › Searching Market crates › 2 Raiders present
EXTRACTING · platform › lift ETA 00:38 › boarding with 1 Raider
TUBE · lift › 00:27 left › Carried load 620 cr
MEDICAL WING · time left › Discharge available
```

The action header is third person and may use a separate roster name.
The Diary line is first person and comes from the same committed source:

```text
"I am filing in A.R.C. so the departure stamp has less to complain about."
```

### 5.3 What earns a Diary line

| Earn a line | Routine data | Keep in details |
|---|---|---|
| real option choice; actual outcome; departure/readiness; route; extraction stay/go | minute ticks; repeated co-presence | seeds, weights, exact chance internals |
| start/completion/interruption of a server activity | unchanged 20-second filler and most stage chatter | browser ETA formatting |
| loot, fight, Downed, KO, extraction, carried haul | neutral repeated presence | private technical differences |
| forced nuke stage; low-health retreat; nearby encounter | stage rerenders | duplicate presentation-only ticks |
| successful/failed trade, repair or discharge | repeated same-state receipt | ledger internals |

The existing pacing tiers and special-fact rules remain: committed special facts
can exceed optional pacing; they must not be merged or hidden as invented
asides.

Every decision or outcome Diary line must name the actual committed choice or
outcome in a separate `choiceOrOutcomeToken` field and at least one causal
`reasonToken`. The reason can be `health`, `bag`,
`greed`, `nuke`, `nearby`, `mood`, `shield`, `time`, `gear`, `preparation`,
`route`, or `settlement`.
The deadpan joke is layered after those facts. Routine stage captions, co-
presence repeats and technical receipts are not decision/outcome lines and do
not require this linter rule.

### 5.4 Pacing

Proposed future pacing:

- material outcome: immediate;
- real decision: immediate or at a 30-second cadence, with no more than one
  optional decision line per decision deadline;
- ordinary raid/Hub aside: 120-second minimum;
- quiet gap: 120-180 seconds of no optional chatter;
- hard quiet cap: 240 seconds for optional chatter;
- burst: maximum one optional line per 45-second window;
- staged activity: start/completion/interruption earn lines; ordinary
  stage-caption changes remain Current Action/thread details rather than
  separate Diary spam;
- nuke stage: each real stage earns a special fact and no duplicate beat.

Quiet gaps are allowed. Repeated no-effect lines are not required to fill them.

### 5.5 21-minute sample life

The following is an example screen life, not an implementation claim.

| Relative time | Current Action (third person) | Diary (first person) |
|---|---|---|
| 00:00 | `HUB · Desperanza › Gate queue` | “I chose to wait at the gate because preparation was incomplete and the departure window was not open.” |
| 02:00 | `HUB · Desperanza › Canteen rest` | “I chose rest because my mood was low after the previous return and rest required no gear change.” |
| 08:00 | `HUB · Gear Weirdos › Prepare` | “I chose to repair and pack because my weapon needed gear work and my field-supply limit was open.” |
| 10:00 | `HUB · Desperanza › Ready` | “I chose departure because the window opened and my health, weapon, shield and preparation all passed the ready gate.” |
| 11:00 | `RAID · Surface route › Entry Tunnel › Pod ride` | “I entered the pod because the duty route opened and my preparation was complete; no route control was chosen.” |
| 12:00 | `RAID · Surface route › Market › Search` | “I chose to search here because there was an open opportunity and my bag still had room.” |
| 14:00 | `RAID · Surface route › Service Depot › Move adjacent` | “I moved to Service Depot because the existing Market-to-Service route offered known loot and my health was acceptable.” |
| 15:00 | `RAID · Service Depot › Nearby encounter` | “I joined the open shared robot encounter in the same live world after arriving at Service Depot before the join cutoff, with exact-location eligibility committed and my shield usable.” |
| 16:00 | `RAID · Service Depot › Fight resolved` | “The shared robot encounter committed an escape while my shield and route remained valid; no unresolved reward was claimed.” |
| 17:00 | `RAID · Service Depot › Begin extraction` | “I began extraction because my 18 Health and non-empty Backpack allowed the successful existing low-health/Backpack roll while the route still had a valid exit.” |
| 18:15 | `EXTRACTING · platform › vehicle arrived` | “The vehicle arrived after the committed route; boarding can begin now without a browser-owned deadline.” |
| 19:00 | `TUBE · lift › time left` | “I remained in the tube after committed boarding; the bag already had 620 cr secured for settlement.” |
| 20:15 | `HOME · Desperanza › Stash complete` | “I returned home as the extraction outcome because settlement completed and the secured bag reached my stash.” |

The sample intentionally omits routine ticks and names the committed choice or
outcome plus at least one reason in every Diary line.

## 6. Location and life-loop UI

### 6.1 Location strings

| Context | Format |
|---|---|
| HUB | `HUB · Desperanza › <area>` |
| RAID | `RAID · <map> › <zone> › The Courtesy Flash: <stage>` |
| EXTRACTING | `EXTRACTING · <platform/tube-adjacent label> › lift ETA` |
| TUBE | `TUBE · lift › time left` |
| MEDICAL WING | `MEDICAL WING · time left + Discharge` |

On a narrow screen, the first line is location and context; the second line is
action; the third line is stage/ETA/participants. No user-readable value should
claim exact seconds if the server only provides a stage.
The deadline stage words remain `Sky clear` -> `Siren testing` ->
`Warheads warming` -> `Inbound`.

### 6.2 Life-loop stepper

Use a compact five-state server-owned stepper:

```text
HUB -> READY -> RAID -> EXTRACTING -> TUBE/HOME
                         \
                          -> MEDICAL WING -> HUB
```

For implementation, show `HUB`, `READY`, `RAID`, `EXTRACTING`, `HOME`.
`TUBE` and `MEDICAL WING` are subphases, not additional world-authority states.
The visual is a stepper with a current node and completed/current/upcoming
labels, not a draggable slider.

### 6.3 Honest progress bars

- Hub activity: server-confirmed stage and 5% progress.
- Raid: server stage plus nuke deadline stage; no smooth countdown invented
  from browser polling.
- Extraction: route/arrival/boarding progress only from confirmed deadlines.
- Tube: remaining server time from the existing first post-return minute.
- Medical Wing: elapsed server recovery progress plus Discharge availability.

The same facts must drive one `Current Action` box and one Diary stream.
Around me remains a compact participant/context panel, not a second life engine.

### 6.4 Mobile-first 390 px layout

- The compact header keeps Raider callsign, context location, Condition and
  Spendable Signal/credits in a single bounded row.
- Current Action appears below the header and before every tab-specific content.
- The life-loop stepper remains 390 px without horizontal scrolling.
- Diary is the default story tab. Technical details use expandable rows.
- LIFE-1A retains raid entries in Activities & Events alongside Current Action
  and Diary. Any later raid-side consolidation is outside LIFE-1A and requires
  separate approval plus equivalent player-visible source details and receipts.
- Verify short and long action/Diary text, all equipment variants, one/multi
  participant cards, nuke stages and expanded/collapsed details.
- Preserve existing desktop parity and the five-tab shell unless a separate
  UX proposal supersedes it.

## 7. JSON content

LIFE-1 uses a separate content/runtime contract. It does **not** modify
ACTIVITY-1:

- ACTIVITY-1 keeps `schemaVersion: 1` and root `activities`.
- ACTIVITY-1 remains the loader/selector for staged Hub, raid, platform and
  recovery presentation content.
- LIFE-1 defines a separate LIFE decision/outcome catalog, strict C# loader,
  linter and default-off feature flag such as `Life:Enabled`.
- Hub staged activities continue to use ACTIVITY-1; the LIFE feature flag does
  not change them.

### 7.1 Proposed catalog shape

The proposed LIFE catalog is separate and illustrative. It may use its own
schema version, for example `schemaVersion: 1`, but must not reuse the
ACTIVITY-1 root or loader.

```json
{
  "schemaVersion": 1,
  "contentVersion": "desperanza-life-decisions-v2",
  "featureScope": "raid",
  "decisions": [
    {
      "id": "raid.begin_extraction.low_health_backpack",
      "context": "RAID",
      "option": "begin_extraction",
      "choiceOrOutcomeToken": "begin_extraction",
      "eligibility": {
        "healthMaxPermille": 450,
        "backpackNotEmpty": true
      },
      "reasonTokens": ["health", "bag"],
      "diaryLines": [
        "I chose extraction because my health was low and the bag still held the haul."
      ]
    }
  ]
}
```

The final LIFE schema, file name and loader class need a dated design review.
The proposed file should be separate from
`server/AFKRaiders.Server/Content/Activities/activity-definition.schema.json`.
A strict loader validates roots, IDs, duplicate entries, eligibility values,
choice/outcome IDs, reason tokens and line families. Invalid enabled LIFE
content rejects startup or keeps the existing fallback exactly; it never falls
through to an invented line or mechanical result.

The feature flag `Life:Enabled` is off by default. An off flag preserves the
current route, outcomes and narration. An on flag enables only the approved
LIFE content catalog and an approved LIFE gameplay slice.

### 7.2 Authorable fields

JSON may contain:

- context, subphase, existing map/location IDs;
- archetype and normalized state eligibility;
- approved weight-family IDs and base preference labels;
- decision and outcome IDs;
- choice and reason token metadata;
- factual Diary line pools;
- start/completion/interruption copy when a staged activity actually exists;
- line/family/cooldown metadata.

JSON may not contain:

- item instances or loot outcomes;
- route/target/opportunity/robot winners;
- direct health, greed, credits or Mood changes;
- a chance, random seed or browser deadline;
- arbitrary C# server policy or unapproved content-file names;
- unregistered encounter participants;
- a successful effect without a committed server transaction.
- `schemaVersion: 2` or an `activities` root for the LIFE catalog.

### 7.3 Minimum variety

Before selection is enabled, every real entry should meet:

| Entry | Minimum |
|---|---:|
| real raid decision | 8 factual decision/outcome lines per context/archetype family, or an audited fallback pool |
| zone flavor | 5 lines for a location/condition family |
| outcome | 5 fact-grounded lines for common outcomes, 3 for rare outcomes |
| interruption | 3 lines per interruption reason |
| personality/archetype | 8 distinct shapes per trait, with no exact repeat in the recent governor |

The existing 60% grounded-noun, trait-frame and recency rules from
DIARY VARIETY remain good review screens. LIFE-1 must not load an unapproved
line pool. New copy should be fact-checked against the source event and
preserve the AFK-original deadpan voice.

The LIFE linter has one additional hard rule:

```text
every decision/outcome line
  -> contains the separate actual committed choiceOrOutcomeToken
  AND contains at least one committed reasonToken
  -> pass
else -> ineligible
```

The approved causal `reasonToken` set is `health`, `bag`, `greed`, `nuke`,
`nearby`, `mood`, `shield`, `time`, `gear`, `preparation`, `route`, and
`settlement`. Choice/outcome labels are not reasons and therefore are not
accepted in this set. The line may add a joke after the fact/reason; it may not
substitute style for the missing fact.

## 8. Balance

### 8.1 Proposed matched simulation

Run future LIFE-1 against the current rules in a matched 64-seed cohort:

- 64 seeds;
- two Raiders/seed unless the workload is deliberately expanded;
- identical IDs, trader state, robot state, loot and admission timing;
- matched 24-hour and 96-hour runs for each arm, with identical seeds, initial
  state, scheduler and stable server checkpoints within each horizon;
- current branch and LIFE-1 branch differ only by the approved life-brain
  overlay;
- recovery/knockout/Discharge replay state remains real and distinct.

The 96-hour run supplies the cumulative 96-hour frame plus `[0,24)`,
`[24,48)` and `[48,96)` reporting windows. The 24-hour run is onboarding
evidence only and is not a proxy for mature 48-96-hour behavior.

At minimum, measure two LIFE-1A arms:

| Arm | Scope |
|---|---|
| G6-only | existing `Health <= 18`/non-empty Backpack probabilistic extraction plus utility route/search/join/extract |
| G6 + below-10% | G6-only behavior plus the authorized strict below-10%-health abandon-and-attempt arm |

The below-10% arm is not an assumed control result. It must report
abandonment counts, extraction attempts, successful departures, KOs and nuke
deaths separately before any designer acceptance.

Measure and report:

- raids/day;
- credits/day;
- knockouts in the 24-hour, cumulative 96-hour and mature 48-96-hour windows;
- mean and median extraction age;
- nuke deaths;
- high/medium/low split;
- carry-out loot value;
- KO-to-next-depart delay;
- rail or brain option distribution;
- no-input/absent-Handler behavior.

Raw seed and event rows belong in `docs/evidence/` CSV and are outside the
human summary.

### 8.2 Proposed targets

Targets below are proposed guardrails for designer review, not accepted tuning.

| Metric | Proposed target |
|---|---|
| Raids/day | median within ±10% of current control; no p5 collapse or >10% p95 increase |
| Credits/day | median within ±10% or modest +5-10% upside for useful risk choices |
| Knockouts | no >5% relative increase at common danger tiers |
| Extraction timing | fewer nuke deaths and no median extraction older than 1320 seconds; 95% of voluntary departures should retain route/vehicle reserve |
| Nuke deaths | no increase; proposed hard guard target <=1.0% of Raider-seed deployments in the 64-seed cohort |
| Low danger | no large unattended viability loss |
| High danger | no reduction of the existing safety/readability guard or unreviewed High survival spike |

For the separately authorized below-10% arm, balance acceptance is stricter:

- no increase in nuke deaths versus control;
- no large KO increase versus control;
- any extra successful extraction is offset in the report by no duplicate loot,
  settlement or KOs;
- extraction attempts and successes remain replayed and distinguishable from
  ordinary G6 low-health attempts.

The final accepted target must use the latest matched implementation baseline,
not a historical report or a 20-minute example.

## 9. Migration and slice plan

### 9.1 Smallest first slice

The smallest slice that may make the game feel alive is:

**LIFE-1A - Raid brain + extraction + unified raid stream**

- keep the existing five-location graph and all existing edges;
- replace fixed Raider route choices with a seeded utility choice among
  search here, move adjacent, join an eligible nearby encounter and begin
  extraction; current-location unresolved loot must be admitted as the search
  action before movement, and each search resolves once through the three
  existing residence beats;
- preserve existing three-residence beats and timing unless a separate dated
  slice changes them; they are implementation details of the selected search,
  not separate no-loot pre-steps;
- prohibit ordinary ready-action movement while that search is active; only
  existing robot/low-health/nuke/exit interrupts may leave it;
- score a destination searched in the last 15 minutes lower and prefer
  connected locations that still contain an opportunity this Raider has not
  searched;
- apply the G6 low-health go input and hard nuke guards;
- add the separate below-10%-health abandon-and-attempt rule only in the
  explicitly enabled, measured arm;
- preserve all combat, loot, ownership, departure and settlement code;
- derive a raid-only Current Action box and one choice/outcome Diary stream;
  one visible result/interruption line per search uses the real place and
  committed result, while mechanical beat and private receipt rows remain
  details;
- retain raid facts in Activities & Events, including shared participants,
  hazard chains and owner-private technical receipts; defer any later removal
  to LIFE-1B or a separately approved display slice;
- no Hub brain, no tube/wing/Medical Wing gameplay, no new zones and no JSON
  gameplay effects.

This is a **GAMEPLAY** slice. It will require a new rules version and parity
hash disclosure if outcomes, timing or route behavior changes.

### 9.2 Following slices

| Slice | Scope | Mode | Expected parity-hash impact | Proposed balance acceptance vs current control |
|---|---|---|---|---|
| LIFE-1A | raid search/move/join/extract utility, stay-vs-go, and raid Current Action + Diary while retaining authoritative Activities & Events | **GAMEPLAY** | expected new hash; disclose old/new bytes, cause and outcome | raids/day median within ±10%; credits/day median within ±10% or modest +5-10%; KOs no >5% relative increase; nuke deaths no increase and proposed hard guard <=1.0% of seed deployments |
| LIFE-1B | Hub brain for idle/social/rest/prepare/depart over the existing economy; keep ACTIVITY-1 staged Hub activities; any raid-side Activities & Events consolidation remains separately approved | **GAMEPLAY** | expected new hash if departure/readiness, hub timing or approved presentation changes behavior | raids/day no >10% median decrease; credits/day within ±10%; KOs and nuke deaths no relative increase |
| LIFE-1C | extraction/platform/tube/wing/Medical Wing presentation in the unified stream | **DISPLAY** | unchanged if all deadlines/outcomes stay byte-identical | no balance change; verify byte identity, 390 px layout and no phantom time/receipt |
| MAP-1 | new map zones/danger tiers/topology/content | **GAMEPLAY** | expected new hash; requires its own matched baseline | new content arm: raids/day 90-110% control, credits/day 90-120% control, KOs/nuke deaths no increase until the designer sets exact targets |

Each line marked DISPLAY must prove byte-identical simulation outcomes and
unchanged S6-1 parity unless a separate fact changes. Any change to
encounter, route, HP, extraction or recovery timing is GAMEPLAY.

### 9.3 Existing slices

| Existing/future slice | LIFE-1 relationship |
|---|---|
| `ACTIVITY-1b` | existing approved Hub staged-activity presentation. LIFE-1B retains it as the Hub stage source and must not replace ACTIVITY-1. |
| `ACTIVITY-1c` | staged display-only RAID/platform/tube presentation. LIFE-1A/LIFE-1C may reuse presentation patterns but must not invent routes or effects. `EXTRACT-RECIPIENT-1` merged through PR #59, so the old block no longer applies. |
| `ACTIVITY-KO-1` | implemented and merged through PR #69. The 2027-01-01 ruling accepts the replay-safe 46-raids/day at-KO Discharge arm; LIFE-1C consumes its 1-hour Medical Wing/Discharge lifecycle as current authority. |
| `ACTIVITY-1d/e` | future effect-bearing content. LIFE-1 does not treat it as a shortcut to new loot, healing or Credits; every effect needs separate approval and server policy. |
| `EXTRACT-RECIPIENT-1` | prerequisite for extraction/platform truth. LIFE-1 uses only actual platform participants and exact event recipients. |
| `ENCOUNTER-PLAN-1` | no approved plan or file of that name was found. Any future shared-battle/participant-tag plan must be independently scoped and reconciled before LIFE-1 references or extends it. |
| `MAP-1` | separate future map/topology/danger-tier slice. LIFE-1A may not add zones or higher-danger locations. |
| `ACTIVITY-KO-1` balance ruling | accepted by the 2027-01-01 ruling at 46 raids/day with at-KO Discharge, matching KO-0b and 4.2% below the 48-raid control. |

### 9.4 Rule and parity impacts

The plan may select different presentation or narration content with no rules
change only if:

- server state and timing remain byte-identical;
- the S6-1 hash remains unchanged: post-KO-1 is
  `EDA9EFE1492108DB8190EE8A663DEE6396939DC630ACAAA474C5B6F64AD3958D`;
  `520134135BB01B42CA6597C3F106EC36FA7B467232033CD4A13AD671DA62EA74` is the
  pre-KO-1 baseline retained by `ACTIVITY-KO-1-report.md`;
- the rules version remains unchanged;
- any narration-only change uses an actual content/schema version and a recorded
  explanation;
- compatibility fingerprints are regenerated and disclosed only for
  intentional presentation changes;
- LIFE-1A retains raid-side Activities & Events, and any later removal requires
  separate approval plus equivalent player-visible source details and receipts.

If utility choices affect route, opportunity, encounter or extraction timing,
use a new rules version, matched balance evidence and old/new parity hash
disclosure.

## 10. Risks and open questions

| Risk/question | Recommended answer |
|---|---|
| Does LIFE-1 replace ECON-1/ECON-2 utility? | No. Keep the existing economy ordered and utility-scored. LIFE-1 only adds a bounded Hub/life option layer after the existing economy pass. |
| Can LIFE-1A move beyond adjacent locations or invent danger zones? | No. LIFE-1A preserves the five-location graph and existing route edges. `MAP-1` owns topology, zone/danger-tier and content expansion. |
| Should movement be a random roll or utility choice? | LIFE-1A uses deterministic utility among existing legal adjacent locations. Stable seeded tie-breaking is recorded; no random teleport or higher-danger invention is allowed. |
| Does LIFE-1 change multiplayer world pools or matching? | No. `MP-1/S6-4b` remains separately gated. LIFE-1 may not alter admission, world pools, population, matching or topology. |
| Does danger × time × greed affect encounters and loot? | A future GAMEPLAY arm may measure this, but no formula is active under this plan. |
| Does life utility replace the G6 low-health/urgency extraction rule? | No. `Health <= 18` plus a non-empty Backpack remains eligible for a probabilistic G6 attempt. LIFE-1 adds it to the go-score but does not force success. |
| Does LIFE-1A add a below-10%-health rule now? | It is implemented as the separately authorized/default-off measurement arm. The failed 64-seed result does not approve production enablement. |
| Does a nuke always interrupt a chosen route or encounter? | Yes. The world deadline and Courtesy Flash must preserve existing precedence. Utility cannot extend time. |
| Can a nearby Raider be joined without exact co-presence? | No. Real Raider only, same live world, exact location, open encounter and current eligibility. |
| Can the life brain decide for a Downed or terminal Raider? | No. LIFE-1 skips both states; the existing survival timer and settlement path remain authoritative. |
| Does PvP/theft return? | No. It remains parked and outside LIFE-1. |
| Can a life-brain output choose a purchase or loot recipient? | No. Economy and ownership remain C#-validated server policies. |
| Can a model decide outcomes? | Only future approved design; LIFE-1's first implementation should use replayable C# utility. AI may only rank approved options or voice facts behind journaled decisions. |
| Should Handler nudges change probability or direct an action? | Change weights temporarily only. Never select a route, target or item. |
| Should the separate Activities/Events view be removed immediately? | No. LIFE-1A retains it. Any LIFE-1B or later consolidation requires separate dated approval and equivalent player-visible source-event details, shared participants and owner-private receipts. |
| Does LIFE-1 change the ACTIVITY-1 schema? | No. ACTIVITY-1 stays at `schemaVersion: 1` with root `activities`. LIFE-1 uses a separate catalog, strict loader, linter and default-off feature flag. |
| Is ACTIVITY-KO-1 a current LIFE-1C authority? | Yes. PR #69 merged it, and the 2027-01-01 ruling accepted the replay-safe 46-raids/day at-KO Discharge arm, matching KO-0b. |
| Should All Raiders receive all nearby facts? | No. Continue owner-filtered private inventory/vitals and only shared eligible participant facts. |
| Where should the first diary line come from when a real choice has no authored pool? | Reuse the existing factual authored fallback; no generation may claim an outcome or choice that did not commit. |
| What happens if JSON content is missing or invalid? | Reject startup or fallback exactly to the existing catalog according to the current loader contract. Never invent a game effect or line slot. |
| Can a UI bar be used to infer or complete a phase? | No. UI may animate only a confirmed server deadline/stage. |
| What is the first implementation acceptance? | LIFE-1A is not complete until deterministic replay, 64-seed balance guard, no-Handler behavior, exact-location joins and 390 px stream checks pass. |

## 11. Acceptance checklist for a later implementation

A later LIFE-1 slice is not complete until it demonstrates:

- 30-second server decisions are repeatable and replay-safe;
- every normalized input is 0-1, stored permille remains permille, every
  weight family sums to 100, and every final score is 0-100;
- absent Handlers lose no state or outcomes;
- LIFE-1A movement stays on the current connected graph and exact-location eligibility;
- MAP-1 and MP-1/S6-4b remain outside LIFE-1A;
- the existing G6 low-health attempt remains probabilistic;
- the below-10% rule remains default off after its authorized failed measurement;
- low-health and nuke safety rules preserve existing precedence;
- extraction cannot be extended past the shared deadline;
- search/loot/settlement remains once-only and unique;
- every Diary decision/outcome line is grounded in a source event, names the
  actual choice/outcome and contains at least one approved reason token;
- LIFE-1A retains authoritative raid-side Activities & Events beside Current
  Action and Diary; no removal is part of that acceptance checklist;
- ACTIVITY-1 remains `schemaVersion: 1` with root `activities`;
- LIFE-1 has a separate strict loader, linter and default-off feature flag;
- ACTIVITY-KO-1 is current authority after PR #69 and the 2027-01-01
  replay-safe 46-raids/day acceptance ruling;
- Hub, raid and post-raid locations are readable at 390 px;
- the current rules, README and web expected-version surfaces stay aligned;
- old/new parity, fingerprints and balance evidence are disclosed;
- every open balance/tuning item remains stopped for designer review.
