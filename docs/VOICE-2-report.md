# VOICE-2 - exposure-ranked comedy and restored punchlines

**Status:** implementation complete locally; stopped for designer review. No commit or push. This is a presentation/text-only slice.

## Frozen boundaries

- Rules version remains `desperanza-bal-4-arm3-econ3b-v1`.
- Gameplay, ownership, settlement, RNG, timing, pacing routing, selection governor and outcomes are unchanged.
- The published frozen gameplay SHA remains
  `7048D6B5E826FDB8C87160053913C902643F947A0A3A53F728BAB25A434BCB98`.
- This Linux/.NET 11 host reproduces the known `fe9c19c439ae95b4ae3bec8568acceea78d01257b2fce3117055b89670f57fcb`
  parity report, not the published Windows-era hash. An isolated clean-`HEAD`
  worktree and the VOICE-2 tree produced byte-identical `fe9c…fcb` reports.
- Raw committed event facts remain available in Details. Only the main Diary
  sentence and authored pools follow VOICE-2 prose rules.
- The production `DiaryAsideSelector`-gated aside catalog remains default-off
  and was not part of the active seed-101 exposure path.

## Method

- Run: one Cautious Raider, seed 101, 24 simulated hours, pacing enabled,
  `2026-11-30T00:00:00Z` start.
- A view means one rendered occurrence of a source family in the main Diary.
  Facts and selected asides are counted separately because a player can see both.
- Catalog pools retain their authored variant count. Fact dispatchers report the
  number of distinct rendered variants observed in the 24-hour run.
- The random review window is deterministic: the low 32 bits of
  `SHA-256("seed-101")` modulo 1,411 selects minute 177,
  `02:57–03:27`. The feed is newest-first, exactly like the live Diary.
- The old/new table ranks the final active inventory. Only 28
  families occur in this one-Raider run; zero rows remain in the full inventory
  to show active templates that the seed did not expose.

## Exposure ranking: all active source families

| Rank | Template family | Views/day | Variants | Observed in run |
|---|---|---|---|---|
| 1 | fact/PersonalityChanged | 272 | 5 | 5 |
| 2 | pool/voice.general | 223 | 30 | 30 |
| 3 | fact/Arrived | 184 | 4 | 4 |
| 4 | pool/voice.arrival | 184 | 12 | 12 |
| 5 | pool/voice.exit | 103 | 20 | 20 |
| 6 | fact/QuietCap | 83 | 50 | 50 |
| 7 | fact/ConsumableUsed | 71 | 6 | 6 |
| 8 | pool/voice.consumable | 71 | 12 | 12 |
| 9 | fact/RaidAdmission | 58 | 6 | 6 |
| 10 | fact/ExtractionStarted | 53 | 2 | 2 |
| 11 | fact/ItemAllocated | 53 | 6 | 6 |
| 12 | pool/voice.allocation | 53 | 14 | 14 |
| 13 | fact/Extracted | 50 | 4 | 4 |
| 14 | fact/ReturnedHome | 50 | 4 | 4 |
| 15 | pool/voice.returned-home | 50 | 20 | 17 |
| 16 | fact/EncounterResolved | 49 | 37 | 37 |
| 17 | fact/SearchCompleted | 47 | 39 | 39 |
| 18 | fact/RobotDefeated | 27 | 7 | 7 |
| 19 | fact/RobotEscaped | 26 | 9 | 9 |
| 20 | fact/Downed | 8 | 1 | 1 |
| 21 | fact/KnockedOut | 7 | 1 | 1 |
| 22 | fact/KnockedOutReturn | 7 | 1 | 1 |
| 23 | fact/ShieldLost | 7 | 2 | 2 |
| 24 | fact/WeaponLost | 7 | 2 | 2 |
| 25 | fact/FoundWeapon | 6 | 2 | 2 |
| 26 | fact/DutyEnabled | 1 | 1 | 1 |
| 27 | fact/RobotCombatStarted | 1 | 1 | 1 |
| 28 | pool/voice.robot | 1 | 12 | 1 |
| 29 | pool/hub.activities | 0 | 12 | 0 |
| 30 | pool/hub.errand-recover | 0 | 6 | 0 |
| 31 | pool/hub.errand-rest-canteen | 0 | 6 | 0 |
| 32 | pool/hub.errand-rest-outpost | 0 | 6 | 0 |
| 33 | pool/settlement.extracted | 0 | 12 | 0 |
| 34 | pool/settlement.knocked-out | 0 | 12 | 0 |
| 35 | pool/survival.downed | 0 | 7 | 0 |
| 36 | pool/survival.knocked-out | 0 | 8 | 0 |
| 37 | pool/survival.robot-progress | 0 | 3 | 0 |
| 38 | pool/tasks.checking | 0 | 6 | 0 |
| 39 | pool/tasks.general | 0 | 6 | 0 |
| 40 | pool/tasks.market | 0 | 6 | 0 |
| 41 | pool/tasks.surveying | 0 | 6 | 0 |
| 42 | pool/voice.admission | 0 | 12 | 0 |
| 43 | pool/voice.brawler | 0 | 12 | 0 |
| 44 | pool/voice.complete-checking | 0 | 6 | 0 |
| 45 | pool/voice.complete-rummaging | 0 | 6 | 0 |
| 46 | pool/voice.complete-surveying | 0 | 6 | 0 |
| 47 | pool/voice.condition | 0 | 6 | 0 |
| 48 | pool/voice.diary-checking | 0 | 8 | 0 |
| 49 | pool/voice.diary-general | 0 | 17 | 0 |
| 50 | pool/voice.diary-surveying | 0 | 8 | 0 |
| 51 | pool/voice.exit-decision | 0 | 6 | 0 |
| 52 | pool/voice.gadgeteer | 0 | 12 | 0 |
| 53 | pool/voice.handler-call-extract | 0 | 4 | 0 |
| 54 | pool/voice.handler-calm | 0 | 4 | 0 |
| 55 | pool/voice.handler-depart | 0 | 4 | 0 |
| 56 | pool/voice.handler-pressure | 0 | 4 | 0 |
| 57 | pool/voice.handler-ready-up | 0 | 4 | 0 |
| 58 | pool/voice.handler-save | 0 | 4 | 0 |
| 59 | pool/voice.handler-spend | 0 | 4 | 0 |
| 60 | pool/voice.hoarder | 0 | 12 | 0 |
| 61 | pool/voice.packing | 0 | 12 | 0 |
| 62 | pool/voice.robot-aftermath | 0 | 12 | 0 |
| 63 | pool/voice.search | 0 | 12 | 0 |
| 64 | pool/voice.shared-exit | 0 | 12 | 0 |
| 65 | pool/voice.start-checking | 0 | 6 | 0 |
| 66 | pool/voice.start-rummaging | 0 | 6 | 0 |
| 67 | pool/voice.start-surveying | 0 | 6 | 0 |
| 68 | pool/voice.travel | 0 | 13 | 0 |
| 69 | template/diary.handler-call-extract | 0 | 1 | 0 |
| 70 | template/diary.handler-calm | 0 | 1 | 0 |
| 71 | template/diary.handler-depart | 0 | 1 | 0 |
| 72 | template/diary.handler-economy-expired | 0 | 1 | 0 |
| 73 | template/diary.handler-economy-rejected | 0 | 1 | 0 |
| 74 | template/diary.handler-pressure | 0 | 1 | 0 |
| 75 | template/diary.handler-ready-up | 0 | 1 | 0 |
| 76 | template/diary.handler-save | 0 | 1 | 0 |
| 77 | template/diary.handler-save-applied | 0 | 1 | 0 |
| 78 | template/diary.handler-spend | 0 | 1 | 0 |
| 79 | template/diary.handler-spend-applied | 0 | 1 | 0 |
| 80 | template/hub.economy-found-weapon | 0 | 1 | 0 |
| 81 | template/hub.economy-shield-bought | 0 | 1 | 0 |
| 82 | template/hub.economy-shield-emergency | 0 | 1 | 0 |
| 83 | template/hub.economy-shield-repaired | 0 | 1 | 0 |
| 84 | template/hub.economy-shield-unaffordable | 0 | 1 | 0 |
| 85 | template/hub.economy-shield-upgraded | 0 | 1 | 0 |
| 86 | template/hub.economy-sold-out | 0 | 1 | 0 |
| 87 | template/hub.economy-substitute | 0 | 1 | 0 |
| 88 | template/hub.economy-weapon-liquidated | 0 | 1 | 0 |
| 89 | template/hub.shield-lost | 0 | 1 | 0 |
| 90 | template/narrator.acknowledged-handler-transmission | 0 | 1 | 0 |
| 91 | template/narrator.arrives-at-area-looks-structurally | 0 | 1 | 0 |
| 92 | template/narrator.autonomous-duty-is-enabled-the | 0 | 1 | 0 |
| 93 | template/narrator.begins-packing-salvage-into-backpack | 0 | 1 | 0 |
| 94 | template/narrator.calls-extraction-the-shuttle-requests | 0 | 1 | 0 |
| 95 | template/narrator.catching-breath-and-recovering-from | 0 | 1 | 0 |
| 96 | template/narrator.checks-in-the-handler-is | 0 | 1 | 0 |
| 97 | template/narrator.contest-a-hoarder-contests-the | 0 | 1 | 0 |
| 98 | template/narrator.cooperation-both-raiders-cooperate-lower | 0 | 1 | 0 |
| 99 | template/narrator.crosses-paths-with-another-operative | 0 | 1 | 0 |
| 100 | template/narrator.departs-from-entry-tunnel-into | 0 | 1 | 0 |
| 101 | template/narrator.duty-paused-the-raider-will | 0 | 1 | 0 |
| 102 | template/narrator.encounters-roomba-prime-at-it | 0 | 1 | 0 |
| 103 | template/narrator.enters-the-ongoing-raid-from | 0 | 1 | 0 |
| 104 | template/narrator.extracts-the-loot-made-it | 0 | 1 | 0 |
| 105 | template/narrator.finds-already-emptied-no-consolation | 0 | 1 | 0 |
| 106 | template/narrator.finished-packing-backpack-now-slightly | 0 | 1 | 0 |
| 107 | template/narrator.joins-combat-against-roomba-prime | 0 | 1 | 0 |
| 108 | template/narrator.leaves-for-eta-s-navigation | 0 | 1 | 0 |
| 109 | template/narrator.no-items-recovered | 0 | 1 | 0 |
| 110 | template/narrator.recovered | 0 | 1 | 0 |
| 111 | template/narrator.recovered-composure-ready-to-proceed | 0 | 1 | 0 |
| 112 | template/narrator.recovered-value-securing-cargo-with | 0 | 1 | 0 |
| 113 | template/narrator.reports-event-at | 0 | 1 | 0 |
| 114 | template/narrator.returns-to-desperanza-with-secured | 0 | 1 | 0 |
| 115 | template/narrator.roomba-prime-escapes-after-rounds | 0 | 1 | 0 |
| 116 | template/narrator.roomba-prime-has-health-it | 0 | 1 | 0 |
| 117 | template/narrator.roomba-prime-is-disabled-the | 0 | 1 | 0 |
| 118 | template/narrator.search-resolved-at | 0 | 1 | 0 |
| 119 | template/narrator.searches-at-standard-operating-procedure | 0 | 1 | 0 |
| 120 | template/narrator.searches-humming-crate-at-salvage | 0 | 1 | 0 |
| 121 | template/narrator.searches-locker-at-service-depot | 0 | 1 | 0 |
| 122 | template/narrator.searches-staycation-locker-at-market | 0 | 1 | 0 |
| 123 | template/narrator.secret-hidden-pocket-check-empty | 0 | 1 | 0 |
| 124 | template/narrator.secret-hidden-pocket-check-x | 0 | 1 | 0 |
| 125 | template/narrator.solosearch-only-one-eligible-raider | 0 | 1 | 0 |
| 126 | template/narrator.the-ongoing-raid-closes-after | 0 | 1 | 0 |
| 127 | template/narrator.the-operative | 0 | 1 | 0 |
| 128 | template/narrator.used-field-supplies | 0 | 1 | 0 |
| 129 | template/simulation.a-hoarder-contests-the-salvage | 0 | 1 | 0 |
| 130 | template/simulation.a-humming-crate-sits-in | 0 | 1 | 0 |
| 131 | template/simulation.a-locker-labeled-staycation-hums | 0 | 1 | 0 |
| 132 | template/simulation.affects-actual-occupants-of-raw | 0 | 1 | 0 |
| 133 | template/simulation.area-check-complete-no-rewards | 0 | 1 | 0 |
| 134 | template/simulation.arrives-at | 0 | 1 | 0 |
| 135 | template/simulation.at-no-loot-damage-or | 0 | 1 | 0 |
| 136 | template/simulation.autonomously-applied-recovering-hp-hp | 0 | 1 | 0 |
| 137 | template/simulation.autonomously-triggered-restoring-shield-charge | 0 | 1 | 0 |
| 138 | template/simulation.begins-at-s-reconnaissance-only | 0 | 1 | 0 |
| 139 | template/simulation.boards-vehicle-and-confirms-departure | 0 | 1 | 0 |
| 140 | template/simulation.both-raiders-cooperate-lower-backpack | 0 | 1 | 0 |
| 141 | template/simulation.calls-vehicle-with-four-sided-doors | 0 | 1 | 0 |
| 142 | template/simulation.caught-their-breath | 0 | 1 | 0 |
| 143 | template/simulation.chassis-recovered-by-medbay-terminal | 0 | 1 | 0 |
| 144 | template/simulation.checking-footing-straps-and-cover | 0 | 1 | 0 |
| 145 | template/simulation.combat-round | 0 | 1 | 0 |
| 146 | template/simulation.completed-at-no-loot-or | 0 | 1 | 0 |
| 147 | template/simulation.cross-paths-at-the-existing | 0 | 1 | 0 |
| 148 | template/simulation.departs-from-entry-tunnel-into | 0 | 1 | 0 |
| 149 | template/simulation.encounters-at | 0 | 1 | 0 |
| 150 | template/simulation.enters-the-ongoing-raid-from | 0 | 1 | 0 |
| 151 | template/simulation.escapes-after-rounds-the-service | 0 | 1 | 0 |
| 152 | template/simulation.eta-s-navigation-guided-by | 0 | 1 | 0 |
| 153 | template/simulation.exit-chance-greed | 0 | 1 | 0 |
| 154 | template/simulation.exposed-footing-at-impact-in | 0 | 1 | 0 |
| 155 | template/simulation.extraction-departure-window-s | 0 | 1 | 0 |
| 156 | template/simulation.extraction-shuttle-landing-in-s | 0 | 1 | 0 |
| 157 | template/simulation.extraction-vehicle-arrived | 0 | 1 | 0 |
| 158 | template/simulation.extraction-vehicle-landing-in-s | 0 | 1 | 0 |
| 159 | template/simulation.field-activity-deadline-in-s | 0 | 1 | 0 |
| 160 | template/simulation.field-activity-started | 0 | 1 | 0 |
| 161 | template/simulation.finished-packing-salvage | 0 | 1 | 0 |
| 162 | template/simulation.greed-mood-resilience | 0 | 1 | 0 |
| 163 | template/simulation.handler-broadcast-calm-radio-transmission | 0 | 1 | 0 |
| 164 | template/simulation.handler-broadcast-pressure-radio-transmission | 0 | 1 | 0 |
| 165 | template/simulation.handler-issued-call-extract-natural | 0 | 1 | 0 |
| 166 | template/simulation.has-health-it-deals-raw | 0 | 1 | 0 |
| 167 | template/simulation.has-no-remaining-fighters-no | 0 | 1 | 0 |
| 168 | template/simulation.has-recovered-and-is-ready | 0 | 1 | 0 |
| 169 | template/simulation.interrupted-by-extraction-decision-no | 0 | 1 | 0 |
| 170 | template/simulation.interrupted-for-extraction-shared-deadlines | 0 | 1 | 0 |
| 171 | template/simulation.is-also-actually-present-here | 0 | 1 | 0 |
| 172 | template/simulation.is-disabled-defeat-cargo-claimed | 0 | 1 | 0 |
| 173 | template/simulation.is-disabled-no-eligible-claimant | 0 | 1 | 0 |
| 174 | template/simulation.is-disabled-the-service-depot | 0 | 1 | 0 |
| 175 | template/simulation.is-downed | 0 | 1 | 0 |
| 176 | template/simulation.it-emits-a-high-pitched | 0 | 1 | 0 |
| 177 | template/simulation.joins-shared-extraction | 0 | 1 | 0 |
| 178 | template/simulation.joins-the-fight-against-the | 0 | 1 | 0 |
| 179 | template/simulation.leaves-for-eta-s-navigation | 0 | 1 | 0 |
| 180 | template/simulation.no-new-rewards-greed-check | 0 | 1 | 0 |
| 181 | template/simulation.nonreward-reconnaissance-shared-loot-remains | 0 | 1 | 0 |
| 182 | template/simulation.only-one-eligible-raider-was | 0 | 1 | 0 |
| 183 | template/simulation.overran-all-fighters-the-service | 0 | 1 | 0 |
| 184 | template/simulation.packing-backpack-complete-in-s | 0 | 1 | 0 |
| 185 | template/simulation.panic-paddle-discharged-defibrillated-back | 0 | 1 | 0 |
| 186 | template/simulation.pod-launches-from-desperanza | 0 | 1 | 0 |
| 187 | template/simulation.positive-mood-trimmed-raw-damage | 0 | 1 | 0 |
| 188 | template/simulation.recovering-breath-after-salvage-contest | 0 | 1 | 0 |
| 189 | template/simulation.round-in-s-hp | 0 | 1 | 0 |
| 190 | template/simulation.rummaging-through-empty-fittings-for | 0 | 1 | 0 |
| 191 | template/simulation.salvage-search-humming-crate | 0 | 1 | 0 |
| 192 | template/simulation.salvage-search-service-depot-locker | 0 | 1 | 0 |
| 193 | template/simulation.salvage-search-staycation-locker | 0 | 1 | 0 |
| 194 | template/simulation.search-completed | 0 | 1 | 0 |
| 195 | template/simulation.searches-at | 0 | 1 | 0 |
| 196 | template/simulation.searching-container-deadline-in-s | 0 | 1 | 0 |
| 197 | template/simulation.secret-hidden-pocket-preserved-value | 0 | 1 | 0 |
| 198 | template/simulation.secret-hidden-pocket-was-empty | 0 | 1 | 0 |
| 199 | template/simulation.shared-extraction-vehicle-called | 0 | 1 | 0 |
| 200 | template/simulation.shared-zone-danger-world-closes | 0 | 1 | 0 |
| 201 | template/simulation.shield-depleted-chassis-takes-unmitigated | 0 | 1 | 0 |
| 202 | template/simulation.shield-lost-charge-hp-got | 0 | 1 | 0 |
| 203 | template/simulation.succumbed-to-trauma-and-was | 0 | 1 | 0 |
| 204 | template/simulation.surveying-the-approach-and-exit | 0 | 1 | 0 |
| 205 | template/simulation.terminal-raider-knocked-out | 0 | 1 | 0 |
| 206 | template/simulation.the-service-depot-locker-contains | 0 | 1 | 0 |
| 207 | template/simulation.vital-signs-failing-medbay-recovery | 0 | 1 | 0 |
| 208 | template/simulation.was-knocked-out-cause | 0 | 1 | 0 |
| 209 | template/simulation.world-deadline-expired-before-extraction | 0 | 1 | 0 |

## Top 40 before to after

The top 40 are ranked by VOICE-2 exposure. Thirty-four positive-exposure
families existed in the baseline; the current run exposes twenty-eight. The
remaining positions are zero-exposure ties from the active inventory, retained
so the requested forty-row table remains explicit.

| Rank | Template family | Views/day | Variants | Before | After |
|---|---|---|---|---|---|
| 1 | fact/PersonalityChanged | 272 → 272 | 217 → 5 | Staying deeper: Greed 19 -> 20; Mood 3 -> 3; resilience 1. | My priorities shift; plans protest. |
| 2 | pool/voice.general | 124 → 223 | 12 → 30 | Desperanza defines a shortcut as two stamps and a witness. | I'm filing that under cautiously optimistic. |
| 3 | fact/Arrived | 169 → 184 | 4 → 4 | Mira "Refund" Malone arrives at Market. | I reach Market. |
| 4 | pool/voice.arrival | 169 → 184 | 12 → 12 | I am at the location. | I reach the location; the map insists it helped. |
| 5 | pool/voice.exit | 103 → 103 | 13 → 20 | I keep my panic optional and my paperwork accessible. | I leave while the next crate is still only a possibility. |
| 6 | fact/QuietCap | 0 → 83 | 0 → 50 | — | I take the Hatch Outpost bench; it has a clear view and no plan. |
| 7 | fact/ConsumableUsed | 73 → 71 | 51 → 6 | Mira "Refund" Malone autonomously applied Purple Bandage, recovering 13 HP (40/40 HP). | I use Purple Bandage. |
| 8 | pool/voice.consumable | 73 → 71 | 12 → 12 | I used the supply. | I used the supply; it has earned one optimistic line in the manifest. |
| 9 | fact/RaidAdmission | 58 → 58 | 58 → 6 | Mira "Refund" Malone autonomously joins an ongoing raid from Desperanza. Raid 101-0001. | I head below again. The departure stamp looks relieved. |
| 10 | fact/ExtractionStarted | 53 → 53 | 2 → 2 | A service elevator is called to the platform; the large doors open on all four sides when it arrives in 60s. | I call the service elevator. |
| 11 | fact/ItemAllocated | 48 → 53 | 5 → 6 | Mira "Refund" Malone recovered Spent Energy Core (+10 value). | I recover Spent Energy Core. |
| 12 | pool/voice.allocation | 49 → 53 | 14 → 14 | Nearly Fresh advertises shelf life as a matter for arbitration. | I read Nearly Fresh's shelf life; it appears to be scheduled for arbitration. |
| 13 | fact/Extracted | 50 → 50 | 1 → 4 | Mira "Refund" Malone extracts. | I leave with the secured cargo. |
| 14 | fact/ReturnedHome | 50 → 50 | 3 → 4 | Mira "Refund" Malone returns to Desperanza with 6 secured items. | I return to Desperanza. |
| 15 | pool/voice.returned-home | 50 → 50 | 12 → 20 | Desperanza has me again. | I return to Desperanza; it asks no questions about the happier version. |
| 16 | fact/EncounterResolved | 49 → 49 | 42 → 37 | Humming-crate search complete. SoloSearch: Mira "Refund" Malone recovered Cracked Circuit Board; Mira "Refund" Malone recovered Shattered Collector Plate. | I finish the search at Salvage Yard; Cracked Circuit Board and Shattered Collector Plate change pockets. |
| 17 | fact/SearchCompleted | 35 → 47 | 32 → 39 | Lost-and-found recovery complete. Mira "Refund" Malone recovered Left Boot; Mira "Refund" Malone recovered Shattered Collector Plate. | I finish the search at Market; Left Boot and Shattered Collector Plate change pockets. |
| 18 | fact/RobotDefeated | 27 → 27 | 2 → 7 | Anxietick is disabled. | I settle the disagreement with Anxietick. The chassis files no appeal. |
| 19 | fact/RobotEscaped | 26 → 26 | 5 → 9 | Anxietick escapes after 3 rounds. | Anxietick leaves the argument early. I call the locker disappointed. |
| 20 | fact/Downed | 8 → 8 | 7 → 1 | Mira "Refund" Malone is DOWNED! Raider is down but still on comms. | I go down; the floor accepts my face as a proposal. |
| 21 | fact/KnockedOut | 7 → 7 | 2 → 1 | Mira "Refund" Malone was KNOCKED OUT. | I am Knocked out; the floor has better lobbyists. |
| 22 | fact/KnockedOutReturn | 7 → 7 | 7 → 1 | Mira "Refund" Malone chassis recovered by medbay drones after Apology Weather; secured salvage: None. Raid 101-0004 closed for this Raider. | I return after the knockout; the medbay keeps the receipt. |
| 23 | fact/ShieldLost | 7 → 7 | 2 → 2 | I lost the equipped Courtesy Bubble when the raid ended. No replacement appeared. | I lost the equipped Courtesy Bubble when the raid ended. A replacement declined to volunteer. |
| 24 | fact/WeaponLost | 7 → 7 | 2 → 2 | Lost equipped weapon Vernerider on raid defeat. | I lost Vernerider in the raid. The Backpack has opened a vacancy. |
| 25 | fact/FoundWeapon | 6 → 6 | 2 → 2 | I recovered Vernerider from the field. It is now equipped property, not Stash salvage. | I recovered Vernerider. It is now owned gear; Gear Weirdos can admire it from a distance. |
| 26 | fact/DutyEnabled | 1 → 1 | 1 → 1 | Mira "Refund" Malone starts autonomous duty from Desperanza. Standard-issue Tea Kettle assigned. | I start autonomous duty. Desperanza hands me a route and no useful supervision. |
| 27 | fact/RobotCombatStarted | 0 → 1 | 0 → 1 | — | I approach an A.R.C. unit. |
| 28 | pool/voice.robot | 0 → 1 | 12 → 12 | — | I compare my maintenance schedule with the unit's; only one of us brought tools. |
| 29 | pool/hub.activities | 7 → 0 | 12 → 12 | I ran a gear check. Everything is technically present; confidence remains borderline. | — |
| 30 | pool/hub.errand-recover | 5 → 0 | 6 → 6 | I let the Water Ration Desk witness my recovery without commentary. | — |
| 31 | pool/hub.errand-rest-canteen | 0 → 0 | 6 → 6 | — | — |
| 32 | pool/hub.errand-rest-outpost | 0 → 0 | 6 → 6 | — | — |
| 33 | pool/settlement.extracted | 0 → 0 | 12 → 12 | — | — |
| 34 | pool/settlement.knocked-out | 0 → 0 | 12 → 12 | — | — |
| 35 | pool/survival.downed | 0 → 0 | 7 → 7 | — | — |
| 36 | pool/survival.knocked-out | 0 → 0 | 8 → 8 | — | — |
| 37 | pool/survival.robot-progress | 0 → 0 | 3 → 3 | — | — |
| 38 | pool/tasks.checking | 0 → 0 | 6 → 6 | — | — |
| 39 | pool/tasks.general | 0 → 0 | 6 → 6 | — | — |
| 40 | pool/tasks.market | 0 → 0 | 6 → 6 | — | — |

### Quality check on the top 40

- Every rendered 24-hour Diary entry passed the first-person test, the expanded
  forbidden-system-word test, and the 25-word limit: **0 violations across
  1,067 entries**.
- Combat is collapsed to one approach-to-outcome beat; per-round receipts are no
  longer visible in the main Diary.
- Economy receipts retain one factual clause and one joke. Mechanical balances,
  condition ratios, owned-stock counts and instance IDs remain in structured UI
  fields or Details.
- Exact repeat in the previous 30 moved from **0.48%** to **3.84%** as raw IDs and
  stats left the sentence, while previous-20 remains **1.02%**. Stable authored
  variants are selected from the existing presentation-only source ID.
- Visible entries moved from **1,037/day** to **1,067/day** because extra unique
  authored lines pass the unchanged deduplication governor; timing and route
  decisions did not move.
- Pool siblings were reviewed for joke-shape repetition. No pool uses the
  `X is a Y, not a Z` construction more than twice.

## Random 30-minute sample

### Before — newest first

| Time | Visible Diary text |
|---|---|
| 03:26 | Mira "Refund" Malone autonomously joins an ongoing raid from Desperanza. Raid 101-0009. |
| 03:21 | I ran a gear check. Everything is technically present; confidence remains borderline. |
| 03:15 | Mira "Refund" Malone was KNOCKED OUT. Medbay stamped me RETURNED MOSTLY, then sent the stamp to Security for emotional verification (raid 101-0008, event 113). |
| 03:15 | Lost equipped weapon Aspperigo on raid defeat. |
| 03:15 | I lost the equipped Courtesy Bubble when the raid ended. No replacement appeared (raid 101-0008). |
| 03:15 | Mira "Refund" Malone chassis recovered by medbay drones after Apology Weather; secured salvage: None. Raid 101-0008 closed for this Raider. |
| 03:15 | Apology Weather: Greed 32 -> 32; Mood 2 -> 1; resilience 0 (raid 101-0008, event 110).<br>Home is where the paperwork recognizes your handwriting. |
| 03:15 | Mira "Refund" Malone is DOWNED! Exit Strategy Unlimited map says nearest safe route is six meters left and several life choices ago (raid 101-0008, event 112). |
| 03:15 | Mira "Refund" Malone autonomously applied White Bandage, recovering 5 HP (30/40 HP).<br>My confidence comes in questionable packaging. |
| 03:15 | A service elevator is called to the platform; the large doors open on all four sides when it arrives in 60s (raid 101-0008, event 105).<br>I keep my panic optional and my paperwork accessible. |
| 03:15 | Mira "Refund" Malone arrives at Service Depot.<br>I am at the location. |
| 03:14 | Passive-Aggressor Drone escapes after 3 rounds (raid 101-0008, event 99).<br>The encounter closed before my final speech. |
| 03:14 | Passive-Aggressor Drone kinetic swipe: Greed 32 -> 32; Mood 4 -> 3; resilience 1 (raid 101-0008, event 92). |
| 03:14 | Applied White Bandage: Greed 32 -> 32; Mood 2 -> 4; resilience 2 (raid 101-0008, event 89). |
| 03:12 | Staying deeper: Greed 29 -> 30; Mood 3 -> 3; resilience 1 (raid 101-0008, event 70).<br>I'm submitting my concerns in the form of continued movement. |
| 03:09 | Mira "Refund" Malone arrives at Salvage Yard.<br>I am on site, which sounds more official than I feel. |
| 03:08 | Mira "Refund" Malone autonomously applied White Bandage, recovering 5 HP (32/40 HP).<br>The treatment is complete. |
| 03:08 | Chassis-parts salvage complete. SoloSearch: Mira "Refund" Malone recovered Chassis Data Shard (Corrupted); Mira "Refund" Malone recovered Twisted Scrap Metal (raid 101-0008, event 39). |
| 03:07 | Staycation locker search complete. Mira "Refund" Malone recovered Robot Finger; Mira "Refund" Malone recovered Bent Scrap Metal (raid 101-0008, event 8). |
| 03:05 | Mira "Refund" Malone arrives at Market.<br>The destination looks occupied by itself. |
| 03:05 | Applied White Bandage: Greed 20 -> 20; Mood 0 -> 2; resilience 1 (raid 101-0008, event 21).<br>I'm treating this as routine. |
| 03:04 | Completed searching: Greed 18 -> 20; Mood 0 -> 1; resilience 0 (raid 101-0008, event 7).<br>All roads lead to a Tube Routes map. |
| 03:03 | Mira "Refund" Malone autonomously joins an ongoing raid from Desperanza. Raid 101-0008. |
| 03:03 | Mira "Refund" Malone's home interval is complete; ready for another eligible admission in Desperanza. |
| 02:58 | Last Call Canteen offers the useful combination of a seat and two exits. No gameplay effects. |

### After — newest first

| Time | Visible Diary text |
|---|---|
| 03:26 | I take my place in the raid line. The gate calls that progress. |
| 03:15 | I am Knocked out; the floor has better lobbyists. |
| 03:15 | I lost Aspperigo in the raid. The Backpack has opened a vacancy. |
| 03:15 | I lost the equipped Courtesy Bubble when the raid ended. A replacement declined to volunteer. |
| 03:15 | I return after the knockout; the medbay keeps the receipt. |
| 03:15 | I take a step; evidence follows. |
| 03:15 | I go down; the floor accepts my face as a proposal.<br>I found the safe route; the word safe has requested counsel. |
| 03:15 | I use White Bandage.<br>My confidence comes in questionable packaging. |
| 03:15 | I call the service elevator.<br>I rate this exit strategy above the alternative. |
| 03:15 | I reach Service Depot.<br>I reach the location; the map insists it helped. |
| 03:14 | Passive-Aggressor Drone and I disagree about the locker. It leaves before I call that a win. |
| 03:14 | I change my mind; paperwork follows. |
| 03:14 | I revise caution; research follows.<br>I'm submitting my concerns in the form of continued movement. |
| 03:12 | My priorities shift; plans protest.<br>I would like my paperwork waterproof. |
| 03:08 | I reach Salvage Yard.<br>I am on site, which sounds more official than my trousers feel. |
| 03:08 | I use White Bandage.<br>I complete the treatment; my confidence requests a smaller billing envelope. |
| 03:08 | I finish the search at Salvage Yard; Chassis Data Shard (Corrupted) and Twisted Scrap Metal change pockets. |
| 03:05 | My priorities shift; plans protest.<br>I call that silence encouraging; my ears call it overstaffed. |
| 03:05 | I finish the search at Market; Robot Finger and Bent Scrap Metal change pockets. |
| 03:04 | I reach Market.<br>I reach a destination occupied by its own reputation; rude. |
| 03:04 | I take a step; evidence follows.<br>I trust the compass after it stops making management promises. |
| 03:03 | I take my place in the raid line. The gate calls that progress. |
| 03:03 | I am ready for the next gate; Desperanza has exhausted the current stamp. |
| 02:58 | I take a Canteen seat with two exits in view; the stool counts as planning. |

## VOICE-1 cut-joke restoration

Every one of the 74 pre-existing VOICE-1 rewrites was compared
below. Added VOICE-1 variants are excluded because they had no old punchline
to remove.

Restored or strengthened punches include:

- **Counted limbs. Total unchanged. Morale: cautiously stamped.**
- **Rat Rating momentarily irrelevant.**
- A.R.C.'s “aggression has office hours” detail.
- Gear Weirdos' **“mostly theoretical, emotionally proven.”**
- The weapon cap's **“promotion to liquid asset.”**
- The disappointed shelf being notified.
- Unshielded deployment becoming “aerodynamic.”
- A replacement shield declining to volunteer.

<details><summary>All 74 pre-existing VOICE-1 rewrites</summary>

| ID | Before VOICE-1 | VOICE-1 | VOICE-2 |
|---|---|---|---|
| voice.complete-surveying:1 | I'm filing the route notes under optimism with supporting evidence. | I filed the route notes under optimism with supporting evidence. | I filed the route notes under optimism with supporting evidence. |
| voice.complete-surveying:2 | I consider this survey adequate. Adequate is a generous department. | I consider the survey adequate. Adequate is a generous department. | I consider the survey adequate. Adequate is a generous department. |
| voice.complete-surveying:3 | I'm ready to stop reading the signs and start disputing the implications. | I can stop reading the signs and start disputing their implications. | I can stop reading the signs and start disputing their implications. |
| voice.complete-surveying:4 | I'm promoting my reservations to a formal travel advisory. | I give my reservations travel-advisory clearance. | I give my reservations travel-advisory clearance. |
| voice.complete-checking:1 | I'm concluding the inspection before the zipper requests counsel. | I concluded the inspection before the zipper requested counsel. | I concluded the inspection before the zipper requested counsel. |
| voice.complete-checking:3 | I'm signing off on the straps. My signature carries no warranty. | I signed off on the straps. The signature carries no warranty. | I signed off on the straps. The signature carries no warranty. |
| voice.complete-checking:4 | I'm ready to proceed with a reasonable amount of unreasonable confidence. | I can proceed with a reasonable amount of unreasonable confidence. | I can proceed with a reasonable amount of unreasonable confidence. |
| voice.complete-rummaging:1 | I'm calling this a thorough review of empty-space management. | I completed a thorough review of empty-space management. | I completed a thorough review of empty-space management. |
| voice.complete-rummaging:2 | I consider my curiosity satisfied. My greed has submitted a dissent. | I satisfied my curiosity. My greed submitted a dissent. | I satisfied my curiosity. My greed submitted a dissent. |
| voice.complete-rummaging:3 | I'm leaving the empty fittings off the souvenir manifest. | I left the empty fittings off the souvenir manifest. | I left the empty fittings off the souvenir manifest. |
| voice.complete-rummaging:4 | I'm filing this under useful directions, questionable priorities. | I found useful directions and several questionable priorities. | I found useful directions and several questionable priorities. |
| voice.robot:1 | I'm not arguing with a chassis. I'm lodging a very loud complaint. | I am not arguing with a chassis. I am lodging a very loud complaint. | I am not arguing with a chassis. I am lodging a very loud complaint. |
| voice.robot:2 | I would like to speak to the machine's warranty department. | I would like to speak to the unit's warranty department. | I would like to speak to the unit's warranty department. |
| voice.robot:3 | I'm entering strategic denial mode. It's a recognized posture. | I entered strategic denial mode. It is a recognized posture. | I entered strategic denial mode. It is a recognized posture. |
| voice.robot:5 | I'm requesting that this be classified as a workplace disagreement. | I requested that this become a workplace disagreement. | I requested that this become a workplace disagreement. |
| voice.robot:6 | I'm reserving my dignity for the performance review. | I am reserving dignity for the maintenance review. | I am reserving dignity for the maintenance review. |
| voice.robot:7 | A.R.C. means Aggressively Roaming Chassis. I am hoping the aggression has office hours. | That A.R.C. unit has no supervisor and behaves accordingly. | I call it Aggressively Roaming Chassis. A name that loud should have office hours. |
| voice.robot:8 | That A.R.C. chassis has the confidence of a machine with no supervisor. | The chassis has the confidence of a machine with lifetime tenure. | I meet a chassis with the confidence of a machine holding lifetime tenure. |
| voice.robot:9 | I would appeal to the chassis. It appears to be the entire department. | I would appeal to the unit. It appears to be the entire department. | I would appeal to the unit. It appears to be the entire department. |
| voice.robot:11 | We both have a maintenance schedule. Only one of us brought tools. | We both have maintenance schedules. Only one of us brought tools. | I compare my maintenance schedule with the unit's. Only one of us brought tools. |
| voice.exit:1 | I'm ready for Desperanza. My dignity can take the next shuttle. | I am ready for Desperanza. My dignity can take the next shuttle. | I am ready for Desperanza. My dignity can take the next shuttle. |
| voice.exit:2 | I consider leaving a tactical investment in future rummaging. | I consider leaving an investment in future rummaging. | I consider leaving an investment in future rummaging. |
| voice.exit:3 | I'm making small talk with the timer. Strictly professional small talk. | I am making small talk with the Extraction clock. Strictly professional. | I am making small talk with the Extraction clock. Strictly professional. |
| voice.exit:4 | I consider boarding priority worth precisely none of my remaining dignity. | Boarding priority is worth none of my remaining dignity. | I rate boarding priority below my remaining dignity. The margin is ceremonial. |
| voice.exit:5 | I'm keeping my panic optional and my paperwork accessible. | I keep my panic optional and my paperwork accessible. | I keep my panic optional and my paperwork accessible. |
| voice.exit:6 | I'm rating this exit strategy above the alternative. | I rate this exit strategy above the alternative. | I rate this exit strategy above the alternative. |
| voice.exit:7 | The Exit Strategy Booth charges extra for maps that acknowledge distance. | The Exit Strategy Booth calls every scribble a route. Mine qualifies through confidence. | I asked why the map costs extra near distance. Exit Strategy Booth charged for the question. |
| voice.exit:10 | My extraction plan was written on a receipt. The return policy is missing. | My Extraction plan is written on a receipt. The return policy is missing. | My Extraction plan is written on a receipt. The return policy is missing. |
| voice.exit:11 | I will board when ready. My dignity will require separate transport. | I will board when ready. My dignity needs separate transport. | I will board when ready. My dignity needs separate transport. |
| voice.exit:12 | The Hatch Authority calls it a departure. My knees call it a negotiation. | Hatch Authority calls it departure. My knees call it negotiation. | I call it departure. My knees call it negotiation; Hatch Authority abstains. |
| voice.exit:13 | The Exit Strategy Booth uses nearby as a unit of distance. | The Exit Strategy Booth says nearby. My boots have filed an appeal. | I hear the Exit Strategy Booth say nearby. My boots file an appeal. |
| hub.activities:1 | Ran a gear check. Everything is technically present. Confidence: borderline. | I ran a gear check. Everything is technically present; confidence remains borderline. | I ran a gear check. Everything is technically present; confidence remains borderline. |
| hub.activities:2 | Spilled synth-coffee on my boots. The boots took it personally. | I spilled synth-coffee on my boots. The boots took it personally. | I spilled synth-coffee on my boots. The boots took it personally. |
| hub.activities:3 | Sat on a cot. The springs made a noise that sounded like judgment. | I sat on a cot. The springs made one noise of professional judgment. | I sat on a cot. The springs made one noise of professional judgment. |
| hub.activities:4 | Mission terminal displayed an error message: 'No.' | The mission terminal displayed one error: no. | I checked the mission terminal. It displayed one error: no. |
| hub.activities:5 | Took a recovery nap on a cot in Desperanza. Dreamed about crates. Woke up reaching for one. | I took a recovery nap and dreamed about crates. I woke already reaching. | I took a recovery nap and dreamed about crates. I woke already reaching. |
| hub.activities:6 | Gave themselves a pep talk in the locker-room mirror. Rat Rating momentarily irrelevant. | I gave my locker-room mirror a pep talk. The mirror remained unconvinced. | I gave the mirror a pep talk. My Rat Rating remained theoretically irrelevant. |
| hub.activities:7 | Studied the Tube Routes map. The dotted line appears to represent administrative confidence. | I studied the Tube Routes map. The dotted line means administrative confidence. | I studied the Tube Routes map. The dotted line means administrative confidence. |
| hub.activities:8 | Watched Hydroponic Arguments debate lettuce custody. The lettuce declined to testify. | I watched Hydroponic Arguments debate lettuce custody. The lettuce declined testimony. | I watched Hydroponic Arguments debate lettuce custody. The lettuce declined testimony. |
| hub.activities:9 | Visited the Water Ration Desk to practice heroic sipping. No water changed ownership. | I practiced heroic sipping at the Water Ration Desk. No water changed hands. | I practiced heroic sipping at the Water Ration Desk. No water changed hands. |
| hub.activities:10 | Hatch Authority stamped the waiting form WAITING. Progress remains mostly ink. | Hatch Authority stamped WAITING on my form. Progress remains mostly ink. | I handed Hatch Authority my waiting form. It stamped WAITING; progress remains mostly ink. |
| hub.errand-recover:1 | Sat on the Security Stamp Maze bench for a minute, breathing until the hands agreed to stop shaking. | I sat on the Security Stamp Maze bench until my hands stopped shaking. | I sat on the Security Stamp Maze bench until my hands stopped shaking. |
| hub.errand-recover:2 | Drank one regulation cup from the Water Ration Desk. Counted limbs. Total unchanged. Morale: cautiously stamped. | I drank a regulation cup. My limbs and morale remain unchanged. | I drank one regulation cup. Counted limbs. Total unchanged. Morale: cautiously stamped. |
| hub.errand-recover:3 | Leaned against the tube-pod wall until the floor stopped behaving like a raid. Paperwork can wait one minute. | I leaned on the tube-pod wall until the floor stopped feeling like a raid. | I leaned on the tube-pod wall until the floor stopped feeling like a raid. |
| hub.errand-recover:4 | Took a minute on a ComfortCo cot. It failed politely, which felt supportive. | I took a minute on a ComfortCo cot. It failed politely. | I took a minute on a ComfortCo cot. It failed politely. |
| hub.errand-rest-canteen:1 | Settled into the Last Call Canteen with synth-coffee and a strong opinion about crates. | I settled into Last Call Canteen with synth-coffee and an opinion about crates. | I settled into Last Call Canteen with synth-coffee and an opinion about crates. |
| hub.errand-rest-canteen:2 | Claimed a stool at the Last Call Canteen. The stool has seen worse raids and says so. | I claimed a Canteen stool. It has seen worse raids and says so. | I claimed a Canteen stool. It has seen worse raids and says so. |
| hub.errand-rest-canteen:3 | Last Call Canteen gossip: someone swears the tubes are improving. Nobody makes eye contact. | Last Call Canteen says the tubes are improving. Nobody makes eye contact. | I hear the Canteen say the tubes are improving. Nobody makes eye contact. |
| hub.errand-rest-outpost:1 | Walked up to the Hatch Outpost to watch the tube board and pretend it is a plan. | I watched the tube board at Hatch Outpost and pretended it was a plan. | I watched the tube board at Hatch Outpost and pretended it was a plan. |
| hub.errand-rest-outpost:2 | Resting at the Hatch Outpost. The Exit Strategy Booth map is upside down; confidence remains upright. | The Exit Strategy Booth map is upside down; my confidence remains upright. | The Exit Strategy Booth map is upside down; my confidence remains upright. |
| hub.errand-rest-outpost:3 | Parked at the Hatch Outpost bench. Hatch Authority stamps the air occasionally for practice. | I parked at Hatch Outpost. Hatch Authority is practicing stamps nearby. | I parked at Hatch Outpost. Hatch Authority is practicing stamps nearby. |
| diary.handler-calm | The Handler sent a Calm Signal. The Raider pauses and becomes more willing to leave. | The Handler sent calm. I inspect the nearest exit and call it restraint. | The Handler sent calm. I inspect the nearest exit and call it restraint. |
| diary.handler-pressure | The Handler sent a Pressure Signal. The Raider remembers the backpack and leans back toward risk. | The Handler sent pressure. I inspect the Backpack and call that permission. | The Handler sent pressure. I inspect the Backpack and call that permission. |
| diary.handler-call-extract | The Handler called extraction. The Raider acknowledges the ride request and keeps the clock in view. | The Handler called Extraction. I start for the platform without another speech. | The Handler called Extraction. I start for the platform without another speech. |
| diary.handler-depart | The Handler confirmed departure. The Raider boards instead of conducting another opinion poll. | The Handler confirmed departure. I board instead of polling the Backpack. | The Handler confirmed departure. I board instead of polling the Backpack. |
| diary.handler-ready-up | The Handler sent Ready Up. The Raider begins leaving Desperanza with no further ceremony. | The Handler sent Ready Up. I start leaving Desperanza immediately. | The Handler sent Ready Up. I start leaving Desperanza immediately. |
| diary.handler-spend | The Handler nudged Spend. The Raider marks the reserve for one less cautious trade. | The Handler suggested spend. I loosen my wallet's committee. | The Handler suggested spend. I loosen my wallet's committee. |
| diary.handler-spend-applied | The Spend nudge landed at the next economy stop. The Raider loosened the reserve by twenty points. | The Handler's Spend advice took hold. I made the next trade less cautious. | The Handler's Spend advice took hold. I made the next trade less cautious. |
| diary.handler-save | The Handler nudged Save. The Raider keeps one hand on the reserve for the next decision. | The Handler suggested save. My Credits return to defensive posture. | The Handler suggested save. My Credits return to defensive posture. |
| diary.handler-save-applied | The Save nudge landed at the next economy stop. The Raider tightened the reserve by twenty points. | The Handler's Save advice took hold. I guarded the reserve at the next trade. | The Handler's Save advice took hold. I guarded the reserve at the next trade. |
| diary.handler-economy-expired | The economy nudge expired before a decision. The Signal was returned, and the Raider carried on. | The economy nudge expired before a decision. My Signal came back with no comments. | The economy nudge expired before a decision. My Signal came back with no comments. |
| diary.handler-economy-rejected | The {0} nudge did not pass Signal validation. The Raider carried on under the existing plan. | The {0} nudge did not clear Signal checks. I kept the existing plan. | The {0} nudge did not clear Signal checks. I kept the existing plan. |
| narrator.reports-event-at | {0} reports event: {1} at {2}. | At {2}, I, {0}, recorded {1}. The paperwork found this acceptable. | I, {0}, note {1} at {2}. The paperwork recognizes my handwriting. |
| narrator.contest-a-hoarder-contests-the | Contest: {0}. A hoarder contests the salvage. Score = greed + aptitude * 3 + initiative - backpack value / 5 (integer division). Highest score wins; exact ties use stable identity order, never request arrival. | I contested the salvage. The committed scoring rules chose the recipient: {0}. | I contested the salvage: {0}. The winner's Backpack is accepting no questions. |
| hub.economy-sold-out | The {0} was already gone at the counter. The Raider left without buying it; the shelf has been notified. | The {0} was gone at the counter. I left without buying it. | The {0} was gone. I left; the shelf was notified of my disappointment. |
| hub.economy-substitute | The {0} was gone, so the Raider bought {1} at the {2} instead. The receipt calls this adaptation. | The {0} was gone, so I bought {1} at {2}. The receipt calls that adaptation. | I asked for {0}; I bought {1} at {2}. The receipt calls that a plan. |
| hub.economy-found-weapon | Recovered {0} from the field. It is now owned equipment, not stash salvage. | I recovered {0} from the field. It is now equipped property, not Stash salvage. | I recovered {0}. It is now owned gear; Gear Weirdos can admire it from a distance. |
| hub.economy-shield-bought | Bought the {0} ({1}) at the Gear Weirdos shield desk for {2} coins. Balance: {3}. | I bought the {0} ({1}) at Gear Weirdos for {2} cr. Balance: {3} cr. | I bought the {0} ({1}) for {2} cr. Gear Weirdos called it future-facing optimism. |
| hub.economy-shield-emergency | Bought the {0} as an emergency shield at the Gear Weirdos shield desk for {1} coins, dipping into the reserve rather than deploying bare. Balance: {2}. | I bought the {0} for {1} cr as an emergency shield. Balance: {2} cr. | I bought the {0} for {1} cr as an emergency shield. My reserve calls this character growth. |
| hub.economy-shield-upgraded | Upgraded to the {0} ({1}) at the Gear Weirdos shield desk for {2} coins and left the old {3} on the counter. The Gear Weirdos called it 'mostly theoretical, emotionally proven.' Balance: {4}. | I upgraded to {0} ({1}) for {2} cr and left {3} behind. Balance: {4} cr. | I upgraded to {0} ({1}) for {2} cr and left {3}; {4} cr remained. Gear Weirdos called it mostly theoretical, emotionally proven. |
| hub.economy-shield-repaired | Patched {1} points into the {0} at the Gear Weirdos shield desk for {2} coins ({3}/100 integrity). Balance: {4}. | I restored {1} Condition to the {0} for {2} cr. Gear Condition: {3}/100; balance: {4} cr. | I paid {2} cr to restore {1} Condition on {0}; it sits at {3}/100. I left {4} cr beside Gear Weirdos' optimism. |
| hub.economy-shield-unaffordable | A replacement {1} was {0} coins out of reach. The Raider deployed unshielded and called it aerodynamic. | A {1} was {0} cr beyond my reserve. I deployed without a shield. | I am {0} cr short for a {1}. I deploy aerodynamic instead. |
| hub.economy-weapon-liquidated | {0} ({1}/{2} durability) was liquidated from owned overflow at {3}% of catalog value {4} for {5} coins. Owned stock: {6}; balance: {7}. The inventory cap calls that a promotion to liquid asset. | I liquidated excess {0} ({1}/{2} Condition) at {3}% of {4} cr Value for {5} cr. Owned stock: {6}; balance: {7} cr. | I liquidated excess {0} for {1} cr. The inventory cap promoted it to liquid asset. |
| hub.shield-lost | Lost the equipped {0} on raid defeat. Admission will not issue another. | I lost the equipped {0} when the raid ended. No replacement appeared. | I lost the equipped {0} when the raid ended. A replacement declined to volunteer. |

</details>

## Narration fingerprints

The factual reuse follow-up merged with VOICE-2 changes the final authored-text
fingerprints as follows.

| Arm | Old (VOICE-1) | New (VOICE-2 plus factual follow-up) |
|---|---|---|
| Arm3Baseline | `FB7C5B58C24E87743E0F8DC47FBF9070C07492D9F97C5ACCDCE98D3DB1D6B229` | `FA27EE92027EA8CB61780A80B0EE21F20740F4606722D8E939A306AE9B289A47` |
| Arm4A | `101EAFF7FC3B6C2FC861A261B0A66EC71DF5AA7A8542B047F68CBB5CF917A013` | `FD27CE8AA434CC9FE0F3E932AC1B76D7492FEB8E58967E1509048170CA39DAC0` |
| Arm4B | `DC55A2784165237719625DA8554ECC7AF067594A9820FA826B46A5012E306045` | `604E8180D310A8CFE871D58364D8F5CB7FF2177C5254AF1917EE58AA320884B5` |
| Arm5 | `5E60A9D07EB6271C924CD78C69659B9AB668EAABC646FE86A7E9C34434BDA6CF` | `006CDA5F820E5AFBDA0010E4A198AF17951F5359A22259D6FEFFED7C05228EAC` |
| Arm4B + Arm5 | `80A598DF96972BAA6CE4D788623FEC9C02409B7898AAD6816440B18024AAB103` | `EE7586B9DCEEC6897F3BD4F0E06857BEE98F3C157E1AF5F66C78495843825B4D` |

## Verification

- 24-hour seed-101 gameplay comparison: committed event, Hub and outcome
  projections remain identical; `GameplayIdentical = true`.
- Twelve frozen 8-hour outcome fixtures: **12/12 passed unchanged**.
- Final narration compatibility assertion: **1/1 passed** with the five hashes above.
- Same-machine gameplay parity: clean `HEAD` and VOICE-2 reports both hashed to
  `fe9c19c439ae95b4ae3bec8568acceea78d01257b2fce3117055b89670f57fcb`;
  `cmp` reported byte identity.
- Focused narration/pacing/content tests: **71/71 passed**.
- Web: **78 passed**, production Vue build passed.
- SQL Server 2022 integration/crash suite: **65/65 passed**.
- Review-remediation focused suite: **86/86 passed**.
- Full server suite: **752/755 passed; 3 known Linux Microsoft-issuer OIDC cases failed with BadRequest (unchanged from the environment caveat).**
- `git diff --check`: **passed**.

## PR review remediation

- Consumable reactions now stay supply-generic for bandages, Panic Paddles and
  shield rechargers; no food, hydration or desk visit is invented.
- Sale, Stash-overflow and weapon-liquidation `HandlerEventView` /
  `LatestPreparationDecisions` entries retain full counts, balances, Condition,
  catalog value and sell-back detail. The short journal line remains separate;
  Technical Details renders the preserved receipt.
- Robot escape prose distinguishes timeout/escape, overrun and no-fighter
  outcomes.
- Shared robot defeat prose reports the committed shared outcome or cargo
  custody without claiming an owner-specific victory.
- Standalone Handler, Ready Up and Hub-ready reactions preserve both authored
  sentences in the main Diary.

## Unsupported-data stop list

None. Raw Details intentionally retain simulation receipts because they are
facts, not Diary prose; every main-feed line can be written from existing event
fields without inventing actors, damage, cargo or outcomes.
