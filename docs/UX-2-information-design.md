# UX-2 - Information design for the Handler console

**Status:** design only, stopped for designer review. No application code,
gameplay, API, rules, settlement, identity or persistence behavior is changed.
Design target: the UX-1 five-tab shell after its merge on `main`.

## Open questions

| Question | Recommendation | Why |
|---|---|---|
| Are the five tab names final? | **Keep `Handler`, `Diary`, `Raider`, `Gear`, `Records`.** | They are short, action-oriented and already established by UX-1. |
| Are Diary and authoritative events the same stream? | **No. Use coordinated streams inside the Diary tab: `Diary` for ambient/personality and `Activities & Events` for committed progress/results.** | The server already owns both; material Diary summaries may link to an authoritative event without replacing it. |
| What does the top bar call the Raider's health resource? | **`Condition`**, with a bar and a short state word. | It avoids pretending the UI is a shooter HUD and supports jokes without hiding urgency. |
| What is the player-facing currency name? | **`Credits`**, abbreviated `cr`, everywhere. | “Coins,” “scrap,” and “value” currently describe the same or overlapping ideas. |
| Should technical Details exist in the normal player UI? | **No. Keep a separate Development diagnostic mode only.** | The reference requirement is “nothing technical”; source IDs, DTO names, cursor data, enums and model status do not serve a player question. |
| Should the current Raider display a level now? | **No. Hide level/progression until the server supplies real data.** | A progress bar for “not tracked” creates false expectation. |
| Should callsign/quirk/motto be invented on the client? | **No. Use trait-only copy until authored fields exist.** | Client invention would drift across reconnects and imply unsupported Raider identity. |
| How are “rare” diary moments identified? | **Prefer catalog rarity; temporarily use a reviewed event/display classification, never drop chance.** | A 150-credit item can be ordinary; no UI may expose unrevealed RNG logic. |
| Which trend window should Records use? | **Last 10 settled raids, compared with the previous 10.** | It is short enough to matter and long enough to smooth one lucky raid. |
| How should time be shown? | **Relative for recent events (`4 min ago`), clock time only for an actual diary timestamp.** | Actionable times should be glanceable without timezone or server-time explanation. |
| Does UX-2 authorize new gameplay decisions? | **No.** Help, labels and summaries only describe existing committed behavior. | Prevents presentation prose from quietly adding a rule. |
| What person should Diary prose use? | **Designer decision: first person from the Raider.** The earlier `The Raider…` examples are placeholders. | VOICE-1 owns the shared template and future narrator voice. |
| Do Diary category labels appear as text prefixes? | **Designer decision: no.** `Handler:`, `Found:`, `Danger:` and outcome prefixes are forbidden. | Category is carried by semantic icon, weight and accent bar. |
| Where does the end-of-raid card appear? | **Designer decision: inline at the settled point in the newest-first Diary, never pinned above it.** | The card remains tied to the event it summarizes. |
| What is the player's Condition maximum? | **Designer decision: use the real `40` maximum.** | The server's Raider maximum is 40, not 100. |
| Which glossary governs templates? | **Designer decision: use section 4.1.** In particular, `Credits (cr)`, `Condition`, `Backpack`, `Stash`, `Knocked out`, `Extraction` and `A.R.C. unit`. | One name per concept keeps UI, templates and the future narrator consistent. |
| Are settlement funny lines part of VOICE-1? | **Designer decision: yes.** Keep at least 12 factual first-person variants for Extraction and 12 for Knocked out. | The lines populate the approved `funnyLineId` presentation gap without adding rules. |

## 1. Current information audit

**Verdicts**

- **KEEP** — answers a tab question, is already understandable and truthful.
- **REWORD** — useful, but the label or form is internal/unclear.
- **MERGE** — useful duplicate; combine with a more prominent instance.
- **MOVE TO DETAILS** — useful rarely, not in the main reading flow; “Details”
  means player-facing explanation, not raw DTO/debug data.
- **REMOVE** — not for the player, hidden-state risk, false precision, roadmap
  text or unjustified duplicate.

### 1.1 System, account and header chrome

| Current or received information | Appears / use | Understandable now? | Verdict | UX-2 direction |
|---|---|---|---|---|
| Service name, environment, runtime label | Main header | Partly; `Development`, `Production`, persistence mode are operational. | **MOVE TO DETAILS** | Player sees only the connection state; runtime/environment stays in an operator/debug view. |
| Rules version, raid revision, state-persistence name, live cap, gameplay mode | Header, health response, raid eyebrow | No. | **REMOVE** | Never show to normal players. Keep for support diagnostics. |
| Narrator generator, available mode, fallback/model status | Development header and Details | No. | **REMOVE** from player view | An accepted aside is story; model provenance is not player content. |
| Connection/transport (`Disconnected`, polling, reconnecting, connected) | Header status | Partly. | **KEEP / REWORD** | Use `Live`, `Reconnecting…`, `Polling`, `Offline`. Add a short reason only after failure. |
| Account ID | Gameplay heading; identity-only page | No. | **MOVE TO DETAILS** | Keep only in account/settings support context, never in the main play flow. |
| Pause/resume future duty, sign out, revoke all, delete account | Header actions | Yes, but mixed with moment-to-moment play. | **MOVE TO DETAILS** | Put in an account menu. Duty is a Raider lifecycle action and may stay on Handler. |
| Server, catalog, auth, command and connection errors | Inline `error`/notices | Mixed. | **REWORD** | Plain-language headline, retry where useful, preserve exact error only in support/debug copy. |
| Age gate, provider sign-in, capacity full, invite-only, account recovery | Sign-in surface | Mostly. | **KEEP / REWORD** | This is a separate identity screen, outside the five gameplay tabs. |

### 1.2 Pinned bar and Now

| Field / current shape | Current problem | Verdict | Proposed player form |
|---|---|---|---|
| `myHealth / myMaxHealth` | Raw ratio lacks a qualitative state and is easy to miss. | **KEEP / REWORD** | `Condition 28/40` + colored bar + `Wobbly`. |
| `signalCurrent / signalMax` | Clear as budget, but regeneration only appears elsewhere. | **KEEP** | `Signal 6/9` + `1 per hour`. |
| Backpack item count, often derived from previous haul | Must be current raid only; `/ 6` capacity is currently an assumed presentation cap. | **KEEP / VERIFY** | `Backpack 3/6 items` after a real capacity contract exists; otherwise `3 items / 420 cr`. |
| Credits / spendable coins | “Coins,” “credits,” “scrap” and “value” are inconsistent. | **REWORD / MERGE** | `Credits 1,240 cr`; use credits for liquid currency only. |
| Current thread summary/title/location | Varies between authored and presentation strings. | **KEEP / REWORD** | One complete sentence in present tense, no `[DRAFT]` or `[PRESENTATION]`. |
| Thread progress percentage | Current source may be server ticks, phase duration or home-stay elapsed. | **KEEP / LABEL** | Show `bar + phase name + time left`; specify what the bar measures each phase. |
| Ends-in, next-activity and home-stay seconds | Raw seconds and server-time phrasing. | **REWORD** | `About 4 min left`, `Ready in 2 min`; exact timestamps only in a detail/help context. |

### 1.3 Handler

| Current or received information | Understandable? | Verdict |
|---|---|---|
| Duty enabled/paused; at-home/hanging-out status | Mostly. | **REWORD** |
| Ready Up and cost; can-ready flag | Yes, but 10-minute stay/pulse wording is technical. | **KEEP / REWORD** |
| Home availability/server timestamp; queue/admission pulse | Not without rules knowledge. | **MOVE TO DETAILS**; the primary label says `Ready for another attempt in 4 min`. |
| Hub resident roster and status | Recognizable, but debug identity/slot can leak. | **MERGE** into a small `Elsewhere in Desperanza` line only if useful. |
| Current Hub errand and exact latest preparation decisions | Useful story, but every desk and timer is too much. | **MERGE**; show current errand in Now, details in Raider/Gear history. |
| Signal budget/regeneration | Yes, after explanation. | **KEEP** |
| Calm, Pressure, Call Extract, Depart, Spend, Save | Effects exist, but current copy names internal variables and exact modifiers. | **KEEP / REWORD** |
| Pending economy nudge, request feedback, failure reasons | Necessary, currently shown in different states. | **KEEP / NORMALIZE** |
| Disabled home buttons for field-only actions | Confusing when the button cannot become available on that screen. | **REMOVE** from home state; replace with a one-line `Field actions open during a raid`. |
| `Greed`, `Mood`, exact modifier points, resilience, “non-blocking,” raw request outcomes | Technical and potentially gamable. | **MOVE TO DETAILS / REMOVE** |
| Economy nudge reserve shift and pending/rejected outcome | Helpful only as result, not a stat calculator. | **REWORD**: `Spend is queued for the next shopping decision.` |

### 1.4 Diary

| Current or received information | Understandable? | Verdict |
|---|---|---|
| Newest-first visible diary, local time and in-world text | Yes. | **KEEP** |
| Routine event lines, travel, activity, personality, loot, fights, KO, extraction | Mixed; some internal mechanics are sentence content. | **REWORD / CATEGORIZE** |
| `channel`, `kind`, source event ID, raid ID, sequence, thread ID, opportunity ID | No; raw implementation provenance. | **REMOVE** from player UI. |
| Narration source/status/reason (`CanonFallback`, `Pending`, `Ready`, `Expired`, etc.) | No. | **REMOVE**; accepted prose appears as prose, nothing else. |
| Accepted generated flavor/aside | Useful as story. | **KEEP / MERGE** into the diary sentence when accepted; never label model provenance. |
| `FactsText` versus text, technical journal, transport/model status | No. | **MOVE TO DETAILS** only in a hidden Development diagnostic, not normal player UI. |
| Jump-to-newest and unread dot | Yes. | **KEEP / REWORD** to `New entry — jump to latest`. |
| Snapshot-reset/sync states | New, technical if overexplained. | **KEEP / REWORD**: `Caught up with the Diary`, `Retry Diary sync`. |
| Mission/end-of-raid summary | Exists separately in Records, not in Diary. | **ADD** as one compact committed summary card. |

### 1.5 Raider

| Current or received information | Understandable? | Verdict |
|---|---|---|
| Name, primary trait | Yes. | **KEEP** |
| `PlayerId`, slot, account ID, world identity | No. | **REMOVE** from this screen. |
| Current goal and level/progress placeholder | Goal may be useful but not currently meaningful; level is absent. | **REWORD / HIDE until real.** |
| Health/shield condition and activity in raid | Yes, but duplicated and over-detailed. | **KEEP / MERGE** into one condition card. |
| Total raids, extractions, KOs, “credits earned” | Understandable core stats. | **KEEP / REWORD**; use `Knocked out`, not `KOs`. |
| Greed, Mood, Resilience, extract chance, appetite, exposure | Internal modifiers/hidden future behavior. | **REMOVE** from normal view. |
| Raw condition/danger, hazard location/time/raw damage | Need-to-know danger is useful; raw values are not. | **REWORD** (UI-FIX-2, words only): `Market is hazardous soon`. No minutes, no countdown, no damage numbers. |
| Shared-world player list, exact location/activity/timers | Useful with real participants; raw IDs and “actual Raider” copy are not. | **KEEP / REWORD** |
| Location graph/neighbors/opportunity status/participants | Useful, but reads like a map debugger. | **MERGE** into `Around me` with plain labels (UI-FIX-2: the Raider tab card, plus a compact Now-strip line during raids). |
| Robot health, participant IDs, round timing | Fight state can be useful; IDs and revision/rules state are not. | **KEEP outcome/progress / MOVE exact facts to Details.** |

### 1.6 Gear

| Current or received information | Understandable? | Verdict |
|---|---|---|
| Equipped weapon name, rarity, damage range, multiplier, durability, repair cost | Name/durability yes; multiplier and catalog notions no. | **KEEP / REWORD**; damage range belongs in item Details, not glance card. |
| Shield tier/color/charge/mitigation/durability | Many numbers repeat the same condition idea. | **MERGE** into shield condition card with words + bar. |
| Owned weapons count/list and duplicate detail | Useful but dense. | **MERGE**; one active card plus compact owned list. |
| Supply stock, staged count/limit/category/effect amounts | Useful, but medical/recharger abbreviations and exact limits need a label. | **KEEP / REWORD** |
| Trader stock cycle, unit prices, quantities, sold-out states | Relevant only at Home. | **KEEP / MOVE timing/details to Details** |
| Latest preparation decisions, exact timestamps, raw reason | Useful history, but reads like a transaction ledger. | **MERGE** into `What the Raider did in Desperanza` with 2-3 concise lines. |
| Stash count/capacity/value, coin balance, group quantities, unit/total price | Core and useful. | **KEEP / REWORD** |
| “Persistent repository,” “read only,” “in-memory session,” server-reset caveat | Engineering text and contradictory persistence labels. | **REMOVE / REPLACE** with one plain account-data note if needed. |
| Backpack item count/value, item flavor, item ID, Pocket/Appraise buttons | Core items yes; IDs and internal labels no. | **KEEP / REMOVE IDs / clarify actions** |
| Secret pocket status and item | Recognizable joke and meaningful ownership exception. | **KEEP / REWORD**; show it as `One-pocket insurance`, with no terminal-failure jargon. |
| Rarity bars/badges and catalog retry error | Color can aid scanning, but rarity labels need a legend and explanation. | **KEEP / ADD HELP** |

### 1.7 Records

| Current or received information | Understandable? | Verdict |
|---|---|---|
| Outcome, cause, loot count/value, loss, protected item | Yes. | **KEEP / MERGE** into one raid summary card. |
| Mission/raid ID, server timestamp, rules/revision | No. | **REMOVE** from player UI. |
| AAR source, generator/archival badge, appraisal source/classification | No. | **REWORD** into optional flavor only. |
| Payoff, auto-sold count/value, credits after, stash units after | Useful summary but repeated. | **MERGE** into `Raid result` with credits delta and wear. |
| Highlights and secured manifest | Useful but duplicates. | **MERGE**; show 2-3 highlights then expandable full manifest. |
| Lifetime/session stats by danger, health, shields, economy | Useful but far too broad for first view. | **MOVE TO DETAILS**; keep headline stats/trends. |
| Raw “scope/since server session” and resets | Important data provenance, but technical. | **REWORD** as `Career records begin when persistence does` or `This device/server session`. |
| Last 10 trends, personal bests, milestones | Not currently available. | **ADD via data gap; do not fake.** |
| Leaderboard | Not implemented. | **RESERVE SPACE ONLY**; show `Later` as design territory, not current feature. |

### 1.8 Fields received but not justified in normal player UX

These are present in the current DTO/API audit and should stay out of the
default five tabs: `Slot`, `PlayerId`, `RaidId`, `Revision`, `RulesVersion`,
`ServerTime`, `Sequence`, `SourceEventId`, `ParticipantIds`, item/weapon
instance IDs, `OpportunityId`, `ThreadId`, `Channel`, `Kind`, cursor data,
retention-floor sequence, `FactsText`, enum state names, narrative source/status
and failure reasons, exact greed/mood/resilience, exact extraction chance,
exposure, appetite, raw hazard damage, and contest scores/factors.

They may remain in Development diagnostics for authorized debugging. They are
not harmless “more information”: precise modifiers and probabilities could
reveal hidden resolution state and change Handler decisions beyond the frozen
game contract.

#### 1.8a Amendment (UI-FIX-2, designer-approved 2026-12-14): the raid deadline

`deadlineAt` was an intentional omission (UI-AUDIT-1 row "World deadline/
exposure", class `I`). The designer approved showing it as a **parody nuke**.
Everything else in 1.8 is unchanged; **exposure stays forbidden**.

- **Lore.** The raid end timer is an incoming nuke that clears everything still
  deployed. A.R.C. treats it as scheduling, not as a threat. Player-facing copy
  never uses the real game's terms and never states a number.
- **Name.** The designer pick is still open (`[DESIGNER PICK]`). The marker is a
  placeholder for review only and is **never rendered**. Lines and the card say
  "the siren", "the warheads" and "Raid deadline". Candidates for the pick:
  *Final Notice*, *The Closing Bell*, *Scheduled Sky Audit*, *The Courtesy
  Flash*, *Termination of Tenancy*.
- **Surface.** One server-derived `deadlineStage` object: a stage **label** and
  a bar. It carries no seconds, no timestamp and no exposure.

| Stage | Label | Starts at (elapsed) |
|---:|---|---|
| 0 | Sky clear | raid start |
| 1 | Siren testing | 720 s (about 55%) |
| 2 | Warheads warming | 990 s (75%) |
| 3 | Inbound | 1140 s (about 86%), until the deadline |

- The bar is the elapsed share of the raid, quantized to 5% steps.
- Stage times are **experimental presentation thresholds**, not gameplay rules.
  They are multiples of the 30 s decision interval, so each crossing falls on a
  simulation iteration. Inbound begins at the same 180 s mark as the existing
  extraction "urgent" margin.
- **Limit of "no exact seconds".** Stage boundaries and bar steps are public,
  so a determined client could recover elapsed time to within about 66 s (one
  5% bar step of the 1,320 s raid), which is finer than "within a stage". The
  amendment forbids *displaying* seconds and *sending* the deadline timestamp or
  exposure; it does not claim the stage or the bar hides elapsed time. If the
  designer wants the bar to hide more, it can be coarsened to the stage
  boundaries or to 25% steps without touching the simulation (open decision in
  the UI-FIX-2 report). Development
  diagnostics still show the `WorldCondition` fact that carries the close time,
  which Production strips.
- **Diary.** At most one beat per Raider per stage crossing (stages 1-3). The
  Inbound beat uses the Fast lane. When the deadline lands on a Raider who is
  still deployed, the existing `DeadlineExpired` event carries one extra line; no
  extra beat is added.
- **Hazard warnings** are words only: where, and "hazardous soon". Never raw
  damage and never a countdown.

### 1.9 Current response contracts, summarized

This is the audit boundary used above; it is intentionally grouped by player
question instead of copying DTO syntax into the proposal.

| Response contract | Current information received | Player-facing treatment |
|---|---|---|
| `HandlerProjection` | Duty/status/home timing, current raid, last haul/summary, journal, credits, stash, gear, stock, Signal, trait, prep decisions, residents, stats, shield, current thread, pending nudge, technical journal | Identity and owned committed state are eligible; technical journal, IDs and raw modifier fields are not. |
| `RaidProjection` | Raid lifecycle/time, players, map/opportunities, condition/danger, robot, owner-private condition/gear/inventory, hidden-world modifiers, hazards, encounters, recent/current threads | Show committed situation and resolved outcomes. Hide exact extraction chance, appetite, exposure, greed/mood/resilience and contest factors. |
| `HandlerJournalEntryView` / `PagedCommsResponse` | Event text/time, category data, item/health/damage values, IDs/source metadata, narrative metadata, cursor/snapshot reset | Render text/time and committed consequence. Remove all IDs, enums and provenance from normal UI. |
| Equipment / catalog / stock / shield views | Names, prices, rarity, quantities, durability, repair values, damage range, supply effects, shield charge/mitigation | Use names, stock state, condition, simple factual value. Detailed numbers may live in item/gear explanation, not top-level scanning. |
| Raider stats | Scope, totals, danger splits, healing/combat/social/loot/economy/shield aggregates | Show headline career stats and trends. Move dense tables and per-danger detail to Records Details. |
| Action responses | command ID, type, success, message, remaining Signal, outcome | Do not show command ID/type. Show plain accepted/applied/rejected/expired state and remaining Signal. |
| Auth session and `/health` | Account/session state, gameplay access/mode, environment, persistence, service/rules/version/cap | Identity-only and operator screens may use it. Normal players do not see environment, rules, persistence or cap internals. |
| `/api/dev/status` narration status | Rules/narration versions, generator availability/mode | Development diagnostics only; accepted narration is presented without provenance. |

## 2. The question each screen answers

| Surface | One-sentence question |
|---|---|
| Pinned top bar | **“How is my Raider doing right now, at a glance?”** |
| Now strip | **“What is my Raider doing, and how far through that phase are they?”** |
| Handler | **“What can I do right now, and why is anything unavailable?”** |
| Diary | **“What did the Raider say, and which committed events matter?”** |
| Raider | **“Who is this Raider, what are they trying to do, and how has that Raider behaved over time?”** |
| Gear | **“What are they carrying, what condition is it in, and what made it home?”** |
| Records | **“What is worth remembering, and is the Raider getting better?”** |

Anything that does not serve its screen's question is moved, combined or
removed.

## 3. Screen specifications

### 3.1 Pinned top bar

| Order | Label | Value format | Example | Why |
|---:|---|---|---|---|
| 1 | Condition | `number / max` + state word + bar | `28/40 · Wobbly` | Primary consequence and survival state. |
| 2 | Signal | `current / cap` + `regen` on expand/help | `6/9 · +1 in 42 min` | Spendable Handler budget. |
| 3 | Backpack | `items / capacity` + compact value | `3/6 · 420 cr at risk` | The current raid's stakes, never the previous haul. |
| 4 | Credits | integer with separators | `1,240 cr` | Liquid spending power without exposing balance internals. |

Rules:

- Keep the labels visible; never use icon-only stats.
- The bar is the visual primary; the number resolves ambiguity.
- At 390px, each stat gets a minimum 44px touch area if tappable for help.
- Streak/trend arrows do not belong in the pinned bar.

### 3.2 Now strip

**Base format**

> **Now** · `[one-line sentence]`  
> `[bar] [phase] · 4 min left`

| Phase | Wording pattern | Progress bar meaning |
|---|---|---|
| Desperanza errands | `I am [activity] at [place].` | Elapsed current Desperanza errand / expected errand duration. |
| Ready / waiting | `Packed, stamped, and waiting for the next departure.` | Readiness wait until next eligible admission; label it `Admission in…`, not “pulse.” |
| Pod / entry tunnel | `Riding the Tube Routes toward [destination].` | Pod trip elapsed. |
| Travel | `Heading from [location] to [destination].` | Current travel elapsed. |
| Search/activity | `[Verb-ing] at [place]; the bag is still a bag.` | Current search/activity elapsed. |
| Robot fight | `Dealing with [robot].` | Fight rounds resolved / expected round cap; do not show a false time. |
| Packing/recovery | `Packing [place] / catching their breath at [place].` | Current packing/recovery duration. |
| Calling/awaiting extraction | `Waiting for the service elevator to arrive.` | Call-to-vehicle arrival or boarding window. |
| Extracting/boarding | `Boarding for Desperanza.` | Current extraction phase. |
| Downed | `Down, but the medbay plan is still running.` | Recovery window remaining; no hidden success chance. |
| KO/settled | `Back in Desperanza; the result is in Records.` | Settlement transition, then clear to Home activity. |

Never expose “ETA 38s,” raw tick counts, “server time,” or a generic percentage
without naming the phase.

### 3.3 Handler tab

Screen question: **What can I do right now, and why is anything unavailable?**

| Order | Element | Label / value / in-world description | Availability wording | Raider response |
|---:|---|---|---|---|
| 1 | Current Signal card | `Signal 6/9` · `+1 per hour` | Always. | None; it is the spendable budget. |
| 2 | Ready Up | `Ready Up · 2 Signal` — `Skip the remaining Desperanza errands and rejoin the departure line.` | `Not enough Signal — 1 regenerates per hour.`; `Already queued.`; `Only available at Desperanza.` | Raider stops the current visit and prepares to leave. |
| 3 | Calm | `Calm · 1 Signal` — `Tell the Raider that survival is also a kind of haul.` | `Field action only.`; `Not enough Signal.`; `A previous Signal is still resolving.` | Raider becomes more willing to leave and less excited by extra loot. |
| 4 | Pressure | `Pressure · 1 Signal` — `Remind the Raider that the backpack has unused space.` | Same availability classes as Calm. | Raider becomes more willing to push for another worthwhile find. |
| 5 | Call Extract | `Call Extract · 3 Signal` — `Send a vehicle request and protect the haul already in hand.` | `Not enough Signal.`; `Extraction already requested.`; `Vehicle is here.` | Raider interrupts the current activity and heads to the extraction platform. |
| 6 | Board Now | `Board · 0 Signal` — `The vehicle is here; make the long goodbye shorter.` | Visible only while boarding is legal. | Raider boards instead of waiting for the automatic departure. |
| 7 | Spend | `Spend · 3 Signal` — `Nudge the next economy decision toward useful gear.` | `Not enough Signal.`; `A Spend/Save nudge is already queued.`; `Field or Hub only.` | On the next autonomous economy decision, the Raider considers less cash reserve. |
| 8 | Save | `Save · 3 Signal` — `Ask the Raider to keep the next wallet shut a little longer.` | Same as Spend. | On the next autonomous economy decision, the Raider protects more reserve. |

Availability rules:

- Disabled controls include the reason in text; do not rely on button opacity.
- Do not show field-only actions as dead buttons at Home; show a one-line
  `Field Signals appear when the Raider deploys`.
- Action responses are factual: accepted, rejected with reason, applied, or
  expired/refunded. Never imply Calm/Pressure/Extract guarantees an outcome.

### 3.4 Diary tab

Ordered elements:

1. **Diary header** — `Diary` + compact Details menu.
2. **View switch** — `Diary` and `Activities & Events`. `Diary` is the default;
   `Activities & Events` owns current/recent authoritative progress and
   outcomes.
3. **Sync/reconnect notice** only when needed — `Catching up…`, `Diary refreshed
   from the latest snapshot`, or `Diary could not sync — Retry`.
4. **Priority legend** hidden behind `What do the marks mean?`
5. **Newest-first entries** — timestamp, semantic icon and text; no textual
   category prefix.
6. **End-of-raid summary card** — inserted at the settled result, not as a
   normal chat line.

Entry hierarchy:

| Type | Mark | Visual treatment | Example |
|---|---|---|---|
| Routine | none / small dot | Neutral text. | `I checked my footing at Market. Nothing volunteered to help.` |
| Loot | `◆` amber | Name and value in stronger weight. | `I found a Half-Full Battery. The Pawn Desk can argue with the value.` |
| Rare loot | `★` yellow + rare border | One-line special find. | `I recovered an Overcharged Energy Core. It is already taking credit.` |
| Handler | `↗` blue | Left accent. | `The Handler called Extraction. I started leaving before the Backpack formed a committee.` |
| Danger | `!` coral | No flashing animation. | `An A.R.C. unit joined the argument without booking a meeting.` |
| Extraction | `→` teal | Strong outcome line. | `I extracted. The Backpack won this round.` |
| KO | `×` red | Heavier label and one-line cause. | `Apology Weather Knocked me out. Medbay recovered the rest.` |
| Settlement | `▣` violet | Compact card. | `Raid complete · +740 cr · 3 items secured · Tea Kettle -1 condition.` |

Priority moments are differentiated by **semantic icon + weight + restrained
accent**, never color alone.

End-of-raid card fields:

| Field | Example | Note |
|---|---|---|
| Outcome | `Extracted` / `Knocked out` | Strongest line. |
| Loot highlight | `Energy Core + a surprisingly useful Left Boot` | 1-2 items only. |
| Credits | `+740 cr` / `-0 cr` / `0 cr` | Net settlement delta, not backpack value. |
| Wear | `Tea Kettle -1 durability` / `Courtesy Bubble lost` | Only committed settlement changes. |
| Funny line | `I extracted before the paperwork finished objecting.` | One joke; it must not invent events. |
| Details link | `See full raid result` | Opens Records, not technical event IDs. |

### 3.5 Raider tab

| Order | Element | Label/value/example | Why |
|---:|---|---|---|
| 1 | Identity block | `Mira "Refund" Malone` · `Cautious` | Recognizable owner-private identity. |
| 2 | Callsign badge | `Refund` | Only if a durable callsign field exists. |
| 3 | Quirk line | `Counts exits twice, trusts maps once.` | One short authored identity line. |
| 4 | Motto | `“A useful haul is the one that gets home.”` | Parody personality, not a gameplay stat. |
| 5 | Current goal | `Bring home a profitable haul without breaking the shield.` | Existing committed phase may be described; do not imply a hidden chosen goal. |
| 6 | Goal progress | `Current raid · 62% of the extraction plan` or `Desperanza errands · 2/4 stops` | A server-defined presentation phase, not RNG prediction. |
| 7 | Lifetime headline | `27 raids · 19 extracted · 8 knocked out · 12.4k cr earned` | Core career answer. |
| 8 | Recent trend | `Extraction, last 10 raids: 70% ↑ 12 pts` | Requires durable settled-raid history. |
| 9 | Shield/condition note | `Condition 28/40 · Reasonable Bubble holding` | Quick current state before the world detail. |
| 10 | Nearby Raiders/world | `2 Raiders · Roomba Prime at Service Depot` | Real, same-world participants only. |

Stat labels use plain language:

- `Raids`
- `Extracted`
- `Knocked out`
- `Credits earned`
- `Best haul`
- `A.R.C. units defeated`
- `Supplies used`
- `Weapons/shields lost`

Trend arrows:

- `↑` for improvement, `↓` for decline, `→` for unchanged (delta within a
  defined 2-point band for percentage rates).
- Every arrow has text and a number; color is supplementary.

### 3.6 Gear tab

| Order | Element | Value format/example | Why |
|---:|---|---|---|
| 1 | Equipped weapon slot | `Tea Kettle · Held together by optimism` + `34%` bar | Current primary. |
| 2 | Shield slot | `Courtesy Bubble · Mostly present · 61%` bar | Current protection. |
| 3 | Supplies | `Bandages 2 · Shield cells 1` | What can be used autonomously. |
| 4 | Backpack | `3/6 items · 420 cr at risk` + item cards | Current raid stakes. |
| 5 | Secret Hidden Pocket | `Protected: Left Boot` / `Empty` | One-item exception is meaningful. |
| 6 | Home stash | `84/120 items · 8,640 cr` | Long-term assets. |
| 7 | Owned weapons | Compact cards, equipped state, condition. | What the Raider can use next. |
| 8 | Last errand decision | `Gear Weirdos: repaired the kettle for 0 cr.` | Explains what the Raider autonomously did. |
| 9 | Trader stock | `3 offers · finite until the next cycle` | Context only at Home; no Handler buy controls. |

Condition words:

| Percent | Label |
|---:|---|
| 100-81 | `Suspiciously sound` |
| 80-61 | `Mostly present` |
| 60-41 | `Held together by optimism` |
| 40-21 | `Audibly concerned` |
| 20-1 | `One bad afternoon away` |
| 0 | `Broken, still owned` |

Items use:

- **Name first:** `Tea Kettle`, `Half-Full Battery`, `Left Boot`.
- **Rarity/condition second:** small badge and bar, not a sentence of raw
  catalog values.
- **Humor third:** one flavor line after the factual description.
- **Value last:** `Value 60 cr` or `Worth 60 cr at the Pawn Desk`.

No item instance ID, catalog ID, internal category, cycle index, JSON field or
source revision is player-visible.

### 3.7 Records tab

| Order | Element | Example | Notes |
|---:|---|---|---|
| 1 | Latest raid card | `Extracted · 3 items · +740 cr` | Full debrief in one card. |
| 2 | Career summary | `19/27 extractions · 12.4k cr earned` | Durable history required. |
| 3 | Personal bests | `Best haul 2,180 cr · longest clean streak 4` | Milestones with actual committed records. |
| 4 | Recent trend | `Last 10 extraction rate 70% ↑12 pts` | Comparison baseline stated. |
| 5 | Milestones | `Survived 10 Anxieticks · First Roomba Prime defeat` | Unlocked from committed outcomes only. |
| 6 | Records detail | Tabs/expanders for raids, gear losses, robots, shields. | Details on demand, not a giant raw table. |
| 7 | Leaderboard placeholder | `Leaderboards — later, after fair comparison rules exist.` | No fake ranking. |

Suggested personal bests now:

- best secured-haul value;
- longest extraction streak;
- most A.R.C. units defeated in one raid;
- highest-value item secured;
- most dramatic shield save, only if a factual outcome metric exists.

## 4. Language guide

### 4.1 One name per concept

| Internal/current variants | Player term | Use |
|---|---|---|
| Handler / player | **Handler** | Person making Signal choices. |
| Raider / operative / player identity | **Raider** | Autonomous character. |
| Signal budget | **Signal** | One resource, shown as current/cap. |
| HP / health / chassis | **Condition** | Current survival state. |
| Coins / credits / scrap / spendable coins | **Credits (`cr`)** | Liquid currency only. |
| Item value / loot value / appraisal | **Value** | Estimated/secured item worth; suffix `cr`. |
| Home stash / vault / repository | **Stash** | Raider-owned home inventory. |
| Backpack / bag / carry | **Backpack** | Current raid-only inventory. |
| Extraction / exit / departure | **Extraction** | Successful field exit. `Departure` is the boarding moment. |
| KO / death / terminal failure / knockout | **Knocked out** | Normal gameplay state; avoid literal death claims. |
| A.R.C. / robot / machine | **A.R.C. unit** on first mention, then **unit/robot**. | Always spell `A.R.C.` with periods. |
| Shield tier/color/mitigation | **Shield** + condition; class only as helpful. | Do not expose permille/raw mitigation in primary UI. |
| Durability | **Condition** for gear, but label `Gear condition` in help. | Avoid confusion with Raider Condition. |
| Wear / damage / durability lost | **Wear** | One consistent settlement label. |
| Comms / Handler channel / journal / feed | **Diary** | One feed. |
| Mission / raid run / world | **Raid** | `World` only in multiplayer explanation/help. |
| Primary trait | **Trait** | Identity flavor; exact gameplay weights stay hidden. |
| Mood / greed / resilience / appetite | Do not name directly in main UI. | Use `Risk appetite`, `exit willingness` or the action outcome sentence only. |

### 4.2 Number formatting

- Integers below 1,000: `840`.
- Thousands: `1,240`; one decimal at large scale: `12.4k`.
- Millions: `1.2M`.
- Currency: `+740 cr`, `-45 cr`, never `+740¢` and never “coins earned”
  inside a credits table.
- Percentages: whole values in normal UI: `68%`; use no decimal unless the
  user needs a narrow comparison.
- Deltas: `↑ 12 pts`, `↓ 8 pts`, `→ no change`.
- Condition: `28/40` plus bar and word.
- Relative time:
  - under 60 seconds: `under a minute`;
  - 1-59 minutes: `4 min`;
  - 1-23 hours: `3 hr`;
  - older: `Yesterday`, `2 days ago`, then date.
- Diary timestamps: local `h:mm AM/PM`; use the full date only at day boundary
  or in an archived Record.
- Values unavailable: `—` not `0`; zero is a real committed value.

### 4.3 Tone rules

- Consequence first, joke second.
- One strong joke beat, not a paragraph of office metaphors.
- State what happened, then the Raider's interpretation.
- Do not imply a Handler action guaranteed safety or loot.
- Do not claim hidden intent; a goal is either supplied by the server or clearly
  an optional flavor summary.
- Keep “Raider is an idiot” warmth affectionate; never humiliate the player.

### 4.4 Ten rewrites

| Current/dull string | UX-2 wording |
|---|---|
| `RAIDER STATUS: In Raid` | `In the field` |
| `CAPACITY / PULSE: 200 live / 2 per world / 30s` | Remove from player UI. If needed, `Departure line is busy.` |
| `Home interval complete; ready for another eligible admission in Desperanza.` | `Packed, stamped, and ready for another raid.` |
| `Greed 39 -> 40; Mood 10 -> 10; resilience 5.` | `I became a little more interested in one more find.` |
| `Extraction chance 42%.` | `Leaving is possible, but the backpack remains persuasive.` Do not show the probability. |
| `CORE HEALTH (HP) 40 / 40` | `Condition 40/40 · Fine, allegedly` |
| `No gameplay effects.` in Hub flavor | Remove; if needed: `A harmless Detour.` |
| `ItemAllocated: Shattered Collector Plate, value 35` | `I secured the Shattered Collector Plate. The Pawn Desk already has opinions.` |
| `HandlerSupportAction applied: reserve shifted 20 percentage points.` | `Save took hold at the next economy stop. I guarded the wallet.` |
| `IN-MEMORY SESSION (DURABILITY PLANNED FOR S6)` | Remove from Gear. A plain account-status screen may say `Some historical records are not yet retained.` |
| `Raw technical event log` | `Debug only — not part of the player Diary.` |

## 5. Help system

Every `?` opens a small, plain-language card. No raw formulas or DTO field
names.

| Topic | Help copy |
|---|---|
| Signal | `Signal is your limited radio budget. It regenerates by one per hour and is spent only when the server accepts an action.` |
| Condition | `Condition tracks how much trouble the Raider's body can still accept. Lower condition makes a bad encounter more expensive; it is not the same as gear condition.` |
| Backpack | `Only items currently carried in this raid count here. At a successful extraction they move to the Stash; at a knockout, normal backpack rules apply.` |
| Stash | `The Stash is what made it to Desperanza. If it is full, the Raider may sell lower-value overflow automatically.` |
| Credits | `Credits pay for the Raider's autonomous repairs and supplies. Handler Signals never buy a specific item.` |
| Now progress | `This bar covers the current phase only: the ride, search, fight, packing step or extraction wait shown in the sentence.` |
| Extraction | `Extraction is the committed route home. Calling it spends Signal; it does not guarantee a safe arrival.` |
| Secret Hidden Pocket | `One designated carried item can survive a knockout. It does not duplicate loot on a successful extraction.` |
| Wear | `Wear is gear condition lost from a committed raid event or settlement. A bar at zero means the item is broken, not gone.` |
| Shield | `A shield spends charge to reduce incoming harm and can still lose durability. Charge is refilled on admission; condition is repaired separately by the Raider.` |
| Temptrest | `Temptrest AR is a trader-only weapon. It may be bought by the Raider from available stock; it is not field loot.` |
| Calm | `Calm spends 1 Signal and nudges the Raider toward survival and leaving. It is not a rescue guarantee.` |
| Pressure | `Pressure spends 1 Signal and nudges the Raider toward another valuable find. It can make the remaining risk less sensible.` |
| Call Extract | `Call Extract spends 3 Signal and requests an extraction vehicle. It interrupts only once the server accepts it.` |
| Ready Up | `Ready Up spends 2 Signal in Desperanza and skips the remaining wait without bypassing an eligible admission.` |
| Spend / Save | `Spend and Save affect the next autonomous economy decision only. They change the Raider's reserve preference, never pick an item.` |
| Diary priority marks | `Icons mark consequence, not hidden probability: loot, danger, Handler, extraction, knockout and settlement.` |
| Trends | `Trends compare the last 10 settled raids with the previous 10. A quiet or incomplete window shows — instead of a fake arrow.` |
| Leaderboards | `Leaderboards are reserved for later, after fair grouping and privacy rules are defined.` |

## 6. Visual language

### 6.1 Palette

| Token | Hex | Use | Contrast on `#0B1020` |
|---|---|---|---:|
| `canvas` | `#0B1020` | Page. | — |
| `panel` | `#131B2E` | Cards. | — |
| `panel-2` | `#1A2540` | Raised card / selected. | — |
| `text` | `#F4F6FB` | Primary. | 18.0:1+ |
| `muted` | `#B7C0D8` | Labels and secondary. | 10.0:1+ |
| `line` | `#34415F` | Borders/dividers. | — |
| `action` | `#7CB6FF` | Primary action / live. | 9.2:1+ |
| `good` | `#55D6BE` | Positive committed change. | 10.0:1+ |
| `bad` | `#FF7B87` | Harm, loss, KO. | 8.5:1+ |
| `valuable` | `#FFD166` | Rare/valuable only. | 12.0:1+ |
| `neutral-change` | `#B7C0D8` | No material outcome. | 10.0:1+ |
| `purple` | `#C5A6FF` | Settlement/record accent. | 9.0:1+ |

Rules:

- Red never stands alone; pair `!`, a label or a minus value.
- Green never means “safe”; it means a committed positive/held-state change.
- Yellow is reserved for valuable/rare, not warning.
- Buttons use solid, focus-visible backgrounds; hover is not required for
  meaning.

### 6.2 Type scale

Use a system sans face at 390px; monospace only for very short values if the
existing project wants it, never body copy.

| Role | Mobile | Desktop |
|---|---:|---:|
| Screen title | 28 / 32 | 34 / 40 |
| Card title | 20 / 24 | 22 / 28 |
| Stat value | 20 / 24 | 22 / 26 |
| Body | 16 / 24 | 16 / 24 |
| Secondary | 13 / 19 | 13 / 19 |
| Eyebrow/label | 11 / 16 | 11 / 16 |
| Diary text | 15 / 23 | 16 / 24 |

### 6.3 Icons

Use a single simple line icon family. Suggested meanings:

- Handler: radio/bolt
- Diary: speech mark
- Raider: person/helmet
- Gear: pack/box
- Records: receipt/star
- Loot: diamond
- Rare: star
- Danger/KO: exclamation/cross
- Extraction: arrow-out
- Settlement: receipt
- Help: circled `?`

Do not use platform emoji as the only differentiation; they render
inconsistently and can obscure meaning.

### 6.4 Spacing and accessibility

- Base spacing unit: **8px**.
- Card gaps: 12px; screen sections: 20px.
- Body/card padding: 16px at 390px.
- Minimum tap target: **44 × 44px** for tabs, help, actions and toggles.
- Primary text contrast: at least **4.5:1**; large display text 3:1.
- Keyboard focus: 2px high-contrast outline with 2px offset.
- No information communicated by color alone.
- Motion: no flashing priority events, no continuous pulsing; honor
  `prefers-reduced-motion`.
- Long item names wrap at 390px; action labels never truncate to mystery.
- Keep the fixed bottom bar and leave 88px screen padding for safe-area.

## 7. Static 390px mockups

The static files are viewable directly; no build step or JavaScript is needed:

- [Handler](ux2-mockups/handler.html)
- [Diary](ux2-mockups/diary.html)
- [Raider](ux2-mockups/raider.html)
- [Gear](ux2-mockups/gear.html)
- [Records](ux2-mockups/records.html)

### Captures

Handler, Diary, Raider, Gear and Records mockup captures are archived in
[PR #55](https://github.com/DanJ210/AFK-Raiders-Online/pull/55), with the
original binaries in the
[pre-deletion `55654c6` evidence tree](https://github.com/DanJ210/AFK-Raiders-Online/tree/55654c630bcff73decc2e70420549291e9dfec92/docs/screenshots/ux2-mockups).

## 8. Data gaps

| Need | Suggested DTO addition / source | Type | Privacy/RNG boundary |
|---|---|---|---|
| Callsign, quirk, motto | `ProfileView { callsign, quirkLine, motto }`, authored and durable. | **Presentation/content state** | No simulation effect. |
| Player-facing current goal | `GoalView { label, shortText, phaseProgress, progressLabel }`. | **Presentation projection** | Derived from committed state; do not expose hidden route/loot intent. |
| Consistent phase/progress | `NowView { phase, sentence, progressPermille, progressKind, endsAt }`. | **Presentation-only DTO** | `progressKind` says elapsed phase/time/fight rounds; never “chance of outcome.” |
| Action availability reasons | `ActionAvailabilityView { action, available, reasonCode, reasonText, cost, cooldownEndsAt? }`. | **Projection/read model** | Uses existing legality; any new cooldown is gameplay and requires separate approval. |
| Handler outcome reaction | Add stable `accepted/applied/expired/rejected` display outcome to action journal. | **Presentation of existing receipt** | Preserve once-only command semantics. |
| Diary priority/category | `DiaryDisplay { category, emphasis, rarity? }`. | **Presentation-only mapping** | Derive only after a committed event. Never reveal drop odds. |
| End-of-raid wear/credits delta | `RaidResultView { outcome, creditsDelta, wear[], securedHighlights[], funnyLineId }`. | **Settlement read model** | If values already exist, project them; otherwise requires approved settlement aggregation, not new rules. |
| Last 10 trend series | `TrendView { window, currentRate, priorRate, delta }`; settled raid history. | **New durable history query** | Owner-private, committed outcomes only. |
| Personal bests/milestones | `RecordView[]` with threshold and achieved raid ID/time. | **New read model / milestone definitions** | Does not change mechanics; rules for milestone eligibility need designer approval. |
| Catalog rarity on item rows | Add `rarity` from catalog to projected item view; no client lookup dependency. | **Presentation DTO** | Rarity is committed catalog metadata, not draw probability. |
| Item condition words | Add `conditionWord` and percentage if not already projected. | **Presentation derivation** | Derive from existing durability only. |
| Durable lifetime-stat scope | Replace session/reset ambiguity with stable career aggregate. | **Persistence/read model** | Does not imply progression XP or balance. |
| Dev diagnostics separation | `TechnicalDebugResponse` gated to Development/operator tooling. | **Transport/presentation** | Keeps raw IDs, cursor, model status and enums away from Production player projections. |

## 9. Follow-up implementation plan

### UX-3 - Core comprehension

- Implement the shared top bar, `Now` phase labels/progress definitions, unified
  Handler action cards, Diary category styling and end-of-raid summary.
- Add the action-availability reason DTO and help copy.
- **Tests:** fixed action states (unauthorized, insufficient Signal, pending,
  applied, expired), no hidden probability text, 390px overflow, 44px targets,
  all priority diary classes, exact one action receipt.

### UX-4 - Raider and Gear content model

- Add callsign/quirk/motto/profile content, truthful goal presentation, condition
  words, simplified shield/weapon cards, Backpack/Stash terminology and item
  details.
- Retain Appraisal/Pocket behavior behind explicit existing authorization; no
  new Handler economy controls.
- **Tests:** populated short/long names, each rarity, broken/zero gear, empty
  and full stash/backpack, all equipment variants, reconnect stability.

### UX-5 - Diary/records history and help

- Build personal bests, milestones, last-10 trend arrows and the expanded
  Records breakdown from committed durable history.
- Remove raw technical/provenance data from normal player UI; keep it in
  Development tooling.
- **Tests:** 0/1/9/10/11 settled-raid windows, unchanged trends, no fabricated
  bests, persistence/restart replay, snapshot reset, accessible arrow text.

### UX-6 - Responsive polish and language pass

- Apply the type/color/icon/spacing system across the console, finalize
  copy/content ownership and run visual/accessibility acceptance.
- **Tests:** 390px/360px and desktop, 200% text zoom, keyboard focus, contrast
  audit, long labels, screen-reader labels, two independent browser identities.

## Frozen boundaries

- No change to gameplay, RNG, rules version, fairness, ownership, settlement,
  extraction/KO, trader stock, Signal cost, autonomous economy or hidden state.
- No Handler action may be added merely because it improves the screen.
- No diary line may describe an event that the server did not commit.
- No mockup statistic is an implementation promise; fake values are clearly
  confined to the static design artifacts.
