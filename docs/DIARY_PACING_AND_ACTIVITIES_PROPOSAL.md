# Diary Pacing and Hub Activities - Design Proposal

**Status: Proposal, awaiting designer review. Design only. No implementation is
authorized.**

> **Supersession note (2026-12-19):** P1/P2 and the display-only staged Hub
> activity slice have been implemented under their recorded reports and the
> ACTIVITY-1 plan. The staged-activity context/effect/Diary rules are now
> governed by [SYSTEMS_CONTRACT.md](SYSTEMS_CONTRACT.md). Short Thoughts, Part 6
> perks/leveling and any future Medical Wing runtime remain proposal-only.

This proposal does not change or approve code, runtime content, catalogs,
simulation state, timing, Raider decisions, balance values, rules versions,
fingerprints, persistence, or any frozen rule. It does not load draft lines and
does not authorize the proposed perks or leveling values in Part 6.

The reference model is the Godville-style experience requested by the
designer: uneven diary cadence, one readable ongoing activity, town life between
adventures, and short quiet thoughts between important events. AFK Raiders
adapts that model without introducing Handler economy controls, PvP/theft, or a
second client-side simulation.

## Scope and evidence

Read before drafting:

- [START-HERE.md](START-HERE.md)
- [DIARY_VARIETY_PROPOSAL.md](DIARY_VARIETY_PROPOSAL.md)
- [DIARY_VARIETY_AUDIT.md](DIARY_VARIETY_AUDIT.md)
- [DIARY_SELECTION_DESIGN.md](DIARY_SELECTION_DESIGN.md)
- [WORLD_ACTIVITY_PROPOSAL.md](WORLD_ACTIVITY_PROPOSAL.md)
- [STORY_SYSTEM_PROPOSAL.md](STORY_SYSTEM_PROPOSAL.md)
- [Implementation checkpoint](IMPLEMENTATION_PROGRESS.md#agent-handoff-checkpoint)
- the complete [lore wiki](lore/README.md), including legal/tone guidance
- the current coordinator, simulator, narrator, journal projection, and
  [App.vue](../web/src/App.vue)

The AFK-original sibling content at
`C:\Users\DanJ2\source\repos\afk-raiders\src\content` was inspected at revision
`f62d088a41da951a1fbe9ed7215d2957a933ce50`; the content paths were clean.
Relevant reference files were `hub_events.json`, `flavor.json`,
`trait_events.json`, `prep_events.json`, and `raider_levels.json`. Their
names, tone, and functions informed this proposal, but no line is copied and no
content is imported. The legacy effects, cadence, saves, and balance are not
approved online behavior.

## Part 1: What happens now

### 1.1 The answer: it is both fixed-cadence and event-driven

Today's Comms journal is not one clock:

1. **Committed simulation events appear immediately.** `RaidSimulation.Emit`
   creates an authoritative `RaidEvent` with a server sequence and timestamp,
   selects an aside, formats it, and appends it to the simulation projection.
   The event schedule is never advanced by browser countdowns or polling.
2. **Some event kinds are deterministic timers.** Area activities use 60-65
   seconds, while the `NextDiaryAt` deadline is 20 seconds after an area
   activity starts and repeats every 20 seconds while the activity has enough
   time remaining. A 60-65 second activity therefore normally emits a diary
   beat at about 20 and 40 seconds.
3. **World pressure also creates events.** `ProcessWorldTime` uses a
   30-second decision interval, emits personality changes at minute boundaries
   while a Raider remains deeper, checks hazards every 60 seconds, and applies
   matching impacts 10 seconds later when a hazard exists.
4. **The Hub is fixed-cadence.** `RaidCoordinator.HubActivityInterval` is one
   minute. Each at-home Raider receives one `HubActivity` at the next minute
   deadline. Existing preparation stops and return/admission receipts are
   additional event-driven Hub journal entries.
5. **Optional AI enrichment updates an existing entry.** It does not create a
   later event or change the authoritative receipt. The existing source ID is
   upserted in `SyncRaidEventsToHandlerJournal`; stale, rejected, or busy output
   remains explicitly represented by the enrichment status.

Current timing constants and owners:

| Timing surface | Current value | File and mechanism |
|---|---:|---|
| Raid admission pulse | 30 seconds | [RaidCoordinator.cs](../server/AFKRaiders.Server/Domain/RaidCoordinator.cs): `AdmissionPulse` |
| Desperanza stay | 10 minutes | [RaidCoordinator.cs](../server/AFKRaiders.Server/Domain/RaidCoordinator.cs): `HomeInterval` |
| Hub idle Comms | 1 minute | [RaidCoordinator.cs](../server/AFKRaiders.Server/Domain/RaidCoordinator.cs): `HubActivityInterval`; `RecordHubActivities` |
| Entry-tunnel pod trip | 60 seconds | [RaidSimulation.cs](../server/AFKRaiders.Server/Domain/RaidSimulation.cs): `PodDeploymentSeconds` |
| Area activity duration | 60-65 seconds | [RaidSimulation.cs](../server/AFKRaiders.Server/Domain/RaidSimulation.cs): `ContinueJourney` |
| AreaDiary beats | every 20 seconds inside eligible activity | [RaidSimulation.cs](../server/AFKRaiders.Server/Domain/RaidSimulation.cs): `SetActivity`, `NextDiaryAt` |
| Exit/personality decisions | 30 seconds; personality minute check is gated within that loop | [RaidSimulation.cs](../server/AFKRaiders.Server/Domain/RaidSimulation.cs): `DecisionIntervalSeconds`, `ProcessWorldTime` |
| World hazard forecast / impact | 60 seconds / 10 seconds later | [RaidSimulation.cs](../server/AFKRaiders.Server/Domain/RaidSimulation.cs): `nextForecastAt`, `nextHazardAt` |
| Robot rounds | 5 seconds | [RaidSimulation.cs](../server/AFKRaiders.Server/Domain/RaidSimulation.cs): `RobotRoundInterval` |
| Narration selection | immediate during `Emit` | [RaidSimulation.cs](../server/AFKRaiders.Server/Domain/RaidSimulation.cs), [NarrationSelectionMemory.cs](../server/AFKRaiders.Server/Content/NarrationSelectionMemory.cs), D3 selector |

### 1.2 How the Comms Log and aside are formed

- `RaidSimulation.Emit` chooses one `SelectedLine` and calls `IRaidNarrator`.
- `TemplateRaidNarrator.FormatEvent` appends the selected line as
  `"\nRaider: ..."`. The authoritative original text remains separate in
  `FactsText`.
- D3 tries the optional approved new pool only for a private singleton event.
  Shared events and ineligible/fallback cases use the existing pool. The
  production pool is empty and the D3 setting is off by default.
- `NarrationSelectionMemory` is the Part B per-Raider repetition governor.
  It stores finite line last-use positions and quote ordinal only.
- `RaidCoordinator.SyncRaidEventsToHandlerJournal` upserts by stable
  `sourceEventId`; `AddJournalEntry` does not create a duplicate on polling.
- [journal.ts](../web/src/journal.ts) and
  [DiaryEntryText.vue](../web/src/components/DiaryEntryText.vue) render facts
  and the Raider aside, keeping selected mechanical detail in Event details.

### 1.3 Current activity thread

`RaidSimulation.BuildActiveThread` builds the active thread from the current
Raider state at projection time. Supported raid activities include:

- waiting for an exit decision;
- Surveying, Checking, Rummaging;
- Travel;
- an active opportunity/search;
- robot combat;
- packing;
- recovery;
- shared extraction/boarding;
- Extraction in Progress;
- Downed;
- terminal KnockedOut as a completed survival thread.

Each existing thread has an ID, kind, title, location, status, start/end,
`TotalSeconds`, a summary, and event logs. The Vue
`threadProgressPercent` function animates a percentage from the client clock,
but the server remains authoritative. The model permits a `null` thread.
`Ready` and several transitions do not create one.

Hub residents currently get a status string (`HubErrandLabel` or "Hanging out
in Desperanza") and Hub Comms, but `HandlerProjection` does not contain a
Hub `CurrentThread`. Therefore no unified activity-thread panel exists at home.

### 1.4 Measured 24-hour baseline

**Method:** the checked-in
[DiaryVarietyReadOnlyAnalysis](../tools/DiaryVarietyReadOnlyAnalysis/DiaryVarietyReadOnlyAnalysis.csproj)
was run in Release for seeds 101, 202 and 303 and all four traits at 24 hours.
Its measured full-journal counts matched an isolated read-only companion used
to add timestamp/thread analysis. The companion was kept in session state and
not added to the repository. It reused the same coordinator, fixed clock,
5-second Advance cadence, default narrator, trait seeding, trader seed, and
one unattended Raider as the existing utility.

Definitions:

- **Entry spacing** is the gap between sorted full-journal timestamps in
  chronological order. Start-to-first and last-to-24h gaps are included;
  simultaneous entries have a 0-second gap.
- **Hub entries** have `Channel = "Hub"`. All other full-journal entries are
  counted as raid-side. Hub includes admission, preparation, return and
  minute activity receipts, so "Hub" is the UI channel, not only idle chatter.
- The percentile shown is the mean of the three per-seed percentiles.
- **No thread** is a 5-second sample in which
  `HandlerProjection.Raid.CurrentThread` is null.
- **Longest silence** is the maximum observed gap in that trait's three runs.

| Trait | Mean entries / day | Raid entries | Hub entries | p10 gap | Median gap | p90 gap | Longest silence | Time with no current thread |
|---|---:|---:|---:|---:|---:|---:|---:|---:|
| Cautious | 7,786.3 | 6,840.7 | 945.7 | 0s | 4s | 34.0s | 60s | 40.33% |
| Hoarder | 7,789.7 | 6,858.3 | 931.3 | 0s | 4s | 35.6s | 60s | 40.30% |
| Brawler | 7,937.3 | 7,020.3 | 917.0 | 0s | 3.7s | 29.3s | 90s | 39.09% |
| Gadgeteer | 7,879.0 | 6,958.0 | 921.0 | 0s | 4s | 30.6s | 90s | 39.32% |

**Reading the baseline:**

- The p10 is zero because event bursts often commit several related entries at
  the same timestamp.
- The median is only 4 seconds, so the feed is generally dense during active
  play.
- The p90 is about 29-36 seconds, but the Hub's fixed minute activity creates a
  regular 60-second ceiling for Cautious/Hoarder. Brawler/Gadgeteer had runs
  with a 90-second gap because return/admission preparation and current event
  timing aligned differently.
- About 12% of all full-journal entries are Hub-channel entries.
- Roughly 39-40% of sampled time has no `CurrentThread`, confirming that the
  current model describes active raid activities but not the whole town/raid
  cycle.

These are deterministic isolated measurements, not live-population forecasts.
The one-Raider cohorts cannot measure co-present social pacing.

## Part 2: Uneven, event-driven pacing

### 2.1 Recommendation

Keep every factual committed event at its real server time. Add a presentation
lane that decides **when the Raider's authored aside or short thought becomes
visible**, without moving, merging, deleting, delaying, or rewriting the
authoritative receipt.

The pacing lane is driven only by committed events and a separate narration
seed. It never enters `RaidSimulation` decisions, timer calculations, route
selection, item allocation, ownership, combat, economy, Signal, extraction, or
settlement.

### 2.2 "Something to say" pressure

Maintain a per-Raider presentation pressure value `P`. Each committed event
adds a fixed weight; only narration reads or reduces `P`.

Proposed starting weights:

| Event class | Proposed pressure |
|---|---:|
| Routine activity start/completion, Travel, Arrived | 0.35 |
| `AreaDiary` filler beat | 0.25 |
| Preparation / Hub minute activity | 0.30 |
| `PersonalityChanged`, ordinary extraction check | 0.60 |
| Item allocation, successful search result | 1.20 |
| Shield absorbed, resilience, consumable used | 1.40 |
| Robot started/joined or one robot round | 1.20 |
| Robot defeat, escape or defeat-cargo resolution | 2.40 |
| Hazard warning or condition impact | 1.80 |
| Downed or unmitigated damage | 2.80 |
| KnockedOut or hidden-pocket salvage | 3.20 |
| Extraction started, extracted or deadline expiry | 2.20 |

Proposed pressure parameters:

| Parameter | Starting value | Reason |
|---|---:|---|
| Ordinary release threshold | 1.50 | A single routine event does not force chatter; related events can reach threshold. |
| Big-moment threshold | 3.00 | A knockdown, jackpot, extraction or fight can release more than one reaction. |
| Pressure cap | 6.00 | Prevent a backlog from dominating the feed after one burst. |
| Ordinary minimum gap | 20 seconds | Keeps most routine narration less dense than today's 4-second median. |
| Big-event follow-up gap | 8-15 seconds | Allows a short burst without emitting everything at one timestamp. |
| Maximum burst entries | 3 in 90 seconds | Prevent one jackpot/fight from flooding the journal. |
| Soft quiet gap | 45-105 seconds | Creates uneven Godville-style pauses while keeping the feed alive. |
| Hard silence cap | 120 seconds | Quiet is allowed but never turns into an unexplained Comms drought. |
| Per-event pressure cost | 1.50 for one emitted event reaction | Leaves residual pressure for a follow-up when it is meaningful. |
| Pressure retention | no persistence across server restart in phase 1 | This is presentation state; S6 can later decide whether to checkpoint it. |

Pressure does not affect which line is factually eligible. D3's event/trait,
status, slot, and gate filters still run before the Part B repetition governor.
Pacing chooses when an already legal result is shown.

### 2.3 Quiet gaps and bursts

Proposed algorithm:

1. Add event pressure in server sequence order.
2. If a big event crosses 3.00, show its eligible event reaction immediately
   and permit at most two follow-up reactions at seeded 8-15 second gaps.
3. If pressure is at least 1.50 and the ordinary gap has elapsed, show one
   eligible reaction and subtract 1.50.
4. During pressure below 1.50, schedule the next quiet thought using a seeded
   random gap from 45-105 seconds.
5. If no narration becomes visible for 120 seconds, force the next eligible
   short thought or event reaction. A forced quiet-cap line is narration, not
   a gameplay event.
6. If an event arrives during a pending quiet thought, evaluate the event
   first. It may replace the thought; never hide a material fact.
7. Every selected line still passes through the existing D3-approved pool and
   Part B repetition governor.

The setting is `DiaryVariety:PacingEnabled`, default `false`. When false, no
pressure values, pacing deadlines, or narration random calls are evaluated.
The path formats the event exactly as it does today.

### 2.4 Seed and replay contract

Pacing uses a separate deterministic substream, never gameplay randomness:

```text
pacing_seed = hash("diary-pacing-v1", worldSeed, raiderId, narrationEpoch)
pacing_roll = hash(pacing_seed, sequenceOrQuoteOrdinal)
```

Use that roll to choose:

- the 45-105 second quiet gap;
- the 8-15 second big-event follow-up gap;
- a stable tie between equally eligible thought categories.

The roll is derived from the same world/narration identity and ordering used
for repeatable narration, but it does **not** consume the simulator RNG. The
same committed event sequence and quote ordinal therefore produce the same
pacing in tests. Polling, UI refresh, and SignalR reconnects do not reroll.

### 2.5 Simulated before/after timelines

These are **illustrative seeded simulations of the presentation lane**, not a
new gameplay run. They use an identical committed event stream so trait voice
is the visible difference:

```text
00:00 Travel
00:35 AreaDiary
00:55 ItemAllocated
01:05 RobotCombatStarted
01:10 RobotRound
01:20 Downed
02:00 no new committed event
```

Current behavior: every event aside appears at its committed timestamp, so
the same 0/35/55/65/70/80-second cadence applies to all traits.

| Trait | Proposed narration appearance times | Expected shape |
|---|---|---|
| Brawler | 00:00, 01:05, 01:13, 01:20, 02:40 quiet thought | Robot pressure produces an immediate, direct three-entry cluster around the fight and knockdown. |
| Cautious | 00:00, 00:55, 01:05, 01:13, 01:20, 02:20 quiet thought | Earlier allocation caution is kept; the fight still breaks the gap for a factual burst. |
| Gadgeteer | 00:00, 01:05, 01:13, 01:20, 02:55 quiet thought | The robot tools/fight produce the cluster; quiet fills later with a gear thought. |
| Hoarder | 00:00, 00:55, 01:03, 01:05, 01:20, 02:35 quiet thought | The allocation creates an earlier loot cluster, followed by the material fight/downed moment. |

In all four columns the committed receipts still exist at 0/35/55/65/70/80
seconds. The table changes only when a Raider aside/thought becomes visible.

## Part 3: One activity thread everywhere

### 3.1 Presentation model

Define one `ActivityThreadView` for raid and Hub presentation:

| Field | Meaning |
|---|---|
| `ThreadId` | Stable visit/activity ID; retries and projections return the same value. |
| `Name` | Human-readable current activity. |
| `Location` | Canon Hub place or committed raid location. |
| `StartedAt` | Server-authoritative presentation/activity start. |
| `ExpectedEndsAt` | Expected duration only; it does not control admission or simulation completion. |
| `TotalSeconds` | Expected visible length. |
| `ProgressTicks` / `TotalTicks` | Coarse presentation checkpoints, not gameplay timers. |
| `Summary` | Current factual one-line state. |
| `Logs` | Related committed or presentation-only lines. |
| `EndingLine` | Normal completion line. |
| `InterruptedLine` | Required line if raid admission ends the Hub visit early. |

Exactly one thread may be active. It may be `null` when nothing meaningful is
happening. Raid threads are the existing `BuildActiveThread` projections.
Hub threads are proposed additions to `HandlerProjection`; they must not move
the existing `HomeAvailableAt`, admission pulse, errand deadlines, or
economy decisions.

Progress is a projection of server timestamps. Browser animation never emits
ticks, chooses an activity, changes the expected length, or marks completion.

### 3.2 Starting and interruption

For Part 3, Hub activities are flavor-only. Their chooser may read:

- primary trait;
- current Mood and Greed;
- latest committed outcome (KO, extracted, no loot, shared robot outcome);
- weapon durability and whether an existing repair already occurred;
- time until the Raider is eligible for the next raid;
- place cooldown and the per-visit activity cap.

The chooser cannot move goods, coins, health, Mood, Greed, Signal, readiness,
raid admission, repair, wear, stock, or preparation. A place visit is not an
economy transaction.

A Hub visit can begin only when it can fit before the earliest normal admission
or, if it is longer, when its UI explicitly displays "expected to be interrupted
by duty." Admission remains the authority: when the Raider is called, the
visit ends immediately with an interrupted line. No Handler action starts or
extends a visit.

### 3.3 Hub activity proposals

| Activity | Lore place | Start rule from real state | Proposed length | Normal ending |
|---|---|---|---:|---|
| Visiting the pub | Last Call Canteen | Mood <= 0, a recent KO or poor extraction, at least 2 minutes before duty; Cautious rests after Brawler/Hoarder socialize | 2-5 minutes | One drink/coffee moment ends; no health or Mood effect. |
| Browsing a trader | Gear Weirdos or Coupon Barons | Greed >= 35, Hoarder/Gadgeteer trait, recent low-value or no-loot outcome, at least 3 minutes before duty | 3-6 minutes | Leaves with no purchase; existing autonomous trade decisions remain separate. |
| Tending their outpost | **Raider's Own Outpost** (new name; needs approval) | Cautious/Gadgeteer, successful prior extraction or active owned-equipment concern, at least 4 minutes before duty | 4-8 minutes | Notes the shelter/kit arrangement; no construction, inventory or readiness effect. |
| Resting | Hatch Outpost | Mood <= 1, recent KO, or Cautious after a long raid; at least 2 minutes before duty | 2-5 minutes | Stands when called/finished; no health, stamina or time-skip effect. |
| Gear upkeep | Gear Weirdos | An equipped weapon has worn during the prior successful raid; Gadgeteer/Brawler favored; at least 3 minutes before duty | 3-6 minutes | Inspects the existing wear and the already-committed repair/equip decision; no new repair or wear action. |

No choice above changes actual repair, purchase, sale, equip, staging, or
field behavior. Gear upkeep reflects the existing once-per-raid weapon wear
and may narrate "worn by one" only after the server committed that wear.

### 3.4 Draft examples for Hub activities

Every line below is a **DRAFT**. It is not canon, not loaded, and not approved.

#### Last Call Canteen

| Trait | Draft examples |
|---|---|
| Brawler | [DRAFT] "The Canteen put a chair in my path; I have accepted its challenge." [DRAFT] "The coffee at Last Call Canteen looks tougher than most warnings." |
| Cautious | [DRAFT] "Last Call Canteen offers the useful combination of a seat and two exits." [DRAFT] "The coffee is hot enough to justify keeping my distance from it." |
| Gadgeteer | [DRAFT] "Last Call Canteen has assigned one kettle to three tables; I am monitoring the load." [DRAFT] "The chair, mug, and table all wobble at different intervals." |
| Hoarder | [DRAFT] "Last Call Canteen has already lost a spoon; I am available to negotiate custody." [DRAFT] "The unpaid coffee coaster looks more valuable with every sip." |

#### Trader browsing

| Trait | Draft examples |
|---|---|
| Brawler | [DRAFT] "I am browsing Gear Weirdos; none of the shelves has shown enough confidence." [DRAFT] "Coupon Barons put a tag on everything, including my patience." |
| Cautious | [DRAFT] "The Gear Weirdos display is visible; its claims remain under inspection." [DRAFT] "Coupon Barons promise a bargain, so I am counting what they did not say." |
| Gadgeteer | [DRAFT] "Gear Weirdos have arranged the batteries by confidence rather than specification." [DRAFT] "The Coupon Barons' price marks obey a system I can almost respect." |
| Hoarder | [DRAFT] "Gear Weirdos have several objects I do not need yet, which is the problem." [DRAFT] "Coupon Barons called it a browse; I consider it a preliminary inventory." |

#### Raider's Own Outpost

| Trait | Draft examples |
|---|---|
| Brawler | [DRAFT] "At my outpost, the bench has been straightened mostly by argument." [DRAFT] "The shelf is holding because I told it what happened to the last one." |
| Cautious | [DRAFT] "At my outpost, I am counting the exits before the loose panel." [DRAFT] "The outpost remains dry, which is more encouraging than I expected." |
| Gadgeteer | [DRAFT] "At my outpost, one cable now serves as three cable labels and a warning." [DRAFT] "The outpost lamp flickers in a pattern I have not approved." |
| Hoarder | [DRAFT] "At my outpost, every empty corner is a storage opportunity in denial." [DRAFT] "The shelf has room if the bunk agrees to become narrower." |

`Raider's Own Outpost` is a **new place name and needs designer approval**.

#### Resting at Hatch Outpost

| Trait | Draft examples |
|---|---|
| Brawler | [DRAFT] "I am resting at Hatch Outpost; the bench is unlikely to start anything." [DRAFT] "Sitting still is the most suspicious part of my plan." |
| Cautious | [DRAFT] "The Hatch Outpost bench has a clear view of the door and no plan of its own." [DRAFT] "I can rest here without confusing it for a rescue." |
| Gadgeteer | [DRAFT] "Hatch Outpost offers one stable seat and several unstable theories." [DRAFT] "The bench's squeak is periodic enough to be useful." |
| Hoarder | [DRAFT] "Resting at Hatch Outpost has not improved the value of the things in my bag." [DRAFT] "The bench wants no fee; this makes it the best counter in Desperanza." |

#### Gear upkeep at Gear Weirdos

| Trait | Draft examples |
|---|---|
| Brawler | [DRAFT] "The weapon took wear, so Gear Weirdos are observing the evidence of confidence." [DRAFT] "I am checking the existing weapon wear; it has no defense I accept." |
| Cautious | [DRAFT] "The weapon's prior-raid wear is visible; I am checking the committed condition, not inventing a fix." [DRAFT] "Gear Weirdos can inspect it while I keep track of the receipt." |
| Gadgeteer | [DRAFT] "The existing durability mark is a useful measurement and a poor diagnosis." [DRAFT] "Gear Weirdos are discussing the wear; I am discussing the missing calibration history." |
| Hoarder | [DRAFT] "Gear upkeep has confirmed that worn equipment remains equipment, which helps my position." [DRAFT] "The weapon lost durability, not sentimental value." |

Generic raid-call interruption lines, also drafts:

| Trait | Interrupted line |
|---|---|
| Brawler | [DRAFT] "Duty called. The visit has lost its argument." |
| Cautious | [DRAFT] "Visit cut short; the exit schedule has the final vote." |
| Gadgeteer | [DRAFT] "Visit interrupted before the next useful check; duty owns the clock." |
| Hoarder | [DRAFT] "Visit interrupted; I leave the place with nothing newly acquired." |

### 3.5 Possible future mechanics (needs balance review)

Nothing in this section belongs to Phase 3 or any current implementation.

- A visit grants a temporary Mood change.
- A trader visit produces a next-purchase discount token.
- Tending an outpost supplies a one-use shelter/route/rumor token.
- Resting changes health, supplies, readiness, or raid timing.
- Gear upkeep performs a repair or reduces weapon wear.
- A place visit changes where the Raider chooses to go in the next raid.

The proposed values and balance plan appear only in Part 6.

## Part 4: Short thoughts

### 4.1 Scope

A short thought is an owner-private, first-person aside with no new committed
gameplay event. It is shown only during a quiet stretch:

- no big event pressure;
- no more than one thought in 90 seconds;
- at most two per Hub stay and two per raid;
- never inside an active 90-second big-event burst;
- never used to state an item, injury, encounter, outcome, route, or other
  fact not present in the current authorized projection.

Suggested categories:

- current activity observation;
- exit/route caution;
- kit or container appraisal;
- remembered committed outcome;
- world-condition observation;
- restrained location joke.

The existing repetition governor remains the single line-selection authority.
Thought lines have their own eligible pool but share narration memory.

### 4.2 Proposed pool size

Measured quiet pressure is ample: at least 39% of sampled time has no current
thread, while fixed Hub activity still creates roughly 921-946 Hub entries
per day. A separate thought pool is not needed every minute. The proposed caps
would create roughly 120-180 eligible thought opportunities per Raider/day,
depending on raid/hub boundaries.

**Recommendation:** draft **24 short thoughts per trait** initially:

- 6 activity observations;
- 6 kit/gear thoughts;
- 6 survival/route thoughts;
- 6 loot or outcome-memory thoughts.

Twenty-four gives a dedicated thought category enough depth to avoid a
previous-20 repeat if one pool remains eligible. A smaller pool would be
exhausted quickly once quiet caps were combined with D3 recency. If a trait
has multiple mutually exclusive subpools, each subpool needs at least 20 legal
lines or must merge with another fact-compatible family.

### 4.3 Draft thought shapes

These are scope examples, not approved runtime lines:

| Trait | Draft shape |
|---|---|
| Brawler | [DRAFT] "The quiet has not identified a winner yet." |
| Cautious | [DRAFT] "Nothing has happened for a while; that is useful, not reassuring." |
| Gadgeteer | [DRAFT] "The lack of alarms is either progress or a failed sensor." |
| Hoarder | [DRAFT] "A quiet route has no loot, which is still a finding worth recording." |

## Part 5: Plan and risks

### 5.1 Phased plan

| Phase | Scope | Setting-off proof | On-phase tests |
|---|---|---|---|
| 1. Pacing | `DiaryVariety:PacingEnabled`, pressure, quiet gaps, bursts, deterministic narration substream | Exact full-journal bytes, source IDs, timestamps, thread state and authoritative projection hashes for fixed seeds; off branch performs no pacing roll | Fixed-seed replay; burst cap; 120s silence cap; event eligibility; no gameplay RNG/state change; shared/private privacy; reconnect/upsert idempotence |
| 2. Hub activity thread | Show one current Hub activity with location, expected duration and progress | `HandlerProjection` and UI snapshots match today's output bit-for-bit while the setting is off | Empty/populated/ending/interrupted states; mobile layout; client clock cannot advance thread; Hub admission still uses original deadline |
| 3. Hub activity content | Add approved place/activity lines with real-state start scoring and no effects | Catalog disabled; no line, journal row, label or selection changes | Fact gates for trait/Mood/Greed/outcome/time; approved names; interruption line; canonical gameplay equality; 12-seed/24h repeated-line measurements |
| 4. Short thoughts | Approved quiet-thought pools, quiet caps and D3 governor integration | No new thought source IDs and exact baseline full journal | Previous-20/50 repeats; 45-105s gaps; 120s cap; no fact claim; no collision with event or AI enrichment upsert |

### 5.2 Interaction with D3 and the story system

- D3 remains the selector: it answers "which approved line is legal for this
  event and Raider?"
- Pacing answers "when may a legal line appear?"
- The Part B governor remains the final recency control; pacing never creates a
  second repetition governor.
- Shared Story System beats have one high pressure entry linked to the
  committed shared moment. Private reactions can be scheduled afterward for
  each authorized participant, but the shared facts remain one canonical
  record and cannot be delayed or contradicted.
- A story beat is an eligible pressure source, not a new gameplay event.
- Optional AI aside remains a later replacement of the existing source ID.
  Pacing must not make a late generated reaction re-open a closed event burst.

### 5.3 Risks and controls

| Risk | Control |
|---|---|
| Factual Comms appear late and mislead the Handler | Keep facts immediate; pace only Raider aside/thought visibility. |
| Multiple event asides queue indefinitely | Pressure cap 6, burst cap 3, hard 120s silence cap, explicit stale cleanup. |
| A big moment is missed by an overflow | Big-event reactions preempt quiet thoughts and preserve the committed event. |
| Pacing consumes gameplay RNG | Separate hash-derived narration substream; no calls in the disabled path. |
| UI refresh/reconnect regenerates lines | Stable source ID, quote ordinal, selected line and pacing deadline. |
| Shared recipients get different facts | Shared moment/fact stays common; any private reaction remains owner-private. |
| Hub threads imply a real errand/action | Start with presentation-only label and "No gameplay effects" details; never reuse purchase/repair as implied proof. |
| D3 pool repetition worsens | Eligibility first, governor unchanged, repeat-20/50 and top-six measured by trait. |
| Thread animation changes outcomes in a client-driven implementation | Server sends timestamps; client displays only. |
| Durable continuity creates stale visit/perk state | S6 schema/replay/versioning is a prerequisite before persistence. |

### 5.4 Decisions required

1. Approve or reject the pressure weights, 20-second ordinary minimum,
   45-105-second quiet range, and 120-second cap.
2. Approve pacing as event-side visibility rather than moving factual entries.
3. Approve the "Raider's Own Outpost" name or replace it.
4. Approve the five effect-free Hub activities and their trait/state start
   conditions.
5. Approve a 24-line first Short Thoughts pool per trait.
6. Decide whether Part 2 begins with only authored fallback or can later
   include approved D3 pool lines; live AI remains separately gated.
7. Approve the phased stop order before any implementation.

## Part 6: Place visits, perks, and Raider leveling

**Everything in Part 6 is future design. Every number is proposed. No value is
put into the game by this proposal. No perk or XP rule is built until approved
and, for outcome/economy effects, a balance run passes.**

### 6.1 Visits and named places

The Part 3 effect-free activities become visits in this future layer. The
Raider chooses autonomously. No Handler command can force a visit, shop,
repair, or perk.

Default perk rules:

- one active visit perk per Raider;
- a second visit replaces, not stacks with, the first;
- at most one visit perk per Desperanza stay;
- a perk expires at the next raid admission unless a shorter timer is named;
- Temptrest remains trader-only;
- no perk creates a new purchase, sale, item, repair, raid, PvP encounter, or
  change to KO/extraction/pocket semantics.

| Place | Who goes and why | Proposed visit / frequency | Proposed perk | Expiry and stack |
|---|---|---:|---|---|
| Last Call Canteen | Brawler after a fight, Hoarder after a poor haul, Cautious after a KO, or any Raider at Mood <= 0 | 2-5 minutes; max 1 per Hub stay | Future `+1 Mood`, capped at the current Mood maximum 10 | Until next raid or 10 minutes, whichever comes first; one active, no stack |
| Gear Weirdos / Coupon Barons browsing | Hoarder at Greed >= 35, Gadgeteer with an equipment concern, or any Raider with coins and no completed trade during the stay | 3-6 minutes; max 1 per Hub stay | One 5% autonomous-purchase token, capped at 15 coins, on one already-planned existing purchase | Expires at next admission or after first eligible purchase; no stack; does not make Temptrest field loot |
| Raider's Own Outpost | Cautious/Gadgeteer after an extraction, or a Raider who recently wore equipment | 4-8 minutes; max 1 per Hub stay | One 1-point weapon-wear waiver for the next successful raid, reflecting the existing once-per-raid wear step | Next successful raid only; no stack; it does not repair broken gear or reduce other loss |
| Hatch Outpost | Cautious after a long raid or any Raider at Mood <= 1 with insufficient time for Canteen | 2-4 minutes; max 1 per Hub stay | Future +1 Mood, capped at 10 | Expires at next raid or after 10 minutes; replaces, never stacks with, Canteen Mood |
| Hydroponic Arguments | Gadgeteer/Hoarder with at least 4 minutes before duty; Cautious after no-loot outcome | 3-5 minutes; future special place | One lore-rumor token that adds +1 only to an existing tie-break among equally ranked next-route choices | Expires at next route choice; no stack; no forced route or loot reveal |

The Canteen, Gear Weirdos, Coupon Barons, Hatch Outpost and Hydroponic
Arguments names are existing canon. **Raider's Own Outpost remains a new name
requiring approval.**

Special later places and perk ideas:

| Later place | Future unique perk idea |
|---|---|
| Pawn Desk | One cosmetic ledger title or a future 1% appraisal rumor; any coin or price effect requires balance review. |
| Nearly Fresh Counter | One small Mood perk with a hard cap; must not add healing. |
| Water Ration Desk | One flavor rumor that does not change supplies or health. |
| Exit Strategy Booth | One route/exit caution flag that never changes the extraction odds. |
| Handler Certification Office | Cosmetic Signal Handling title only; no Signal grant or Handler power. |
| Wipe Counselor's Folding Chair | Prestige/story reset proposal only; not an S6 prerequisite or current mechanic. |

### 6.2 Perk balance boundaries

Every proposed perk value that can affect an outcome or economy:

| Value | Affected system | Balance risk |
|---|---|---|
| +1 Mood at Canteen/Hatch Outpost | Resilience, exit behavior and committed personality state | Can reduce damage impact or alter extraction decisions. |
| 5% discount, 15-coin cap | Autonomous purchase economy | Changes coin velocity, stock uptake and equipment mix. |
| one-point wear waiver | Once-per-raid weapon durability | Can extend equipment lifetime and raise later combat readiness. |
| +1 route tie-break weight | Autonomous route choice | Can shift location/opportunity exposure, hazard time and raid outcomes. |
| 1 perk per stay, one active perk, no stack | All perk frequencies | Limits compounding but must still be measured at 24h and 96h. |

Mood, discount, wear and route behavior are not "safe" merely because they
are small. They are balance levers and remain off for this proposal.

### 6.3 Raider leveling

Recommended rule: **leveling is story/progression presentation, not combat
power.** The level system should unlock voice categories, titles, cosmetics and
Hub places. It should not add HP, damage, shields, drop odds, exit odds,
economy capacity, or shop priority. Stat power stacked on the once-per-raid
economy would let older Raiders compound wealth, equipment and survivability.

The Raider starts at **level 1**.

Proposed XP sources:

| XP kind | Event and proposed award |
|---|---:|
| Raid survival | 20 XP at a raid settlement where the Raider was not terminally knocked out; one award per raid. |
| Extraction | 40 XP at a successful `Extracted` event, in addition to survival. |
| Searching and salvage | 5 XP for a committed `SearchCompleted` or equivalent private opportunity resolution; no XP for merely starting. |
| Robot fight | 8 XP for an actual participated fight; +12 XP if that fight ends in a committed defeat with the Raider eligible under current contribution rules. |
| Hazard survived | 3 XP for each committed condition impact after which the Raider is not Downed/KnockedOut immediately by that event. |
| Hub social time | 2 XP after one completed Hub visit, capped at 3 awards per server day; interrupted visits do not count. |

All awards require a stable committed event/visit ID and idempotent XP ledger.
Polling, retry, AI enrichment, or source-ID upsert cannot award XP twice.

### 6.4 Level curve and expected pace

Proposed XP to reach the next level:

```text
XP_for_next_level(L) = 500 + 250 x (L - 1)
```

For the first 20 levels:

| Level reached | Cumulative XP | Proposed expected time at about 4,100 XP/day |
|---:|---:|---:|
| 2 | 500 | about 2h 55m |
| 5 | 3,500 | about 20h 30m |
| 10 | 13,500 | about 3.3 days |
| 20 | 52,250 | about 12.7 days |

The 4,100 XP/day estimate comes from the measured current cadence: roughly
50 extractions, 55-57 searches, 50-some robot participations, many condition
impacts and capped Hub visits per 24 hours, plus survival awards. It is a design
projection, not measured XP because no XP system exists.

Recommend an initial **level cap of 20**. Past level 20, record cumulative
veterancy points for future cosmetics but grant no more stat, economy or visit
power. The cap prevents a permanent content treadmill from becoming an
unbounded balance variable.

### 6.5 What levels unlock

| Level | Proposal |
|---:|---|
| 1-4 | Base trait voice; `Freshly Briefed Liability` title proposal adapted from AFK-original reference data. |
| 5 | One additional quiet-thought set and the first cosmetic sticker/title. |
| 10 | `Crate Whisperer` title proposal and one new Hub place presentation option. |
| 15 | One veteran callback/milestone line family per trait; no stat gain. |
| 20 | `Tactical Bystander` title proposal, final veteran voice subset and additional cosmetics. |

The proposed level title names above are AFK-original sibling-reference
names, not copied source content. They require online lore/index approval
before runtime use.

No level grants:

- damage, HP, shield, Mood, Greed, resilience or extraction chance;
- inventory, stash, stock, discount, repair or coin bonuses;
- access to Temptrest outside the existing trader-only path;
- priority in ownership, shared allocations, or admissions;
- PvP, theft, favor, rescue, or rescue-credit mechanics.

### 6.6 Leveling in diary voice

All lines below are **DRAFTS**:

| Trait | Early-level / veteran-level contrast |
|---|---|
| Brawler | Level 1: [DRAFT] "Level 2 says I can argue with a machine from closer range." / Level 20: [DRAFT] "Level 20 has taught me which fights deserve a shorter speech." |
| Cautious | Level 1: [DRAFT] "Level 2 confirms that more exits are still useful." / Level 20: [DRAFT] "Level 20 means I recognize a bad plan before the clipboard confirms it." |
| Gadgeteer | Level 1: [DRAFT] "Level 2 unlocked no new tool, which is a disappointing first result." / Level 20: [DRAFT] "Level 20: the kit is familiar, and the failures are finally indexed." |
| Hoarder | Level 1: [DRAFT] "Level 2 has improved nothing that I can inventory, so I remain concerned." / Level 20: [DRAFT] "Level 20 means my collection of bad decisions has a title." |

Milestone entries:

- level-up has one committed presentation source ID;
- the milestone never changes a gameplay stat by itself;
- line variants can reference level bands and the last committed event, not an
  invented achievement;
- veteran voice remains event-fit and cannot replace a required factual
  receipt.

### 6.7 Balance-check plan for perks and any future stat gains

The recommended default is zero stat power. If any perk, route bias, wear,
discount, or stat gain is approved for an experiment, use the following
BAL-4-style protocol:

1. First produce and approve a combined **Arm 4B + Arm 5** baseline. The
   existing documents measured them independently; no combined baseline
   currently exists.
2. Run matched seeds 1-64, two unattended Raiders per seed, five-second
   scheduling and the recurring autonomous economy, with no Handler Signals.
3. Compare at both **24 hours and 96 hours**:
   - presentation-only/XP-only control;
   - one perk lever at a time;
   - each proposed stat-gain alternative, if any;
   - one final combined candidate only after individual effects pass.
4. Report by true settlement-time window and danger:
   - KO rate and 95% seed-cluster interval;
   - High/Medium/Low secured value and net assets;
   - extraction rate, medical use and high-level gear readiness;
   - coins, purchases, sales, repairs, stock and once-per-raid wear;
   - level distribution and perk uptake;
   - KO/net-asset delta for level-20 versus level-1 cohorts.
5. Preserve the existing BAL-4 bands and the Arm 4B + Arm 5 recommendation
   checks. Treat unexplained mature High deltas under the established roughly
   2-point noise floor conservatively rather than tuning to them.
6. Fail the lever if it creates a clear older-level advantage, shifts the
   High/Medium/Low value order, materially worsens net assets, or moves KO
   outside the designer-approved bands. A perk is not accepted because its
   mean is small if its high-level tail is runaway.

Nothing in Part 6 is built merely because this plan exists.

### 6.8 Data and persistence

New proposed state:

| State | Scope | Persistence note |
|---|---|---|
| `ExperienceTotal` | per Raider | Requires S6 durable identity and save/recovery. |
| `Level`, `LevelContentVersion` | per Raider | Reducer version must be saved with XP event sequence. |
| XP award IDs / last processed event sequence | per Raider | Prevent retries, polling and replay from double-awarding. |
| `CurrentPerk`, type, amount, expiry | per Raider | Replay must derive the same active/expired state. |
| visit history and last-visit cooldown | per Raider/place | Cap one visit/stay/day without relying on browser state. |
| activity thread start/expected end | per Raider projection | Presentation state may stay in memory before S6; durable resume is a separate recovery policy. |
| pacing pressure / next narration deadline | per Raider presentation | Phase 1 can be in-memory; persisted continuity depends on S6. |
| approved title/cosmetic unlocks | per account | No gameplay authority. |

The implemented Development activity/pacing path and the deployed Production
durable identity/state/ledger foundation are distinct surfaces.
ACTIVITY-1/Hub activity recovery uses the implemented contracts in the active
reports. Any future Short Thoughts, visit-history, XP, perk or gameplay state
would still need its own durable schema, migration, concurrency, replay,
export/deletion and privacy design; completed S6 foundations do not authorize
that state. A restart during a visit or pending narration must not silently
invent completion, XP, a perk or gameplay recovery.

## Review report

- **File added:** `docs/DIARY_PACING_AND_ACTIVITIES_PROPOSAL.md`.
- **Index/ledger documentation:** [START-HERE.md](START-HERE.md) and
  [IMPLEMENTATION_PROGRESS.md](IMPLEMENTATION_PROGRESS.md) record P1/P2 and
  the display-only staged Hub slice as implemented under their reports.
  Short Thoughts, Part 6 and future Medical Wing runtime remain proposal-only;
  the whole original document is not an active implementation authorization.
- **Key measured numbers:** 7,786-7,937 full-journal entries per 24h;
  0s/4s/29-36s p10/median/p90 spacing; longest silence 60-90s; about 39-40%
  of sampled time has no current activity thread; Hub-channel entries are about
  917-946 per day.
- **Resolved for their bounded slices:** P1/P2 pacing thresholds/gaps/caps,
  outpost naming and the ACTIVITY-1 effect-free Hub activity eligibility
  contract. See their reports and the progress checkpoint.
- **Open future decisions:** 24-line Short Thoughts pools, future perk policy,
  story-only leveling versus any power, level/XP curve, Arm 4B + Arm 5 combined
  baseline, and durable schemas for any new Part 6 state.
