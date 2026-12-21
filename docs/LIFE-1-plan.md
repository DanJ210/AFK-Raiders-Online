# LIFE-1 - Autonomous Raider life decision brain and one story stream

Status: **proposal only; no runtime, rules, content, UI or balance implementation
authorization.** The plan reconciles the active GodVille-like life-loop direction
with the server-authoritative contracts already implemented or separately gated.

Authority: [`SYSTEMS_CONTRACT.md`](SYSTEMS_CONTRACT.md),
[`IMPLEMENTATION_PROGRESS.md` Agent handoff checkpoint](IMPLEMENTATION_PROGRESS.md#agent-handoff-checkpoint),
[`ACTIVITY-KO-1-report.md`](ACTIVITY-KO-1-report.md), and
[`COMBAT_ATTACK_PROFILES.md`](COMBAT_ATTACK_PROFILES.md).

Current authority: `desperanza-bal-4-arm3-econ3b-ko1-v1`. LIFE-1 must not change
the rules version, `RaidSimulation.RulesVersion`, the synchronized README and
`App.vue` expected values, or the S6-1 parity hash unless a later dated
designer decision explicitly approves a GAMEPLAY slice.

This is the planning handoff for a future LIFE-1 milestone. It does not make
the proposed utility values, loot multipliers, encounter odds, targets or
screen copy current behavior.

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
- **Medical Wing:** ACTIVITY-KO-1 owns a persisted 1-hour recovery timeout and
  cost-3-Signal Discharge. Timeout wins an exact tie. The life brain has no
  gameplay decision until the authoritative recovery commit.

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
| Health | 0-1000 permille of maximum health |
| Shield | charge/durability, if active |
| Bag fullness | backpack count/capacity, with value density |
| Carried loot value | current committed backpack value |
| Secured marginal loot | best additional known opportunity value |
| Greed | existing 0-100 Raider personality |
| Mood | existing -10 to 10 personality |
| Time in zone | authoritative elapsed seconds |
| Zone danger | Low/Medium/High profile |
| Nuke stage/time | existing stage and deadline reserve |
| Archetype/personality | Cautious, Hoarder, Brawler, Gadgeteer |
| Recent outcome | extraction, poor haul, KO, recent near-death |
| Nearby Raiders | actual exact-location participants only |
| Medical/field supplies | current private carried quantities |
| Weapon/gear | usable weapon and shield state |
| Signal nudge | existing temporary action weight; never a route command |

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
- **Move adjacent:** a connected zone/location is available.
- **Push higher danger:** only if a later higher-danger location/zone is
  available and the Raider passes the proposed readiness and nuke-reserve
  guard.
- **Hide/rest:** only if the current context has an existing recovery policy
  and the health/state is eligible.
- **Join nearby encounter:** only an actual exact-location shared encounter
  with current participants and existing eligibility.
- **Begin extraction:** route reserve passes and the nuke margin remains valid.

At first implementation, “higher danger” means a server-known later zone
choice, never random access to a non-adjacent location or a PvP target.

### 2.4 EXTRACTING / tube / Medical Wing options

| Context | Proposed choices |
|---|---|
| EXTRACTING | No route or loot choice. The Raider waits for the existing vehicle/board result and retains only the existing independent Departure/boarding state. |
| TUBE | No gameplay choices. The life stream narrates the existing one-minute post-return ride. |
| MEDICAL WING | No Raider choices during recovery. Discharge remains a validated Handler Signal; timeout remains server-owned. |

This prevents LIFE-1 from becoming a control surface for the recovery lifecycle.

### 2.5 Example weighted choice model

The proposed score is a bounded integer:

```text
optionScore =
  basePreference
  + sum(inputWeight * normalizedInput)
  + archetypeModifier
  + recentOutcomeModifier
  + nearbyRaiderModifier
  + approvedSignalNudge
  - hardGuardCost
```

The server chooses the highest eligible score, with stable seeded tie-breaking.
Signal nudges alter weights only and must record the pending nudge and
expiration. A missing/absent Handler has no penalty.

### 2.6 Example score table: situation 1 - low health, valuable find

Assumptions: 18/40 Health, 500-cr backpack, 200-cr adjacent opportunity,
Medium danger, 780 seconds in zone, nuke margin 420 seconds.

| Archetype | Search here | Move adjacent | Push higher danger | Hide/rest | Begin extraction |
|---|---:|---:|---:|---:|---:|
| Cautious | 28 | 31 | 5 | 62 | 74 |
| Brawler | 48 | 42 | 38 | 18 | 44 |
| Hoarder | 58 | 49 | 47 | 12 | 36 |

In this example Cautious extraction is a forced/strong safety choice, Brawler
may still fight if not under a hard guard, and Hoarder is weighted toward
loot until a hard guard supersedes utility. The low-health Backpack rule and
nuke margin remain authoritative constraints.

### 2.7 Example score table: situation 2 - open Hub window, good gear

Assumptions: preparation complete, duty enabled, 25 coins reserve, complete
weapon, 5-minute social horizon, Mood 2.

| Archetype | Idle/social | Rest | Prepare | Depart |
|---|---:|---:|---:|---:|
| Cautious | 55 | 42 | 18 | 61 |
| Brawler | 48 | 22 | 28 | 68 |
| Hoarder | 41 | 25 | 45 | 63 |

Depart wins only if every existing readiness gate passes. Brawler's higher
depart preference does not bypass health/weapon/onboarding requirements.
Hoarder may choose a final high-value preparation errand instead of departing.

### 2.8 Example score table: situation 3 - extraction platform route near nuke

Assumptions: 31/40 Health, 620-cr backpack, 90 seconds of route/vehicle/boarding
reserve, nuke margin 180 seconds, Cautious mood.

| Archetype | Search/move after platform | Join nearby encounter | Hide/rest | Begin extraction |
|---|---:|---|---:|---:|
| Cautious | 3 | 8 | 18 | 82 |
| Brawler | 16 | 25 | 12 | 67 |
| Hoarder | 20 | 28 | 8 | 62 |

The platform and nuke guards dominate. LIFE-1 must never use a search or nearby
encounter option to cancel a life-saving extraction decision in this state.

### 2.9 Trait modifiers

The values above are examples, not approved tuning.

| Trait | Prefer | Avoid |
|---|---|---|
| Cautious | rest, safety reserve, extraction, nearby shield/medical coverage | higher-danger push with low health |
| Brawler | fight/join, pushing danger, close searches | hide/rest while health and gear are good |
| Hoarder | valuable adjacent/known loot, finish bag, social/trader checks | immediate low-value extraction or giving away space |
| Gadgeteer | high-value/interesting opportunity, gear upkeep, shield/consumable options | unverified pushes when supplies are depleted |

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
    dangerBase
    + dangerTierWeight
    + timeInZoneWeight * clamp(timeInZone / 600, 0, 1)
    + greedWeight * clamp(greed / 100, 0, 1)
    + archetypeModifier
    + recentOutcomeModifier,
    0,
    encounterChanceCap
  )
```

Proposed cap guidance is 35% of a 30-second tick for ordinary opportunities and
separate existing robot/hazard deadlines; it is not an approved tuning value.
The world deadline, vehicle, boarding and robot state remain higher precedence.

Loot quality may use an existing-separate roll:

```text
lootQualityBias =
  dangerTierBonus
  + timeInZoneBonus
  + greedyBonus
  - bagFullnessPenalty
  + moodPersonalityBonus
```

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

LIFE-1 may expose this as a strong safety score or a stricter presentation,
but it must not turn it into a guaranteed retreat or change the HP threshold
without a separate dated gameplay decision.

## 4. Extraction decision

### 4.1 Proposed stay and go formula

Normalize each input to 0-100 and keep the result in whole permille.

```text
stayScore =
  30 * greedNorm
  + 25 * marginalLootNorm
  + 15 * bagRoomNorm
  + 12 * dangerChallengeNorm
  + 10 * timeInZoneNorm
  + 8 * archetypeGreedModifier

goScore =
  35 * healthSafetyNorm
  + 25 * carriedLootNorm
  + 15 * nukeMarginNorm
  + 10 * bagFullnessNorm
  + 8 * shieldSafetyNorm
  + 7 * recentFailurePenaltyNorm

goMargin = goScore - stayScore
```

`healthSafetyNorm` decreases sharply at low health. `nukeMarginNorm` is based
on time remaining after route reserve, vehicle arrival and boarding; it must
not use a browser countdown.

A go decision is eligible if `goScore >= stayScore + hysteresis`. Hysteresis
prevents a Raider from oscillating between stay and go every tick. The
suggested starting hysteresis is 8 points; this is proposed, not approved.

### 4.2 Hard guards

The brain must:

1. force go when the existing low-health early-extract rule succeeds;
2. force go when nuke margin is less than shortest route/travel reserve plus
   vehicle arrival, 30-second boarding and one 30-second decision interval;
3. force go if health is zero, already Downed or terminal;
4. force go if bag space is full and no higher-value marginal opportunity is
   known enough to justify the risk;
5. never choose movement or rest after the nuke margin reaches the safety
   reserve;
6. never promise arrival before the platform/vehicle deadline;
7. use the existing extraction interrupt path rather than a parallel timer.

### 4.3 Worked examples

**Example A - greedy but healthy**

- Health: 38/40
- Greed: 78
- Carried value: 700
- Bag: 7/12
- Marginal known loot: 450
- 8 minutes in zone
- 330 seconds nuke margin

The example stay score is approximately 77 and go score 60. It is reasonable
to stay, but the Raider must reevaluate every tick and apply hysteresis.
The existing low-health and urgency rules remain separate.

**Example B - high haul, declining health**

- Health: 20/40
- Greed: 35
- Carried value: 1,100
- Bag: 11/12
- Marginal loot: 80
- 11 minutes in zone
- 260 seconds nuke margin

Example stay score is approximately 41 and go score 88. Go wins even for a
Hoarder. Bag fullness and declining health supersede the remaining small
loot appetite.

**Example C - low-health Backpack**

- Health: 16/40
- Greed: 15
- Carried value: 180
- Nuke margin: 600 seconds
- Danger: Medium

The existing low-health rule remains eligible. It is a probabilistic
extraction attempt, not a forced guaranteed extraction, and success still
depends on the existing roll and route/vehicle rules.

**Example D - urgent nuke**

- Health: 35/40
- Greed: 90
- Carried value: 900
- Nuke margin equals route reserve

The safety guard forces begin-extraction. Greed cannot cancel the world
deadline or extend the vehicle.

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

Activities & Events is retired as a separate tab. Technical details remain
expandable under the relevant source event or shared encounter card.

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
| real option choice; departure/readiness; route; extraction stay/go | minute ticks; repeated co-presence | seeds, weights, exact chance internals |
| start/completion/interruption of a server activity | unchanged 20-second filler | browser ETA formatting |
| loot, fight, Downed, KO, extraction, carried haul | neutral repeated presence | private technical differences |
| forced nuke stage; low-health retreat; nearby encounter | stage rerenders | duplicate presentation-only ticks |
| successful/failed trade, repair or discharge | repeated same-state receipt | ledger internals |

The existing pacing tiers and special-fact rules remain: committed special facts
can exceed optional pacing; they must not be merged or hidden as invented
asides.

### 5.4 Pacing

Proposed future pacing:

- material outcome: immediate;
- real decision: immediate or at a 30-second cadence, with no more than one
  optional decision line per decision deadline;
- ordinary raid/Hub aside: 120-second minimum;
- quiet gap: 120-180 seconds of no optional chatter;
- hard quiet cap: 240 seconds for optional chatter;
- burst: maximum one optional line per 45-second window;
- staged activity: start, stage, completion/interruption each earn one line;
- nuke stage: each real stage earns a special fact and no duplicate beat.

Quiet gaps are allowed. Repeated no-effect lines are not required to fill them.

### 5.5 20-minute sample life

The following is an example screen life, not an implementation claim.

| Relative time | Current Action (third person) | Diary (first person) |
|---|---|---|
| 00:00 | `HUB · Desperanza › Gate queue › Stage 1 of 4` | “I am back with a stamped invitation to leave eventually.” |
| 02:00 | `HUB · Canteen › Rest › Stage 1 of 3` | “The Canteen chair has a recovery plan. It starts with paperwork.” |
| 08:00 | `HUB · Gear Weirdos › Prepare › Stage 3 of 4` | “I replaced the loud strap and packed the first useful medicine.” |
| 10:00 | `HUB · Desperanza › Gate queue › Ready` | “My gear is passable; the gate is no longer the problem.” |
| 11:00 | `RAID · Surface route › Entry Tunnel › Pod ride › 00:49` | “The pod ride starts with fewer exits than promised.” |
| 12:00 | `RAID · Surface route › Market › Searching crates › 1 Raider` | “The Market has offered a crate. I have offered to reconsider.” |
| 14:00 | `RAID · Surface route › Salvage Yard › Moving adjacent › 00:12` | “I left the first search and found a shelf still interested in me.” |
| 15:00 | `RAID · Salvage Yard › 2 Raiders › Anxietick encounter` | “Anxietick and I share a finding: neither of us belongs in this aisle.” |
| 16:00 | `RAID · Salvage Yard › Search result › Stage complete` | “I secured 240 cr of salvage and declined to explain the dent.” |
| 17:00 | `RAID · Chassis Graveyard › Push higher danger › 00:18` | “The next zone looks expensive. I have raised my standards.” |
| 18:00 | `RAID · Chassis Graveyard › Low-health stay/go check` | “My bag is valuable; my current plan is already not enough.” |
| 18:30 | `RAID · Chassis Graveyard › Begin extraction › 00:55 ETA reserve` | “I am going. The loot can be reasonable after I am also reasonable.” |
| 19:00 | `EXTRACTING · platform › lift ETA 00:39 › 1 Raider boarding` | “The platform has its own closing system, and it dislikes drama.” |
| 19:45 | `TUBE · lift › 00:15 left › 620 cr secured at arrival` | “The tube agrees I am not at work until I am home.” |
| 20:00 | `HOME · Desperanza › Stash and handoff › Complete` | “My haul reached the Stash. The chair may now hear the full story.” |

The sample intentionally omits routine ticks and uses only real decisions,
outcomes or staged transitions.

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
- Activities & Events is removed; a source-event detail is opened from the
  relevant Diary/outcome card.
- Verify short and long action/Diary text, all equipment variants, one/multi
  participant cards, nuke stages and expanded/collapsed details.
- Preserve existing desktop parity and the five-tab shell unless a separate
  UX proposal supersedes it.

## 7. JSON content

LIFE-1 should reuse the existing ACTIVITY-1 authoring/trust model rather than
introducing a second content runtime.

### 7.1 Proposed catalog shape

The `serverPolicyRef` value below is a placeholder, not a new runtime policy
name. LIFE-1 may reference only an already approved server-side whitelist entry;
JSON authors cannot add or invoke an implementation policy by editing the data.

```json
{
  "schemaVersion": 2,
  "contentVersion": "desperanza-life-v1",
  "contexts": [
    {
      "context": "RAID",
      "zoneIds": ["damp_battlegrounds", "arc_ruins", "stella"],
      "archetypes": ["Cautious", "Brawler", "Hoarder", "Gadgeteer"],
      "decisions": [
        {
          "id": "raid.low_health.begin_extraction",
          "option": "begin_extraction",
          "eligibility": ["backpack_not_empty", "health_at_or_below_18"],
          "serverPolicyRef": "<approved-whitelist-id>",
          "stageLines": [],
          "outcomeLines": [],
          "diaryLines": []
        }
      ]
    }
  ]
}
```

The final schema should be validated as an actual contract. This example is
illustrative; JSON must not invent server fields or bypass C# guards.

### 7.2 Authorable fields

JSON may contain:

- context, subphase, map/zone/location identifiers;
- archetype and state eligibility;
- base preference tags and weight families;
- decision and stage IDs;
- factual Diary line pools;
- start/completion/interruption copy;
- existing-server-policy references;
- line/family/cooldown metadata.

JSON may not contain:

- item instances or loot outcomes;
- route/target/opportunity/robot winners;
- direct health, greed, credits or Mood changes;
- a chance, random seed or browser deadline;
- arbitrary C# server policy names;
- unregistered encounter participants;
- a successful effect without a committed server transaction.

### 7.3 Minimum variety

Before selection is enabled, every real entry should meet:

| Entry | Minimum |
|---|---:|
| staged Hub/raid/wing activity | 3 lines per stage, 3 completion lines |
| real raid decision | 8 factual decision/outcome lines per context/archetype family, or an audited fallback pool |
| zone flavor | 5 lines for a location/condition family |
| outcome | 5 fact-grounded lines for common outcomes, 3 for rare outcomes |
| interruption | 3 lines per interruption reason |
| personality/archetype | 8 distinct shapes per trait, with no exact repeat in the recent governor |

The existing 60% grounded-noun, trait-frame and recency rules from
DIARY VARIETY remain good review screens. LIFE-1 must not load an unapproved
line pool. New copy should be fact-checked against the source event and
preserve the AFK-original deadpan voice.

## 8. Balance

### 8.1 Proposed matched simulation

Run future LIFE-1 against the current rules in a matched 64-seed cohort:

- 64 seeds;
- two Raiders/seed unless the workload is deliberately expanded;
- identical IDs, trader state, robot state, loot and admission timing;
- same 24-hour window and pinned stable server checkpoints;
- current branch and LIFE-1 branch differ only by the approved life-brain
  overlay;
- recovery/knockout/Discharge replay state remains real and distinct.

Measure and report:

- raids/day;
- credits/day;
- knockouts/96-hour and 24-hour;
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

The final accepted target must use the latest matched implementation baseline,
not a historical report or a 20-minute example.

## 9. Migration and slice plan

### 9.1 Smallest first slice

The smallest slice that may make the game feel alive is:

**LIFE-1A - Raid brain + extraction + unified raid stream**

- replace fixed route/three-area residence behavior with a seeded utility choice
  among search, adjacent move, higher-danger move and extraction only;
- add nearby encounter join and hide/rest when existing server states allow;
- preserve all combat/loot/departure/settlement code;
- derive a raid-only Current Action box and one decision/outcome Diary stream;
- no Hub life-brain replacement, no tube/wing brain and no JSON gameplay effects.

This is a **GAMEPLAY** slice. It will require a new rules version and parity
hash disclosure if outcomes, timing or route behavior changes.

### 9.2 Following slices

| Slice | Scope | Label | Prerequisites |
|---|---|---:|---|
| LIFE-1A | raid movement/extraction utility + raid unified stream | **GAMEPLAY** | G6 extraction seams, 64-seed gate, invariant review |
| LIFE-1B | raid-only stream/UI migration, retire raid side of Activities & Events | **DISPLAY** | LIFE-1A or an approved byte-identical presentation adapter |
| LIFE-1C | Hub utility for idle/social/rest/prepare/depart over existing economy | **GAMEPLAY** | leave existing ordered economy intact; 64-seed/absent-Handler checks |
| LIFE-1D | extraction/platform/tube/wing Current Action and Diary | **DISPLAY** | ACTIVITY-1c recipient truth, ACTIVITY-KO-1, existing tube/wing deadlines |
| LIFE-1E | JSON decision/outcome/stage/Diary authoring behind feature gate | **DISPLAY** or **GAMEPLAY** | schema/loader approval and a complete line audit |

Each line marked DISPLAY must prove byte-identical simulation outcomes and
unchanged S6-1 parity unless a separate fact changes. Any change to
encounter, route, HP, extraction or recovery timing is GAMEPLAY.

### 9.3 Existing slices

| Existing/future slice | LIFE-1 relationship |
|---|---|
| `ACTIVITY-1c` | staged display-only RAID/platform/tube presentation. It should reuse the single stream and should not invent routes or effects. It remains blocked until `EXTRACT-RECIPIENT-1` is verified. |
| `ACTIVITY-KO-1` | implemented 1-hour Medical Wing/Discharge lifecycle. LIFE-1 consumes it unchanged for the first life-loop pass. |
| `ACTIVITY-1d/e` | future effect-bearing content. LIFE-1 must not treat it as a shortcut to new loot, healing or Credits; every effect needs separate approval and server policy. |
| `EXTRACT-RECIPIENT-1` | prerequisite for extraction/platform truth. LIFE-1 uses only actual platform participants and exact event recipients. |
| `ENCOUNTER-PLAN-1` | no approved plan or file of that name was found. Any future shared-battle/participant-tag plan must be independently scoped and reconciled before LIFE-1 references or extends it. |
| `ACTIVITY-KO-1` balance guard | remains pending separate designer acceptance. LIFE-1 does not count it as balance certification. |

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
  intentional presentation changes.

If utility choices affect route, opportunity, encounter or extraction timing,
use a new rules version, matched balance evidence and old/new parity hash
disclosure.

## 10. Risks and open questions

| Risk/question | Recommended answer |
|---|---|
| Does LIFE-1 replace ECON-1/ECON-2 utility? | No. Keep the existing economy ordered and utility-scored. LIFE-1 only adds a bounded Hub/life option layer after the existing economy pass. |
| Can a Raider move beyond adjacent locations? | No. Keep connected edges in first implementation. Higher danger is a separate server-known option, not a teleport or arbitrary ZoneId choice. |
| Should a move to danger be a random roll or utility choice? | Use deterministic utility with one stable seeded tie roll for equal scores. Record the chosen option. |
| Does danger × time × greed affect encounters and loot? | A future GAMEPLAY arm may measure this, but no formula is active under this plan. |
| Does life utility replace the G6 low-health/urgency extraction rule? | No. The existing G6 extraction seam remains a hard rule/attempt and LIFE-1 wraps it. |
| Does a nuke always interrupt a chosen route or encounter? | Yes. The world deadline and Courtesy Flash must preserve existing precedence. Utility cannot extend time. |
| Can a nearby Raider be joined without exact co-presence? | No. Real Raider only, same live world, exact location, open encounter and current eligibility. |
| Does PvP/theft return? | No. It remains parked and outside LIFE-1. |
| Can a life-brain output choose a purchase or loot recipient? | No. Economy and ownership remain C#-validated server policies. |
| Can a model decide outcomes? | Only future approved design; LIFE-1's first implementation should use replayable C# utility. AI may only rank approved options or voice facts behind journaled decisions. |
| Should Handler nudges change probability or direct an action? | Change weights temporarily only. Never select a route, target or item. |
| Should the separate Activities/Events view be removed immediately? | Phase it: LIFE-1A raid stream first, LIFE-1B presentation merge, then Hub/extraction contexts. Do not remove data before all source-event details are represented. |
| Should All Raiders receive all nearby facts? | No. Continue owner-filtered private inventory/vitals and only shared eligible participant facts. |
| Where should the first diary line come from when a real choice has no authored pool? | Reuse the existing factual authored fallback; no generation may claim an outcome or choice that did not commit. |
| What happens if JSON content is missing or invalid? | Reject startup or fallback exactly to the existing catalog according to the current loader contract. Never invent a game effect or line slot. |
| Can a UI bar be used to infer or complete a phase? | No. UI may animate only a confirmed server deadline/stage. |
| What is the first implementation acceptance? | LIFE-1A is not complete until deterministic replay, 64-seed balance guard, no-Handler behavior, exact-location joins and 390 px stream checks pass. |

## 11. Acceptance checklist for a later implementation

A later LIFE-1 slice is not complete until it demonstrates:

- 30-second server decisions are repeatable and replay-safe;
- absent Handlers lose no state or outcomes;
- movement stays on connected edges and exact-location eligibility;
- low-health and nuke safety rules preserve existing precedence;
- extraction cannot be extended past the shared deadline;
- search/loot/settlement remains once-only and unique;
- every Diary sentence is grounded in a source event;
- no separate Activities/Events event authority remains;
- Hub, raid and post-raid locations are readable at 390 px;
- the current rules, README and web expected-version surfaces stay aligned;
- old/new parity, fingerprints and balance evidence are disclosed;
- every open balance/tuning item remains stopped for designer review.
