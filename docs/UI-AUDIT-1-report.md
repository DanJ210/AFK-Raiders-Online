# UI-AUDIT-1 - User interface regression inventory

**Status:** documents-only audit complete for committed `main`; stopped before
implementation, commit or push. No server, gameplay, Vue, CSS, configuration or
test source was changed by this slice.

**Reviewer verdict:** **PASS WITH CAVEATS.** The audit confirms the primary
data-disconnection inventory, D-1/D-2 and populated local Records at 390 px.
It also found one mobile BROKEN case (Diary settlement list wrapping) and one
prerequisite decision blocker: Home has no authoritative current Condition
read model. The proposed UI-FIX slices remain unauthorized and must follow
FIX-1 where they overlap Hub, Now, Diary or encounters.

## 1. Audit boundary

### Baseline and current revisions

| Name | Revision | Why |
|---|---|---|
| BASELINE | `4bad3667c29dcaf0bdaf09975d43c7348fccced4` | First parent of the UX-1 merge and the last `main` commit before UX-1 merged. |
| UX-1 merge | `6bbe7db03f1160a264dfbff967b3388b8c1bc045` | Boundary after the merge of PR #18. |
| Main audited | `acdf7fbb268c9551108d745715856d9e493b77ca` | Committed `main` (`acdf7fb`), isolated in a detached worktree so the parallel FIX-1 worktree edits could not affect the result. |
| Primary loss-causing UX-3 commit | `a44148bea7b1bcdc10c7beb15929ff5133a170c0` | Replaced the broad UX-1 information surface with the narrow `Handler`, `Raider`, `Gear` and `Records` components; merged at `c68ffd80bd5cd9d3e0d6c98e521fc162a4040ab5`. |

The rules version is unchanged in both revisions:
`desperanza-bal-4-arm3-econ3b-v1`.

### Same seeded test world

The local fixture was produced from the public server coordinator in each clean
revision, with:

- seed `101`;
- 48 simulated hours;
- normal (non-fast) authoritative raid pacing;
- the same two development Raiders;
- the same generated raid IDs, result IDs, stats and owned state at the compared
  points.

The compared state satisfied the requested populated conditions:

| Snapshot | Verified data |
|---|---|
| Home | 2 completed raids, 1 knockout, 3 Stash items worth 65 cr, 20 Credits, settlement/Handler journal history and another Raider's committed Hub/raid presence. |
| In raid | Active 2-Raider world, 2 Backpack items, 40 Condition at capture, equipped weapon and shield, 3 Stash items, 1 prior knockout, completed raids and Handler action history. The Raiders were co-located at Extraction Platform. |

BASELINE and `main` produced the same home result ID, active raid ID
`ui-audit-101-0005`, total raids, knockout count and ownership facts. The
transport projections differ by presentation revision, as expected.

### Method and limits

- Both Vue applications were served locally with their own committed source.
- Both applications received equivalent coordinator-generated payloads at
  390 px and 1280 px.
- REST/JSON contracts were replayed from the real generated
  `HandlerProjection`, `RaidProjection` and paged Comms shapes.
- Screenshots suppress only the mock-only SignalR negotiation error. The
  corresponding HTTP payloads and rendered state were not altered.
- A real SignalR handshake/reconnect was not emulated. Subscription and
  invalidation semantics were checked in `App.vue` and the server hub contract,
  but live WebSocket/Long Polling delivery still needs the live check listed
  in section 11.
- FIX-1 is in progress in the shared working tree. The clean worktree used here
  excludes it. No FIX-1 file was edited by UI-AUDIT-1.

## 2. Executive result

1. **No main desktop/mobile visibility gap was reproducible at 390 px and
   1280 px.** Every current tab rendered non-empty, measurable content with
   populated Home and in-raid fixtures. The current Records tab is populated
   at both sizes; the reported "desktop data, mobile blank" case needs a live
   client/version check.
2. **The major regression is screen-to-screen loss, not responsive hiding.**
   UX-3 retained the five-tab shell but moved only selected fields into narrow
   components, while many fields still arrive over the API.
3. **Two home-state semantic regressions are confirmed:** the pinned Condition
   can show the terminal `0/40 Knocked out` state from the last completed raid
   after the Raider has returned home, and `Nearby Raiders` can read the stale
   completed-raid player list while `/api/dev/handler` also supplies current
   `hubResidents`.
4. **One true mobile BROKEN case was confirmed:** 390 px Diary settlement
   highlight bullets inherit the outer `.unified-diary li` grid and can wrap
   almost one word per line. The panel remains visible and does not overflow,
   so a height/overflow-only check did not detect it.
5. **No current populated tab was CSS-hidden and no horizontal overflow was
   found.** The browser checks measured non-zero tab panels at both widths.
6. **Many removals are intentional under UX-2 section 1.8.** IDs, rules and
   revision metadata, raw journal provenance, exact hidden modifiers and odds,
   and raw contest/hazard values are correctly absent from the normal player
   UI. The problem is that UX-3 also removed non-forbidden factual surfaces.

## 3. Full surface inventory

Legend:

- `Yes` means rendered in that combination in the applicable state.
- `Tab` means rendered after selecting the named tab at 390 px.
- `State` means the item is rendered only in its Home, in-raid, pending,
  completed or empty state.
- `B` is BASELINE; `M` is committed `main`.
- `I` is an intentional UX-2 removal; `L` is LOST; `D` is DATA DISCONNECTED;
  `MOVED` is retained elsewhere.

### 3.1 Shell, account and help

| Information/action | Data source | BASELINE component | B 1280 | B 390 | Main component | M 1280 | M 390 | Verdict |
|---|---|---|---:|---:|---|---:|---:|---|
| AFK Raiders brand | Static App copy | `App.vue` | Yes | Yes | `App.vue` | Yes | Yes | Kept |
| Service/environment/runtime | `/health.environment`, `statePersistence` | `App.vue` header/footer | Yes | Yes | `App.vue` connection/account-only | State | State | I |
| Rules version, raid revision, live cap and gameplay mode | `/health`, `RaidProjection.rulesVersion/revision` | `App.vue` header/session/raid eyebrow | Yes | Yes | Hidden normal play | - | - | I |
| AI generator/availability/fallback status | `/api/dev/status` | `App.vue` AI badge | Yes | Yes | Hidden normal play | - | - | I |
| Connection/reconnect/polling state | SignalR `SnapshotChanged`; local transport state | `App.vue`, `HandlerCommsPanel` | Yes | Yes | `App.vue`, `HandlerCommsPanel` | Yes | Yes | Kept |
| Account ID in the normal play header | `/api/auth/session.accountId` | `App.vue` raid head | Yes | Tab | Account/identity screens only | State | State | I |
| Pause/resume autonomous duty | `PUT /api/dev/handler/duty` | `App.vue` header | Yes | Yes | `App.vue` Account menu | Yes | Yes | MOVED |
| Sign out, revoke all, delete account | `/api/auth/signout`, `/api/auth/sessions/revoke-all`, `DELETE /api/auth/account` | `App.vue` header | Yes | Yes | `App.vue` Account menu | Yes | Yes | MOVED |
| Development/Microsoft/Google sign-in controls | `/api/auth/providers`, `/api/auth/development` | `App.vue` sign-in | Yes | Yes | `App.vue` sign-in | Yes | Yes | Kept |
| Age gate, capacity-full and recovery-required states | `/api/auth/session`, identity endpoints | `App.vue` | State | State | `App.vue` | State | State | Kept |
| Sign-in/account/action errors | REST errors | Inline `App.vue` alerts | Yes | Yes | Inline `App.vue` alerts | Yes | Yes | Kept |
| Pinned stat help | `PinnedTopBar` static explanation | - | - | - | `PinnedTopBar.vue` | Yes | Yes | New |
| Now/help copy | `NowView` plus static explanation | Current thread boundary controls in `App.vue` | Yes | Tab | `NowStrip.vue` | Yes | Yes | MOVED |
| Handler action explanations | Static UX copy + `ActionAvailabilityView` | `App.vue` directive copy | State | Tab | `HandlerActionBoard.vue` `?` controls | Yes | Yes | Kept |
| Diary category legend and sync retry | Display mapping + paged Comms state | Category/filter controls | Yes | Tab | `HandlerCommsPanel.vue` | Yes | Tab | MOVED |
| Collapsible legacy panels | Local component state | `CollapsiblePanel.vue` on nearly every panel | Yes | Tab | Not used on core tabs | - | - | Presentation change |

### 3.2 Pinned and Now state

| Information/action | Data source | BASELINE component | B 1280 | B 390 | Main component | M 1280 | M 390 | Verdict |
|---|---|---|---:|---:|---|---:|---:|---|
| Raider name | `HandlerProjection.displayName` | `App.vue` header | Yes | Yes | `App.vue` header / `RaiderTab` | Yes | Yes | Kept |
| Duty enabled/paused | `HandlerProjection.dutyEnabled` | Session header / Hub | State | Tab | Account menu / Handler availability | State | State | MOVED |
| Raider status/Home/raid | `HandlerProjection.status`, `isHome` | Session bar / Hub | Yes | Tab | Now + Handler availability | Yes | Yes | MOVED |
| Current raid ID | `HandlerProjection.currentRaidId` / `RaidProjection.raidId` | Session bar, debrief, Comms | Yes | Tab | Hidden | - | - | I |
| Signal current/max | `HandlerProjection.signalCurrent/signalMax` | Session bar / Signal | Yes | Tab | `PinnedTopBar`, `HandlerActionBoard` | Yes | Yes | Kept |
| Next Signal point | `nextSignalAt` | Signal copy/availability | State | Tab | `PinnedTopBar` | Yes | Yes | Kept/reworded |
| Coins/Credits | `HandlerProjection.coins` | Session bar / Stash | Yes | Tab | `PinnedTopBar`, `GearTab` | Yes | Yes | MOVED/reworded |
| Condition/HP number and meter | `RaidProjection.myHealth/myMaxHealth` | Survival HUD | Raid | Raider | `PinnedTopBar` plus loadout/encounter data | Yes | Yes | MOVED; D-1 at Home |
| Current-raid Backpack count/value | `RaidProjection.myInventory` | Backpack panel | Raid | Signal | `PinnedTopBar`, `GearTab` | Yes | Yes | MOVED |
| Current weapon and durability | `equippedWeapon` or `LoadoutView` | Session/Loadout panel | Yes | Raider | `RaidLoadoutCard`, `GearTab` | Yes/raid | Yes/raid | MOVED |
| Shield tier/name, charge, condition/durability | `shield`, `RaidProjection.myShield*`, `LoadoutView` | Session/Survival HUD/Loadout | Yes | Raider | `RaidLoadoutCard`, `GearTab` | Yes/raid | Yes/raid | MOVED |
| Staged field supplies count/names | `stagedSupplies`, `myFieldSupplies`, `loadout.supplies` | Session/Loadout/Survival HUD | Yes | Raider | `RaidLoadoutCard`, `GearTab` | Yes | Yes | MOVED |
| Home Stash count/capacity | `stashCount/stashCapacity` | Session bar / Stash | Yes | Tab | `GearTab` + Gear badge | Yes | Yes | MOVED |
| Current activity sentence/title | `currentThread`, `NowView` | Active thread/raid heading | Yes | Tab | `NowStrip`, `RaiderTab` | Yes | Yes | MOVED |
| Phase progress/time | `ActivityThreadView` / `NowView` | Thread ticks, raw seconds | Yes | Tab | `NowStrip` progress and relative time | Yes | Yes | Kept/reworded |
| In-raid loadout collapse preference | Local storage + `LoadoutView` | Full panel | Raid | Raider | `RaidLoadoutCard` | Raid | Raid | New |

### 3.3 Home/Hub/shared-space state

| Information/action | Data source | BASELINE component | B 1280 | B 390 | Main component | M 1280 | M 390 | Verdict |
|---|---|---|---:|---:|---|---:|---:|---|
| Hub/home timing explanation | `homeAvailableAt`, Hub policy copy | Hub duty board | Yes | Hub | Now + Handler note | State | State | MOVED |
| Ready Up and cost/availability | `canReadyUp`, `readyUpSignalCost`, ready-up endpoint | Hub duty board | Home | Hub | `HandlerActionBoard` | Home | Home | MOVED |
| Exact next re-entry/server timestamp | `homeAvailableAt` | Hub duty board | Home | Hub | Relative Now only | State | State | I/reworded |
| Current Hub resident roster | `HandlerProjection.hubResidents` | `App.vue` Hub resident list | Home | Hub | No mounted component; stale `raid.players` used instead | - | - | D-2 / L-2 |
| Resident status/current errand | `hubResidents[].status`, `hubErrand` | Hub resident rows / prep | Home | Hub | Now owns only the current Raider; other residents absent | - | - | D-2 / L-2 |
| Recent Hub Comms history | Paged Comms filtered to `Hub` | Hub recent Comms | Home | Hub | Unified Diary | Yes | Tab | MOVED |
| Hub-resident empty state | `hubResidents` | Hub panel | State | State | No Hub roster empty state | - | - | L-2 |
| Ongoing shared-world monitor after the Raider returned | `HandlerProjection.raid` completed/current world | Hub world monitor | Home | Hub | Only stale `Nearby Raiders` name/location | Home | Home | L-2 / D-2 |
| Current errand detail | `HandlerProjection.hubErrand` | Preparation decisions | Home | Raider | Only summarized by `NowView` | State | State | MOVED, but history L-6 |
| Shared preparation/trader cycle and stock | `traderStock` | Raider Loadout & Inventory | Home | Raider | No component | - | - | L-6 |
| Latest committed preparation decisions list | `latestPreparationDecisions` | Raider Loadout & Inventory | Home | Raider | No component; Diary carries some facts | - | - | L-6 |
| Shared trader item category/stock/price states | `traderStock.items` | Raider Loadout & Inventory | Home | Raider | No component | - | - | L-6 |

### 3.4 Raider, Gear, Stash and owned inventory

| Information/action | Data source | BASELINE component | B 1280 | B 390 | Main component | M 1280 | M 390 | Verdict |
|---|---|---|---:|---:|---|---:|---:|---|
| Primary trait | `primaryTrait` | Loadout header | Yes | Raider | `RaiderTab` | Yes | Yes | MOVED |
| Raider identity card/avatar | `displayName`, trait | Header only | Yes | Yes | `RaiderTab` | Yes | Yes | New presentation |
| Career raids/extractions/knockouts | `stats.total` | `RaiderStatsPanel` | Yes | Raider | `RaiderTab`, `RecordsTab` | Yes | Yes | MOVED/simplified |
| Credits earned | `stats.economy` sales/liquidation | `RaiderStatsPanel` | Yes | Raider | `RaiderTab`, `RecordsTab` | Yes | Yes | Kept/reworded |
| Danger-by-danger/robot/economy/shield career stats | `stats.byDanger/economy/shieldStreaks` | `RaiderStatsPanel.vue` | Yes | Raider | Component still exists but is never mounted | - | - | D-3 |
| Stats scope/since and empty-state text | `stats.scope/since`, `total.raids` | `RaiderStatsPanel.vue` | State | State | No equivalent | - | - | D-3 |
| Equipped weapon name | `equippedWeapon`, `loadout.weaponName` | Loadout card | Yes | Raider | `GearTab`, `RaidLoadoutCard` | Yes | Yes | Kept |
| Weapon damage range/damage multiplier and rarity | `ShopCatalogView` / `OwnedWeapon.rarity` / `weaponDamage` | Loadout card | Yes | Raider | No item-details view | - | - | L-5 |
| Weapon durability number | `OwnedWeapon.currentDurability/maxDurability` | Loadout card | Yes | Raider | Qualitative/percent condition | Yes | Yes | MOVED/reworded |
| Owned weapons list | `ownedWeapons` | Loadout panel | Home | Raider | `GearTab` owned-weapons list | Yes | Yes | Kept/simplified |
| Shield mitigation, max charge, numeric durability/tier/color | `shield`, raid shield fields | Loadout/Survival HUD | Yes | Raider | Charge/condition summary in Loadout/Gear | Yes/raid | Yes/raid | L-5 for non-forbidden detail |
| Owned medical/recharger quantities and staged limits | `supplyStock`, `stagedSupplies` | Loadout panel | Home | Raider | Deployed/staged names and quantities are rendered; owned stock and staging limits are absent | Yes | Yes | Staged counts kept; stock/limits L-5 |
| Stash count/capacity meter/value | `stashCount/capacity/value` | Stash panel | Yes | Stash | `GearTab` | Home | Home | MOVED |
| Stash item groups, names, quantities, flavor, values | `stashGroups` | Stash panel | Yes | Stash | `GearTab` | Home | Home | MOVED |
| Stash Appraise button and result modal | `/api/dev/handler/item/appraise` + catalog/appraisal | Stash/Backpack | Yes | Tab | No mounted Appraise UI | - | - | L-7 |
| Backpack list, item flavor/value | `RaidProjection.myInventory` | Backpack panel | Raid | Signal | `GearTab` Backpack | Raid | Raid | MOVED |
| Hidden Pocket status/designate/clear | `myHiddenPocketInstanceId`, designate endpoint | Backpack panel | Raid | Signal | `GearTab` | Raid | Raid | Kept/MOVED |
| Item and weapon instance IDs | Projection item IDs | Backpack/owned rows | Raid | Tab | Hidden | - | - | I |
| Stash/Backpack empty states | Empty arrays | Stash/Backpack | State | State | `GearTab` | State | State | Kept |

### 3.5 Active raid and shared world

| Information/action | Data source | BASELINE component | B 1280 | B 390 | Main component | M 1280 | M 390 | Verdict |
|---|---|---|---:|---:|---|---:|---:|---|
| Current location/activity/destination/countdown | `RaidProjection.players` / `NowView` | Raid heading | Raid | Tab | `NowStrip` | Raid | Raid | MOVED |
| Active world status/player count | `RaidProjection.status/players` | Raid heading, world monitor | Raid | Raider/Hub | Only generic current phase | - | - | L-2/L-3 |
| All actual Raiders in the world and each status | `RaidProjection.players` | Raider/people panels | Raid | Raider | Only `Nearby Raiders` name/location, not full roster/status | Partial | Partial | L-3 |
| Shared map, neighbors and per-location occupancy | `RaidProjection.locations/players` | Shared map panel | Raid | Raider | No component | - | - | L-3 |
| Opportunity title/activity/status/remaining items/participants | `RaidProjection.opportunities` | Shared map panel | Raid | Raider | No normal-play component | - | - | L-3 |
| Robot name/location/status/HP/next round/participants | `RaidProjection.robot` | Shared map panel | Raid | Raider | No normal-play component | - | - | L-3 |
| Zone/condition description and danger | `RaidProjection.condition/location/deadline` | Survival HUD banner | Raid | Raider | Committed facts may appear in Diary only; no live card | - | - | L-4 |
| Hazard forecast and raw impact | `hazardWarnings` | Survival HUD | Raid | Raider | No component | - | - | L-4 for warning; I for raw values |
| World deadline/exposure | `deadlineAt/exposure` | Survival HUD | Raid | Raider | No live value | - | - | I |
| Greed, Mood, Resilience, extraction chance, appetite | Raid projection private modifiers | Survival HUD | Raid | Raider | Hidden | - | - | I |
| Vitals (Condition) meter/critical state | `myHealth/myMaxHealth` | Survival HUD | Raid | Raider | `PinnedTopBar` | Raid | Raid | MOVED |
| Shield charge/condition meter | Raid shield fields / `LoadoutView` | Survival HUD | Raid | Raider | `RaidLoadoutCard`, Gear | Raid | Raid | MOVED |
| Deployed supplies chips/list | `myFieldSupplies` | Survival HUD / Loadout | Raid | Raider | `RaidLoadoutCard`, Gear | Raid | Raid | MOVED/simplified |
| Current/recent thread progress and logs | `currentThread/recentThreads` | Thread panel + recent chips | Raid | Comms/Raider | `NowView` summary and Diary only | Partial | Partial | L-10 |
| Thread boundary/ending lines and server tick counts | `ActivityThreadView` | Thread details | State | State | Not mounted | - | - | L-10 / I for ticks |
| Shared encounter receipt and per-Raider damage/contribution | `RaidProjection.encounters` | Receipt cards | State | Comms | Factual journal only; no receipt card | - | - | L-11; factor/score fields I |
| Robot encounter receipt and factual damage/outcome | `robotEncounter` | Receipt card | State | Comms | Factual journal only | - | - | L-11 |

### 3.6 Handler actions and results

| Information/action | Data source | BASELINE component | B 1280 | B 390 | Main component | M 1280 | M 390 | Verdict |
|---|---|---|---:|---:|---|---:|---:|---|
| Ready Up | `ActionAvailabilityView`, ready-up endpoint | Hub | Home | Hub | `HandlerActionBoard` | Home | Home | MOVED |
| Calm/Pressure and cost | `ActionAvailabilityView`, support endpoint | Signal directives | Raid | Signal | `HandlerActionBoard` | Raid | Raid | MOVED |
| Call Extract and Board | `ActionAvailabilityView`, support endpoint | Signal directives | State | State | `HandlerActionBoard` | State | State | MOVED |
| Spend/Save pending nudge | `pendingEconomyNudge`, action endpoint | Signal directives | State | Signal | `HandlerActionBoard` | State | State | MOVED |
| Availability reason and disabled state | `ActionAvailabilityView` | Hand-written conditions | State | State | `HandlerActionBoard` | Yes | Yes | Improved/moved |
| Accepted/pending/applied/rejected/expired receipt | REST response + paged journal `sourceEventId/factsText` | Inline support feedback | State | State | `HandlerActionBoard` receipt cards | State | State | MOVED |
| Exact Greed/Mood/reserve point description on action buttons | Static baseline copy | Signal directives | Raid | Signal | Plain-language action copy; help omits hidden deltas | Yes | Yes | I |
| Handler action history rows | Paged private journal | Diary/Comms | Yes | Comms | Diary and transient board receipt | Yes | Diary | Kept |

### 3.7 Diary/Comms

| Information/action | Data source | BASELINE component | B 1280 | B 390 | Main component | M 1280 | M 390 | Verdict |
|---|---|---|---:|---:|---|---:|---:|---|
| Newest-first private journal | `/api/dev/handler/comms` | `HandlerCommsPanel` | Yes | Comms | `HandlerCommsPanel` | Yes | Diary | Kept |
| Live invalidation transport | SignalR `SnapshotChanged` then REST page | `App.vue` / live connection | Yes | Yes | `App.vue` / live connection | Yes | Yes | Kept; live check pending |
| All/Diary/Hub/Encounters filter buttons | Local journal filter | `HandlerCommsPanel` | Yes | Comms | Legend, no filters | - | - | L-1 |
| Time plus event text | Paged journal `at/text` | `HandlerCommsPanel` | Yes | Comms | `HandlerCommsPanel` | Yes | Diary | Kept |
| Channel/category and kind badges | Journal `channel/kind` + categories | `HandlerCommsPanel` | Yes | Comms | Semantic icon/accent category only | Yes | Diary | Kept presentation; raw I |
| Source/raid/thread/item IDs | Journal projection | `HandlerCommsPanel` metadata | Yes | Comms | Hidden normal play | - | - | I |
| Narration source/status/reason | Journal narrative metadata | `HandlerCommsPanel` Details | Yes | Comms | Development diagnostics only | Dev | Dev | I |
| Generated flavor label/provenance | `journal.flavor` | `HandlerCommsPanel` | Yes | Comms | Accepted prose; Development only provenance | Yes | Diary | I/reworded |
| Unread indicator and jump-to-latest | Local scroll + additions | `HandlerCommsPanel` | Yes | Comms | `HandlerCommsPanel` | Yes | Diary | Kept |
| Paged sync/cursor reset/retry state | `PagedCommsResponse`, local journal cursor | Paged sync | Yes | Comms | Player-facing sync notice | State | State | Kept/reworded |
| Inline settlement at committed point | `JournalEntryView.raidResult` | No compact inline card | - | - | `RaidResultCard` inside Diary | State | State | MOVED/new |
| Empty diary state | Empty `entries` | `HandlerCommsPanel` | State | State | `HandlerCommsPanel` | State | State | Kept |

### 3.8 Settlement, Records and history

| Information/action | Data source | BASELINE component | B 1280 | B 390 | Main component | M 1280 | M 390 | Verdict |
|---|---|---|---:|---:|---|---:|---:|---|
| Latest extraction/KO outcome | `lastReturnSummary.outcome` / `raidResult.outcome` | Mission debrief | Home | Raider | Diary inline + `RecordsTab` | Yes | Yes | MOVED |
| Secured count and credits delta | Return summary / `raidResult` | Debrief/payoff | Home | Raider | `RaidResultCard` | Yes | Yes | Kept/simplified |
| Total secured value | `lastReturnSummary` / `raidResult` payout fields | Debrief/payoff | Home | Raider | Not shown | - | - | L-8 |
| KO cause and salvaged pocket-item name | `lastReturnSummary` KO fields / `raidResult.highlights` | KO debrief | Home | Raider | Generic result highlights retain these facts when present | Yes | Yes | Kept |
| Lost haul value and Medbay text | `lastReturnSummary` KO fields | KO debrief | Home | Raider | Not shown | - | - | L-8 |
| Payoff retained/auto-sold/overflow, stash-after and balance-after | `HaulPayoffView` | Debrief payoff | Home | Raider | Not mounted | - | - | L-8 |
| AAR bullets and source | `lastReturnSummary.aarDebrief` | Debrief card | Home | Raider | Not mounted | - | - | L-8 |
| Top-item appraisal/classification/cause | `lastReturnSummary.topItemAppraisal` | Debrief appraisal card | Home | Raider | Not mounted | - | - | L-8 |
| Latest secured item list | `myLastExtractedLoot` / return `items` | Last secured result | Home | Raider | Short retained item highlights, not the full manifest | Partial | Partial | L-8 |
| Career total raids/extractions/KO/Credits earned | `stats.total/economy` | `RaiderStatsPanel` | Yes | Raider | `RaiderTab`, `RecordsTab` | Yes | Yes | MOVED |
| Detailed per-danger combat, hazard, social, loot and economy stats | `stats.byDanger/economy` | `RaiderStatsPanel` | Yes | Raider | No mounted component | - | - | D-3 / L-9 |
| No-result empty state | Null `lastReturnSummary` | Empty/last result fallback | State | State | `RecordsTab` | State | State | Kept/new |
| Trends/personal bests placeholder | No durable settled-history source | No equivalent | - | - | `RecordsTab` muted "Later" card | Yes | Yes | New honest gap |

## 4. Differences by classification

### 4.1 LOST

| ID | Missing surface | Cause slice/commit | Likely cause |
|---|---|---|---|
| L-1 | All/Diary/Hub/Encounters journal filters | UX-1 unified-Diary change `6bbe7db` | `HandlerCommsPanel` at the UX-1 merge already used one category-neutral journal view and no filter buttons; the filter removal predates UX-3. |
| L-2 | Current Hub resident roster, resident errand/status, world monitor and its empty state | UX-3 `a44148b` | `hubResidents` remained in `HandlerProjection` but `RaiderTab` received a derived `nearbyRaiders` list from `raid.players`; the Home roster was never mounted. |
| L-3 | Full shared world roster, map/neighbors, per-location occupancy, opportunities and robot state | UX-3 `a44148b` / `c68ffd8` | UX-3 replaced the broad `App.vue` Raider panels with `RaiderTab`; the DTO still types and receives `players`, `locations`, `opportunities` and `robot`. |
| L-4 | Live condition/zone description, hazard warning and factual world-state copy | UX-3 `a44148b` | Survival-HUD data was reduced to `NowView`, `LoadoutView` and own Condition. Warning/condition prose has no normal UI consumer. |
| L-5 | Gear detail not forbidden by UX-2: damage/rarity, owned supply stock, staging limits, and detailed shield facts | UX-3 `a44148b` | `GearTab` accepts a narrow weapon/loadout/supply-summary subset; staged/deployed quantities remain visible, but `shopCatalog`, owned supply stock and staging limits are not consumed. UX-2 required details to be moved, not silently omitted. |
| L-6 | Trader stock/cycle/price/quantity and latest preparation decisions | UX-3 `a44148b` | `traderStock`, `hubErrand` and `latestPreparationDecisions` remained in `HandlerProjection` but no new component accepts them. |
| L-7 | Appraise controls and appraisal results for Stash/Backpack items | UX-3 `a44148b` | The Appraisal route/client action was removed from `App.vue`; `GearTab` has no Appraise action or modal. |
| L-8 | Missing settlement detail: total secured value, lost haul/Medbay detail, payout/AAR/appraisal fields and full secured manifest | UX-3 `a44148b` | `RecordsTab` receives only `lastReturnSummary.raidResult`. Payout, AAR, appraisal, lost-haul/Medbay fields and the full item list are not mounted; retained count, credits delta, KO highlights and occasional pocket-salvage names remain. |
| L-9 | Per-danger, combat, social, loot, economy and shield career statistics | UX-3 `a44148b` | The existing `RaiderStatsPanel.vue` was unmounted, and only four total fields are passed into `RaiderTab`/`RecordsTab`. |
| L-10 | Current/recent thread logs, progression and completed-thread summaries | UX-3 `a44148b`; design began UX-1b P3 | `currentThread`/`recentThreads` remain in the raid DTO but are not rendered except as a compressed `NowView` and Diary rows. |
| L-11 | Encounter and robot receipt cards with committed factual damage/outcome details | UX-3 `a44148b` | Receipt templates were deleted from `App.vue`; only journal facts remain. |

### 4.2 MOBILE-ONLY GAP

No current `main` item was desktop-visible and mobile-missing, or the reverse.
Each of `Handler`, `Diary`, `Raider`, `Gear` and `Records` had:

- a non-zero panel height at 390 px and 1280 px;
- non-empty rendered text with the populated fixture;
- no horizontal document overflow;
- the same data source and component at both sizes.

**Known report, not reproduced:** "Records shows a lot on desktop and nothing on
mobile." The populated Home and in-raid `Records` captures are non-empty at
390 px. This needs a live recheck for a stale bundle, an older tab route, an
unauthenticated/settlement transition, or a specific absence of
`lastReturnSummary.raidResult`. See section 11.

### 4.3 MOVED

| Old surface | Main location |
|---|---|
| Hub Ready Up | Handler |
| Signal field directives | Handler |
| Hub/raid/owning duty controls | Account menu and Handler |
| Comms tab | Diary |
| Stash tab | Gear |
| Raider vitals and shield HUD | Pinned bar, Now and in-raid loadout |
| World current activity/thread | Now |
| Mission debrief | Inline Diary settlement plus Records |
| Career totals | Raider and Records |
| App sign-out/revoke/delete | Account menu |

### 4.4 INTENTIONALLY REMOVED

UX-2 section 1.8 is the governing rule:

> These are present in the current DTO/API audit and should stay out of the
> default five tabs: `Slot`, `PlayerId`, `RaidId`, `Revision`, `RulesVersion`,
> `ServerTime`, `Sequence`, `SourceEventId`, `ParticipantIds`, item/weapon
> instance IDs, `OpportunityId`, `ThreadId`, `Channel`, `Kind`, cursor data,
> retention-floor sequence, `FactsText`, enum state names, narrative
> source/status and failure reasons, exact greed/mood/resilience, exact
> extraction chance, exposure, appetite, raw hazard damage, and contest
> scores/factors.
>
> They may remain in Development diagnostics for authorized debugging. They
> are not harmless "more information": precise modifiers and probabilities
> could reveal hidden resolution state and change Handler decisions beyond
> the frozen game contract.

Accordingly, these BASELINE fields being gone from normal play is correct:

- account/player/raid/item/opportunity/thread/source IDs;
- rules version, revision, raw server time, sequence and cursor data;
- raw `Channel`/`Kind` and narrative source/status/reason;
- exact greed, mood, resilience, extraction chance, exposure and appetite;
- raw hazard damage, contest factors/scores and internal enum labels;
- environment/persistence/model details outside operator/Development contexts.

The audit does **not** recommend restoring those fields.

### 4.5 DATA DISCONNECTED

| ID | Symptom | Payload evidence | Cause slice/commit | Likely cause |
|---|---|---|---|---|
| D-1 | At Home after a KO, the pinned bar says `Condition 0/40 - Knocked out` | `handlerProjection.isHome=true` and `raid` contains the just-completed projection with `myHealth=0`; live Home state has no separate Condition field | UX-3 `a44148b` | `myHealth` is computed from `projection.value?.myHealth` without guarding `isHome` or using a current Home/medbay projection. |
| D-2 | At Home, `Nearby Raiders` can show names/locations from the completed raid rather than current Hub residents | Both `hubResidents` and completed `raid.players` arrive in the same Home payload | UX-3 `a44148b` | `nearbyRaiders` is always derived from `raid.players`; `hubResidents` is not consumed. |
| D-3 | Dense career stats component exists but receives no data | `stats.total`, `stats.byDanger`, `stats.economy` and `shieldStreaks` arrive; `RaiderStatsPanel.vue` still defines the full contract | UX-3 `a44148b` | `RaiderStatsPanel` is no longer imported/mounted; only four totals are passed to new tabs. |
| D-4 | Trader/preparation data is received but never reaches a renderer | Non-null `traderStock`, `latestPreparationDecisions` and `hubErrand` were present in the seeded Home payload | UX-3 `a44148b` | `App.vue` type declarations retained the fields, but the component prop wiring was not recreated after tab split. Classified as L-6 for visibility, with D-4 documenting the transport is healthy. |

No REST or journal field was found to be missing, renamed or empty in a way that
explains the reported Records problem. The main issue is render wiring and
state qualification, not a renamed API field.

### 4.6 BROKEN

One current-main viewport-specific item is BROKEN:

| ID | Symptom | Cause slice/commit | Likely cause |
|---|---|---|---|
| B-1 | At 390 px, `RaidResultCard` highlight bullets inside a Diary entry can render nearly one word per line. Records using the same card is unaffected because it is not nested under the Diary list. | UX-3 `a44148b` / `c68ffd8` | The broad `.unified-diary li` CSS selector also matches nested `RaidResultCard.vue` `<li>` elements, so the inner list inherits the outer 54 px time-column/grid layout. FIX-1 is not required to establish the defect. |

There was still no current horizontal overflow, no empty active panel and no
populated panel hidden by a responsive `display:none`.

The stale Home Condition and Home Nearby rows are classified as DATA
DISCONNECTED rather than BROKEN because the components render without error.

## 5. Root causes

The differences reduce to five root causes.

### R1 - UX-3 component split accepted too narrow a projection

`a44148b` introduced `HandlerActionBoard`, `RaiderTab`, `GearTab`,
`RaidResultCard` and `RecordsTab`. It correctly added UX-2's core
comprehension, but the replacement props covered only the minimum visible
core. Broad data that survived in `HandlerProjection` and `RaidProjection` was
not mapped into another screen.

This one cause explains L-2 through L-11 and D-3/D-4. L-1 is separate:
the All/Diary/Hub/Encounters filter boundary was already removed by the UX-1
unified-Diary change, before the later UX-3 redesign.

### R2 - A completed `raid` projection was reused as current Home state

The client retains `HandlerProjection.raid` after settlement for reconnect and
last-world context. UX-3 derives `myHealth` and `nearbyRaiders` directly from
that nested raid without checking `handlerProjection.isHome`.

This one cause explains D-1 and D-2.

### R3 - UX-1's navigation rewrite plus UX-2's information rules changed where to look

This is expected movement, not failure:

- `Hub/Stash/Raider/Signal/Comms` became
  `Handler/Diary/Raider/Gear/Records`;
- desktop changed from an all-panels dashboard to the same tab model as
  mobile;
- internal/forbidden detail moved into Development diagnostics or was
  removed.

The inventory above distinguishes this from actual lost content.

### R4 - A broad mobile selector broke nested Diary list content

UX-3's `.unified-diary li` selector is broad enough to style every descendant
list item, including the two settlement highlights inside `RaidResultCard`.
This explains B-1.

### R5 - No active responsive subscription/mount defect was reproduced

All tab panels mount, `activeTab` only controls CSS visibility, and the
Dictionary/SignalR journal consumer is not lazy to a tab. The likely explanation
for a live-only mobile Records blank is therefore an old bundle, a version
mismatch, a transition where `lastReturnSummary.raidResult` has not arrived
yet, or a selector/visual observation issue. A real live check remains open.

## 6. Prioritized fix plan (proposal only)

No fix was built in UI-AUDIT-1.

| Slice | Priority/content | Likely files | Size | FIX-1 conflict |
|---|---|---|---|---|
| UI-FIX-1 - state-qualified Home projections | Fix D-1/D-2 first: choose current Home Condition and Hub residents; never render completed-raid state as live. Add D-1/D-2 regression fixtures. | `web/src/App.vue`, `RaiderTab.vue`, `PinnedTopBar.vue`, `ux3.ts`, focused web tests; potentially a small server `HomeView` field if current Home Condition is not otherwise authoritative. | M (3-6 files) | **High:** FIX-1 is already changing `App.vue`, Now/shared-presence projection and admission/presentation files. Merge after FIX-1 or explicitly carve non-Now `App.vue` lines. |
| UI-FIX-2 - restore shared world facts | Add one responsive "Around the Raider"/shared-world card for actual roster, location/activity, map/occupancy, opportunities and robot state, hiding only UX-2-forbidden fields. | `App.vue`, `RaiderTab.vue`, new `SharedWorldCard.vue`, `style.css`, web tests. | M-L (5-8 files) | **Partial/High:** FIX-1 touches encounters, shared presence and Now; keep this after FIX-1's presentation contracts settle. |
| UI-FIX-3 - restore Gear details and Stash utilities | Show trader stock/cycle, preparation decisions, factual weapon/shield detail, owned supply stock and staging limits, plus item appraisal without economy controls. Preserve the staged supply quantities already rendered. | `App.vue`, `GearTab.vue`, `style.css`, `web/tests/*`; optional Appraisal modal component. | M-L (5-9 files) | **Medium/High:** FIX-1 is also changing Hub life/preparation and shared-state presentation. `App.vue` overlap and the live preparation semantic model require sequencing after FIX-1. |
| UI-FIX-4 - restore settlement and Records depth | Render committed pocket loss/salvage, payoff, full secured manifest, AAR/top appraisal where available; mount summarized `RaiderStatsPanel` or an approved successor in Records. | `RecordsTab.vue`, `RaidResultCard.vue`, `RaiderStatsPanel.vue`, `App.vue`, `ux3.ts`, CSS/tests. | M-L (6-10 files) | Low except `App.vue`; no Now/Diary dependency. |
| UI-FIX-5 - restore event/thread and receipt navigation; fix B-1 | Add Diary filters or equivalent category navigation, recent/current thread summary and compact committed encounter receipts; scope settlement-list CSS so nested bullets do not become Diary rows. Keep IDs/modifiers/probabilities hidden. | `HandlerCommsPanel.vue`, `RaidResultCard.vue`, `style.css`, `App.vue`, possible receipt component, web tests. | M (5-8 files) | **Direct/High:** FIX-1 is working in Diary/encounters. Do after FIX-1. |
| UI-FIX-6 - parity manifest and browser guard | Add seeded populated-state fixture, desktop/mobile parity checks and a manifest consumed by the verifier. | `web/tests`, test fixtures, `tools/copilot/verify-change-set.mjs`, possibly `package.json` script. | M (4-6 files) | No FIX-1 feature overlap; can run after its worktree settles. |

Estimated sizes are relative: S 1-2 files, M 3-6, L 7+.

### UI-FIX-1 decision blocker

`HandlerProjection` has no authoritative current Home Condition. A future fix
must not invent recovery, silently show `40/40`, or reinterpret the terminal
raid value. The designer must choose one of:

1. omit Condition while Home;
2. keep it but explicitly label it `Last raid: 0/40 Knocked out`;
3. add an approved Home/medbay read model to the server presentation contract.

Option 2 preserves truth without a gameplay change. Option 3 requires separate
design approval because a current Home state is not represented today.

### Guard proposal

1. Add a versioned `UI surface manifest` containing:
   - route/tab ID;
   - Home or in-raid state;
   - required visible section/test ID;
   - required non-empty source field;
   - mobile and desktop applicability;
   - intentional UX-2 omission rule, if any.
2. Add one Playwright/fixture check for 390 px and 1280 px that:
   - loads the same seeded populated Home and in-raid snapshots;
   - selects every tab;
   - asserts each manifest section exists, is non-empty and has positive
     rendered height;
   - checks no horizontal overflow and no hidden active panel;
   - explicitly asserts that Records shows `raidResult` and career data on
     mobile;
   - verifies Home Condition does not reuse a terminal raid value and Home
     presence comes from `hubResidents`;
   - verifies `traderStock`, preparation, shared-world and settlement fields
     reach an approved renderer when present.
3. Make `tools/copilot/verify-change-set.mjs` run the guard when an
   `App.vue`, tab component, `ux3.ts` projection, `style.css`, or relevant
   server presentation DTO changes.
4. Fail on a missing manifest entry rather than auto-generating one from the
   DOM; the manifest is the reviewed product contract.

## 7. Data-contract verification

REST payloads reviewed:

- `GET /health`;
- `GET /api/auth/session`;
- `GET /api/dev/status`;
- `GET /api/dev/handler`;
- `GET /api/dev/handler/comms`;
- Handler duty, Ready Up, support, Pocket and Appraise routes;
- SignalR `SnapshotChanged` as an invalidation followed by REST refresh.

Findings:

- No renamed field explains the missing render.
- The seeded `HandlerProjection` contains non-null `traderStock`,
  `latestPreparationDecisions`, `hubResidents`, full `stats`, settlement
  subobjects and an owner-private raid projection.
- `raid` contains locations, players, opportunities, robot, hazards,
  encounters, threads and inventory.
- Main types those fields in `App.vue` but does not pass most of them to a
  rendered component.
- Private action history and settlement facts still arrive through paged
  Comms; the receipt display is a stateful client render, not missing journal
  data.

## 8. Screenshot evidence

### 8.1 Current main - Home

| Width | Handler | Diary | Raider | Gear | Records |
|---|---|---|---|---|---|
| 1280 | ![Handler](screenshots/ui-audit-1/main-home-desktop-handler.png) | ![Diary](screenshots/ui-audit-1/main-home-desktop-diary.png) | ![Raider](screenshots/ui-audit-1/main-home-desktop-raider.png) | ![Gear](screenshots/ui-audit-1/main-home-desktop-gear.png) | ![Records](screenshots/ui-audit-1/main-home-desktop-records.png) |
| 390 | ![Handler](screenshots/ui-audit-1/main-home-mobile-handler.png) | ![Diary](screenshots/ui-audit-1/main-home-mobile-diary.png) | ![Raider](screenshots/ui-audit-1/main-home-mobile-raider.png) | ![Gear](screenshots/ui-audit-1/main-home-mobile-gear.png) | ![Records](screenshots/ui-audit-1/main-home-mobile-records.png) |

### 8.2 Current main - in raid

| Width | Handler | Diary | Raider | Gear | Records |
|---|---|---|---|---|---|
| 1280 | ![Handler](screenshots/ui-audit-1/main-raid-desktop-handler.png) | ![Diary](screenshots/ui-audit-1/main-raid-desktop-diary.png) | ![Raider](screenshots/ui-audit-1/main-raid-desktop-raider.png) | ![Gear](screenshots/ui-audit-1/main-raid-desktop-gear.png) | ![Records](screenshots/ui-audit-1/main-raid-desktop-records.png) |
| 390 | ![Handler](screenshots/ui-audit-1/main-raid-mobile-handler.png) | ![Diary](screenshots/ui-audit-1/main-raid-mobile-diary.png) | ![Raider](screenshots/ui-audit-1/main-raid-mobile-raider.png) | ![Gear](screenshots/ui-audit-1/main-raid-mobile-gear.png) | ![Records](screenshots/ui-audit-1/main-raid-mobile-records.png) |

### 8.3 BASELINE - Home and in raid

BASELINE desktop had no tab navigation, so all sections are visible in one
capture:

- [BASELINE Home desktop, all panels](screenshots/ui-audit-1/baseline-home-desktop-all-panels.png)
- [BASELINE in-raid desktop, all panels](screenshots/ui-audit-1/baseline-raid-desktop-all-panels.png)

BASELINE 390 px Home:

| Hub | Raider | Comms | Signal | Stash |
|---|---|---|---|---|
| ![Hub](screenshots/ui-audit-1/baseline-home-mobile-hub.png) | ![Raider](screenshots/ui-audit-1/baseline-home-mobile-raider.png) | ![Comms](screenshots/ui-audit-1/baseline-home-mobile-comms.png) | ![Signal](screenshots/ui-audit-1/baseline-home-mobile-signal.png) | ![Stash](screenshots/ui-audit-1/baseline-home-mobile-stash.png) |

BASELINE 390 px in raid:

| Hub | Raider | Comms | Signal | Stash |
|---|---|---|---|---|
| ![Hub](screenshots/ui-audit-1/baseline-raid-mobile-hub.png) | ![Raider](screenshots/ui-audit-1/baseline-raid-mobile-raider.png) | ![Comms](screenshots/ui-audit-1/baseline-raid-mobile-comms.png) | ![Signal](screenshots/ui-audit-1/baseline-raid-mobile-signal.png) | ![Stash](screenshots/ui-audit-1/baseline-raid-mobile-stash.png) |

### 8.4 Sign-in/account entry

| Revision | 1280 | 390 |
|---|---|---|
| BASELINE | ![BASELINE sign-in](screenshots/ui-audit-1/baseline-signin-desktop.png) | ![BASELINE sign-in](screenshots/ui-audit-1/baseline-signin-mobile.png) |
| Main | ![Main sign-in](screenshots/ui-audit-1/main-signin-desktop.png) | ![Main sign-in](screenshots/ui-audit-1/main-signin-mobile.png) |

### 8.5 Regression close-ups

- Home stale Condition:
  [main](screenshots/ui-audit-1/closeup-main-stale-home-condition.png)
- Home stale Nearby Raider:
  [main](screenshots/ui-audit-1/closeup-main-stale-home-nearby.png)
- Records at 390 px (not blank):
  [main](screenshots/ui-audit-1/closeup-main-mobile-records.png)
- Shared Raiders:
  [BASELINE](screenshots/ui-audit-1/closeup-baseline-shared-raiders.png) /
  [main remaining card](screenshots/ui-audit-1/closeup-main-world-content-lost.png)
- Shared map/opportunities:
  [BASELINE](screenshots/ui-audit-1/closeup-baseline-shared-map-opportunities.png)
- In-raid vitals/world state:
  [BASELINE](screenshots/ui-audit-1/closeup-baseline-vitals-world-state.png) /
  [main retained loadout](screenshots/ui-audit-1/closeup-main-loadout-retained.png)
- Backpack/Pocket:
  [BASELINE](screenshots/ui-audit-1/closeup-baseline-backpack-pocket.png)
- Handler actions:
  [BASELINE](screenshots/ui-audit-1/closeup-baseline-handler-actions.png) /
  [main](screenshots/ui-audit-1/closeup-main-handler-actions.png)
- Preparation/trader stock:
  [BASELINE](screenshots/ui-audit-1/closeup-baseline-preparation-trader.png)
- Stash/Appraise:
  [BASELINE](screenshots/ui-audit-1/closeup-baseline-stash-appraisal.png)
- Simplified Gear:
  [main](screenshots/ui-audit-1/closeup-main-gear-simplified.png)
- Settlement:
  [BASELINE](screenshots/ui-audit-1/closeup-baseline-settlement-detail.png)
- Career stats:
  [BASELINE](screenshots/ui-audit-1/closeup-baseline-career-stats.png)
- Encounter receipt:
  [BASELINE](screenshots/ui-audit-1/closeup-baseline-encounter-receipt.png)
- Mobile Diary settlement wrapping defect:
  [main](screenshots/ui-audit-1/closeup-main-mobile-diary-settlement-broken.png)

## 9. Verification

Documentation-only validation performed:

- `main` and BASELINE clean worktrees were both used; FIX-1 dirty source files
  were not touched.
- Seeded BASELINE/main Home outcomes and active raid identity matched.
- All 54 screenshots exist under
  `docs/screenshots/ui-audit-1/`.
- 390 px and 1280 px active-tab measurements were non-empty for all five
  current tabs.
- No horizontal overflow was measured at either current-main width.
- The 390 px Diary settlement nested-list defect is visible in a dedicated
  close-up and classified as B-1; it is separate from horizontal overflow.
- The forbidden UX-2 field list was checked against normal player controls.
- No gameplay, rules, tests, config or application source was changed by this
  slice.
- Raw payload snapshots and a rerunnable browser harness remain in session
  storage rather than the repository. Same-world facts, dimensions and
  screenshots are reported evidence; making them independently rerunnable is
  the UI-FIX-6 proposal.
- `git diff --check` passed for all UI-AUDIT-1 documents and all 54 linked
  screenshots resolved. The changed-set verifier also passed whitespace and
  the web production build. Its server-test phase did not run to completion
  because a pre-existing `testhost` process from the parallel shared
  environment held the test DLL open; that is not a UI-AUDIT-1 test failure.

## 10. Reviewer handoff

Required read-only review result: **PASS WITH CAVEATS.**

The reviewer confirmed:

- the product-contract and documents-only scope;
- D-1/D-2 as presentation-truth failures;
- the UX-2 section 1.8 removals;
- the main LOST/MOVED classification and FIX-1 overlap;
- B-1 as an additional 390 px BROKEN case.

The caveats applied in this revision are the missing authoritative Home
Condition source, the mobile Diary nested-list defect, the live
SignalR/mobile verification limit, the FIX-1 sequencing update and the
non-rerunnable-in-repo fixture limitation.

## 11. Live checks still needed

1. Reproduce the reported blank Records tab in the currently deployed/live
   bundle at 390 px, including an old client cache and a freshly loaded client.
2. Verify SignalR `SnapshotChanged`, reconnect and journal cursor sync on the
   real deployed server; the screenshot harness used REST polling, not a real
   SignalR transport.
3. Verify Home Condition and Nearby behavior with a freshly KOd Raider in the
   live account state after a real return, not only the deterministic fixture.
4. Check Microsoft identity sign-in, age, recovery, capacity and account action
   states; only Development sign-in was rendered in the local capture.
5. Re-run after FIX-1 because it is changing the Now strip, Diary/encounter
   presentation, shared presence and admission-related files audited here.
6. Repeat Records on Safari/iOS or the exact device where "nothing on mobile"
   was observed if the locally rendered 390 px case remains healthy.
