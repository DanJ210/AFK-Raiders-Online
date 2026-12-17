# FIX-1 - stuck gate, Hub life and encounter time

**Status:** local implementation verified for presentation, scheduler,
watchdog and restart-persistence work. No commit, push, migration, deployment
or Production restart occurred. FIX-1b below records the designer-approved
`complete as-is` resolution, implemented locally and verified without any
Production action.

## Frozen contract

- Rules remain `desperanza-bal-4-arm3-econ3b-v1`.
- No admission cadence, one-active-world rule, two-Raider gameplay cap,
  ownership, settlement, trader, Temptrest, weapon wear, no-PvP/theft,
  extraction, knockout or Hidden Pocket rule changed.
- The before and after authoritative gameplay reports are byte-identical:
  `7048D6B5E826FDB8C87160053913C902643F947A0A3A53F728BAB25A434BCB98`.
- The five existing narration compatibility fingerprints remain unchanged.
  FIX-1 adds presentation catalog
  `desperanza-narration-fix1-v1`.

## Part A - stall diagnosis and watchdog

### Synthetic reproduction

Account-linked production evidence is retained only in a private incident
record. This public report uses a synthetic reproduction of the same
server-state shape, without a callsign, account reference, exact private
timestamp or owner-private journal history.

For a synthetic Raider:

| Evidence | Value |
|---|---|
| Home state | `IsHome=true`, `DutyEnabled=true` |
| Readiness | Home stay completed |
| Home visit / preparation start / completion | 4 / 4 / 3 |
| Remaining persisted errands | empty |
| Latest preparation receipts | recovery, then one early sale |
| Planned but absent receipts | remaining sale chunks, repair, supply purchase, staging, ready |
| Active recovery row for this Raider | none |

The synthetic timeline reproduces the visible symptom without exposing a
player's journal:

- A long quiet-journal gap follows the stalled preparation state.
- The next quiet row begins a fresh in-memory pacing sequence after restart.
- Before the gap, quiet rows paraphrase the stale `Now` sentence.
- No raid, loot or encounter entry commits because admission eligibility never
  passes.

### Reproduction and root cause

`PrepareForArrival` starts a preparation visit once and schedules paced
errands. `EligibleHandlers` then requires `PreparationCompletedVisit` to equal
`HomeVisit`.

`PrepareUncompletedHomeVisits` kept calling the preparation path, but
`PrepareForArrival` only schedules errands when `PreparationStartedVisit`
differs from the current visit. For the synthetic orphan:

```text
started == home visit
completed != home visit
pending errands == empty
```

so every admission pulse did nothing. S6-5 restart recovery restored the same
state, and the 30-second clock had nothing it could safely replay. This is why
the wait survived restart and why the active world's other participants could
continue while the synthetic Raider remained at the gate.

Every other admission gate was checked:

| Gate | Result |
|---|---|
| Other Raider / batch | Not required; solo admission is established behavior. |
| Duty and home stay | Duty was enabled; the ten-minute stay elapsed long before the synthetic check. |
| Handler Signal / Ready Up | Automatic admission spends no Signal. Ready Up is optional and was not the blocker. |
| Usable weapon | Admission never reached this check because preparation was incomplete. |
| First-24h High readiness | Not applicable to the completed-eligibility failure; High fallback still uses Low/Medium. |
| Condition / cooldown | No cooldown or Condition gate blocked a Low/Medium admission after ready. |
| AllowList | A permitted synthetic account has normal prior admissions. |
| Active-world / 300-second admission window / capacity | Real constraints, but a new solo world continued operating for the other Raider; they did not explain this state. |
| S6-5 cursor | Cursor/page state controls delivery only. The durable state and admission marker had no replay gap. |
| S6-4 recovery | No recovery row existed for this orphan. Restart restored the checkpointed home state unchanged. |

### FIX-1 scheduler/watchdog change

- A `RaidClock` tick failure is now logged and the hosted service remains alive
  for the next 250 ms pulse.
- A warning-only world rule starts after a permitted, duty-enabled Raider has
  been home-ready for **30 minutes** without admission:

> If gate readiness has lasted 30 minutes, warn once per Home visit and mark
> the visible phase `Gate delayed`. Do not force a new world, bypass capacity,
> consume supplies, alter trade stock or change an existing raid.

Thirty minutes is longer than the 22-minute world deadline plus an eight-minute
recovery margin for the current solo topology. It therefore catches an
impossible solo wait without reacting to the normal 30-second pulse or ordinary
20-second combat rounds. Under larger populations it is an operator warning,
not an S6-4b fairness promise.

The warning marker is durable and survives restart. The regression test creates
the exact empty-errand/incomplete-visit state, advances past the limit,
round-trips the Raider, restarts the coordinator and verifies:

- the Raider was not force-admitted;
- no inventory, stock or settlement changed;
- `Now` changed from an unexplained gate to `Gate delayed`;
- the marker did not disappear across restart.

### GAMEPLAY proposal - required to resolve the existing live orphan

FIX-1 does **not** replay the missing live errands. Any of the possible repairs
changes deploy timing or outcomes:

1. **Resume missing original errands once** and persist a per-stop source ID.
   This is the recommended direction, but it can perform old sales, repair,
   purchase and staging against current stock and balances.
2. **Mark the interrupted plan complete as-is.** This preserves current coins
   and items but admits with the uncommitted repair/purchases/staging omitted.
3. **Rebuild the plan from current state.** This avoids old-plan replay but can
   duplicate a decision basis and select different items/stock.

Selecting one is a GAMEPLAY review decision. No Production row was mutated.

## Part B - quiet time

Quiet filler no longer derives from the current `Now` thread. The catalog is
split into:

- Hub;
- Gate;
- in-raid lull;
- Recovering.

Hub/Gate contain 96 original AFK lines. The unconditional Hub and Gate pools
each exceed the 30-entry recency window. All lines are first-person, deadpan,
25 words or fewer, and carry no banned system vocabulary. Every selection must
be absent from the previous 30 visible asides; its family must be absent from
the previous five families. The phase and state choose grounded pools where
available: Stash, recent return, trader stock and low Raider Condition.
Selection recency, last-visible time, quiet sequence and the next quiet deadline
are now persisted with durable Raider state.

The first quiet line may appear after the ordinary silence cap. After a quiet
line, the next eligible quiet line is deterministically scheduled 6-10 minutes
later and still requires six minutes of visible silence. It is acceptable for
the Diary to remain empty.

### Two-hour idle diary sample (verbatim)

```text
00:00:00 | DutyEnabled | I start autonomous duty. Desperanza hands me a route and no useful supervision.
00:00:00 | DutyPaused | I pause future duty. The current raid still expects a proper exit.
00:02:30 | QuietCap | I let the Water Ration Desk measure my cup; my dignity is not part of the allowance.
00:09:00 | QuietCap | I count the lockers still holding their doors; the others have reconsidered employment.
00:16:20 | QuietCap | I note Hydroponic Arguments has achieved peace with three leaves; I keep this out of the minutes.
00:25:55 | QuietCap | I adjust my collar; Desperanza mistakes this for confidence every time.
00:32:50 | QuietCap | I let a loose tile introduce itself; it has become locally important.
00:40:15 | QuietCap | I move one empty cup out of the walkway; civic policy remains mostly theoretical.
00:48:00 | QuietCap | I call the Canteen cup warm enough to claim civic importance.
00:56:25 | QuietCap | I check the bulletin's date; the bulletin has chosen a broader historical frame.
01:05:30 | QuietCap | I trust the Tube Routes map with recreational caution; it still promises shortcuts.
01:12:45 | QuietCap | I return a borrowed wrench to the bench; the wrench looks personally relieved.
01:19:20 | QuietCap | I hear a cot complain once; the mattress refuses a formal hearing.
01:27:40 | QuietCap | I inspect a chalk arrow on the floor; its destination remains aspirational.
01:34:05 | QuietCap | I count four exits and one decorative grate; the grate remains ambitious.
01:41:05 | QuietCap | I inspect a wall cable; it appears more organized than the whole desk.
01:47:40 | QuietCap | I test the drinking fountain; it produces a statement about pressure.
01:56:40 | QuietCap | I see stock at the field counter; my wallet has begun a separate meeting.
```

Idle result: **18 entries / 2h = 9.0 entries/hour**. Exact quiet-line repeats in
the previous 30: **0%**. Quiet-family repeat in the previous five: **0%**.

### Sixty-minute active-raid diary sample (verbatim)

```text
00:00:00 | DutyEnabled | I start autonomous duty. Desperanza hands me a route and no useful supervision.
00:02:30 | QuietCap | I let the Water Ration Desk measure my cup; my dignity is not part of the allowance.
00:09:00 | QuietCap | I count the lockers still holding their doors; the others have reconsidered employment.
00:10:00 | RaidAdmission | I join another raid. Desperanza stamps me away with suspicious speed.
Raider:
00:11:10 | SearchCompleted | I start a search at Market; I finish the search at Market; Left Boot and Shattered Collector Plate change pockets.
Raider: I took one prudent step; the floor accepted it as a down payment.
00:11:35 | AreaActivityStarted | I begin a fresh check at Market.
Raider: I'm checking the sightlines; my dignity prefers an unobstructed escape.
00:13:35 | Travel | I leave Entry Tunnel for Market.
Raider: I read the arrival line in smaller print; my boots expected better typography.
00:14:40 | RobotDefeated | I approach an A.R.C. unit; I hear Anxietick is disabled; The cargo has a new owner; I secure Spent Energy Core from the resolved A.R.C. unit cargo.
Raider: I hear the fight is over; my complaint remains open.
00:15:35 | PersonalityChanged | My priorities shift; plans protest.
Raider: I brought a spare plan; it has no spare pages.
00:17:05 | AreaActivityStarted | I begin a fresh check at Service Depot.
Raider: I consider a suspiciously philosophical label useful route intelligence.
00:19:35 | PersonalityChanged | I stay deeper; paperwork follows.
Raider: I let my boots lead; they billed for the route afterward.
00:21:30 | EncounterResolved | I start a search at Salvage Yard; I finish the search at Salvage Yard; Cracked Circuit Board and Shattered Collector Plate change pockets.
Raider: I hear the Before-ish described like a filing category with excellent publicity.
00:22:35 | PersonalityChanged | I take a step; evidence follows.
Raider: I know I am home when the paperwork recognizes my handwriting.
00:24:25 | AreaActivityStarted | I begin a fresh check at Salvage Yard.
Raider: I'm inspecting empty fittings; even my greed needs directions.
00:26:05 | ExtractionStarted | I call the service elevator.
Raider: I leave while the next crate is still only a possibility.
00:27:30 | ReturnedHome | I make Desperanza again.
Raider: I return to Desperanza; it asks no questions about the happier version.
00:34:00 | QuietCap | I inspect a chalk arrow on the floor; its destination remains aspirational.
00:37:30 | RaidAdmission | I join another raid. Desperanza stamps me away with suspicious speed.
Raider:
00:38:05 | Travel | I leave Entry Tunnel for Market.
Raider: I'm following the route; my instincts are strictly advisory.
00:38:50 | SearchCompleted | I start a search at Market; I finish the search at Market; Left Boot and Shattered Collector Plate change pockets.
Raider: I keep my optimism in a pocket with no zipper.
00:40:00 | PersonalityChanged | My priorities shift; plans protest.
Raider: I follow all roads to a Tube Routes map; the routes remain a separate matter.
00:42:10 | Search | I start a search at Salvage Yard.
Raider: I'm conducting research; the clipboard would only introduce bias.
00:42:55 | EncounterResolved | I finish the search at Salvage Yard; Chassis Data Shard (Corrupted) and Robot Toe change pockets.
Raider: I'm maintaining a professional distance from my own judgment.
00:44:05 | PersonalityChanged | I revise caution; research follows.
Raider: I'm filing that under cautiously optimistic.
00:46:30 | AreaActivityStarted | I begin a fresh check at Market.
Raider: I'm evaluating this route as an exit strategy, not a lifestyle.
00:48:25 | Travel | I leave Salvage Yard for Market.
Raider: I'm treating every step as a small investment in dry socks.
00:49:15 | RobotDefeated | I approach an A.R.C. unit; I get the report: Anxietick is disabled; its cargo is claimed; I secure Spent Energy Core from the resolved A.R.C. unit cargo.
Raider: I survive the machine encounter with several unhelpful insights.
00:50:25 | PersonalityChanged | My priorities shift; plans protest.
Raider: I consider my confidence provisional, like the flooring.
00:54:10 | ExtractionStarted | I call the train.
Raider: I keep one boot pointed home and the other pointed toward evidence.
00:55:30 | ReturnedHome | I make Desperanza again.
Raider: I am back with the haul; dignity may arrive in a second trip.
```

Active result: **30 entries / 1h = 30.0 entries/hour**. One material line
repeated across the full visible stream, so the all-row previous-30 repeat rate
was **3.33%**. The quiet-pool repeat rate remained **0%**.

## Part C - Hub and shared-space audit

### What still exists

The simulation still produces:

- actual Hub residents from enrolled home Raiders;
- current Hub activity threads and completed Hub commits;
- actual same-world players and their locations;
- `CrossedPaths`, shared search contests/cooperation and `EncounterResolved`;
- shared robot participation and per-Raider private receipts.

No saved opponent snapshots are used.

### Where it was hidden

| Loss | Slice / commit | What happened | FIX-1 |
|---|---|---|---|
| Current Hub resident list | UX-3 `a44148b` | The old visible list was removed from the Raider route while the DTO remained in `HandlerProjection`. | Now names any actual co-resident by callsign in first-person Hub prose. |
| Active/recent thread spotlight | UX-3 `a44148b` | `currentThread`, recent threads and their logs stopped being shown as a standalone UI; only the compact Now projection remained. | Now owns the current committed activity and current progress. |
| Same-location truth | UX-3 `a44148b` | The new `nearbyRaiders` included every other player in the world, not only the committed location. | It now filters to the Raider's location and renders callsigns plus display locations. |
| Committed shared outcomes | UX-1b `954c557` routed them to lower-priority technical/thread lanes; UX-3 restored result-bearing rows. | The simulation never stopped producing them. | Remains visible; FIX-1 does not alter routing. |
| Quiet Hub life | UX-1b `954c557` introduced `NowLines`, so every filler paraphrased `Now`. | This was presentation-only, but it became the main visible symptom. | Replaced by the phase/state pools above. |

No smallest-restore proposal is needed: all requested Hub/shared state is still
produced. The loss was presentation routing, and FIX-1 restored it without
exposing account data or another Raider's inventory.

## Part D - Now strip

`Now` now projects:

- phase: Hub, Gate, Deploying, Searching plus location, Encounter plus robot,
  Extracting, Returning or Recovering;
- a first-person committed sentence;
- current-activity progress, never odds;
- elapsed time (`for 3 min`);
- display names through explicit location/robot mapping;
- actual same-location or Hub callsigns, excluding Raiders still in transit.

The web regression guard now fails any rendered player line containing a lowercase raw-ID
pattern such as `desperanza_gate`. The test fixture also verifies
`desperanza_gate` becomes `Desperanza Gate` and `service-depot` becomes
`Service Depot`.

### 390 px screenshots

Screenshot evidence for Hub, Gate, Searching, Encounter and Extracting at
390 px is archived in [PR #55](https://github.com/DanJ210/AFK-Raiders-Online/pull/55),
with the original binaries preserved in the
[pre-deletion `55654c6` evidence tree](https://github.com/DanJ210/AFK-Raiders-Online/tree/55654c630bcff73decc2e70420549291e9dfec92/docs/screenshots/fix1).
The captures used the real `NowStrip.vue` component with representative
committed DTOs.

## Part E - encounter timing

Encounters already are multi-round, HP-based server state:

| Danger | A.R.C. unit | HP | Raider damage / round | Max rounds | Wall time |
|---|---|---:|---:|---:|---:|
| Low | Anxietick | 12 | 8 | 3 | 5-15 s |
| Medium | Passive-Aggressor Drone | 22 | 12 | 3 | 5-15 s |
| High | Roomba Prime | 45 | 18 | 4 | 5-20 s |

Rounds are resolved from explicit five-second deadlines. Weapon damage reduces
shared robot HP first; if it survives, it attacks each active participant,
Condition and shield are applied, and autonomous supplies may be used. A fight
ends on robot HP zero, the round cap/escape rule or no remaining fighter. The
round stream is authoritative and already survives durable world recovery.

During normal running, rounds are separated by real server time. On a restart,
`AdvanceWorlds(recoveryTime)` processes all overdue deadlines deterministically
in one recovery call while preserving their original committed timestamps.
Polling and animation never mutate the encounter.

FIX-1 only changes display: the Now strip shows the robot's condition bar,
Raider Condition, shield charge and round-progress over server revisions. The
diary still receives the terminal outcome; `RobotRound` remains thread/detail
material. No current fight reaches 90 seconds, so no mid-fight Diary row is
needed. There is **no Part E GAMEPLAY proposal** because HP rounds already exist.

## Part F - verification

| Check | Result |
|---|---|
| Full server suite | 792/792 passed in 19m03s. **Over 10 minutes: flagged.** |
| Full web suite | 86 passed, 9 expected skips, 0 failed; production build passed. |
| SQL integration | 65 tests discovered. Not executed: no `AFK_SQL_INTEGRATION_CONNECTION` and Docker daemon unavailable. Live SQL was read-only only. |
| Focused FIX-1 | watchdog/restart, clock-failure retry, quiet timing/restart, content, shared callsigns, Now/round updates and web guards passed. |
| Gameplay parity | Before and after reports are byte-identical, 53,575 bytes, SHA-256 `7048D6B5E826FDB8C87160053913C902643F947A0A3A53F728BAB25A434BCB98`. |
| Narration compatibility | Arm3 `FA27EE92027EA8CB61780A80B0EE21F20740F4606722D8E939A306AE9B289A47`; Arm4A `FD27CE8AA434CC9FE0F3E932AC1B76D7492FEB8E58967E1509048170CA39DAC0`; Arm4B `604E8180D310A8CFE871D58364D8F5CB7FF2177C5254AF1917EE58AA320884B5`; Arm5 `006CDA5F820E5AFBDA0010E4A198AF17951F5359A22259D6FEFFED7C05228EAC`; Arm4B+Arm5 `EE7586B9DCEEC6897F3BD4F0E06857BEE98F3C157E1AF5F66C78495843825B4D` (all unchanged). |
| Browser | 390 px component captures checked for all five requested states. Shared Hub Now was also observed in an integrated local session as a callsign-only `Wet Socks` presence; a second independent browser context could not be retained by the available browser tool. Server-side two-Raider projection coverage passed. |
| Changed-set verifier | PASS: 80 changed files considered; unstaged whitespace, staged whitespace, server tests and web production build passed. |
| `git diff --check` | Passed through both verifier whitespace checks. |
| Review remediation | Hub/Gate idle pools exceed the 30-line window; server, AI prompt and web co-presence exclude transit; public evidence is synthetic. Focused server **51/51** plus narration/prompt **88/88**, web **10/10**, and the full changed-set verifier passed. |

## Invariant review

Final `afk-invariant-reviewer` verdict: **CONDITIONAL**. After final remediation,
no code, ownership, determinism or parity blocker remained. The reviewer
confirmed the warning-only watchdog, clock retry, quiet recency/cadence and
restart state, callsign fail-closed behavior, shared-presence truth, Now/combat
display and untouched orphan recovery. The remaining condition is the
designer's explicit GAMEPLAY choice for the existing live orphan at that
historical FIX-1 review stop. FIX-1b below records the later complete-as-is
approval and implementation. SQL integration and a retained second-browser
session remained FIX-1 evidence limitations.

## Limitations / next action

The existing live orphan could not be repaired inside FIX-1's original
frozen-outcome contract. The separate FIX-1b section resolves that historical
gate with the designer-approved complete-as-is rule and crash-tested,
source-ID-deduplicated startup recovery. The presentation/watchdog/scheduler
work is otherwise ready for normal review; nothing in this report authorizes
deployment or a Production mutation.

## FIX-1b - Orphaned visit recovery

**Status:** implementation and full local verification complete on 2026-12-11.
The final `afk-invariant-reviewer` handoff verdict is **PASS**. No commit, push,
migration, deployment, service restart or Production query/write occurred. The
designer's supplied `complete as-is` ruling resolves the GAMEPLAY gate above.

### Designer-approved recovery rule

An interrupted preparation visit is an orphan only when all of these facts are
true on load:

```text
IsHome
CurrentRaidId is null
PreparationStartedVisit == HomeVisit
PreparationCompletedVisit != HomeVisit
PendingErrands is empty
RestoredPendingErrands is empty
```

The visit is closed by setting `PreparationCompletedVisit = HomeVisit`.
No preparation policy, trader lookup, stop, purchase, sale, repair, equip,
staging action, narration request or gameplay-random draw runs. Coins/Credits,
Signal, items, inventory, balances, stock, statistics, domain ledger and raid
state remain unchanged. The existing `EligibleHandlers` predicate and normal
30-second admission pulse then apply without another recovery-only admission.

Both pending lists are required in the predicate. Durable snapshots restore
valid errands into `RestoredPendingErrands` before `PendingErrands` is rebuilt;
checking only the runtime list would incorrectly discard legitimate paced
errands. Valid restored queues are rebuilt and completed through their normal
once-only stops.

### Root cause and prevention

`PrepareForArrival` previously wrote `PreparationStartedVisit` before it built
the durable plan and pending queue. Enrollment and settlement callers supplied
outer transactions, but `PrepareUncompletedHomeVisits` did not. A process stop
or thrown failure could therefore leave an in-memory started marker that a
later unrelated persistence transaction could checkpoint without its plan or
queue. On the next load, the original start guard saw
`started == HomeVisit`, skipped planning and left the normal admission gate
incomplete forever.

`PrepareForArrival` now owns a unit of work around the entire visit start,
preparation plan, queue and immediate errand commits. Existing outer
transactions remain nested; scheduler-only recovery gets its own atomic
write. The logical fault boundaries are `Started`, `PlanStored`,
`ErrandsStored` and `ErrandsCommitted`. An exception at any boundary rolls all
Raider state, inventory, balances, stock, ledger and private-event staging back
to the pre-write snapshot.

### Startup recovery and operator visibility

After loading durable states, the coordinator rebuilds any valid restored
errands first. It then recovers exact empty-queue orphans in deterministic
Slot/Raider order. One transaction persists:

1. the completed-visit marker; and
2. one owner-private private-journal entry with kind
   `PreparationVisitRecoveredAsIs`, channel `Details`, and source ID
   `hub:preparation:<visit>:completed-as-is`.

The fact says only that the visit was closed complete-as-is and that no economy
action was replayed. It bypasses narrator/model callbacks and authored gameplay
text. The Vue client removes `Details` entries from the visible Diary and unread
tracking, then includes them only in the default-off Development diagnostics
view. Production renders neither the toggle nor the row.

After the recovery transaction commits, the coordinator writes a
`LogWarning` through the existing admission-watchdog channel:

```text
Admission watchdog recovery: ... Action=complete_as_is; EconomyActionsReplayed=false.
```

The source-ID/private-row write is idempotent. Logging is deliberately
commit-following best effort: an injected crash after SQL commit can lose that
process log call, but restart cannot duplicate the completed marker or
private fact.

### Live row/field delta

No live or Production connection was used. The values below are from a
read-only before/after SQL query over a disposable, shape-equivalent
non-Production `MSSQLLocalDB` orphan replay. The actual deployed orphan may have
different visit/cursor/timestamp values; the operator query and checks below
must supply its values before deployment.

| Row | Field | Before | After |
|---|---|---:|---:|
| `RaiderStates` for the target `RaiderId` | `StateJson.HomeVisit` | `2` | `2` |
| `RaiderStates` | `StateJson.PreparationStartedVisit` | `2` | `2` |
| `RaiderStates` | `StateJson.PreparationCompletedVisit` | `1` | `2` |
| `RaiderStates` | `StateJson.PendingErrands` | `[]` | `[]` |
| `RaiderStates` | `RowVersion` | `0x00000000000007dd` | `0x00000000000007e1` |
| `BalanceStates` | `Coins` | `500` | `500` |
| `BalanceStates` | `FreeSignal` / `BankedSignal` | `3` / `0` | `3` / `0` |
| `InventoryStates` | `StateJson` SHA-256 | `350A16CE7C2F1D747D72B79DF668146BD0FDBABD011C7EBBD1D7F7433635F519` | unchanged |
| `PrivateEventCursors` | `LastSequence` | `1` | `2` |
| `DomainLedgerEntries` | target-row count | `4` | `4` |
| `SharedStockStates` | row count | `2` | `2` |
| `PrivateEventOutbox` | row | absent | one inserted row |

The inserted `PrivateEventOutbox` row was:

| Field | After value |
|---|---|
| `SourceEventId` | `hub:preparation:2:completed-as-is` |
| `Sequence` | `2` |
| `OccurredAtUtc` | `2026-12-11T14:10:00+00:00` |
| `ExpiresAtUtc` | `2027-01-10T14:10:00+00:00` |
| `Payload` byte length | `528` |
| `RowVersion` | `0x00000000000007e0` |

The same read-only replay returned `IsHome=true` and `CurrentRaidId=NULL`
before and after recovery. No row in `Accounts`, `InventoryStates`,
`BalanceStates`, `SharedStockStates`, `ActiveRaidRecoveries`,
`WorldCheckpoints`, `DomainLedgerEntries` or the active-world tables is inserted,
deleted or materially changed by FIX-1b itself.

Use this exact read-only query before deployment and again immediately after
startup, substituting the private operator-selected `RaiderId`:

```sql
DECLARE @RaiderId nvarchar(100) = N'<target-raider-id>';

SELECT
    r.RaiderId,
    a.AccountId,
    r.Slot,
    r.IsHome,
    r.CurrentRaidId,
    CONVERT(int, JSON_VALUE(r.StateJson, '$.HomeVisit')) AS HomeVisit,
    CONVERT(int, JSON_VALUE(r.StateJson, '$.PreparationStartedVisit')) AS PreparationStartedVisit,
    CONVERT(int, JSON_VALUE(r.StateJson, '$.PreparationCompletedVisit')) AS PreparationCompletedVisit,
    JSON_QUERY(r.StateJson, '$.PendingErrands') AS PendingErrands,
    sys.fn_varbintohexstr(r.RowVersion) AS RaiderRowVersion,
    b.Coins,
    b.FreeSignal,
    b.BankedSignal,
    CONVERT(varchar(64), HASHBYTES('SHA2_256', i.StateJson), 2) AS InventorySha256,
    c.LastSequence,
    sys.fn_varbintohexstr(c.RowVersion) AS CursorRowVersion,
    (SELECT COUNT(*) FROM dbo.DomainLedgerEntries WHERE RaiderId = @RaiderId) AS DomainLedgerCount,
    (SELECT COUNT(*) FROM dbo.SharedStockStates WHERE IsolationNamespace IS NULL) AS SharedStockRows
FROM dbo.RaiderStates AS r
JOIN dbo.Accounts AS a ON a.RaiderId = r.RaiderId
JOIN dbo.BalanceStates AS b ON b.RaiderId = r.RaiderId
JOIN dbo.InventoryStates AS i ON i.RaiderId = r.RaiderId
JOIN dbo.PrivateEventCursors AS c ON c.AccountId = a.AccountId
WHERE r.RaiderId = @RaiderId;

SELECT
    p.SourceEventId,
    p.Sequence,
    p.OccurredAtUtc,
    p.ExpiresAtUtc,
    DATALENGTH(p.Payload) AS PayloadBytes,
    sys.fn_varbintohexstr(p.RowVersion) AS RowVersion
FROM dbo.PrivateEventOutbox AS p
JOIN dbo.Accounts AS a ON a.AccountId = p.AccountId
WHERE a.RaiderId = @RaiderId
  AND p.SourceEventId LIKE '%:completed-as-is'
ORDER BY p.Sequence;

SELECT
    s.StockType,
    s.KeyType,
    s.KeyJson,
    CONVERT(varchar(64), HASHBYTES('SHA2_256', s.StateJson), 2) AS StockStateSha256,
    sys.fn_varbintohexstr(s.RowVersion) AS RowVersion
FROM dbo.SharedStockStates AS s
WHERE s.IsolationNamespace IS NULL
ORDER BY s.StockType, s.KeyType, s.KeyJson;
```

### One-time live repair and deployment

**Prerequisite:** the target database must already have migration
`20261207230635_S6_5PrivateEventJournal` applied. The documented Production
baseline is S6-4; if S6-5 is not applied, stop before running the queries above
or deploying this artifact and obtain separate migration approval. This
procedure does not authorize that migration. The schema-unchanged instruction
below applies only after this prerequisite is met.

No separate SQL orphan-repair script is needed. Once the prerequisite is met,
deploy Part A; the coordinator constructor performs the one-time recovery.

1. Run the focused, full server, SQL, web, parity and invariant checks recorded
   below. Preserve the successful artifact and release checks; do not hot-patch
   a running process.
2. Do not execute this query from this task. At deployment time, after separate
   read-only access authorization to the target environment, run the query
   above from an operator connection. Require exactly one orphan row with
   `IsHome=1`, no `CurrentRaidId`, started visit equal to home visit,
   completion behind it and an empty `PendingErrands` array. Preserve the
   output privately; never paste account IDs or journal payloads into a public
   report.
3. Take a normal application/database backup according to the live operating
   runbook. Do not issue an `UPDATE`, `INSERT` or `DELETE`.
4. Deploy the artifact through the existing protected workflow. Keep the
   database schema unchanged and allow the normal Container App revision
   restart to load durable state.
5. Before the next 30-second admission pulse, repeat the query. The completion
   marker must equal the current visit, the private cursor must advance by one
   and exactly one `completed-as-is` source row must exist. Coins, Signal,
   inventory hash, domain-ledger count and stock rows must be unchanged.
6. Confirm one warning with `Action=complete_as_is` and
   `EconomyActionsReplayed=false`.
7. Wait no more than one normal admission pulse after normal eligibility
   conditions are met. Verify the Raider is admitted by the ordinary path; do
   not call a force-admission or Ready Up repair endpoint.
8. After normal admission, capture the current cursor/fact baseline. Restart
   once more with the same artifact and repeat the read query: relative to that
   post-admission baseline, cursor and fact count must remain unchanged. This
   is the idempotence check.
9. Verify the owner-only Details routing only with synthetic state in an
   isolated Development environment. It must not appear in the visible Diary.
   Do not enable or copy Production diagnostics to verify it.

### Verification

| Check | Result |
|---|---|
| Focused server recovery | **15/15** in `AutonomousGameplayGateTests` plus the Details-tier routing guard: all logical start/plan/queue/immediate-commit and recovery marker/fact interruptions; mixed-handler rollback/retry; exact orphan; restored errands; no-RNG/no-owned-state; privacy; one-cycle admission. |
| SQL integration/crash | **77/77 passed in 59s** on disposable non-Production `MSSQLLocalDB`. The new suites cover every `SqlCommitPhase` for visit writes and orphan recovery. |
| Journal routing web guard | **18/18 passed**; Details are excluded from visible Diary, unread and filters, and merged only into Development diagnostics. |
| Full server suite | **805/805 passed**. Wall time **16m32.134s** (runner **16m23s**), below the 30-minute ceiling. |
| Full web suite/build | **88 passed, 9 expected skips, 0 failed**; production build passed. |
| Gameplay parity | Eight-seed, 24-hour, four-policy normal-run report is byte-stable at **53,575 bytes**, SHA-256 `7048D6B5E826FDB8C87160053913C902643F947A0A3A53F728BAB25A434BCB98`. Recovery is covered separately and does not enter normal runs. |
| Narration compatibility | All five unchanged: Arm3 `FA27EE92027EA8CB61780A80B0EE21F20740F4606722D8E939A306AE9B289A47`; Arm4A `FD27CE8AA434CC9FE0F3E932AC1B76D7492FEB8E58967E1509048170CA39DAC0`; Arm4B `604E8180D310A8CFE871D58364D8F5CB7FF2177C5254AF1917EE58AA320884B5`; Arm5 `006CDA5F820E5AFBDA0010E4A198AF17951F5359A22259D6FEFFED7C05228EAC`; Arm4B+Arm5 `EE7586B9DCEEC6897F3BD4F0E06857BEE98F3C157E1AF5F66C78495843825B4D`. |
| Changed-set verifier | **PASS**: 13 changed files; unstaged/staged whitespace, full server tests and web production build passed. |
| Invariant review | Final `afk-invariant-reviewer` verdict **PASS**. The restored-errand rollback condition and documentation/operator caveats were fixed and rechecked. |
