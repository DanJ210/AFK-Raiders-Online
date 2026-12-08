# UX-1 - Follow the Raider

**Status:** presentation-layer implementation complete locally and stopped for
designer review. No commit, push, migration, deployment or live configuration
change was made. Gameplay rules, rules version
`desperanza-bal-4-arm3-econ3b-v1` and the frozen simulation outcomes remain
unchanged.

## Open questions for designer review

1. Are the requested `Handler`, `Diary`, `Raider`, `Gear` and `Records` tab
   names final?
2. Should Raider level/progression remain explicitly unavailable until a
   progression system exists, or should UX-1 show a provisional level derived
   from settled raids?
3. Is item value `>= 150` an acceptable temporary presentation proxy for
   "rare loot," or must journal events carry the authoritative catalog rarity?
4. Confirm the compressed in-world Handler-action wording and the use of the
   short trailing raid ID on repeated raid-start/end/settlement diary lines.
5. UX-1 now reuses the S6-5 durable private journal/cursor flow that landed
   on main. The UX-1 merge must continue to page the released visible entries,
   not the raw technical projection, after reconnect.

## Implemented scope

- One newest-first Diary combines raid, Hub and Handler outcomes. Local
  `h:mm AM/PM` timestamps sit in a fixed left column.
- A single `Details` switch is off by default. It reveals the raw committed
  technical event stream and narration status; the main view no longer shows
  narrator fallback status.
- The existing presentation scheduler now runs by default with cadence in
  `DiaryVariety:Pacing`. It uses its own seeded hash stream and never consumes
  gameplay RNG.
- Unreleased facts no longer enter the visible journal. Priority entries release
  immediately; the visible timestamp is the scheduler release slot.
- Routine travel/arrival, combat rounds, ordinary loot allocations, damage
  mitigation and preparation detail stay in the activity/technical lanes.
  Search outcomes name the recovered loot; fights retain approach/outcome and
  loot as at most a few lines.
- Exact visible templates are suppressed from the last 30 entries and ordinary
  template families cannot be selected back-to-back.
- Pinned condition, Signal, backpack and credits remain available on every
  tab. A `Now` strip projects authoritative current activity and progress.
- The five requested tabs share one layout model on mobile and desktop.
- Handler-action prose is authored in `desperanza-narration-v8`; it adds no
  model generation or gameplay effect. The text follows AFK-original deadpan
  and `A.R.C.` lore guidance.

## 24-hour one-Raider measurement

Method: one unattended Cautious Raider, seed 101, 24 simulated hours, five-second
advancement, fixed clock, default-off D3 pool. Pacing-off and pacing-on runs used
the same committed event stream and hub commits.

| Metric | Pacing off | Pacing on |
|---|---:|---:|
| Visible journal entries | 7,800 | 903 |
| Raid / Hub entries | 6,850 / 950 | 692 / 211 |
| Mean visible entries/hour | 325.0 | 37.6 |
| Minimum / maximum hourly entries | 271 / 371 | 24 / 49 |
| Priority entry share | 4.3% | 37.1% |
| Identical visible template in previous 30 | 4.5% | 0.0% |
| Median / p90 gap | 4s / 42s | 43s / 300s |
| Longest observed journal silence | 90s | 600s |

The pacing-on seeded scheduler used 803 paced releases, including 100 quiet-cap
entries. The 24 hourly counts were:

`31, 40, 35, 37, 34, 33, 34, 34, 49, 36, 40, 33, 41, 24, 32, 49, 34, 46, 44, 36, 42, 44, 36, 38`.

Gap histogram (between visible entries, including start/end boundary gaps):

| Gap | Count | Share |
|---|---:|---:|
| 0-1 minute | 466 | 51.5% |
| 1-2 minutes | 157 | 17.4% |
| 2-4 minutes | 106 | 11.7% |
| 4-5 minutes | 44 | 4.9% |
| 5+ minutes | 131 | 14.5% |

The mean fits the requested 20-40 entries/hour target, although priority bursts
push several hours to 41-49 entries. The short gaps are those bursts; p90 is
five minutes. The 5+ minute tail and ten-minute maximum are a review limitation
rather than a gameplay failure: quiet-cap eligibility still requires a
non-repetitive factual/approved thread line, so it intentionally refuses filler
once the local candidate set has been used recently.

## Frozen-outcome and durability evidence

- Matched pacing-off/on committed raid event archives and Hub activity commits:
  identical.
- Matched gameplay fingerprint in the 24-hour measurement: identical.
- Measured payout/outcome: 4,707 secured value, 7 knockouts, 50 extractions in
  both matched paths.
- Rules version remained
  `desperanza-bal-4-arm3-econ3b-v1`; no gameplay, RNG, settlement, ownership or
  economy rule changed.
- Existing S6-5 private journal source-ID upsert and monotonic cursor are the
  replay boundary. `TechnicalJournal` is a filtered owner-private projection
  of committed raw events, not a second writable store.

## Responsive evidence

The pre-redesign desktop layout had no tab navigation, so it is represented by
one all-panels baseline image. The mobile baseline and every after-state tab are
captured separately at 390 px; every new desktop tab is captured at 1440 px.

| Width | Before | After |
|---|---|---|
| 390 px | [Comms](screenshots/ux1/before-mobile-comms.png), [Hub](screenshots/ux1/before-mobile-hub.png), [Raider](screenshots/ux1/before-mobile-raider.png), [Signal](screenshots/ux1/before-mobile-signal.png), [Stash](screenshots/ux1/before-mobile-stash.png) | [Diary](screenshots/ux1/after-mobile-diary.png), [Handler](screenshots/ux1/after-mobile-handler.png), [Raider](screenshots/ux1/after-mobile-raider.png), [Gear](screenshots/ux1/after-mobile-gear.png), [Records](screenshots/ux1/after-mobile-records.png) |
| 1440 px | [All panels](screenshots/ux1/before-desktop-all-tabs.png) | [Diary](screenshots/ux1/after-desktop-diary.png), [Handler](screenshots/ux1/after-desktop-handler.png), [Raider](screenshots/ux1/after-desktop-raider.png), [Gear](screenshots/ux1/after-desktop-gear.png), [Records](screenshots/ux1/after-desktop-records.png) |

## Validation

- Full web suite: 71/71; Vue/TypeScript production build passed.
- SQL integration/crash suite: 54/54 against a disposable SQL Server 2022
  container.
- Focused final UX-1 plus frozen-outcome selection: 25/25.
- Final Release server suite: 738/741. All UX-1 tests passed; the only failures
  were three pre-existing OIDC issuer/callback cases with
  `Expected Found / Actual BadRequest`.
- Frozen 12-case diary-variety outcome fixtures: 12/12 within the focused gate.
- Clean `HEAD` and the UX-1 tree generated the same byte-identical eight-seed /
  four-policy parity report hash on exact .NET 10:
  `fe9c19c439ae95b4ae3bec8568acceea78d01257b2fce3117055b89670f57fcb`.
  The published `7048D6...434BCB98` was not reproducible in this Linux
  environment. No gameplay or fixture was changed to make the hashes converge.
- `git diff --check` passed.

### Merge validation (latest main)

After merging the S6-5 durable private-journal and UI-1 truthfulness work:

- Web suite: 77/77 and Vue/TypeScript production build passed.
- Focused merged pacing, storage-transaction and private-journal reconnect
  suite: 19/19 passed.
- Conflict-resolution files passed `git diff --check`.
- PR-review regression selection: 29/29 backend tests and 21/21 focused web
  tests passed; the production Vue build passed.
- The remeasurement above includes review fixes that retain repeated priority
  facts while suppressing only their duplicate optional asides.
