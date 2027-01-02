# AFK Raiders systems contract

Status: current reconciled contract for planning and implementation. Gameplay
values remain experimental unless a verified entry explicitly says otherwise.
Last reconciled: 2026-12-19.

This document resolves the authority and terminology drift between the main
game design, multiplayer brief, implementation ledger, proposal documents, and
the current server/UI. It does not authorize a proposal merely by describing
it.

## Authority order

Use these sources in order:

1. [Implementation progress](IMPLEMENTATION_PROGRESS.md#agent-handoff-checkpoint)
   for the current verified step, active implementation, frozen behavior,
   decisions, blockers, evidence, and next action.
2. This document for the reconciled cross-system contract, vocabulary, and
   current-versus-future boundaries.
3. [README](../README.md) and the three synchronized rules-version surfaces for
   implemented runtime behavior.
4. [Multiplayer rebuild brief](MULTIPLAYER_REBUILD_BRIEF.md) and
   [game design](GAME_DESIGN.md) for confirmed product direction and the
   original main-game baseline. Inline supersession notes take precedence over
   historical wording.
5. Reports and proposals for measured evidence or proposed future work only.
   `Status: proposal`, design-only, and historical sections never become
   implementation authority without a dated decision.

The stable S/G step IDs are history and dependency labels. A checked step means
only that bounded slice was verified; it does not mean a whole milestone,
balance target, or proposed product feature is complete.

## Product boundary

AFK Raiders is an autonomous zero-player extraction RPG with social PvPvE. The
Handler is in Desperanza; the Raider moves, searches, fights, trades, prepares,
extracts, and returns autonomously. Human meetings occur only between actual
Raiders in the same current server-owned raid. Saved snapshots and NPCs are
never presented as live human Raiders.

The server owns the timeline, membership, locations, opportunities, robot
state, RNG-derived choices, ownership, and settlement. Clients render
owner-filtered projections and submit validated, deduplicated intent. Browser
timers, polling, reconnects, and narration never advance gameplay or decide
ownership.

Disconnecting the Handler does not remove the Raider or erase unfavorable
outcomes. A server outage requires durable recovery policy; browser replay is
not an authority source.

## Handler and autonomous economy

The Raider sells, buys, equips, repairs, stashes, prepares, and decides when to
depart. Current decisions use deterministic, trait-weighted server-owned
utility scoring. That is current behavior, not a permanent ban on future
approved decision systems.

The Handler uses spendable Signal actions only:

- existing field actions and Ready Up;
- existing Spend/Save economy nudges;
- no item-specific buy, sell, equip, repair, staging, or route selection;
- no action bypasses cost, eligibility, validation, ownership, deadlines, or
  deterministic ordering.

The one designated Secret Hidden Pocket remains a narrow documented Handler
exception. Any additional direct item/lifecycle control requires a separate
product decision and authorization.

### Current G6 early distress/support exit

The existing G6 exit is a probabilistic **extraction attempt**, not a
guaranteed retreat action or a second lifecycle. On each 30-second decision
deadline, `RaidSimulation.CurrentExtractChance` normally remains zero before the
danger-specific minimum extraction age. The lockout has two exceptions:
deadline urgency (the exit window has 180 seconds or less of margin) bypasses
the minimum age for any eligible Raider, and a Raider with `Health <= 18` plus
a non-empty Backpack can attempt early even without urgency. An urgent late
entrant can therefore attempt extraction while healthy and with an empty
Backpack. `RaidConditions.ExtractChance`
adds 0.10 to the ordinary roll chance at that health threshold, and
`RaidSimulation.ProcessWorldTime` performs the deterministic roll. On a
successful roll it sets `EmergencyExtract`, interrupts the current eligible
activity, removes that Raider from any open search membership, clears the
route and builds the shortest extraction path through `InterruptForExit`.
Handler `CallExtract` is a separate validated Signal action that enters the
same emergency-extraction interrupt path through `ExecuteCallExtract`.

This seam changes no survival state by itself and guarantees neither vehicle
arrival nor successful departure. Normal extraction travel, platform timing,
boarding, combat interruption rules, ownership and settlement still apply.
Any future low-health retreat design must start from this seam and explicitly
decide trigger, probability, route interruption, combat behavior and success
before implementation.

## One event stream, two readable surfaces

The domain has one authoritative committed-event stream. Diary and
Activities/Events are projections of that stream, not separate simulation
engines.

### Committed event

A committed event records a fact that the server has resolved. It has:

- one stable source identity and authoritative order;
- scope: world, Raider, shared encounter, or presentation;
- actual participants at commit time;
- source facts and structured effects;
- privacy/recipient rules;
- idempotent source-keyed journal delivery;
- optional narration, which cannot replace the source facts.

### Presentation classes

Every committed event is assigned presentation metadata without changing its
domain meaning:

| Class | Purpose | Main surface |
|---|---|---|
| `Ambient` | Optional authored/validated Raider observation with no unsupported actor, loot, damage, or state claim | Diary |
| `Activity` | Start/progress/completion/interruption for a server-owned task | Now plus Activities/Events |
| `SharedEvent` | A real shared opportunity, crossing, robot, or extraction fact involving actual co-present Raiders | Activities/Events; optional concise Diary summary |
| `Outcome` | A committed material result such as allocation, defeat/escape, Downed/KO, extraction, or settlement | Activities/Events plus Diary summary where useful |
| `Details` | Mechanical receipts and private/technical effects kept behind the player-readable result | Event details or Development diagnostics |

A pacing-only row such as `QuietCap` is presentation state, not a committed
world event and not a crossing/shared-event metric.

### Diary/Comms

Diary is the ambient and personality story stream. It may contain:

- authored Raider observations;
- phase/Handler acknowledgements;
- concise summaries of material committed outcomes;
- settlement and outcome cards tied to their source event.

A Diary sentence must remain true if the server event is replayed. It may not
invent a recipient, rival, item, damage source, rescue, victory, or causal
Handler result.

### Activities/Events

`Now` is the single current server-owned activity summary. Activities/Events
provides current and recent authoritative threads and event history:

- travel, searching, packing, recovery, extraction, Downed, and robot combat;
- hazard warning and actual impact;
- shared opportunity and shared robot participants;
- owner-private allocations, damage, shield/supply effects, and settlement;
- interruption and stale/expired event state.

The same shared event may fan out to every eligible participant, but each
participant retains a distinct private receipt.

### LIFE-1A raid stream (authorized 2027-01-01)

When `Life:Enabled` is active, raid choice and outcome lines belong to the
unified raid stream. The raid Current Action is a server projection in the
format `RAID · map › zone › action › participants`, with a server-owned The
Courtesy Flash stage. These events do not run a client-side simulation.
Decision/outcome rows carry committed `choiceOrOutcomeToken` and `reasonTokens`
metadata; natural first-person text explains the actual choice and reason and
is linter-checked against the committed event.

LIFE-1A retains raid facts in the authoritative Activities/Events projection
and also adds concise committed summaries and details to the unified Diary
stream. Hub and non-raid entries remain there as well. Any later raid-side
retirement requires separate dated approval and equivalent player-visible
details/receipts. LIFE-1A does not authorize a Hub brain, post-raid gameplay,
new topology, combat changes or JSON effects.

### ACTIVITY-KO-1 balance ruling (2027-01-01)

ACTIVITY-KO-1 is accepted at the replay-safe 46 raids/day result with the
at-KO Discharge arm, matching KO-0b and 4.2% below the 48-control baseline. The
superseded 41/day result is not current evidence. This ruling closes the
separate at-KO balance gate. `ACTIVITY-1c` is no longer described as blocked by
`EXTRACT-RECIPIENT-1`; that prerequisite merged through PR #59.

## Shared-world eligibility

Current participation requires all of the following:

- the Raider is a real admitted participant in the same live world;
- the Raider is at the exact event location at the server-owned arrival/join
  cutoff;
- the event is still open under its explicit deadline/state;
- the Raider is eligible for that event type;
- no saved snapshot, queued Raider, departed Raider, home resident, NPC, or
  AI/test identity is substituted for a human participant.

Traveling Raiders are not present at their origin for eligibility. Exact
simultaneous deadlines use stable server ordering. A late arrival may observe
an exhausted event but cannot reset its deadline or retroactively receive
ownership.

Future `ZoneId` eligibility must be separately defined and must not silently
broaden the current exact-location rule.

## Shared opportunities and finite loot

The world owns each shared opportunity and its one finite lifecycle. A search
or robot cargo event must:

1. open once for the selected world opportunity;
2. admit only eligible actual participants;
3. close on its explicit deadline or terminal event;
4. create/resolve its final reward set once;
5. transfer each unique instance to at most one owner exactly once;
6. mark the opportunity exhausted or resolved;
7. keep extraction, KO/pocket, stash overflow, and durable settlement as later
   custody transitions rather than second rewards.

Current G6 weighted loot is finalized at the committed search-resolution
point. The initial world item rows are finite slot/candidate reservations, not
allocatable owner state. They are never awarded to a Raider and are replaced by
the one final selected item set at close. This preserves the verified seed and
distribution while making the authority boundary explicit. A presentation,
schema, or documentation change may not re-roll, duplicate, prematurely grant,
or later overwrite an owner-committed unit.

Solo, cooperation, and contest are terminal outcomes:

- no second resolution on repeated scheduling;
- exact contest ties use stable identity order;
- private item recipients are filtered per Handler;
- the shared terminal fact remains compatible for all actual participants.

The robot defeat reward bundle is created once. Actual capped positive damage
and stable join/identity order determine eligible allocation; a late or
zero-damage Raider is not granted equal credit by narration.

## Shared robot combat

Robots have one health pool per current world and one shared encounter state.

Current sequence:

1. The first eligible actual Raider opens combat.
2. A later actual arrival may join and participates from the next due round.
3. Each participant rolls outgoing weapon damage in stable order.
4. Actual damage is capped to the shared remaining HP.
5. Killing damage ends combat without a final retaliation.
6. If the robot survives, it resolves its incoming attack for each active
   participant.
7. Each participant applies owner-private defensive and supply state.
8. The encounter ends on defeat, round cap/escape, no eligible fighters, or
   an authorized interruption path.
9. Defeat cargo is allocated once from the committed eligible contributions.

### Outgoing damage

The current and planned contract remains **weapon-only**:

```text
base roll in the equipped weapon's inclusive damage range
  -> apply the weapon damage multiplier
  -> deterministic integer rounding
  -> cap to remaining shared robot HP
```

Raider Level, skills, traits, or future stats do not add outgoing raw damage.
Any future change to that rule requires a new designer decision, balance arm,
and rules-version change.

### Incoming damage

Current normal-world robots select one reviewed attack from the pinned
COMBAT-ATTACK-1A profile for each shared round:

```text
selected attack raw damage
  -> current approved pre-shield modifiers
  -> shield mitigation and charge/durability effects
  -> remaining damage to Condition
  -> autonomous supply/revive/Downed handling
```

The current 1A names vary at equal weights, but the raw values remain exactly
8/12/18 and all gameplay outcomes remain fixed-equivalent. The values are
experimental balance, not permanent robot capability. The selected name/raw
value is committed once per round and persisted for replay.

Value-varying 1B profiles, stronger robots and special attack effects remain
future work. Any such implementation requires:

- an explicit catalog and event field;
- stable selection by world/robot/round;
- recorded validation/replay;
- one-lever matched balance evidence and exact value approval;
- no AI/model authority;
- the same shield-to-Condition pipeline;
- a coordinated rules-version/fingerprint update.

## Environmental hazards

Hazards belong to the authoritative world and actual location occupancy.
A forecast is not impact. Only Raiders present and active at the committed
impact time receive the owner-private damage/effects. A shared warning may be
visible to several Raiders while resulting Condition, shield, supply, and
Downed consequences remain private.

Activities/Events must preserve the causal chain from warning to impact and
then to any interruption, Downed, or KO. A Diary summary is allowed but may
not imply an impact on an absent Raider.

## Extraction and settlement

Extraction is an individual terminal decision and custody transition inside a
shared world. A shared vehicle may be called once, joined during an explicit
boarding window by independently eligible Raiders, and settles each Raider
individually.

Extraction and KO are mutually exclusive terminal outcomes for a Raider.
Repeated commands, callbacks, scheduler passes, reconnects, or crash recovery
cannot:

- settle twice;
- restore and consume the same item twice;
- mint a duplicate item;
- duplicate coins/stock/Signal refunds;
- replay a closed loot or robot outcome.

Pocket, weapon, shield, supply, stash, and balance loss/retention follow the
verified ownership contracts. Narration must link to the actual committed
settlement receipt.

## Activities and Hub events

An activity is a server-owned timed state with a stable identity, current
location, start/expected end, progress, status, source events, summary, and
ending/interruption line. Hub errands and raid activities remain separate from
ambient messages.

Every enrolled Raider resolves to one current authoritative Home or raid
activity. Home activities continue during paused duty and absent-Handler play;
completion starts the successor at the same server timestamp, and raid
admission interrupts without refunding an already committed visit service
charge. The active identity, timing and interruption facts survive durable
Raider checkpoint replay.

Hub flavor normally may not move stock, coins, health, Mood, Greed, Signal,
readiness, admission, repair, wear, or the authoritative preparation plan.
The approved Last Call Canteen visit is the sole current coin exception: 5
credits are committed once at visit start when affordable, the receipt is
private, and debt is never created. The browser can animate progress but
cannot create or complete the activity.

### ACTIVITY-1 staged activities

ACTIVITY-1 is a presentation/content adapter around existing server-owned
deadlines; it is not a second simulator, timer, settlement path or Handler
control. The four contexts are:

1. `HUB` — canonical Home places and existing Hub visit/errand deadlines;
2. `RAID` — exact map `LocationId` participation and existing travel,
   search, encounter and deadline activity;
3. `EXTRACTING` — the existing platform call/boarding window and the approved
   first-minute tube mapping, with no lifecycle extension;
4. `KNOCKED_OUT` — carried-home settlement, the persisted 1-hour Desperanza
   Medical Wing recovery, and Discharge/timeout exit. The timeout comes from
   the one server-side `MedicalWingRecoveryDuration` rules constant.

Only `HUB` and the staged `KNOCKED_OUT` Medical Wing presentation are
implemented as data-driven activities. Discharge costs 3 Signal and is
idempotent for one recovery instance. Timeout wins an exact tie. Selection
never crosses contexts, and `ZoneId` is authored copy metadata rather than
shared-event eligibility.

Activity JSON may request only whitelisted server-side policies. It cannot
select an item, route, opportunity, robot, target or winner; create ownership;
mint Credits; change HP directly; alter deadlines; bypass stock, inventory,
ownership, settlement or Signal validation; or invent a policy. Every request
is revalidated and committed by authoritative server code; failure must not
produce success narration.

For the implemented Hub slice, stage captions are not Diary rows; one staged
Hub activity owns the quiet window and emits its committed start, any
committed-effect receipt and its completion/interruption. Future longer staged
activities follow the plan's 6-10 minute ordinary Diary cadence in addition
to those start/effect/end facts. The approved future Medical Wing planning
target is 6-9 minutes plus the existing 10-minute hard-silence safeguard.
Actual material facts remain immediate and separate from optional activity
narration.

The reconciled plan and implementation boundary are in
[ACTIVITY-1-plan.md](ACTIVITY-1-plan.md). See
[ACTIVITY-1b-report.md](ACTIVITY-1b-report.md) for the implemented Hub slice.

## Maps, zones, and future content

The current world uses one hard-coded five-location route graph:

- Entry Tunnel;
- Market;
- Salvage Yard;
- Service Depot;
- Extraction Platform.

The world selects one zone wrapper, one condition/danger profile, and one
shared robot. Market, Salvage Yard, and Service Depot opportunities are
attached to their current exact locations.

Future schemas must distinguish:

- `WorldId`: one authoritative live raid instance;
- `MapId`: the route/location definition used by that world;
- `ZoneId`: an approved district/area grouping inside the map;
- `LocationId`: the exact position used by current participation.

See [WORLD_MAP_SCHEMA.md](WORLD_MAP_SCHEMA.md) for the current IDs, graph,
projection metadata and expansion gates.

More locations, robots, zones, maps, loot, and stronger robots are content or
rules slices; their availability in lore does not authorize runtime use. New
world pools, admission grouping, and matching wait on S6-4b and measured
population/fairness work.

## AI and authored narration

AI may enrich committed narration or be used in future approved decision
designs; that does not make an AI output an authoritative event. Current
optional generation remains outside domain mutation and uses authored fallback,
validation, backpressure, staleness guards, and source-ID upserts.

Future AI-controlled Raiders, Handlers, residents, or directors must be clearly
labelled, validated, idempotent, privacy-reviewed, and kept separate from
human-only crossing/balance metrics. The shared human event contract is not
changed by AI permission.

## Production and privacy boundaries

Development diagnostics and development identities remain Development-only.
The normal Production player projection excludes:

- source/technical IDs and internal DTO fields;
- hidden probability, odds, modifiers, weights, and balance data;
- model/provider status and raw AI diagnostics;
- another Raider's private inventory, Condition, shield/supplies, destination
  deadline, or other hidden state;
- raw technical journal rows when the same facts already have a player view.

Production gameplay with AllowList or Everyone must have durable SQL
persistence and must fail startup rather than silently run in memory. The
currently deployed environment must be verified operationally; code and
documentation alone are not deployment evidence.

## Rules, fingerprint, and change control

Current synchronized build identifier:
`desperanza-bal-4-arm3-econ3b-ko1-life1a-v1`.

`RaidSimulation.RulesVersion`, `web/src/App.vue`'s `expectedRulesVersion`, and
the README's current version must match.

LIFE-1A remains default off. New worlds created with
`Life:Enabled=false` persist the effective runtime version
`desperanza-bal-4-arm3-econ3b-ko1-v1`; enabled worlds persist the LIFE-1A build
identifier above. Restored worlds retain their pinned effective version even
when a coordinator's current flag differs.

- Documentation, routing, projection, and narration-only work may not bump the
  rules version.
- A gameplay, timing, damage, participation, ownership, settlement, or balance
  change requires one bounded decision, matched evidence, a deliberate rules
  version bump, and synchronized version surfaces.
- Presentation-only work must preserve gameplay and settlement parity.
- A proposal remains proposal-only until a dated ledger decision authorizes its
  bounded slice.

## Proposals that do not modify this current contract

The following remain future work unless separately authorized:

- direct PvP/theft or forced transfer — **parked "not now, maybe later"**;
- rescue, retreat branches, trades, favors, or relationship mechanics;
- rare/chained mechanical events;
- story memory with behavioral effects;
- AI/learned combat or economy decisions;
- same-zone expansion beyond exact current locations;
- new maps/world pools and public population expansion;
- stronger robots, value-varying attack arms, progression combat modifiers,
  and new rewards.

See [COMBAT_ATTACK_PROFILES.md](COMBAT_ATTACK_PROFILES.md) for the
implemented fixed-equivalent 1A runtime contract, durable replay pipeline,
receipt/privacy boundary and separately gated value-varying arms.
