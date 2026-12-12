# SYS-1 - Events, shared events, combat and shared combat

**Status:** Design review only. Stopped for designer review. No code, config,
rules, fixtures, tests or runtime content changed.

**Systems-alignment update (2026-12-11):** the presentation/combat direction is
now recorded in [SYSTEMS_CONTRACT.md](SYSTEMS_CONTRACT.md): coordinated Diary
and Activities/Events, weapon-only outgoing damage, exact current same-location
eligibility, and the 2026-12-12 fixed-equivalent robot attack implementation.
Value-varying and stronger profiles remain future work. This does not approve
SYS-2 through SYS-6 implementation; each remains a separately
authorized slice, with gameplay proposals still gated by matching balance and
rules-version review.

**Baseline capture:** Source, reports and seed-101 examples were captured from
the clean task-start `main` worktree. Later unrelated in-progress changes in
the shared workspace are not incorporated into this frozen review.

**Frozen baseline:** rules version
`desperanza-bal-4-arm3-econ3b-v1`; current RNG streams; settlement and unique
ownership; extraction, knockout and Secret Hidden Pocket semantics; trader-only
Temptrest; once-per-raid weapon wear; no Handler economy controls; no PvP or
theft. Proposals below never change that baseline silently. Any proposal marked
`GAMEPLAY CHANGE — needs designer approval and a new rules version` is not
authorized by this review.

## 0. Open questions

| Designer choice | Recommendation | Why |
|---|---|---|
| Should shared search results name the winner, loser and recipient in the main Diary? | **Yes.** Keep the score, formula and hidden factors out of the player sentence. | The current sentence says what changed pockets but can erase the contest itself; both participants otherwise see the same apparent result. |
| Is combat narration an approach/outcome summary or a round report? | **Approach -> turning point -> outcome.** Keep round numbers, exact damage and shield math in Details. | The game needs a story without recreating the technical log in the Diary. |
| Can a late or low-contribution Raider be shown as assisting without implying equal credit? | **Yes, but use factual roles:** engaged, landed damage, arrived late, withdrew, or ineligible. | "Shared" must not become "the same credit for everyone." |
| Should recurring rivals and grudges affect gameplay now? | **No. Start presentation-only.** Record meetings and callbacks first. | The first problem is visibility and continuity, not AI-targeted or mechanically biased encounters. |
| Should a Handler action claim a causal outcome? | **Only from a committed receipt.** Say a Signal was accepted, which decision it preceded, and what that decision actually did. Never say it guaranteed safety or loot. | The UX must explain whether the Handler mattered without inventing counterfactuals. |
| Should rare events begin with presentation-only oddities or new mechanical outcomes? | **Presentation-only oddities first; rare gameplay events only in a separate approved slice.** | A rare authored setup can be tested for fun and repetition before changing risk, loot or economy. |
| Must S6-4b multi-world concurrency land before SYS-2? | **No for the presentation-first slices. Yes before claiming population-wide shared-event gains or balancing 200/500-player behavior.** | The existing two-Raider rule is enough to prove truthful story composition, but not enough to validate cadence at scale. |

## 1. How it works today

### 1.1 The raid timeline

```mermaid
flowchart LR
    H[Desperanza\nRaider prepares autonomously] -->|30 s admission pulse| W[One active server world]
    W --> D[60 s pod deployment]
    D --> M[Market search]
    M --> B1[First branch\nService Depot or Salvage Yard]
    B1 --> M2[Market\nthree 60-65 s no-reward residence activities]
    M2 --> B2[Second branch]
    B2 --> X[Extraction Platform]
    X -->|independent exit roll or Handler Call Extract| V[Shared 60 s vehicle + 30 s boarding window]
    V --> E[Individual settlement\nExtracted or Knocked out]
    E --> H
```

The current implementation has:

- one authoritative server timeline and one active autonomous world for the
  whole database;
- at most **two Raiders per world**;
- a 30-second admission pulse and no concurrent second world;
- a 300-second admission window, 1,320-second world deadline and independent
  extraction for each Raider;
- a connected, deterministic route. One world still selects one opportunity
  at each of Market, Salvage Yard and Service Depot;
- three 60-65-second, no-reward "Surveying / Checking / Rummaging" activities
  at each visited location;
- 20-second residence diary beats during those activities;
- autonomous search, fight, consumable, exit and settlement decisions. Polling
  never advances or changes outcomes.

At the world boundary, both Raiders have the same condition, danger, zone,
robot state, finite opportunities and deadlines. Each Raider still has private
Condition, weapons, shield, supplies, cargo, terminal result and journal.

### 1.2 Event family inventory

| Family | Committed event kinds | What resolves |
|---|---|---|
| World lifecycle | `DutyAdmission`, `WorldCondition`, `Departure`, `RaidWorldClosed` | World membership, shared condition/zone and closure. `Departure` is the old field-departure fact; the recurring autonomous coordinator additionally journals `DutyAdmission` and closure in the Hub stream. |
| Movement and presence | `Travel`, `Arrived`, `CrossedPaths`, `OpportunityExhausted` | Connected movement, actual co-location and a finite opportunity already used by a prior Raider. |
| No-reward residence | `AreaActivityStarted`, `AreaDiary`, `AreaActivityCompleted` | A committed 60-65-second Surveying/Checking/Rummaging thread. It cannot create loot, damage or an actor. |
| Search and loot | `Search`, `SearchCompleted`, `EncounterResolved`, `ItemAllocated`, `PackingStarted`, `PackingCompleted` | Finite Market, Salvage Yard and Service Depot opportunities; ownership is created once and transferred once. |
| Shared-result recovery | `RecoveryStarted`, `RecoveryCompleted` | The eight-second pause after a contested Salvage result for every participant. |
| Personality and interruption | `PersonalityChanged`, `ActivityInterrupted` | Committed Greed/Mood changes and a search/activity interrupted by extraction. |
| Robot combat | `RobotCombatStarted`, `RobotParticipantJoined`, `RobotRound`, `RobotDefeated`, `RobotEscaped`, `RobotDefeatCargoResolved` | One shared robot, shared remaining health, per-Raider damage, defeat/escape and two world-scoped defeat rewards. |
| Hazards and survival | `HazardWarning`, `ConditionImpact`, `Resilience`, `ShieldAbsorbed`, `UnmitigatedDamage`, `ConsumableUsed`, `Downed`, `KnockedOut`, `HiddenPocketEmpty`, `HiddenPocketSalvaged` | Forecast and actual location impact, shield/health changes, supplies, Downed, terminal knockout and pocket outcome. |
| Extraction | `ExtractionDecision`, `ExtractionStarted`, `SharedExtractionCalled`, `ExtractionJoined`, `ExtractionVehicleArrived`, `Extracted` | Independent Raider choice to leave, one shared vehicle call, possible join during boarding and individual extraction. |
| Deadline | `DeadlineExpired` | World timeout with no completed extraction starts the terminal Downed race. |

#### What the table cannot hide

- `CrossedPaths`, a contest, a cooperation result and a shared robot fight all
  require an actual second Raider in the same current world.
- `AreaDiary` is high-volume committed narration but explicitly creates no
  actor, item, damage or stat effect.
- `PersonalityChanged` is committed every relevant Greed/Mood change, even when
  UX-1b removes it from the main Diary.
- `ItemAllocated` is the authoritative ownership receipt. Ordinary allocations
  are usually thread/detail data after UX-1b; they only become Immediate Diary
  rows when their item value is at least 150.
- `RobotRound` is authoritative but is thread-only. The visible Diary should not
  read like a per-round status console.

### 1.3 Shared searches: solo, contest or cooperation

Each location has one deterministic world-selected opportunity:

- Market: a 10-second, non-contestable two-draw search;
- Salvage Yard: a 12-second, contestable two-draw search;
- Service Depot: a 10-second opportunity that is normally resolved through the
  robot. On robot defeat its generic draws are replaced by the two BAL-2 defeat
  slots.

The same-time order is fixed:

```mermaid
flowchart TD
    A[Travel arrivals admitted] --> B[Robot and shared extraction deadlines]
    B --> C[Search closes]
    C --> D{Contestable Salvage Yard?}
    D -- one participant --> S[SoloSearch: that Raider receives the draws]
    D -- two participants, no Hoarder --> C2[Cooperation: lower backpack value receives first,\nthen alternate by stable order]
    D -- two participants, at least one Hoarder --> T[Contest: highest score receives all draws]
    T --> R[Every participant waits 8 seconds in Recovery]
    C2 --> P[Each participant packs for 2 seconds]
    S --> P
```

The contest score is deterministic:

```text
score = Greed + Aptitude * 3 + Initiative - backpack value / 5
```

Exact ties use stable Slot identity. Request arrival time is not a reflex or
tie-break. There is no PvP, theft or direct Raider target selection.

### 1.4 Robot combat

Current danger profiles:

| Danger | Robot | HP | Raw damage/round | Maximum rounds | Round interval |
|---|---|---:|---:|---:|---:|
| Low | Anxietick | 12 | 8 | 3 | 5 s |
| Medium | Passive-Aggressor Drone | 22 | 12 | 3 | 5 s |
| High | Roomba Prime | 45 | 18 | 4 | 5 s |

Combat sequence:

1. The first actual Raider to reach Service Depot starts the shared robot.
2. Another actual Raider can join later and participate on the next due round.
3. Each due participant rolls seeded weapon damage. Stable participant order
   caps actual damage at remaining shared robot HP.
4. If the robot reaches zero, there is **no final retaliation**.
5. Otherwise the robot attacks every active participant.
6. Resilience trims damage; the shield spends charge and mitigates HP damage;
   medical and shield supplies can be used autonomously after the hit.
7. At zero Condition, a Panic Paddle may revive the Raider immediately;
   otherwise the Raider becomes Downed. A Downed Raider stops fighting.
8. The robot escapes at the maximum round limit, when all fighters are gone, or
   when an interrupt/extraction leaves no active fighter. Escape closes the
   Service Depot opportunity and creates no robot reward.
9. At defeat, exactly two cargo slots are generated. Eligible positive-damage
   contributors are ranked by actual capped damage, join time, Slot and ID.
   The two items are allocated round-robin. Ownership is not duplicated.

```mermaid
sequenceDiagram
    participant R1 as Raider 1
    participant R2 as Raider 2
    participant Bot as Shared A.R.C. unit
    R1->>Bot: Approach / start shared health pool
    R2->>Bot: Join current encounter
    loop Every 5 seconds, up to danger round limit
        R1->>Bot: Seeded capped damage
        R2->>Bot: Seeded capped damage
        Bot->>R1: Raw swipe -> resilience -> shield -> Condition
        Bot->>R2: Raw swipe -> resilience -> shield -> Condition
    end
    alt Robot reaches zero
        Bot-->>R1: Defeated; contribution-ranked cargo
        Bot-->>R2: Same shared outcome; owner-private receipt
    else Round cap / no fighters
        Bot-->>R1: Escaped; no defeat cargo
        Bot-->>R2: Escaped; no defeat cargo
    end
```

There are no authored retreats or rescue actions. Handler Call Extract can
interrupt an active fight through the existing extraction path, but the
visible story currently treats the resulting exit as an ordinary escaped
robot, not as a Raider choice or a rescue.

### 1.5 Hazards

Every 60 seconds, the server forecasts hazards for each of four field
locations. A seeded roll is compared with:

```text
danger base chance * (1 + exposure * 0.5)
```

Base chances are Low 2.5%, Medium 16% and High 20%. The warning resolves 10
seconds later. Damage is applied only to Raiders actually present and active at
the location. A shared warning can affect both Raiders, but the resulting
Condition and shield receipts remain private.

The normal UX-1b router marks `HazardWarning` and `ConditionImpact` as thread
material. It therefore often says nothing in the main Diary before a
subsequent supply, Downed or knockout row. The Handler can see a hazard in the
current raid projection, but the newest-first Diary does not reliably explain
the causal chain.

### 1.6 How committed events become Diary rows

```mermaid
flowchart LR
    C[Committed RaidEvent] --> R{DiaryEventRouting}
    R -->|Diary| P[UX-1b pacing queue]
    R -->|Thread| T[Active/recent thread logs]
    R -->|Details| D[Technical Details / event receipt]
    P --> I[Immediate\nKO, hidden pocket, rare allocation, Handler result]
    P --> F[Fast\nDowned, robot outcome, search outcome]
    P --> N[Normal\n90-150 s weighted slot]
    I --> V[Newest-first private Diary]
    F --> V
    N --> V
```

After UX-1b:

| Current fact | Main Diary treatment |
|---|---|
| `KnockedOut`, `HiddenPocketSalvaged`, `Extracted`, rare `ItemAllocated` (>=150 cr), `FoundWeapon`, Handler result | Immediate; material fact is not suppressed by an aside-repeat guard. |
| `Downed`, robot defeat/escape, raid admission | Fast; waits for at least 30 seconds after the previous visible row. |
| Search start/outcome (`SearchCompleted`, `EncounterResolved`), travel, nonreward activity, extraction start, ordinary supply use and normal asides | Normal 90-150-second slots, weighted and repeat-checked. |
| Same-thread facts inside 45 seconds | Merged into one visible row while every source fact remains in Details. |
| `RobotRound`, ordinary `ItemAllocated`, `ConditionImpact`, `HazardWarning`, `PersonalityChanged` below threshold | Thread/detail data, not normally a standalone Diary row. |
| `Extracted` and `ReturnedHome` at settlement | The player normally sees the compact `ReturnedHome` result, not a separate visible `Extracted` row. |
| Four minutes without a raid row | A queued normal fact is released; if none exists, `Now` is presented as a short committed-state row. |

The visible timestamp is the UX release time, not necessarily the source event
time. That keeps newest-first presentation paced, but it also shifts a
30-second combat or hazard into a one-line result that can no longer be read as
a sequence without opening Details.

### 1.7 Read-only 24-hour seed-101 measurement

**Method.** Three isolated in-memory coordinator runs used the built
`desperanza-bal-4-arm3-econ3b-v1` server:

- start: `2026-11-30T00:00:00Z`;
- world seed 101 followed by the normal incrementing seed stream;
- trader seed 101;
- 24 simulated hours;
- 30-second coordinator sampling, which advances through all explicit
  intermediate deadlines inside `RaidSimulation.Advance`;
- no Handler Signal policy;
- existing UX-1b pacing enabled for visible-journal capture;
- populations of 1, 2 and 5 actual Raiders.

The one-Raider default Slot is Hoarder. The two-Raider run is Hoarder +
Brawler. The five-Raider run is Hoarder, Brawler, Gadgeteer, Cautious and
Hoarder. No project file, fixture or tool was changed. The 30-second measurement
pulse can quantize visible release times differently from the official UX-1b
five-second seed-101 audit, so the official UX-1b rhythm metrics remain the
authority for cadence; these runs are the event/system baseline.

Shared event counts below deduplicate common world-event sequences across
participant journals. Owner-private admissions, loot receipts, damage and
terminal events count once per owner.

| Population | Worlds | Settled Raider raids | Fights/world | Mean observed rounds per started fight | Robot defeated / escaped | Raid Knocked out | Shared search worlds | Shared combat worlds | Crossing worlds |
|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| 1 | 56 | 55 | 0.964 | 2.59 | 34 / 19 | 6 (10.91%) | 0 | 0 | 0 |
| 2 | 85 | 91 | 0.941 | 2.66 | 64 / 16 | 5 (5.49%) | 1 (1.18%) | 1 (1.18%) | 3 (3.53%) |
| 5 | 90 | 176 | 0.911 | 2.56 | 50 / 32 | 28 (15.91%) | 30 (33.33%) | 31 (34.44%) | 81 (90.00%) |

One robot fight is normally 5-20 seconds. The means above count `RobotRound`
receipts plus one terminal round per defeat, divided by fights started. The
one-Raider run includes one unfinished fight; these are not completed-fight
duration measurements. Among resolved fights, defeat / escape rates were
64.2% / 35.8% for one Raider, 80.0% / 20.0% for two Raiders and 61.0% / 39.0%
for five Raiders.

Shared resolution split:

| Population | Solo search | Cooperation | Contest | CrossedPaths events | Shared robot fights |
|---:|---:|---:|---:|---:|---:|
| 1 | 49 | 0 | 0 | 0 | 0 |
| 2 | 72 | 0 | 1 | 4 | 1 |
| 5 | 54 | 9 | 21 | 110 | 31 |

#### Complete committed event counts

Known route kinds are retained at zero when the seed did not exercise them.
Hub-only settlement/economy rows are outside this raid-event table but appear
in the visible tapes where they describe `ReturnedHome`.

| Event type | 1 Raider | 2 Raiders | 5 Raiders |
|---|---:|---:|---:|
| ActivityInterrupted | 53 | 88 | 160 |
| AreaActivityCompleted | 615 | 1,011 | 1,765 |
| AreaActivityStarted | 660 | 1,088 | 1,917 |
| AreaDiary | 1,812 | 2,927 | 5,177 |
| Arrived | 261 | 423 | 766 |
| ConditionImpact | 89 | 151 | 189 |
| ConsumableUsed | 106 | 153 | 179 |
| CrossedPaths | 0 | 4 | 110 |
| DeadlineExpired | 0 | 0 | 1 |
| Departure | 0 | 0 | 0 |
| Deployment | 0 | 0 | 0 |
| Downed | 6 | 5 | 27 |
| DutyAdmission | 56 | 92 | 178 |
| EncounterResolved | 49 | 73 | 84 |
| Extracted | 49 | 86 | 148 |
| FoundWeapon | 0 | 0 | 0 |
| ExtractionDecision | 146 | 256 | 448 |
| ExtractionJoined | 0 | 2 | 26 |
| ExtractionStarted | 53 | 86 | 135 |
| ExtractionVehicleArrived | 51 | 84 | 130 |
| HandlerAction | 0 | 0 | 0 |
| HazardWarning | 84 | 144 | 184 |
| HiddenPocketEmpty | 6 | 5 | 28 |
| HiddenPocketSalvaged | 0 | 0 | 0 |
| ItemAllocated | 278 | 444 | 448 |
| KnockedOut | 6 | 5 | 28 |
| OpportunityExhausted | 0 | 11 | 69 |
| PackingCompleted | 139 | 224 | 319 |
| PackingStarted | 139 | 224 | 320 |
| PersonalityChanged | 1,150 | 1,835 | 3,070 |
| RecoveryCompleted | 0 | 2 | 42 |
| RecoveryStarted | 0 | 2 | 42 |
| Resilience | 167 | 262 | 296 |
| RobotCombatStarted | 54 | 80 | 82 |
| RobotDefeatCargoResolved | 34 | 64 | 50 |
| RobotDefeated | 34 | 64 | 50 |
| RobotEscaped | 19 | 16 | 32 |
| RobotParticipantJoined | 54 | 81 | 113 |
| RobotRound | 106 | 149 | 160 |
| Search | 105 | 162 | 284 |
| SearchCompleted | 56 | 85 | 90 |
| SharedExtractionCalled | 53 | 86 | 135 |
| ShieldAbsorbed | 189 | 293 | 389 |
| Travel | 261 | 423 | 766 |
| UnmitigatedDamage | 6 | 12 | 61 |
| WorldCondition | 56 | 92 | 178 |

The committed stream is dominated by `AreaDiary` and `PersonalityChanged`,
neither of which normally reaches the visible Diary at that volume. Combat is
common (0.91-0.96 fights per world), but shared combat is common only when more
Raiders are waiting to join the same two-seat world.

### 1.8 The single-world cap and shared-event frequency

The S6-4 durable design has one global active raid ID and an active-world
uniqueness constraint. `RaidSimulation.MaxRaiders` is 2. In the existing
24-hour five-Raider queue probe:

- maximum concurrent worlds: **1**;
- at most two Raiders could be field participants;
- first admission: 30 seconds;
- median first admission wait: **1,200 seconds**;
- p95 and maximum first admission wait: **16,950 seconds (4h 42m 30s)**;
- every Raider was admitted at least once only because later worlds recycled,
  not because three additional worlds opened.

This is why the two-Raider seed behaves very differently from the five-Raider
population. With exactly two enrolled Raiders, independent Home stays and
readiness make shared opportunities accidental: only 1.18% of worlds had a
shared search and only 1.18% had a shared robot fight. With five queued
Raiders, the global bottleneck still limits each world to two people but
repeatedly places pairs into the same current world: 33.33% of worlds had a
shared search and 34.44% had shared combat. The cap creates shared meetings by
queue pressure; it does not provide a fair or scalable social population.

## 2. Watch the tape

The committed timelines below collapse only repeated no-effect
`AreaDiary`/activity and routine `PersonalityChanged` blocks; material
committed transitions keep their actual times and order. Visible Diary excerpts
are reproduced exactly from the existing UX-1b path, newest first. Their
timestamps are release times and can differ from source-event times.

### Tape 1 - Ordinary: Low raid, normal win

**Run:** `sys1-1-raid-18`; one-Raider population.

#### A. Committed event timeline

```text
02:10:00 DutyAdmission + Light Fog / Damp Battlegrounds + 60 s pod departure
02:11:00 Arrive Market; start 10 s Retail-Shelf Rummage
02:11:10 Two cargo draws: Bent Scrap Metal (10) + Basic Scrap Metal (8)
02:11:12-02:14:17 Three no-reward Market activities
           9 AreaDiary, 6 AreaActivity events, 4 routine PersonalityChanged
02:14:17 Travel Market -> Service Depot
02:14:29 Arrive; Anxietick 12/12; Raider joins
02:14:34 Raider deals enough damage to leave Anxietick at 1/12;
           shield spends 8 charge and Raider takes 5 Condition damage
02:14:39 Anxietick defeated; two Spent Energy Cores (10 each) allocated;
           combat had 1 surviving RobotRound
02:14:41-02:17:45 Three no-reward Service Depot activities
02:17:45-02:20:59 Return to Market; three no-reward activities
02:21:11 Arrive Salvage Yard; start 12 s Humming Crate
02:21:23 SoloSearch; Prototype Chip (Faulty) (20) + Twisted Scrap Metal (12)
02:21:25-02:24:37 Three no-reward Salvage Yard activities
02:24:47 Reach Extraction Platform; first Greed Check says stay
02:25:30 Greed Check says leave; call shared train
02:26:30 Train arrives; 30 s boarding
02:27:00 Extract successfully
```

#### B. Visible Diary, newest first

```text
02:27:00 ReturnedHome
I make Desperanza again.
Raider: I returned in one recognized body shape and several administrative pieces.

02:27:00 ExtractionStarted
I call the train.
Raider: I consider leaving an investment in future rummaging.

02:25:00 AreaActivityStarted
I begin a fresh check at Extraction Platform.
Raider: I'm surveying the exits; optimism is not a route marker.

02:21:30 EncounterResolved
I finish the search at Salvage Yard; Prototype Chip (Faulty) and Twisted Scrap Metal change pockets.

02:21:00 Travel
I leave Market for Salvage Yard.
Raider: I read the tube map's arrows; none has any interest in follow-up questions.

02:18:30 AreaActivityStarted
I begin a fresh check at Market.
Raider: I'm taking field notes; the margins are mostly reservations.

02:15:00 RobotDefeated
I finish the search at Service Depot; Spent Energy Core changes pockets.
Raider: I survived the chassis meeting; minutes will be distributed later.

02:14:30 RobotCombatStarted
I approach an A.R.C. unit.
Raider: I entered strategic denial mode; it is a recognized posture.

02:12:30 AreaActivityStarted
I begin a fresh check at Market.
Raider: I'm inspecting the buckles; trust is good; industrial stitching is better.

02:11:30 SearchCompleted
I finish the search at Market; Bent Scrap Metal and Basic Scrap Metal change pockets.

02:10:00 RaidAdmission
I join another raid. Desperanza stamps me away with suspicious speed.
```

#### C. Critique

The raid lasted 17 minutes and produced a complete, readable success. It still
contains almost no escalation:

- three long no-reward activity blocks exist mainly to fill route time;
- a fight that caused a five-Condition hit is reduced to "approach" and
  "survived" with no turning point;
- the two identical robot rewards are presented as one Spent Energy Core
  sentence, so the player cannot see that two unique items were created;
- extraction happened because of a 30-second autonomous roll, but the visible
  line at `02:27` says the vehicle was called as if the committed call had just
  occurred.

### Tape 2 - Knockout: loot at risk disappears in a hazard chain

**Run:** `sys1-2-raid-13`; Dev was the only Raider in this world at the
selected events.

#### A. Committed event timeline

```text
22:48:00 DutyAdmission + Apology Weather / Chassis Graveyard + pod departure
22:49:00 Arrive Market; start Retail-Shelf Rummage
22:49:10 Recover Vernerider (140) + Single Sock (5)
22:50:50 Hazard warning: Market, 22 raw damage in 10 s
22:51:00 Impact; mood trims 3; shield loses 19 charge; 11 Condition damage
22:52:37 Arrive Salvage Yard; start Humming Crate
22:52:49 SoloSearch; Messy Circuit Bundle (35) + Prototype Chip (Faulty) (20)
22:53:50 Second warning at Salvage Yard
22:54:00 Impact; shield loses 19; 10 Condition damage
22:55:50 Third warning
22:56:00 Impact; shield loses 20; 11 Condition damage;
           Duct-Taped Capacitor restores 35 shield charge
22:56:00 Extraction roll says stay
22:57:30 Extraction roll says leave; travel to platform
22:57:41 Call 60 s shared service elevator
22:57:50 Platform warning: 22 raw damage in 10 s
22:58:00 Impact; shield spends 20; 10 Condition damage; Dev becomes Downed
22:58:05 Knocked out by Apology Weather; four items / 200 cr lost;
           Secret Hidden Pocket empty
```

#### B. Visible Diary, newest first

```text
22:58:30 KnockedOut
I am Knocked out; the floor has better lobbyists; I check the hidden pocket.
Raider: I am applying confidence at a range best measured in apologies.

22:58:30 ExtractionStarted
I call the service elevator.
Raider: I count the doors; four is paperwork disguised as transport.

22:58:00 Downed
I go down; the floor accepts my face as a proposal.
Raider: I go forward with apologies available later; the details can jog.

22:56:00 ConsumableUsed
I use Duct-Taped Capacitor.
Raider: My dignity is not covered by the warranty.

22:54:00 AreaActivityStarted
I begin a fresh check at Salvage Yard.
Raider: I'm arguing with my backpack zipper like it has legal standing.

22:53:00 EncounterResolved
I finish the search at Salvage Yard; Messy Circuit Bundle and Prototype Chip (Faulty) change pockets.
Raider: I met the complication at conversational volume plus confidence.

22:49:30 SearchCompleted
I finish the search at Market; Vernerider and Single Sock change pockets.
Raider: I am bringing momentum; the details may follow.

22:48:00 RaidAdmission
I join another raid. Desperanza stamps me away with suspicious speed.
```

#### C. Critique

The committed facts form a clear hazard story. The Diary does not:

- four impacts occur, but zero hazard rows are visible;
- the 140-credit Vernerider is not visually marked as the haul's anchor after
  its ordinary search row;
- the knockout row hides the lost four-item / 200-credit consequence in
  Details;
- the elevator call appears at the same release time as the knockout, after
  the Raider is already Downed, so newest-first presentation can look
  contradictory;
- there is no visible statement that extraction failed because the last
  hazard hit the platform during the vehicle wait.

### Tape 3 - Big haul: a 900-credit jackpot with no jackpot moment

**Run:** `sys1-2-raid-73`; Dev, High danger.

#### A. Committed event timeline

```text
15:21:00 DutyAdmission + Overtime Red / The Staycation Celebration
15:22:00 Arrive Market; recover Rusted Spork (10) + Single Sock (5)
15:25:34 Arrive Service Depot; Roomba Prime 45/45
15:25:39 Round 1: Raider damage leaves 33/45; shield 14; 8 Condition damage
15:25:44 Round 2: 24/45; shield 15; 7 damage; Blue Bandage restores 15
15:25:49 Round 3: 9/45; shield 14; 7 damage
15:25:54 Roomba Prime defeated
15:25:54 Chassis Data Shard (Prime Archive) (900)
           + Chassis Data Shard (60) allocated to Dev
15:26:50 Hazard warning at Service Depot
15:27:00 Overtime Red impact: 14 Condition damage;
           Green Bandage +10; Fizz Cell +20 shield charge
15:29:50 New warning at Market
15:30:00 Impact: 13 Condition damage; another Fizz Cell used
15:30:30 Greed Check says leave
15:30:38 Call service elevator
15:31:38 Vehicle arrives
15:32:08 Extract with 975 cr allocated during the raid
```

#### B. Visible Diary, newest first

```text
15:32:08 ReturnedHome
I cross back under Desperanza.
Raider: I leave the raid behind; home resumes its usual paperwork.

15:31:30 ExtractionStarted
I call the service elevator.
Raider: I leave while the next crate is still only a possibility.

15:29:30 AreaActivityStarted
I begin a fresh check at Market.
Raider: I consider this floor plan a strongly worded suggestion.

15:27:30 ConsumableUsed
I use Green Bandage.
Raider: I applied the field supply with full respect for its warnings.

15:26:00 ItemAllocated
I finish the search at Service Depot; Chassis Data Shard (Prime Archive) and Chassis Data Shard change pockets.
Raider: I hold a coupon; it is a promise with arithmetic attached.

15:25:30 Travel
I leave Market for Service Depot.
Raider: I read the tube map's arrows; none has any interest in follow-up questions.

15:23:30 AreaActivityStarted
I begin a fresh check at Market.
Raider: I'm arguing with my backpack zipper like it has legal standing.

15:22:30 SearchCompleted
I finish the search at Market; Rusted Spork and Single Sock change pockets.
```

#### C. Critique

This is the intended "big haul" emotional peak, but it reads like another
search:

- the 900-credit item is not named as rare, valuable or a jackpot;
- the preceding Roomba Prime defeat is merged into the item row and is not
  visible as a combat outcome in its own right;
- the four rounds, three hits, bandage and shield pressure disappear;
- the Handler cannot see the raid's 975-credit risk moving down to 0 at risk
  in the Diary; the end card should carry that fact later, but the feed does
  not celebrate or contextualize it.

### Tape 4 - Shared/contested: the contest happened, but the loser cannot see it

**Run:** `sys1-2-raid-2`; Mira and Dev.

#### A. Committed event timeline

```text
19:10:00 Mira and Dev admitted to the same Low world and depart in separate pods
19:11:00 Both arrive at Market and begin the same search
19:11:00 CrossedPaths at Market
19:11:10 Search: Mira receives Bent Scrap Metal; Dev receives Basic Scrap Metal
19:14:24 Mira arrives at Salvage Yard; starts Questionable Cache Recovery
19:14:29 Dev arrives and joins the still-open search
19:14:29 CrossedPaths at Salvage Yard
19:14:36 Contest: Mira wins both draws, Messy Circuit Bundle (35)
           + Prototype Chip (Faulty) (20); Dev receives none
19:14:36 Both enter an 8-second Recovery
19:21:11 Mira reaches Service Depot and starts Anxietick 12/12
19:21:16 Mira deals 6; 4 Condition damage
19:21:21 Mira deals 3; 4 Condition damage; robot remains 3/12
19:21:24 Dev arrives and joins the active fight
19:21:26 Mira deals the final 3 before Dev's next round;
           Anxietick is defeated
19:21:26 Only Mira has positive actual damage and receives both rewards
19:26:30 Dev calls extraction
19:27:00 Mira independently joins the same train
19:27:30 Vehicle arrives
19:28:00 Both extract independently
```

#### B. Visible Diary, newest first

**Mira**

```text
19:28:00 ReturnedHome
I cross back under Desperanza.
Raider: I return to Desperanza; it asks no questions about the happier version.

19:28:00 AreaActivityStarted
I begin a fresh check at Extraction Platform.
Raider: I'm conducting a clipboard-free study of salvageable regret.

19:25:30 ItemAllocated
I finish the search at Service Depot; Spent Energy Core changes pockets.
Raider: I consider sentiment a perfectly legitimate accounting category.

19:21:30 RobotDefeated
I get the report: Anxietick is disabled; its cargo is claimed.

19:20:30 AreaActivityStarted
I begin a fresh check at Market.
Raider: I'm inspecting empty fittings; even my greed needs directions.

19:18:30 PersonalityChanged
My priorities shift; plans protest.
Raider: I can call that future infrastructure without a straight face.

19:16:30 Search
I finish the search at Salvage Yard; Messy Circuit Bundle and Prototype Chip (Faulty) change pockets.
Raider: I'm conducting research; the clipboard would only introduce bias.

19:15:00 EncounterResolved
I finish the search at Salvage Yard; Messy Circuit Bundle and Prototype Chip (Faulty) change pockets.

19:14:00 Search
I finish the search at Market; Bent Scrap Metal changes pockets.
Raider: I'm listening for the hum; I prefer my bad decisions with a soundtrack.

19:12:00 AreaActivityStarted
I begin a fresh check at Market.
Raider: I'm checking the sightlines; my dignity prefers an unobstructed escape.

19:11:30 SearchCompleted
I finish the search at Market; Bent Scrap Metal and Basic Scrap Metal change pockets.

19:10:00 RaidAdmission
I join another raid. Desperanza stamps me away with suspicious speed.
```

**Dev**

```text
19:28:00 ReturnedHome
I return to Desperanza.
Raider: I return to Desperanza; it asks no questions about the happier version.

19:26:00 Travel
I leave Service Depot for Extraction Platform.
Raider: I'm budgeting my optimism for the return journey.

19:23:30 AreaActivityStarted
I begin a fresh check at Service Depot.
Raider: I'm checking my straps; I prefer my baggage attached.

19:21:30 RobotDefeated
I get the report: Anxietick is disabled; its cargo is claimed.

19:21:00 Travel
I leave Salvage Yard for Market.
Raider: I'm following the route; my instincts are strictly advisory.

19:18:30 AreaActivityStarted
I begin a fresh check at Market.
Raider: I'm surveying the exits; optimism is not a route marker.

19:16:00 PersonalityChanged
My priorities shift; plans protest.
Raider: I met the complication at conversational volume plus confidence.

19:15:00 EncounterResolved
I finish the search at Salvage Yard; Messy Circuit Bundle and Prototype Chip (Faulty) change pockets.

19:14:00 Search
I finish the search at Market; Basic Scrap Metal changes pockets.
Raider: I'm listening for the hum; I prefer my bad decisions with a soundtrack.

19:12:00 AreaActivityStarted
I begin a fresh check at Market.
Raider: I'm checking the sightlines; my dignity prefers an unobstructed escape.

19:11:30 SearchCompleted
I finish the search at Market; Bent Scrap Metal and Basic Scrap Metal change pockets.

19:10:00 RaidAdmission
I join another raid. Desperanza stamps me away with suspicious speed.
```

#### C. Critique

The server state is social and consequential, but the story is false by
omission:

- Dev's `EncounterResolved` says the items "change pockets" without saying
  they moved to Mira, that Dev lost the contest, or why both had Recovery;
- Dev joined the robot at 3/12 HP and landed zero damage, but the visible result
  only says "cargo is claimed";
- Mira receives both robot items while Dev receives no explicit credit,
  blame or late-arrival explanation;
- neither Handler sees a clean two-Raider sequence: crossed paths is thread
  data, contest labels are compacted away and extraction join is absent;
- the visible Market search row repeats both item names to both players while
  private recipient rows later say only "my" item, making ownership harder to
  interpret than the committed state.

### Tape 5 - Robot fight: a four-round High escape

**Run:** `sys1-1-raid-39`; Mira, High danger.

#### A. Committed event timeline

```text
11:40:30 DutyAdmission + Overtime Red / Chassis Graveyard
11:41:40 Market loot: Broken Servo (20) + Rusted Spork (10)
11:45:12 Salvage loot: Messy Circuit Bundle (35)
          + Chassis Encrypted Drive (Broken) (18)
11:48:30 Market hazard: 30 raw; resilience trims 5; shield loses 25;
           14 Condition damage; Blue Bandage restores the full 14
11:51:48 Roomba Prime starts at 45/45
11:51:53 Round 1: 36/45; 7 Condition damage; resilience and shield matter
11:51:58 Round 2: 28/45; 7 damage; bandage +5; Fizz Cell +20 charge
11:52:03 Round 3: 20/45; 7 damage; bandage +5; Fizz Cell +20 charge
11:52:08 Round 4: 13/45; 7 damage; bandage +5;
           round limit reached; Roomba Prime escapes; no Depot cargo
11:52:08-11:55:12 Three no-reward Service Depot activities
11:56:20 Platform hazard warning
11:56:30 Platform impact: 30 raw; shield spends 25; 14 Condition damage
11:57:00 Autonomous exit choice; call service elevator
11:58:00 Vehicle arrives
11:58:30 Extract with 83 cr allocated
```

#### B. Visible Diary, newest first

```text
11:58:30 ReturnedHome
I cross back under Desperanza.
Raider: I come back carrying less fear and more straps.

11:57:00 ExtractionStarted
I call the service elevator.
Raider: I count the doors; four is paperwork disguised as transport.

11:55:30 AreaActivityStarted
I begin a fresh check at Extraction Platform.
Raider: I consider this floor plan a strongly worded suggestion.

11:52:30 RobotEscaped
I approach an A.R.C; unit; I use White Bandage; I use Fizz Cell; I hear Roomba Prime left the fight; The locker stays closed for this raid.
Raider: I outlast the A.R.C. argument; it has stopped generating replies.

11:48:30 ConsumableUsed
I use Blue Bandage.
Raider: I use the carried supply; its label refuses to promise character development.

11:46:30 AreaActivityStarted
I begin a fresh check at Salvage Yard.
Raider: I'm arguing with my backpack zipper like it has legal standing.

11:45:30 EncounterResolved
I finish the search at Salvage Yard; Messy Circuit Bundle and Chassis Encrypted Drive (Broken) change pockets.
Raider: I consider restraint an optional accessory.

11:42:00 SearchCompleted
I finish the search at Market; Broken Servo and Rusted Spork change pockets.
```

#### C. Critique

The fight has several genuine dramatic beats:

- Roomba Prime remained at 13/45 HP when its round limit expired;
- shields, resilience and Fizz Cells repeatedly prevented the fight from
  becoming a knockout;
- three White Bandages kept the Raider fighting;
- escape cost the Raider the Depot opportunity.

The visible row turns that into one semicolon chain with mangled `A.R.C;`
punctuation. There is no setup, close-call turning point or explicit "13 HP
left" tension. The result hides that the Raider survived because supplies and
the shield worked, which makes the gear loop less memorable.

## 3. Problem list

Ranked by impact on "fun to watch."

### P1 - Shared outcomes are mechanical but often narratively false by omission

The two-Raider tape records a contest and a contribution-ranked robot defeat.
Dev's main Diary says the Salvage items "change pockets" and the robot's cargo
"is claimed," without saying that Mira received all of them. A player cannot
reconstruct whether they lost, helped or arrived too late.

### P2 - Combat has no visible turning point

Combat is 1-4 identical five-second rounds. The main Diary gets approach and
outcome. Shield saves, close calls, comebacks, supplies and "13 HP remained"
remain in thread/Details. High combat can be consequential but reads as a
single status update.

### P3 - Shared events are rare in a natural two-Raider run

The seed-101 run with two Raiders produced:

- crossing paths in 3.53% of worlds;
- a shared Salvage contest/cooperation in 1.18%;
- shared robot combat in 1.18%;

The one-active-world cap is not the only reason. Home residence, independent
routes and the 12-second Salvage deadline must also overlap. With five Raiders,
queue pressure raises shared results sharply, but only because everyone waits
behind the same two-seat world.

### P4 - Hazards can decide the raid without reaching the Diary

The knockout tape contains four forecast/impact chains in one raid. None becomes
a visible hazard line. The Handler sees a capacitor, Downed and knockout, then
has to infer the location-specific cause. It is especially confusing when the
last hit happens during extraction boarding.

### P5 - The visible loot story loses ownership and scale

Ordinary `ItemAllocated` rows do not reach the main Diary. Search compaction
shows names but not who received them, value, total haul at risk or that a
900-credit result is exceptional. The 900-credit jackpot is presented as an
ordinary two-item search row.

### P6 - Most events resolve in the same deterministic shape

- Market always splits or gives the finite draws.
- Salvage is either solo, cooperation or an all-or-nothing Hoarder contest.
- Service Depot always has the same danger-specific robot and defeat/escape
  outcome.
- Each arrival runs the same three nonreward activities.
- Extraction is always 60-second call plus 30-second boarding.

The text varies, but the setup/outcome grammar repeats.

### P7 - Shared combat has participants but weak roles

The server knows join time, actual damage, who was Downed and who was
contribution-eligible. The Diary does not expose a shared result:

- "I did most of the damage."
- "You arrived for the last strike."
- "We both took a hit."
- "The other Raider kept the unit occupied while I withdrew."

No rescue event currently exists, so those moments cannot be invented.

### P8 - Moments often have no remembered consequence

Mira can repeatedly meet Dev, win a contest, beat the same named robot or find
the same favorite item, and the next raid has no continuity. There is no
visible rival, streak, scar, reputation, favored item or follow-up callback.
The AI-2 memory design remains design-only.

### P9 - Handler Signals lack a committed "this mattered" receipt

The action row can say accepted, rejected or applied, but the later committed
choice is usually not linked back to the action in a player-readable sequence.
Calm/Pressure and Call Extract are consequential, yet the Handler cannot
quickly answer "did that cost save the haul?"

### P10 - Routine volume and story volume use the same source

In the largest run, 5,177 committed `AreaDiary` events and 3,070
`PersonalityChanged` events compete for presentation with 82 robot fights and
30 shared search outcomes. UX-1b solves cadence by suppressing volume; it does
not make the remaining facts a story.

### P11 - A world bottleneck blocks the product promise

At five Raiders, the first-admission p95/max is 4h 42m 30s and only one world
exists. Repeated "crossing" is not evidence that the architecture can support
the requested social density. S6-4b is required before public shared-event
claims, not necessarily before presentation prototypes.

## 4. What makes a good moment

For this game, a good Diary moment has four parts:

```text
SETUP -> COMPLICATION -> OUTCOME -> REMEMBERED CONSEQUENCE
```

1. **Setup:** a committed fact gives the Handler a reason to care.
   - A valuable item is in the Backpack.
   - A High robot blocks the Depot.
   - Mira and Dev reach the same live search.
   - The Handler has just spent Signal.
2. **Complication:** the next committed fact makes the setup uncertain.
   - The shield is nearly empty.
   - The robot remains at 13/45 after four rounds.
   - A Hoarder forces a contest.
   - The platform is warned before the vehicle arrives.
3. **Outcome:** one factual result closes the immediate question.
   - Defeated, escaped, won, lost, extracted, Downed, saved by a supply.
4. **Consequence:** something changes and remains worth remembering.
   - Cargo is at risk or secured.
   - The rival won and now has a callback.
   - The shield proved useful but needs repair.
   - A Signal demonstrably changed the next legal decision.

### Variety principles for a zero-player game

- **Escalate, do not enumerate.** One warning, one turning point and one
  outcome are stronger than every round and receipt in the main Diary.
- **Make rare mean memorable.** A rare event should alter the setup or
  consequence, not merely use rarer adjectives.
- **Use recurring facts.** "The same robot again" matters only if the prior
  encounter exists in this Raider's memory.
- **Favor streaks over raw totals.** "Third clean extraction" is more watchable
  than an isolated lifetime number.
- **Use callbacks with a cooldown.** A callback should reference the last
  factual anchor, rest for several entries and expire when contradicted.
- **Let equipment fail or save the day.** Shields and supplies should appear
  at the moment their committed effect changes the likely story, not as every
  numerical receipt.
- **Keep social credit asymmetrical and true.** Shared result does not mean
  shared credit, shared loot or equal blame.
- **Show consequences at two scales.** Immediate: "I lost the Depot cargo."
  Durable: "This is the second Roomba Prime escape with this weapon."
- **Reserve the joke for the interpretation.** The first clause states what
  happened. The second gives the Raider's wrong lesson, understatement or
  bureaucratic framing.

No proposed principle copies another game's content or world.

## 5. Proposals

### 5.1 Combat moment composer

- **Classification:** `PRESENTATION ONLY`.
- **What changes:** Build one presentation group for each robot encounter from
  committed `Started`, `Round`, shield/supply turning points and terminal
  outcome. Emit at most approach, turning point and outcome. Preserve every
  receipt in Details.
- **Moment created:**

  > I step in on Roomba Prime.
  > The Fizz Cell keeps my shield alive while the unit is one good argument
  > from failure.
  > Roomba Prime leaves on the final round. The Depot locker files a missing
  > chaperone report.

- **Balance/economy impact:** None; no gameplay timing, damage, items or wear
  changes.
- **Effort:** M.
- **Risks:** Over-aggressive merging can hide a material Downed or Handler
  action; merged facts need source-ID and privacy tests.
- **S6-4b first?** No.

### 5.2 Shared result truth

- **Classification:** `PRESENTATION ONLY`.
- **What changes:** Display one common shared fact plus a recipient-private
  receipt. Contest rows explicitly say who won; cooperation says how the draws
  were split. Shared combat says who did damage, who arrived late and who
  received cargo.
- **Moment created:**

  > Mira wins the Salvage cache; Dev leaves with the argument.
  > I arrived with a sound strategy and no remaining receipts.

- **Balance/economy impact:** None. This changes visibility of existing facts,
  including current contribution eligibility.
- **Effort:** M.
- **Risks:** Another player's name or private inventory must never leak outside
  the committed shared result. Score/factor details stay hidden.
- **S6-4b first?** No.

### 5.3 Signal action -> committed consequence

- **Classification:** `PRESENTATION ONLY`.
- **What changes:** Link an accepted Handler Signal to the next relevant
  committed decision without claiming a counterfactual. The Handler card shows
  `Accepted`, `Applied`, `Expired` or `Rejected`; the later Diary row says what
  changed. Add a compact "Signal mattered" marker only when a decision was
  actually applied.
- **Moment created:**

  > The Handler's Calm reaches my next exit decision.
  > I leave with the crate still theoretical. The Handler has called that
  > progress.

- **Balance/economy impact:** None; existing Signal costs and scoring stay
  frozen.
- **Effort:** S.
- **Risks:** Causality must not be overstated for a Signal whose state change
  would have happened anyway. Expired/refunded and insufficient-Signal paths
  need distinct UI.
- **S6-4b first?** No.

### 5.4 Hazard setup and consequence

- **Classification:** `PRESENTATION ONLY`.
- **What changes:** Pair the warning with the actual impact at the same
  location. Show a shared setup, then a private Condition/shield consequence.
  If the impact is the cause of Downed, knockout or interrupted extraction,
  keep that link in the main row.
- **Moment created:**

  > Apology Weather gives Market ten seconds to reconsider its footing.
  > The shield takes the hit; I reach the platform on an unfavorable invoice.
  > The last impact arrives while the elevator is still making an entrance.

- **Balance/economy impact:** None.
- **Effort:** S-M.
- **Risks:** Warning and impact can be separated by a different activity state;
  stale warnings must not imply an impact on an absent Raider.
- **S6-4b first?** No.

### 5.5 Loot stakes and rare/allocation framing

- **Classification:** `PRESENTATION ONLY`.
- **What changes:** Add a compact allocation row that names the recipient and
  whether this raid's Backpack is now the player's main stake. Mark catalog
  rarity from authoritative data, not drop chance. Inline a 1-3 item raid
  manifest on extraction/knockout.
- **Moment created:**

  > Chassis Data Shard (Prime Archive) enters my Backpack; its price tag turns
  > the ride into a nervous system.
  > I extract with the shard. The Stash has requested a larger opinion.

- **Balance/economy impact:** None.
- **Effort:** M.
- **Risks:** Item value and rarity can mislead if copied without the current
  result; owned weapons and ordinary loot need separate wording.
- **S6-4b first?** No.

### 5.6 Recurring rival and partner callbacks

- **Classification:** `PRESENTATION ONLY` first.
- **What changes:** Store a bounded, factual record of actual meetings, shared
  search outcomes and robot participation. Use it for a callback when the same
  Raiders meet again. No mechanical favoritism, targeting or change to world
  assignment.
- **Moment created:**

  > Dev reaches the same crate first. Again.
  > I note the repeat result for the next meeting and call that experience.

- **Balance/economy impact:** None in the first slice.
- **Effort:** M; L if durable narrator memory is included.
- **Risks:** Co-presence cannot imply friendship or rivalry. Cooldowns, privacy,
  account deletion and contradicted memory need explicit rules.
- **S6-4b first?** No for a bounded two-Raider pilot; yes for meaningful
  population coverage.

### 5.7 Trades and tension without PvP or theft

- **Classification:** `GAMEPLAY CHANGE — needs designer approval and a new
  rules version`.
- **What changes:** Add a server-owned, autonomous exchange protocol between
  actual co-present Raiders: factual offers, acceptance and deterministic
  one-time settlement. The first pilot can allow only a clearly bounded signal
  of intent or shared-extraction coordination; no forced transfer, theft or
  click-speed contest.
- **Moment created:**

  > Dev offers me the Battery route note before the Depot.
  > I keep the crate claim; Dev keeps the favor. The paperwork has finally
  > produced something useful.

- **Balance/economy impact:** Could alter loot ownership, future route pressure
  and wealth distribution even if no item is stolen. Needs matched item-flow
  and exploit tests.
- **Effort:** L.
- **Risks:** Botting, coercion, duplicate settlement, deadlocks, free transfer
  abuse and new privacy surfaces. Favor/debt semantics are undefined today.
- **S6-4b first?** Yes for useful population testing.

### 5.8 Combat turning points, comeback and voluntary retreat

- **Classification:** `GAMEPLAY CHANGE — needs designer approval and a new
  rules version`.
- **What changes:** Introduce a small number of explicit, fact-recorded combat
  branches: a shield save, supply comeback, final-round close call and a
  voluntary retreat decision. Preserve the existing robot and no-PvP contract.
  Extraction interruption should resolve as a retreat receipt, not an
  indistinguishable robot escape.
- **Moment created:**

  > The shield catches the last Roomba Prime swing with one charge left.
  > I stay for one more round; the unit stops at 0 and the Backpack inherits
  > the argument.

- **Balance/economy impact:** Could change defeat/escape rates, medical use,
  shield wear and loot exposure. Needs a one-lever matched balance arm.
- **Effort:** L.
- **Risks:** Retreat may become dominant, raise High survival, or destroy the
  deadline tension. New branch randomness must use deterministic recorded
  streams.
- **S6-4b first?** No for isolated rules; yes for multi-Raider fairness.

### 5.9 Shared combat rescue and credit

- **Classification:** `GAMEPLAY CHANGE — needs designer approval and a new
  rules version`.
- **What changes:** Add a bounded rescue or covering action that is only legal
  between actual co-present Raiders. Record who rescued, who remained fighting
  and the shared terminal result. Cargo eligibility can remain unchanged in
  the first measurement or be separately approved.
- **Moment created:**

  > Dev holds the line while I crawl through the Downed timer.
  > I make Extraction; Dev gets the shared credit and the right to mention it
  > twice.

- **Balance/economy impact:** Changes knockout, extraction and survival rates;
  may shift wealth and reward eligibility if rescue affects contribution.
- **Effort:** L.
- **Risks:** Rescue abuse, cross-world targeting, invented blame and persistent
  safety. This needs authorization, validation and idempotent settlement.
- **S6-4b first?** Yes for population-level verification, although a two-Raider
  fixture can prove the rule.

### 5.10 Rare, chained and location-specific events

- **Classification:** `GAMEPLAY CHANGE — needs designer approval and a new
  rules version`.
- **What changes:** Add an authored event graph: a location-specific setup,
  a rare branch and an optional next event at the following location. The first
  pilot may be informational-only at first commit, but any damage, loot, timer
  or movement branch is a gameplay change.
- **Moment created:**

  > Market's silent locker gives up a service tag, not an item.
  > At Service Depot the tag wakes one extra terminal.
  > I leave the extra warning behind and call that restraint.

- **Balance/economy impact:** Depends on reward, damage and timing. The pilot
  must report event frequency, raid length and downstream robot/hazard exposure.
- **Effort:** M-L.
- **Risks:** Chain events can consume a disproportionate number of minutes,
  repeat too often or create unsupported causality in the narrator.
- **S6-4b first?** No for a one-world content proof; yes before population
  fairness and world-density tuning.

### 5.11 Persistent scars, favorite items, reputation and streaks

- **Classification:** mixed. `PRESENTATION ONLY` for factual memory labels;
  `GAMEPLAY CHANGE — needs designer approval and a new rules version` for any
  stat, decision-weight, reward or encounter effect.
- **What changes:** Maintain small, versioned per-Raider memories derived from
  committed facts: last rescue, repeated robot escape, favorite extracted
  catalog item, clean-extraction streak, contest wins/losses and equipment
  failures. Feed approved active memory into the narrator.
- **Moment created:**

  > The White Bandage survives a third raid.
  > I call it a favorite item; the medical desk calls that evidence of poor
  > decisions.

- **Balance/economy impact:** None for presentation-only callbacks. Any
  reputation or item-affinity modifier needs a separate rules baseline.
- **Effort:** L.
- **Risks:** Privacy, durability, expiry, contradictory facts, repetition and
  account deletion. Memory cannot turn narration into a new source of truth.
- **S6-4b first?** No for one Raider; S6-5 durable private journal is a
  prerequisite for a persistent production version.

### 5.12 Multi-world pacing director

- **Classification:** `GAMEPLAY CHANGE — needs designer approval and a new
  rules version` unless constrained to presentation-only admission grouping.
- **What changes:** After S6-4b, use bounded population telemetry to group
  actual Raiders into worlds without exposing private state. Aim for a useful
  shared-outcome rate, not maximum co-presence. Include queue-age fairness and
  a solo fallback.
- **Moment created:**

  > The Hatch pairs me with the same Cautious Raider from two raids ago.
  > We both pretend this was route planning rather than a queue decision.

- **Balance/economy impact:** Higher same-time population can change loot
  splits, contests and robot contribution/reward. Requires matched 1/2/5 and
  200/500 cohorts.
- **Effort:** L.
- **Risks:** starvation, repeat-pair dominance, queue fragmentation, gear
  mismatch, hidden matchmaking fairness and SQL lock pressure.
- **S6-4b first?** Yes.

## 6. Recommended plan

### SYS-2 - Material moment composer (presentation first)

- **Scope:** Combat approach/turning-point/outcome; hazard warning/impact; rare
  loot and result grouping; preserve source facts in Details.
- **Rules-version note:** no gameplay, timing, RNG, settlement, item or ownership
  changes. Rules version stays unchanged.
- **Before/after measurement:**
  - 100% of shared combat outcomes retain a factual source link;
  - 100% of hazard-caused Downed/KO rows identify the causal hazard;
  - robot/jackpot rows retain one approach, one turning point and one outcome;
  - UX-1b 25-35 rows/hour and silence limits remain inside bounds;
  - gameplay/parity hashes remain byte-identical.
- **Test notes:** 1/2 Raider fixed seeds; Low/Medium/High; shield saves; supply
  comeback; Downed; final-round defeat; escape on round cap; rare ItemAllocated;
  45-second merge; stale warning; same-timestamp terminal facts.
- **S6-4b:** not required.

### SYS-3 - Shared result truth and credit

- **Scope:** winner/loser/recipient language for Salvage contests and
  cooperation; common shared fact plus private receipt; late join, zero-damage,
  Downed and cargo eligibility in shared robot results.
- **Rules-version note:** no score, allocation, eligibility or settlement
  changes. Rules version stays unchanged.
- **Before/after measurement:**
  - 100% of participants can identify the recipient(s), their own role and the
    shared terminal outcome;
  - 0 unsupported claims or other-player private data;
  - current 2-Raider and 5-Raider shared-result counts remain unchanged;
  - retry/upsert still produces one common event.
- **Test notes:** contest winner/loser, non-Hoarder cooperation, late robot
  arrival, positive and zero contribution, overkill cap, two rewards/one
  Raider, two rewards/two Raiders, all fighters Downed, independent extraction.
- **S6-4b:** not required for the rules proof; required for scale claims.

### SYS-4 - Handler Signal consequence and UI

- **Scope:** accepted/applied/expired/rejected state; link to the next committed
  field/economy decision; plain "Signal mattered" or "no eligible change"
  receipt; action availability language from UX-2.
- **Rules-version note:** unchanged 1/3/2 Signal costs, scoring, refunds,
  deduplication and absent-Handler behavior. No new Signal action.
- **Before/after measurement:**
  - each accepted action ends in one applied/expired/rejected receipt;
  - repeat delivery cannot repeat the outcome;
  - compare matched Calm, Pressure, Call Extract, Spend and Save runs with
    `None`;
  - presentation says "committed change" only when the receipt proves it;
  - gameplay and economy parity remain unchanged.
- **Test notes:** absent Handler, insufficient Signal, pending nudge, expiry and
  refund, Signal applied before/after raid admission, interrupted combat,
  shared vehicle, reconnect and duplicate command ID.
- **S6-4b:** no.

### SYS-5 - Rare and chain event pilot

- **Scope:** first one-location rare setup and a follow-on event at the next
  connected location. Prefer a presentation-only dry run, then one isolated
  gameplay lever if approved.
- **Rules-version note:** presentation-only dry run may keep the version. Any
  new loot, damage, timer, branch, reward or movement effect is a
  `GAMEPLAY CHANGE — needs designer approval and a new rules version`.
- **Before/after measurement:**
  - event frequency per 100 raids and per danger;
  - raid duration, KO, robot defeat/escape, secured/lost value and medical use;
  - number of visible callbacks and prior-20/50 repeat rates;
  - exact source-fact/narrator validation failures.
- **Test notes:** chain setup without payoff, absent second location, world
  close, repeated seed, two participants, one leaves early, Handler extraction
  interrupt and narrator rejection fallback.
- **S6-4b:** no for a bounded pilot.

### SYS-6 - Persistent moment memory and optional gameplay follow-up

- **Scope:** bounded per-Raider facts for repeat meetings, wins/losses,
  favourite extracted items, streaks, scars and shared robot history. Ship as
  narration memory first. Any future behavior effect is a separate decision.
- **Rules-version note:** narration-only memory may keep the gameplay rules
  version. Decision weights, reputation, rescue or relationship mechanics
  require a new approved rules version.
- **Before/after measurement:**
  - callback factuality and privacy: 100%;
  - repeat callback rate after cooldown;
  - memory-bound size, expiry and deletion;
  - unchanged gameplay parity in the narration-only phase;
  - separate KO/value/combat measurements if a gameplay use is later approved.
- **Test notes:** same pair twice, three-pair overlap, factual contradiction,
  account deletion, stale summary, shared event with owner-private receipts,
  narrator timeout and authored fallback.
- **S6-4b:** S6-5 durability and recovery are prerequisites for persistent
  production memory. S6-4b is required to validate recurring social coverage at
  scale.

## Design-review stop

SYS-1 proposes a sequence; it does not authorize implementation. The first
recommended work is presentation-only and should be stopped for review before
any rule, event, AI authority, balance or concurrency scope expands.
