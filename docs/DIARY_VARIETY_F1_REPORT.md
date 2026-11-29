# DIARY VARIETY F1 high-volume draft report (2026-11-29)

Status: **draft-only; stopped for designer review**. This slice adds 128
documentation rows for the four highest-volume `0 new lines` event kinds from
E2 Part B. It changes no runtime behavior and approves no line.

## Frozen scope

- Added no code, catalog row, selector, gate, simulation, timing, Raider-decision,
  item, reward, Signal, balance, outcome, payload, rules-version, fingerprint,
  journal/snapshot/thread or presentation change.
- No existing row or wording in [DIARY_PILOT_LINES.md](DIARY_PILOT_LINES.md)
  was edited. Every F1 Decision is exactly `draft`.
- IDs are `AD2-`, `PC2-`, `AS-` and `AC-` plus trait letter and two-digit
  number. Exact search found no collision in existing docs, code or catalogs.
- No exact item, robot, condition or opportunity name is required. No raw
  periodless acronym is present; no F1 row needs to spell A.R.C.
- `PersonalityChanged` F1 rows do not depend on `Reason`, Greed direction,
  Mood direction or an exact item name.
- No F1 row is approved, loaded, measured as a selectable pool, or ready for
  production. Designer review is the next step.

## Step 1: current-path inventory

The current extractor accepts the actual `RaidEvent` and intended speaker.
It never reads later simulation state, and a slot is missing unless an exact
committed value can be established. Every F1 target kind reaches the
private-only path with one recipient and a Raider projection.

| Event kind | Payload fields used by the current path | Slots extractor can supply | F1 availability and use |
|---|---|---|---|
| `AreaDiary` | sole participant, nonblank `Location`, committed `Activity`, `OriginalText` | `{location}` from `Location`; `{activity}` from known lowercase-gerund conversion of `Activity` | Both were present for all 21,456 measured events. F1 uses only these two slots. |
| `AreaActivityStarted` | sole participant, nonblank `Location`, committed `Activity`, `OriginalText`, `DurationSeconds` | `{location}`; `{activity}`; duration has no aside slot | Both slots were present for all 7,933 measured events. F1 ignores duration and uses only location/activity. |
| `AreaActivityCompleted` | sole participant, nonblank `Location`, committed completed `Activity`, `OriginalText` | `{location}`; `{activity}` | Both slots were present for all 7,394 measured events. F1 uses only location/activity and does not claim quality or rewards. |
| `PersonalityChanged` | sole participant, nonblank `Location`, exact `Reason`, `OriginalText`; numeric old/new Greed and Mood only inside the receipt text | `{location}` always; `{activity}` only when `Reason` is exactly `Completed <known activity>`; `{greedDirection}` / `{moodDirection}` only when the exact receipt parses and the value is unequal | Location was available for all 13,730 measured events. F1 uses location in six rows per trait and no slot in two, so it depends on neither `Reason`, direction nor an exact item. |

No other extractor slot is available on these F1 paths:

- `{item}` is restricted to exact owner-private item events and is not inferred
  from a personality or area receipt.
- `{source}` applies to recognized damage, resilience and knockout receipts.
- `{condition}` and `{robot}` require their own recognized event receipts.
- `{opportunity}` is unavailable because the approved mapping is empty.
- `PositiveShieldLoss` is a gate, not a target-kind fact.

The known `{activity}` vocabulary is `searching`, `recovering`, `rummaging`,
`salvaging`, `dismantling`, `surveying`, `checking`, `packing`, `hanging out`,
`traveling`, `calling extraction`, `waiting for a vehicle`, `extracting`,
`waiting to depart`, `fighting a robot` and `waiting for an exit decision`.
Unknown/non-gerund values are missing rather than guessed. If a slot is missing,
the row is ineligible; F1 does not propose a grammar or payload fallback.

### Hub/raid wording boundary

`AreaActivityStarted` and `AreaActivityCompleted` F1 lines are based only on
the fact that an exact activity began or ended. They avoid raiding, searching,
combat, equipment, loot, travel, health and success assumptions. They therefore
read for Hub or raid activities if the same event kinds are later used there;
none depends on a location being a raid node. `AreaDiary` likewise requires only
an ongoing committed activity. This is a wording constraint, not a new Hub
event or event-routing authorization.

## Legacy inventory and 24-hour use counts

Counts below come from the existing Part B cohort: 24 simulated hours, seeds
101/202/303, Cautious, Hoarder, Brawler and Gadgeteer, with the existing K=8
blend enabled. The four target kinds had `0` new-pool selections, so every row
below is a fallback/legacy aside.

Area pools are shared by all four traits; their counts are pooled across traits.
Personality pools are trait-specific and retain the trait column.

### AreaDiary — 21,456 uses

| Legacy rendered line | Uses |
|---|---:|
| I distrust confidence sold without a map. | 957 |
| I prefer exits with fewer philosophical requirements. | 954 |
| My clipboard deserves hazard pay. | 954 |
| My sense of direction is on probation. | 953 |
| I consider signage a complicated relationship. | 952 |
| My route notes need an optimism disclaimer. | 952 |
| I consider north a suggestion with excellent branding. | 951 |
| My reservations have acquired their own appendix. | 950 |
| I consider stitching more reliable than promises. | 882 |
| My socks deserve a grievance procedure. | 881 |
| My confidence is held together by adhesive. | 880 |
| My zipper has retained opposing counsel. | 880 |
| I consider preventive embarrassment a sound investment. | 879 |
| I distrust buckles with management ambitions. | 878 |
| I prefer warranties without emotional exclusions. | 878 |
| My baggage relationship needs firmer boundaries. | 878 |
| Civilization is one working stamp away from requesting another stamp. | 401 |
| I consider nostalgia a poorly labeled aisle. | 401 |
| I resent the retail markup on disappointment. | 401 |
| I trust the hub's directions as far as I can fold them. | 401 |
| My patience qualifies as antique stock. | 401 |
| My priorities need a returns policy. | 401 |
| The Permit Choir can make silence sound like a required attachment. | 401 |
| The Water Ration Desk believes every sip needs a witness. | 401 |
| Desperanza calls this a home interval. My backpack calls it unpaid leave. | 400 |
| My ambition exceeds the shelving specification. | 400 |
| I consider lettuce custody a matter for Hydroponic Arguments. | 399 |
| Old-world companies promised comfort. The warranty survived with questions. | 399 |
| The Great Downstairs sounds less like an era and more like a basement committee. | 399 |
| I consider empty shelves an aggressive sales strategy. | 398 |
| I consider lettuce custody a matter for Hydroponic Arguments. | 398 |
| I prefer directions without a subscription. | 398 |
| The Before-ish survives best on labels. The labels have very optimistic historians. | 398 |

The legacy pool is 33 lines, split by current activity into surveying (8),
checking (8) and general (17).

### PersonalityChanged — 13,730 uses

| Trait | Legacy rendered line | Uses |
|---|---|---:|
| Brawler | I heard a problem. It appears to have volunteered for a meeting. | 595 |
| Brawler | I am applying confidence at a range best measured in apologies. | 592 |
| Brawler | My tactical reserve consists of forward momentum and one bandage. | 569 |
| Brawler | The plan is direct. The paperwork can catch up afterward. | 567 |
| Brawler | I am keeping my shield charged and my argument louder. | 566 |
| Brawler | I have elected to make this problem regret its posture. | 558 |
| Cautious | Desperanza defines a shortcut as two stamps and a witness. | 306 |
| Cautious | All roads lead to a Tube Routes map. The routes remain a separate matter. | 299 |
| Cautious | I maintain a respectful distance from the hydroponic committee. | 299 |
| Cautious | The Pawn Desk can appraise anything except my confidence. | 299 |
| Cautious | The Before-ish sounds like a filing category with excellent publicity. | 298 |
| Cautious | Home is where the paperwork recognizes your handwriting. | 290 |
| Cautious | I'm treating this as routine. Routine has declined to comment. | 288 |
| Cautious | I'm submitting my concerns in the form of continued movement. | 286 |
| Cautious | I'm filing that under cautiously optimistic. | 279 |
| Cautious | I consider my confidence provisional, like the flooring. | 279 |
| Cautious | I would like my paperwork waterproof. | 272 |
| Cautious | I'm maintaining a professional distance from my own judgment. | 269 |
| Gadgeteer | Every spare component is essential once the correct component is known. | 589 |
| Gadgeteer | I packed the adapter. Now I need to identify what it adapts. | 582 |
| Gadgeteer | The equipment is ready. Its instructions remain theoretical. | 571 |
| Gadgeteer | This battery has been assigned three jobs and a supervisory title. | 548 |
| Gadgeteer | I am optimizing the plan around the device I brought by mistake. | 547 |
| Gadgeteer | I have a tool for this. The tool is currently evaluating me. | 540 |
| Hoarder | I consider restraint an optional accessory. | 519 |
| Hoarder | I prefer to call it inventory ambition. | 508 |
| Hoarder | I can justify this in writing. My handwriting is classified. | 498 |
| Hoarder | I consider hoarding a form of long-term strategic planning. | 497 |
| Hoarder | I have a system. Please don't audit it. | 477 |
| Hoarder | I'm emotionally invested in the phrase 'could be useful'. | 476 |
| Hoarder | I'm budgeting for regret. It's a renewable resource. | 467 |

### AreaActivityStarted — 7,933 uses

| Legacy rendered line | Uses |
|---|---:|
| I'm evaluating this route as an exit strategy, not a lifestyle. | 482 |
| I consider this floor plan a strongly worded suggestion. | 481 |
| I'm checking the sightlines. My dignity prefers an unobstructed escape. | 480 |
| I'm reading the signage. My confidence has filed an appeal. | 478 |
| I'm taking field notes. The margins are mostly reservations. | 478 |
| I'm surveying the exits. Optimism is not a route marker. | 477 |
| I'm inspecting the buckles. Trust is good; industrial stitching is better. | 438 |
| I'm reviewing my equipment's commitment to remaining equipment. | 438 |
| I'm checking the footing. My socks deserve legal representation. | 436 |
| I'm arguing with my backpack zipper like it has legal standing. | 435 |
| I'm treating this inspection as preventive embarrassment. | 435 |
| I'm checking my straps. I prefer my baggage attached. | 434 |
| I consider a suspiciously philosophical label useful route intelligence. | 408 |
| I'm conducting a clipboard-free study of salvageable regret. | 408 |
| I'm inspecting empty fittings. Even my greed needs directions. | 407 |
| I'm approaching this empty shelf with professionally unreasonable expectations. | 406 |
| I'm calling this reconnaissance so my priorities look respectable. | 406 |
| I'm rummaging for route clues, not another payday. Could be useful. | 406 |

The 18 lines are split into three current pools of six (surveying, checking,
rummaging).

### AreaActivityCompleted — 7,394 uses

| Legacy rendered line | Uses |
|---|---:|
| I'm ready to stop reading the signs and start disputing the implications. | 656 |
| I'm filing the route notes under optimism with supporting evidence. | 655 |
| I'm promoting my reservations to a formal travel advisory. | 655 |
| I consider this survey adequate. Adequate is a generous department. | 654 |
| I'm concluding the inspection before the zipper requests counsel. | 611 |
| I'm ready to proceed with a reasonable amount of unreasonable confidence. | 611 |
| I'm signing off on the straps. My signature carries no warranty. | 611 |
| I consider my baggage relationship functional, pending appeal. | 610 |
| I'm filing this under useful directions, questionable priorities. | 584 |
| I'm leaving the empty fittings off the souvenir manifest. | 584 |
| I'm calling this a thorough review of empty-space management. | 582 |
| I consider my curiosity satisfied. My greed has submitted a dissent. | 581 |

The 12 lines are split into three current pools of four (surveying, checking,
rummaging).

## Top 20 repeated legacy rendered lines across all kinds

This is the full trait/event aggregate from the same K=8 Part B cohort, not
the target-kind-only view.

| Rank | Trait | Uses/day | Rendered line |
|---:|---|---:|---|
| 1 | Brawler | 902 | I am keeping my shield charged and my argument louder. |
| 2 | Brawler | 902 | I have elected to make this problem regret its posture. |
| 3 | Brawler | 902 | My tactical reserve consists of forward momentum and one bandage. |
| 4 | Brawler | 901 | I heard a problem. It appears to have volunteered for a meeting. |
| 5 | Brawler | 901 | The plan is direct. The paperwork can catch up afterward. |
| 6 | Brawler | 900 | I am applying confidence at a range best measured in apologies. |
| 7 | Gadgeteer | 883 | Every spare component is essential once the correct component is known. |
| 8 | Gadgeteer | 883 | I am optimizing the plan around the device I brought by mistake. |
| 9 | Gadgeteer | 882 | I packed the adapter. Now I need to identify what it adapts. |
| 10 | Gadgeteer | 882 | This battery has been assigned three jobs and a supervisory title. |
| 11 | Gadgeteer | 881 | I have a tool for this. The tool is currently evaluating me. |
| 12 | Gadgeteer | 881 | The equipment is ready. Its instructions remain theoretical. |
| 13 | Hoarder | 771 | I can justify this in writing. My handwriting is classified. |
| 14 | Hoarder | 771 | I consider hoarding a form of long-term strategic planning. |
| 15 | Hoarder | 771 | I consider restraint an optional accessory. |
| 16 | Hoarder | 771 | I prefer to call it inventory ambition. |
| 17 | Hoarder | 771 | I'm budgeting for regret. It's a renewable resource. |
| 18 | Hoarder | 771 | I'm emotionally invested in the phrase 'could be useful'. |
| 19 | Hoarder | 770 | I have a system. Please don't audit it. |
| 20 | Cautious | 454 | Desperanza defines a shortcut as two stamps and a witness. |

## Step 2: draft structure

The new section `F1 high-volume drafts (2026-11-29)` in the pilot contains:

| Event kind | Prefix | Per trait | Shapes per trait | Total |
|---|---|---:|---|---:|
| `AreaDiary` | `AD2-` | 8 | J 3 / M 3 / O 2 | 32 |
| `PersonalityChanged` | `PC2-` | 8 | J 3 / M 3 / O 2 | 32 |
| `AreaActivityStarted` | `AS-` | 8 | J 3 / M 3 / O 2 | 32 |
| `AreaActivityCompleted` | `AC-` | 8 | J 3 / M 3 / O 2 | 32 |
| **Overall** |  | **8 per trait/kind** | **48 J / 48 M / 32 O** | **128** |

All 128 Decisions are `draft`; all gates are explicitly `none`. The F1 rows use
128 unique IDs and 128 unique texts.

## Lexical and structure checks

The F1-only standard-library screen followed the embedded C5 vocabulary,
three-word opener, colon-slot, appetite, exit/route and raw-acronym checks,
adapted only to recognize `AD2-` and `PC2-` prefixes.

| Check | Result |
|---|---|
| Row count / ID uniqueness / text uniqueness | **Pass:** 128 / 128 / 128 |
| J/M/O per trait/kind set | **Pass:** 3 / 3 / 2 in all 16 sets |
| Status | **Pass:** all 128 are `draft` |
| ID collision with existing rows/code/catalogs | **Pass:** none |
| Cross-trait vocabulary flags | **Pass:** 0 |
| Repeated three-word opening frames above three | **Flag:** 6 groups, 21 rows; exact list below |
| Colon + slot + terminal punctuation endings | **Warning/pass:** 2/128 (1.56%), below the existing 4%/5-row limit |
| Whole-word `appetite` by B/C/G/H | **Pass:** 0/0/0/0; cap 3 each |
| Whole-word `exit` or `route` by B/C/G/H | **Pass:** 0/0/0/0; cap 4 each |
| Periodless A.R.C. spelling | **Pass:** 0 |

Repeated-opening flags:

| Normalized first three words | IDs |
|---|---|
| `the task is` | `AD2-C-03`, `AS-C-07`, `AC-B-03`, `AC-C-03`, `AC-H-03` |
| `at slot i` | `AD2-C-05`, `PC2-C-02`, `AS-G-08`, `AS-H-08` |
| `starting slot at` | `AS-B-02`, `AS-C-02`, `AS-G-02`, `AS-H-02` |
| `the task has` | `AS-B-03`, `AS-C-03`, `AS-G-03`, `AC-G-03` |
| `finishing slot at` | `AC-B-02`, `AC-C-02`, `AC-G-02`, `AC-H-02` |
| `the end of` | `AC-B-06`, `AC-B-08`, `AC-G-08`, `AC-H-08` |

Colon-slot rows: `AS-C-06` and `AS-G-01`. No wording was silently rewritten
after the screen. The six opening-frame failures and the two colon-slot warnings
remain visible for designer review.

## K=8 estimated new-pool share

The Part B selector builds `L` eligible new channels plus `K` legacy channels.
At `K=8`, eight eligible F1 lines for a trait/kind give an intended steady-state
new share of:

`8 / (8 + 8) = 50%`.

The fixed cohort showed all required `{location}` / `{activity}` values for
these four kinds, and F1 adds no fact gate. The table is therefore a
steady-state eligibility estimate, not a measured selection result.

| Event kind | Current uses/day | Estimated F1 new | Estimated legacy |
|---|---:|---:|---:|
| `AreaDiary` | 21,456 | 10,728 | 10,728 |
| `PersonalityChanged` | 13,730 | 6,865 | 6,865 |
| `AreaActivityStarted` | 7,933 | ≈3,967 | ≈3,966 |
| `AreaActivityCompleted` | 7,394 | 3,697 | 3,697 |

LRU ordering, missing values outside the cohort and subsequent approvals can
change an actual run. No selection measurement was run on draft rows.

## Designer stop

Review is required for every F1 line before approval or loading. Approval through
a spreadsheet must distinguish final text, replacements and rejections; no
review result is authorized by this drafting report.
