# UX-3 - Core comprehension

**Status:** implementation and local verification complete on
`ux-3-core-comprehension` / PR #27, with locally verified follow-up remediation
on PR #29 recorded below. No deployment or gameplay change is part of this
slice.

## Open questions

| Question | Recommendation |
|---|---|
| Does `25-35 visible entries/hour` mean the 24-hour mean or every individual clock hour? UX-3 is **27.08/hour**, with two 23-entry and several 24-entry clock hours. | Keep the UX-1b interpretation (24-hour mean). Raising every low hour with filler would conflict with the no-consecutive-filler and outcome/start priority rules. |
| Is 10.29% exact repetition in the previous 30 acceptable now that all result rows remain visible? | Review it as the measured trade-off. The dedicated filler rule is stricter and passes at **0%** repeats in the previous 50; no filler is back-to-back. |
| Should the temporary `value >= 150 cr` rare proxy remain outside UX-4? | Keep it only for UX-3 as explicitly authorized; replace it with catalog rarity in UX-4. |
| Should a broken-weapon state be required in a live in-raid projection? | Do not change rules. The UI supports the state defensively, but frozen once-per-raid wear means the active raid normally cannot break a weapon before settlement hides the loadout. |
| Should old durable journal rows without `display`/`raidResult` be migrated? | No migration in UX-3. The client derives categories for old rows; a matching latest settled result is attached in memory. Historical pre-UX-3 settlement backfill belongs to a later read-model decision. |

## Frozen boundary

- Rules version remains `desperanza-bal-4-arm3-econ3b-v1`.
- No gameplay, RNG, Signal cost, Handler legality, ownership, settlement,
  shield/durability rule, cooldown or in-memory simulation state changed.
- Weapon wear remains once per raid.
- New DTOs only project committed state and presentation metadata.
- Rare Diary presentation uses the authorized `item value >= 150` proxy.
- No authored narration catalog text changed; all narration fingerprints remain
  unchanged.

## Part A - loot and outcome routing

Result-bearing `SearchCompleted`, `EncounterResolved` and item-allocation
threads now outrank activity starts and filler. Same-thread item awards merge
into one outcome line, sorted by committed value, with the highest-value name
first. Empty searches stay in Details/threads. Filler is emitted only with no
queued fact, cannot be adjacent to filler, is capped at six in a rolling hour,
and rejects a line seen in the previous 50.

Method: one unattended Cautious Raider, seed 101, 24 simulated hours, five-second
advancement, normal authoritative gameplay and pacing enabled.

### Rhythm

| Metric | UX-3 before (UX-1b final) | UX-3 final | Target / result |
|---|---:|---:|---|
| Visible entries/day | 753 | 651 | — |
| Visible entries/hour, 24h mean | 31.33 | **27.08** | 25-35 / Pass |
| Median gap | 120 s | **105 s** | 90-150 s / Pass |
| Gaps below 45 s | 12.77% | **13.69%** | <15% / Pass |
| Longest active-raid silence | 240 s | **345 s** | <=360 s / Pass |
| Longest idle-home silence | 340 s | **475 s** | <=600 s / Pass |
| `PersonalityChanged` | 6/day | **6/day** | <=6/day / Pass |
| Standalone `Arrived` | 0 | **0** | 0 / Pass |
| Quiet filler/day | 178 | **59** | <=~6 active-hour / Pass |
| Filler repeat in previous 50 | Not separately measured | **0%** | 0 / Pass |
| Back-to-back filler | Not separately measured | **0** | 0 / Pass |
| Peak filler in a rolling hour | Not separately measured | **4** | <=~6 / Pass |
| Exact repeat in previous 30, all rows | 8.63% | **10.29%** | Report |
| Immediate/Fast priority share | 24.04% | **27.80%** | UX-3 outcome preference |

Final hourly counts:

`32, 29, 24, 31, 24, 24, 26, 25, 26, 29, 28, 25, 27, 23, 25, 30, 28, 27, 29, 29, 25, 29, 30, 25`

The five low clock hours are 23-24 entries. They are a clock-bucket trade-off,
not a failed 24-hour mean target. The result preserves the stricter
result/filler ordering and all stated rhythm limits.

### Visible kinds

`ItemAllocated` is intentionally zero as a standalone kind because item awards
merge into the corresponding search, encounter or robot outcome row.

| Kind | UX-1b final | UX-3 final | Disposition |
|---|---:|---:|---|
| `SearchCompleted` | 6 | **58** | One committed row naming merged loot |
| `EncounterResolved` | 0 | **49** | Contest/cooperation outcome restored |
| `ItemAllocated` | 0 | **0** | Merged into its outcome |
| `QuietCap` | 178 | **59** | No queued fact, no consecutive filler |
| `AreaActivityStarted` | 130 | **135** | Routine starts |
| `Travel` | 89 | **77** | Routine starts |
| `Search` | 84 | **5** | Lower-priority starts |
| `ExtractionStarted` | 44 | **40** | Start rows |
| `ConsumableUsed` | 31 | **29** | Committed supply use |
| `RobotDefeated` | 27 | **27** | Fast outcome |
| `RobotEscaped` | 24 | **24** | Fast outcome |
| `ReturnedHome` | 50 | **50** | Inline extraction result |
| `KnockedOutReturn` | 0 | **7** | Inline knockout result |
| `RaidAdmission` | 58 | **58** | Fast start |
| `PersonalityChanged` | 6 | **6** | Rolling daily cap |
| `Arrived` | 0 | **0** | No standalone row |

### Thirty-minute newest-first sample

Window: `03:00-03:30` on `2026-11-30`. Presentation markers are omitted below;
the live UI renders first-person prose plus the icon/accent.

| Time | Kind | Visible Diary |
|---:|---|---|
| 03:28 | Start | I begin a fresh check at Market. I'm reviewing my equipment's commitment to remaining equipment. |
| 03:27 | Loot | I finish the search at Market; Robot Toe and Single Sock change pockets. I found my caution under the cot, still warm. |
| 03:26 | Start | I join another raid. Desperanza stamps me away with suspicious speed. |
| 03:26 | Travel | I leave Entry Tunnel for Market. I trust the tube map exactly as far as I can fold it. |
| 03:19 | Filler | I stay resting at Hatch Outpost. |
| 03:15 | Knocked out | I am Knocked out; the floor has better lobbyists; I check the hidden pocket. |
| 03:15 | Settlement | I return after the knockout; the medbay keeps the receipt. |
| 03:15 | Danger | I go down; the floor accepts my face as a proposal. |
| 03:15 | Danger | I approach an A.R.C. unit; I use White Bandage; I hear Passive-Aggressor Drone left the fight; the locker stays closed for this raid. |
| 03:14 | Travel | I leave Market for Service Depot. |
| 03:09 | Start | I begin a fresh check at Salvage Yard. |
| 03:08 | Loot | I finish the search at Salvage Yard; Chassis Data Shard (Corrupted) and Twisted Scrap Metal change pockets. |
| 03:07 | Search | I start a search at Salvage Yard. |
| 03:05 | Routine | I use White Bandage. |
| 03:04 | Loot | I finish the search at Market; Robot Finger and Bent Scrap Metal change pockets. |
| 03:03 | Start | I join another raid. Desperanza stamps me away with suspicious speed. |

## Parts B-H - implementation

### Read models

| DTO | Committed state it reads |
|---|---|
| `NowView { phase, sentence, progressPermille, progressKind, endsAt? }` | Home `HubActivityThreadState` or current `RaidProjection` player/thread; fight rounds use the committed `RaidConditions` danger profile. |
| `LoadoutView { shieldName?, chargePermille?, shieldConditionPermille?, weaponName, weaponConditionPermille, supplies[] }` | Current raid shield state/supplies plus the equipped owned weapon committed before admission. |
| `ActionAvailabilityView { action, available, reasonCode, reasonText, cost }` | Existing home/field state, Signal balance, pending economy nudge, and `CanCallExtract` / `CanDepartExtraction` / pending Handler-action state. |
| `DiaryDisplay { category, emphasis }` | Committed journal kind plus item value for the frozen rare proxy. Old rows receive a client fallback mapping. |
| `RaidResultView { outcome, creditsDelta, securedCount, highlights, wear[], funnyLineId, funnyLine }` | Latest `ReturnSummary`, `HaulPayoff`, settled weapon/shield wear/loss and the authored `settlement.extracted` / `settlement.knocked-out` pools. |

`funnyLineId` is stable from raid + Raider + outcome; the ID is transport-only
and never rendered. `funnyLine` is also projected so the web client does not
need a second catalog fetch.

### Surfaces

- Pinned top bar: always-labeled Condition, Signal plus next point, current-raid
  Backpack and Credits. Each opens a help card.
- Now: one phase sentence; relative time for time phases; rounds for fights;
  never raw seconds, ticks, server time or unlabeled percentages.
- In-raid loadout: only while deployed, directly below Now; collapsed preference
  is device-local; committed deltas persist for three seconds and animate once.
- Handler: availability reasons are text, Board appears only when legal, and
  receipts show accepted/pending/applied/rejected/expired plus remaining Signal.
- Diary: routine/loot/rare/Handler/danger/extraction/knockout/settlement use icon
  plus accent plus weight. The legend and sync retry are player-facing; raw
  diagnostics are Development-only.
- Raid result: inserted after the settlement commit, not pinned; Records receives
  the same DTO.
- Visual basics: UX-2 palette tokens, 8 px spacing, 44 px targets, focus outline,
  reduced-motion handling and body/muted contrast above 4.5:1.

### Data intentionally omitted

- Backpack capacity: no committed server capacity contract.
- Real catalog rarity: UX-4.
- Trends, personal bests and milestones: no durable settled-history query.
- Exact handler modifiers, drop chance, extraction chance, mitigation and hidden
  scoring: intentionally excluded by the frozen product boundary.
- Broken active weapon is a defensive render fixture, not a current in-raid
  simulation transition, because weapon wear commits once at settlement.
- `creditsDelta` is the committed coin movement during settlement: zero when no
  overflow coin was earned, positive for committed auto-sale. It does not infer
  a value from item ownership.

## Verification

### Suites and parity

| Check | Result |
|---|---|
| UX-3 server pacing/projection selection | 37/37 passed |
| Full server suite | 780/780 passed after final review remediation |
| Web suite | 86 passed, 9 expected skips, 0 failed after final review remediation |
| Vue production build | Passed |
| Narration compatibility fingerprints | Passed; all five hashes unchanged |
| `git diff --check` | Passed |
| Same-machine parity, clean isolated `HEAD` vs UX-3 | Byte-identical `7048D6B5E826FDB8C87160053913C902643F947A0A3A53F728BAB25A434BCB98` |
| Published parity | Same `7048...CB98`; passed |
| SQL Server 2022 suite | PR #27 CI job passed 65/65. Local rerun was environment-blocked because `AFK_SQL_INTEGRATION_CONNECTION` was unset and no local SQL listener was available. |

Narration fingerprint values were unchanged because UX-3 did not edit authored
text:

| Arm | Before | After |
|---|---|---|
| Arm3Baseline | `7472D5449AAE64DB56CC712131AFC627232C38A413C5400A0060A0B8F38DA3F9` | unchanged |
| Arm4A | `2B8D96BA532E05A7B7627EF3D0EC7A5C8DB81609FD805C57CE5DBA0537350362` | unchanged |
| Arm4B | `DADACE3DD4A94EBB6DA6328AC6151F7D6F7F2A8F7B0DA1522069B685C8134E72` | unchanged |
| Arm5 | `4D230740C601DE35DE8D9EE1473C2D9459DA111105D23CBB7DD9A977F1C0569F` | unchanged |
| Arm4B + Arm5 | `3989AB1D688BA8159609B60AD8DDBA7C2ABF35698121126770E9D8758DB9C918` | unchanged |

The task-supplied earlier same-machine baseline is `fe9c...f57fcb`. On this
Windows host, both clean `HEAD` and UX-3 generate the published `7048...CB98`
report. This is an environment-family difference, not a UX-3 gameplay delta:
the isolated before/after reports are byte-identical on the same host.

### Responsive DOM and visual checks

Integrated-browser verification was run at 360, 390 and 1440 CSS widths:

- 360/390: no horizontal overflow on any tab.
- 360/390: no interactive button or summary target smaller than 44 px.
- rendered player DOM: no `HP`, `ETA`, rules/revision, hidden modifier, chance
  percentage or identifier strings.
- 390 and 1440 captures checked with populated Home/Records and representative
  in-raid loadout, Handler receipt, Diary category and result fixtures.

## Screenshots

### UX-1 baseline ("before") vs UX-3

#### 390 px

| Handler | Diary | Raider | Gear | Records |
|---|---|---|---|---|
| ![Before Handler](screenshots/ux1/after-mobile-handler.png) | ![Before Diary](screenshots/ux1/after-mobile-diary.png) | ![Before Raider](screenshots/ux1/after-mobile-raider.png) | ![Before Gear](screenshots/ux1/after-mobile-gear.png) | ![Before Records](screenshots/ux1/after-mobile-records.png) |
| ![After Handler](screenshots/ux3/after-mobile-handler.png) | ![After Diary](screenshots/ux3/after-mobile-diary.png) | ![After Raider](screenshots/ux3/after-mobile-raider.png) | ![After Gear](screenshots/ux3/after-mobile-gear.png) | ![After Records](screenshots/ux3/after-mobile-records.png) |

#### 1440 px

| Handler | Diary | Raider | Gear | Records |
|---|---|---|---|---|
| ![Before Handler](screenshots/ux1/after-desktop-handler.png) | ![Before Diary](screenshots/ux1/after-desktop-diary.png) | ![Before Raider](screenshots/ux1/after-desktop-raider.png) | ![Before Gear](screenshots/ux1/after-desktop-gear.png) | ![Before Records](screenshots/ux1/after-desktop-records.png) |
| ![After Handler](screenshots/ux3/after-desktop-handler.png) | ![After Diary](screenshots/ux3/after-desktop-diary.png) | ![After Raider](screenshots/ux3/after-desktop-raider.png) | ![After Gear](screenshots/ux3/after-desktop-gear.png) | ![After Records](screenshots/ux3/after-desktop-records.png) |

### Handler action states

| Available | Insufficient Signal | Field-only at Home |
|---|---|---|
| ![Available](screenshots/ux3/handler-state-available.png) | ![Insufficient](screenshots/ux3/handler-state-insufficient.png) | ![Field-only at home](screenshots/ux3/handler-state-field-only-home.png) |

| Pending | Applied | Rejected | Expired |
|---|---|---|---|
| ![Pending](screenshots/ux3/handler-state-pending.png) | ![Applied](screenshots/ux3/handler-state-applied.png) | ![Rejected](screenshots/ux3/handler-state-rejected.png) | ![Expired](screenshots/ux3/handler-state-expired.png) |

### Diary categories

| Routine | Loot | Rare | Handler |
|---|---|---|---|
| ![Routine](screenshots/ux3/diary-category-routine.png) | ![Loot](screenshots/ux3/diary-category-loot.png) | ![Rare](screenshots/ux3/diary-category-rare.png) | ![Handler](screenshots/ux3/diary-category-handler.png) |

| Danger | Extraction | Knocked out | Settlement |
|---|---|---|---|
| ![Danger](screenshots/ux3/diary-category-danger.png) | ![Extraction](screenshots/ux3/diary-category-extraction.png) | ![Knocked out](screenshots/ux3/diary-category-knockedout.png) | ![Settlement](screenshots/ux3/diary-category-settlement.png) |

### In-raid loadout states

| Normal | Low charge | Shield down |
|---|---|---|
| ![Normal](screenshots/ux3/loadout-normal.png) | ![Low charge](screenshots/ux3/loadout-low-charge.png) | ![Shield down](screenshots/ux3/loadout-shield-down.png) |

| No shield | Weapon broken (defensive render fixture) | Collapsed |
|---|---|---|
| ![No shield](screenshots/ux3/loadout-no-shield.png) | ![Weapon broken](screenshots/ux3/loadout-weapon-broken.png) | ![Collapsed](screenshots/ux3/loadout-collapsed.png) |

### Raid results

| Extracted | Knocked out | Nothing secured | Missing optional fields |
|---|---|---|---|
| ![Extracted](screenshots/ux3/raid-result-extracted.png) | ![Knocked out](screenshots/ux3/raid-result-knocked-out.png) | ![Nothing secured](screenshots/ux3/raid-result-nothing-secured.png) | ![Missing optional](screenshots/ux3/raid-result-missing-optional.png) |

## PR #27 review remediation

The first Copilot review found ten open threads. All ten are addressed:

1. Handler receipts are cleared at sign-out, account change and gameplay-access
   revocation; stale async action writes are guarded by request/session sequence.
2. Exhausted recent filler candidates now produce no filler instead of falling
   back to a repeated line.
3. Raid-result copy describes extra items as secured in the raid, not
   incorrectly transferred to the Stash.
4. `creditsDelta` uses the full balance change across weapon liquidation and
   Stash overflow settlement.
5. Robot-cargo consolidation preserves the robot outcome and uses cargo wording
   rather than calling the row a search.
6. The verifier rejects compound/pathspec/`-a` commit forms and requires exact
   staging (`c85abf4`).
7. The verifier includes deleted files when selecting application checks and
   skips deleted customization content reads (`c85abf4`).
8. Applied Spend/Save receipts use applied copy rather than pending copy.
9. Existing Hidden Pocket designation/clear controls are restored in Gear.
10. Mobile Diary remains a bounded scroller so unread and jump-to-newest continue
    to use the component's scroll state.
11. Shared Search/Encounter projections, completed threads and encounter factors
    now expose only the requesting owner’s cargo/factors; shared robot merges
    use the owner’s highest-value private award as display primary.
12. Runtime verification, live startup, comms, Pocket, duty, Ready Up and
    account-action 401s clear expired state without clearing a replacement
    session.
13. The internal simulation projection keeps its frozen authoritative
    `Text`/`FactsText` and serialized shape. Owner-safe copies are produced only
    at player-response boundaries for handler/session projections, raid reads,
    full/technical journals and paged Comms snapshots/entries.

Focused remediation evidence:

- Server presentation/pacing/survival selection: 48/48 passed.
- Frozen narrator, parity fixtures, presentation, pacing and simulation
  selection: 149/149 passed after moving sanitization to transport copies.
- Identity, hosting-guard and private-journal selection: 65/65 passed.
- Owner-private raid projection selection: 4/4 passed.
- Web suite: 86 passed, 9 expected skips.
- Verifier tests: 8/8 passed.
- Vue production build passed.

### PR #29 follow-up

The follow-up review found three journal/privacy findings, all addressed
locally:

1. Owner-safe compact journal text is now projected separately from sanitized
   `FactsText`, so an `ItemAllocated` primary retains the committed robot/search
   outcome and its Raider aside instead of becoming a generic search-complete
   line.
2. New private-journal payloads carry hidden, structured owner allocations.
   SQL persistence writes a versioned payload and continues to read legacy
   direct-entry payloads. Missing technical-raider groups fall back to the
   durable owner-private allocation rows; unknown legacy cargo is described as
   unavailable instead of falsely reporting no cargo.
3. Normal Comms pages sanitize only their requested entries at the transport
   boundary. They no longer read or deserialize the full retained journal and
   only construct a Handler snapshot when a cursor reset requires it.
   Ownership-metadata-only updates retain the existing journal sequence.

Focused evidence:

- Parity plus review regression selection: **17/17 passed**, including all 12
  frozen 8-hour outcome fixtures.
- Existing shared-owner/private-journal selection: **5/5 passed**.
- `node tools\copilot\verify-change-set.mjs` passed its full changed-set server
  tests and staged/unstaged whitespace gates.
- Public journal JSON contains no ownership metadata.

This follow-up changes neither gameplay nor rules version, narration hashes,
presentation cadence, SQL schema or settlement. No commit, push, thread
resolution or deployment occurred.

## Stop assessment

No gameplay-rule, new-state or parity stop condition was encountered. PR #27 CI
verified the SQL suite. The original local SQL rerun lacked a configured local
listener, but GitHub's disposable SQL Server run passed. The slice is committed
and pushed for designer review; no deployment occurred.
