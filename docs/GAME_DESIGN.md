# AFK Raiders — Game Design Document (Original Draft of Previous Offline Implementation)

> **Online contract note (2026-12-11):** Read [SYSTEMS_CONTRACT.md](SYSTEMS_CONTRACT.md)
> for the reconciled implementation boundary. The original design remains the
> main-game baseline, while online-specific economy, event presentation,
> persistence, combat, and shared-world supersession notes below control the
> server rebuild.

## Online supersession decisions (2026-12-19)

These dated notes supersede conflicting wording below for the online rebuild:

- **The Courtesy Flash:** the raid deadline is the named nuke clearing anyone
  still deployed. Use the UX-2 §1.8a stage words `Sky clear` → `Siren testing`
  → `Warheads warming` → `Inbound`. This is current behavior and presentation,
  not a new deadline or settlement path.
- **KNOCKED_OUT recovery direction (approved, not implemented):** future
  `KNOCKED_OUT` flow is carried home → Desperanza Medical Wing → **Discharge**
  to Hub through a Handler Signal action (provisionally 3 Signal), or through a
  natural server-owned timeout. The 24h and 8h candidates are rejected.
  ACTIVITY-KO-0b measured the remaining 30m/1h/2h/4h candidates; designer
  selection remains pending. No runtime rules constant exists yet.
- **Revive name:** `Revive` is reserved for a possible future in-raid Downed
  rescue action. The post-KO Medical Wing action is **Discharge**.
- **PvP/theft:** parked — **"not now, maybe later."** Any implementation
  requires its own dated design decision. Cooperation, opportunity contests,
  shared combat and shared extraction do not imply PvP, theft or forced
  transfer.

> An autonomous extraction comedy game where you, the Handler, prepare a Raider, manage emerging danger, and help them bring home increasingly valuable loot. Their encounters and terrible decisions create the story.

- **Genre:** Autonomous / idle / text-driven extraction comedy — inspired by [Godville](https://wiki.godvillegame.com/Main_Page), with meaningful Handler intervention
- **Parody target:** Extraction-shooter tropes (loot greed, extraction camping, hoarding, killer robots)
- **Platforms:** Web, iOS, Android — one codebase, offline-first PWA; Capacitor wrappers in a later phase
- **Current prototype scope:** Fully client-side, no backend or real-player encounters
- **Multiplayer direction:** Asynchronous encounters between real players' Raiders; both Handlers need not be online

---

## 1. The Pitch
You are **not** the raider. You are their Handler back in the underground hub. The Raider prepares, deploys, searches, and fights autonomously; you monitor danger and spend limited Signal support. Left alone, they keep raiding and can still succeed or fail. Good handling should visibly change the outcome without becoming direct item control or mandatory moment-to-moment play.

The core tension is: **"The backpack is getting valuable. Can I keep this idiot alive long enough to extract?"** Comedy gives the Raider personality and makes consequences memorable; it does not replace satisfying gameplay.

### Design pillars
- **Autonomy, not spectator-only play:** No direct movement, aiming, or mandatory command every tick. The Handler still makes consequential preparation and survival decisions.
- **Readable danger and meaningful intervention:** Threats expose enough information and response time to support a decision. Healing, shield recharge, Signal spending, and extraction must affect outcomes, not just produce feedback text.
- **Loot worth bringing home:** Secured loot supports preparation, progression, or concrete goals. More time raiding offers upside while putting the current haul at risk.
- **Offline continuity without mandatory vigilance:** Unattended raids remain playable and can succeed, especially on Low danger. Attention should improve results without requiring continuous monitoring to avoid account-wide ruin.
- **Social uncertainty:** Real-player cooperation and shared events are an
  approved direction alongside robots. PvP and theft remain parked under the
  2026-12-19 supersession decision above.
- **Comedy with consequences:** Diary personality and continuity complement clear combat/support feedback. The player should understand what happened and why their intervention mattered.

### Document status and precedence
**Online rebuild clarification (user-confirmed 2026-10-12):** This document remains the main game's design baseline, not merely historical inspiration for social encounters. The server rebuild supplies the authoritative raid engine needed to support that game and real social encounters; it does not replace the original game with a small multiplayer demonstration. The Handler stays in Desperanza while the Raider acts autonomously and reports every gameplay action, encounter, and outcome through the Comms Log, including parody actions and personality. Preparation, loot tables and value, home stash/economy, survival, progression, and Handler interactions remain part of the design baseline.

Descriptions of "current" or "existing" mechanics below refer to the legacy client-side prototype, not features already implemented in AFK Raiders Online. Preserve the intended gameplay and experience while adapting execution to server authority; do not import client-side simulation, saves, or offline replay. Exact tuning is not certified balance, explicitly planned features remain planned, and conflicts with the shared-world lifecycle need a documented decision rather than silently dropping a feature. The [multiplayer rebuild brief](MULTIPLAYER_REBUILD_BRIEF.md) governs shared-world architecture and multiplayer-specific decisions; the [implementation ledger](IMPLEMENTATION_PROGRESS.md) records actual online implementation status. Legacy architecture references below describe the previous implementation, not this server's contracts. The earlier story-first proposal is historical; its spectator-only emphasis does not replace autonomous play with meaningful Handler interactions.

### Bounded online G6 adaptation (2026-10-14)

G6 now implements server-owned shared conditions/danger, evolving greed/mood/resilience, time-sensitive finite loot selection, fallible extraction urgency and consequential Calm/Pressure. It retains three 60-65-second residence activities per arrival and adds 20-second diary beats, including waiting at the exit. Connected seed-derived movement remains the bounded route policy; random movement/revisits and a recurring-admission Ready Up adaptation are open decisions.

Online ordinary extraction eligibility is 900/960/1020 seconds by danger, with early distress/support exits and a 1320-second world deadline. One condition belongs to the world, not each Handler. No SLM creates mechanical weather, actors, loot or rewards. See the [G6 ledger](IMPLEMENTATION_PROGRESS.md#g6-autonomous-riskreward-conditions-and-broader-parody-content) for frozen audits and exact experimental rules. Low unattended viability and support thresholds passed; High starter unattended survival is only 1.67% in the frozen solo cohort, and staged High unattended mean net is negative. This is not final balance or human comedy/pacing approval. The legacy tick counts, generation examples and progression below are not online implementation claims.

### BAL-2 foundation and BAL-4 experimental tuning (2026-11-02; arms updated 2026-11-03)

The bounded [BAL-2 proposal](balance/BAL-2-proposal.md) has been implemented
and technically verified; the [ledger checkpoint](IMPLEMENTATION_PROGRESS.md#agent-handoff-checkpoint)
is authoritative for step status, and the [paired measurement report](balance/BAL-2-measurements.md)
records BAL-2 outcomes and limitations. BAL-4 changes the experimental Low/Medium/High
robot profiles to 12/8/3, 22/12/3, and 45/18/4 (HP/raw damage/rounds; the
first arm briefly measured High at 40 HP, and the measured
[BAL-4 Arm 1](balance/BAL-4-arms.md) restored 45), and
replaces—not supplements—the Service Depot's two generic draws with two
world-scoped defeat rewards. On committed defeat, actual positive capped-damage
contributors are ranked and receive cargo round-robin with deterministic ties.
This removes the Depot's 10-second search and its completion personality gain.
Cargo follows existing extraction, KO, and designated pocket semantics.

BAL-4 keeps the two-slot reward structure and raises the High table tail to
35% for the existing 900-value cargo. Owned weapon stock is capped at four
across all sources; overflow is deterministically sold for a quarter of the authoritative
catalog value (floor; BAL-4 Arm 2) with owner-private receipts. During a
Raider's first 24 hours of age (deterministic server-owned enrollment clock),
it is not offered or admitted to a High raid unless it deploys with a usable
weapon, a carried medical supply, and an unbroken shield; blocked Raiders
fall back to the next Low/Medium world and mature Raiders are unaffected
(BAL-4 Arm 3 — an experimental onboarding admission rule, not a mature-play
equipment gate). Preserve BAL-1 weapon rules and
BAL-1S shield values, trader-only Temptrest, and once-only wear/settlement.
The older solo-High best-healing wording is a balance
aspiration: favorable lesser-loadout wins remain legal, with no mature-play
equipment gate or nonlethal floor. BAL-4 implementation remains experimental and is not
balance certification. It does not authorize Handler equipment controls,
PvP/theft, BAL-3 activities, or ECON-3.

### Autonomous Raider economy (confirmed 2026-10-17)

This supersedes every Handler-driven preparation description below (§1 pitch "you prepare their equipment", §2 prep phase, Preparation Economy, purchase/equip/repair confirmations). In the online game, as in Godville, the **Raider** sells, buys, equips, repairs, and decides when to depart. **Current implementation:** it uses a deterministic, trait-weighted, server-owned utility policy. Weapons come mainly from raid loot and sometimes from Desperanza traders. The Handler influences the Raider only through Signal actions, including temporary nudges to its spending and risk appetite. The current AI implementation voices these decisions; this is current behavior, not a permanent constraint on future approved AI decision-making. See the [rebuild brief](MULTIPLAYER_REBUILD_BRIEF.md#autonomous-raider-economy-confirmed-2026-10-17) and [decision authority](IMPLEMENTATION_PROGRESS.md#agent-handoff-checkpoint). Legacy prices, stock, and preparation audits remain historical references, not approved online balance.

## 2. Core Loop
**Current prototype:** The lifecycle and mechanics below are the foundation to evaluate against the design pillars, not proof that the intended intervention loop already feels rewarding.

1. **Prep phase (hub):** *(Online: the Raider performs this autonomously; Handler purchase/equip/stage controls are superseded, see the 2026-10-17 economy clarification above.)* The Raider sells loot, buys questionable gear, equips one usable weapon, and stages consumable stock before deployment. Preparation is HUB-only. Deployment transfers staged quantities out of persistent stock into the raid. Used supplies are consumed; unused carried supplies return on extraction and are lost on terminal failure. Each autonomous trade or equipment move commits once through the server and never overdraws stock or coins.
2. **Deploy:** Raider autonomously picks a zone and a seeded **zone condition** (for example Light Fog, Acid Rain, Robot Surge). Greed carried over from the last raid nudges whether the next condition comes from the minor or major condition pool.
3. **Raid diary and active threads:** Ambient raid diary lines cover loot finds, weather, suspicious noises, Raider commentary, and manual shield-recharger use/progress. Multi-tick active threads cover searches, extraction drama, DOWNED recovery, and robot fights. The selected condition sets a `dangerLevel` (Low/Medium/High), which then drives the danger-level profile for both upside (loot value/rarity) and risk (ambient downed pressure, robot pressure, extraction danger).
   - Raider **mood** now provides a tiny secondary bias to loot quality: positive mood slightly improves higher-rarity odds, while negative mood slightly favors lower-rarity outcomes. Greed adds a second small loot-appetite bias toward higher-rarity finds.
4. **The Greed Check™ (signature mechanic):** Every eligible tick in active RAIDING, the Raider rolls to start extracting *or* keep looting. Ordinary natural extraction is locked out early in the raid, scaled by danger: roughly the first half of RAIDING on Low danger (30 ticks / 15 minutes), longer on Medium (38 ticks) and High (46 ticks). Deadline urgency overrides that guard and can interrupt combat: most surviving Raiders should call extraction with time for their zone's countdown, but ignoring the deadline and losing remains possible. CALL EXTRACT bypasses both rolls and, when consumed on the next tick, immediately starts EXTRACTING while interrupting any active raid activity or shield recharge thread. **Greed rises slowly when the Raider keeps pushing deeper**, can jump from specific raiding/extraction-condition events, and is modified by Handler actions (Calm lowers it, Pressure raises it). Higher greed directly suppresses the extraction roll — the Raider wants one more crate — and also nudges rare loot odds, makes risky robot/extraction events more likely, and decays into major-condition momentum after successful returns. Failed raids that reach KNOCKED_OUT reset greed to 0. Elapsed raid time independently increases dangerous-encounter pressure and favors valuable loot; danger-level profiles remain the primary risk/reward lever. The Raider continues autonomously, but the Handler can manage support resources and call extraction to protect the haul.
5. **Extract or get knocked out:** Extraction is a timed condition layered on
   RAIDING, not a separate phase. During that window **extraction events** can
   fire — the shuttle may arrive early, the beacon may get jammed and clear the
   extracting condition, or the raider may get DOWNED at the LZ. DOWNED is also
   a RAIDING condition: the raider is incapacitated, normal events/actions
   stop, and a short rescue timer starts. The legacy prototype's 5-Signal
   Revive and Panic Paddles descriptions are historical; for the online
   rebuild `Revive` remains reserved for a future in-raid rescue and has no
   currently served action contract. If extraction completes before the DOWNED
   timer expires, the raid succeeds and returns straight to HUB. If the DOWNED
   timer expires first, the raid transitions to KNOCKED_OUT and commits the
   existing failed-raid settlement. At the raid deadline, The Courtesy Flash
   downs every still-deployed, nonterminal Raider, including a Raider calling
   extraction or waiting to depart, and the existing terminal settlement path
   follows.

### RAIDING Conditions: DOWNED and EXTRACTING
`RAIDING` is the field phase. `DOWNED` and `EXTRACTING` are timed conditions that can overlap during RAIDING:
- **EXTRACTING** is the only successful way to leave a raid. When it completes, the raid transitions `RAIDING → HUB` and the backpack transfers into Home Stash.
- **DOWNED** means the raider is still in the raid but unable to perform normal actions. Normal raiding/extraction events pause unless a comms event explicitly requires the DOWNED condition.
- EXTRACTING and DOWNED also write progress into the active-thread log so timed danger is visible separately from ordinary diary chatter.
- If DOWNED and EXTRACTING overlap, the timers race. Extraction completing first is a successful return; the DOWNED timer expiring first transitions `RAIDING → KNOCKED_OUT`.
- **Raid timeout / The Courtesy Flash:** the online nuke downs every
  still-deployed nonterminal Raider at the server-owned deadline, including
  Raiders already calling extraction or waiting to depart. Existing terminal
  settlement remains the authority; starting extraction does not grant extra
  time, and this note does not add a new rescue or overlap rule.
- Reviving a future in-raid Downed state is reserved to a possible future
  **Revive** action. Panic Paddles and Handler rescue remain separate design
  work, not synonyms for Medical Wing Discharge.
- **Danger-level scaling:** Extraction timers vary by zone difficulty, so
  safer routes extract faster and hostile zones take longer. DOWNED uses the
  current short expiry window; a future in-raid Revive or compressed Downed
  variants remain separate design work.
- **KNOCKED_OUT (online approved direction, not implemented):** future flow is
  carried home → Medical Wing → Hub by provisional 3-Signal **Discharge** or
  a tunable natural timeout. The 24h and 8h values are rejected. ACTIVITY-KO-0b
  measured 30m/1h/2h/4h; the designer's final timeout selection remains
  pending. The existing served online
  transition still follows current recovery/return code, not this future
  design.

### The Home Stash
Loot that makes it home goes into the **Stash** — a persistent collection that survives raids, deaths, and sessions:
- On successful extraction the raider's backpack is transferred into the stash.
- The stash has a hard cap of 120 total items (quantity counts).
- Overflow is auto-sold by lowest value first and credited as coins (value is never deleted).
- Duplicate items stack with a ×N quantity multiplier, and their displayed value is multiplied accordingly.
- The in-raid backpack resets if the raider dies or fails to extract — the stash is untouched.

### Preparation Economy (current implementation)
- The Preparation panel is available in HUB (desktop panel and mobile tab parity).
- Weapon loop:
   - Buy weapon tiers with coins.
   - Equip exactly one weapon for the next raid.
   - Repair owned weapons in HUB.
   - Online death-stakes clarification (2026-10-22): terminal defeat removes the equipped weapon, unprotected raid loot and remaining carried supplies, retaining only the designated one-item Secret Hidden Pocket exception. Home inventory and coins are not forfeited; autonomous preparation can equip a home weapon or obtain the free Tea Kettle. Successful extraction retains the weapon with existing one-point wear.
- Healing loop:
   - Buy healing items into persistent stock.
   - Stage quantities into raid loadout.
   - On deployment start, staged loadout is copied into current-raid healing inventory.
   - Successful HUB return keeps staged loadouts configured; KNOCKED_OUT clears staged loadouts.
- Shield recharger loop:
   - Buy shield rechargers into persistent stock.
   - Stage quantities into raid loadout.
   - On deployment start, staged rechargers are copied into current-raid backpack as manual-use shield consumables.
   - Successful HUB return keeps staged loadouts configured; KNOCKED_OUT clears staged loadouts.

### Secret Hidden Pocket (parody safe pocket)
The Raider has one manual **Secret Hidden Pocket** slot per raid:
- The player must manually pick an item from the current raid backpack; it is never auto-assigned.
- The slot can be changed or cleared at any time during the active raid.
- On failed raids that clear the backpack (KNOCKED_OUT recovery into HUB), exactly one unit of the selected item is transferred safely to Home Stash.
- On successful extraction, normal extraction transfer already keeps everything, so the pocket provides no extra duplicate item.

### Shields
**BAL-1S implemented (2026-11-01, `desperanza-bal-1s-v1`; experimental balance):** the accepted defaults below are live. The rebased post-BAL-1 lab and production BAL-0 runs show lower KO, more Heavy deployment and higher spend than the pre-BAL-1 plausibility evidence; those departures are recorded, not tuned (BAL-4). See the [gate and measurement note](balance/BAL-1S-post-BAL-1-gate.md) and [ledger](IMPLEMENTATION_PROGRESS.md#bal-1s---shield-tiers-wear-and-paid-autonomous-repair-2026-11-01).

Before BAL-1S the online build started each raid with a basic **Makeshift Confidence Shield** layered on top of the normal health system. These general rules still hold:
- Shields mitigate incoming damage while they still have both charge and durability.
- Shields are not extra HP; they reduce the HP damage taken from a hit while spending shield charge.
- Shield durability wears down as shield charge is spent.
- When a shield soaks part of a hit, the active-thread feed shows both the shield loss and the remaining HP damage so the mitigation is visible beside the fight or hazard that caused it.
- ~~For the MVP, returning to the HUB restores the starter shield to full charge and durability.~~ Superseded by BAL-1S: durability persists and repair is paid; admission refills charge only.
- **BAL-1S direction (user-confirmed 2026-10-22; implemented 2026-11-01):** shield durability will persist between raids and will no longer be restored for free. The Raider repairs it autonomously in Desperanza for coins. The deterministic decision belongs in `RaiderEconomyPolicy`, using trait-weighted repair thresholds and a protected coin-reserve floor; it is not a Handler action. Repair cost rises with the amount of durability restored, and harder dangers wear shields faster. Open details are tracked in the [BAL plan](IMPLEMENTATION_PROGRESS.md#bal---danger-difficulty-weapon-relevance-and-robot-loot-plan-proposed-2026-10-22).
- **BAL-1S accepted experimental defaults (2026-10-31; implemented 2026-11-01, experimental):** Shields become owned Raider equipment. Each Raider receives one free Light initially; a knockout removes the equipped shield. Replacements and upgrades are bought with Raider coins from the Gear Weirdos desk; upgrading discards the old shield without trade-in. No loaner, recurring free shield, or shield loot is authorized. A missing shield remains missing. Admission refills charge to the owned shield's maximum but never repairs durability.

  | Tier | Color | Maximum charge | Mitigation |
  |---|---|---:|---:|
  | Light | Green | 40 | 42.1% |
  | Medium | Blue | 70 | 46.2% |
  | Heavy | Pink | 100 | 49.6% |

  These are deliberate parody divergences from the source game's listed values. Prices are 30 / 90 / 300 Desperanza for Light / Medium / Heavy. Shields are unlimited standing offers, not part of the finite rotating trader stock; their purchase path must validate affordability and journal the coin deduction once. If a replacement is unaffordable, the Raider deploys unshielded rather than waiting; an emergency Light may waive the reserve. Preparation spending order is weapon, shield, supplies, staging.

  Charge spent per hit is `min(charge, damage)`. Mitigation is full while charge is at least 1 and durability is above 0. Use a per-raid permille remainder carry (never per-hit floor). Rechargers are autonomous only, restore charge only (+20 / +35 / +50), and cap at maximum. Recharge when charge is at or below `floor(maxCharge × 3/8)` (15 / 26 / 37).

  Durability is 100 points and persists between raids; represent it in integer centi-points. Wear per hit is `chargeSpent / maxCharge × 20 × danger`, with Low / Medium / High multipliers ×1 / ×1.5 / ×2. Paid autonomous repair runs through `RaiderEconomyPolicy`; trait thresholds are Cautious 75, Hoarder 50, Gadgeteer 50, Brawler 25, with the reserve waived only at zero durability. Allow partial repairs in blocks of at least 10 points (or the remaining amount when less). For `m` points repaired and `s = m/100`, cost is `ceil(price × (0.25s + 0.35s²))`; evaluate affordable upgrades before repairs. These values are experimental starting points, not validated balance; BAL-4 owns tuning. Implementation notes: the Gear Weirdos shield desk is an autonomous errand stop with placeholder parody names Courtesy / Reasonable / Excessive Bubble; a missing shield buys the highest tier affordable above reserve; the shield reserve is the preparation reserve floor; KO removal and every purchase/repair are journaled once. See the [BAL plan and lab evidence](IMPLEMENTATION_PROGRESS.md#bal---danger-difficulty-weapon-relevance-and-robot-loot-plan-proposed-2026-10-22).

### Online weapon combat (BAL-1, 2026-11-01)

The authoritative raid snapshots the equipped usable catalog weapon at admission. Each round rolls an inclusive base integer from its damage range, applies its multiplier, and rounds to nearest integer (ties away from zero). Seed, raid, robot, round and Raider identity key each roll independently; scheduling, admission order, polling and retries do not advance a random stream. Shared contributions record actual damage, capped to remaining robot HP in stable identity order.

Historical BAL-1 snapshot (before BAL-2): experimental robot HP was Low 12 /
Medium 19 / High 25, with unchanged incoming damage and a three-round limit.
Weapon-specific solo win rates varied in that historical profile; these were
distribution observations, not equipment gates, and do not describe the
current profiles. The approved BAL-2 reading is that best-healing-loadout solo
High is a balance aspiration, while lesser-loadout wins remain legal. The
approved BAL-2 section above supersedes the earlier danger profiles and
rewards. The [BAL-1 ledger](IMPLEMENTATION_PROGRESS.md#bal-1---weapons-matter-2026-11-01)
records those historical measurements. BAL-1 itself changed no shield, reward
or trader rules; BAL-1S followed, and BAL-2 superseded the earlier robot
profile. The served experimental rules now include the BAL-4 Arm 3/ECON-3b
follow-up; Medium hazard work assigned to the separate BAL-3 gate remains open.

**Systems-alignment decision (2026-12-11):** outgoing damage remains
weapon-only; Raider Level and future stats do not add raw damage under the
current contract. The approved future direction for incoming combat is a
deterministic, server-selected attack profile per robot/round, followed by the
existing pre-shield modifiers, shield mitigation, and remaining Condition
damage. Attack names, values, selection conditions, event receipts, and balance
remain proposal/design work until a separately measured rules slice is
approved.

### Weapon maintenance
- Successful extraction costs one durability point on the equipped weapon; failed recovery loses that weapon instead. Combat-based wear is not implemented.
- At zero durability, a weapon stays owned but cannot be equipped or used in combat until repaired in HUB at its catalog repair cost.
- Online field weapon finds start at 5%-60% durability (confirmed 2026-10-22), rather than full condition; purchased weapons still start full. Existing trait-weighted repair thresholds and affordability checks remain unchanged, so a find does not force an immediate repair.
- The Raider equips another usable owned weapon when needed. If none remains, the HUB restores/supplies the starter Tea Kettle for free and narrates it. Paid broken gear remains broken; this prevents an offline equipment softlock.
- Shield rechargers cannot repair a zero-durability shield. Since BAL-1S (see Shields), there is no free HUB restoration: durability persists and the Raider repairs it autonomously for coins.

### Resilience
Mood also feeds a small hidden **resilience** bonus against robot damage:
- Positive mood slightly reduces failed-robot damage before shield mitigation.
- Mood at or below zero gives no resilience bonus.
- Robots still roll and hit for the same raw damage; resilience only trims the amount that reaches shields and HP.
- The active-thread feed calls out the bonus when it happens so the player can see the mood effect in the same place as the fight math.

### Shield Rechargers
Shield rechargers are manual-use backpack consumables available from both RAIDING finds and HUB loadout prep:
- They drop into the normal current-raid backpack, not the separate field-meds pocket.
- The player can buy them in HUB, stage them in a prep loadout, and deploy with them already in the backpack.
- Legacy offline build: the player applied them manually. Online, the Raider uses them autonomously at the tier recharge trigger, without Handler controls.
- Rechargers restore shield charge only; they do not repair shield durability.
- If unused, RAIDING-found rechargers extract into Home Stash like normal backpack loot; unused purchased rechargers return to supply storage and are excluded from earned-loot receipts.

### Consumables on Loot
When normal loot is received, the raid also rolls independent bonus chances for:
- one healing item
- one shield recharger

Because the rolls are independent, the same loot event can award both bonus consumables in addition to normal loot.

Completed search activities also have a chance to uncover a current-raid healing item, while dedicated medical searches remain the high-confidence source for field meds.

## 3. The Handler (player) — support and survival
**Current Signal actions:** Signal is the regenerating radio-support budget. Current ECON-3b rules start at 3, cap at 9, and regenerate 1 per 60 minutes.
- **Ready Up! (2 Signal):** HUB-only action that immediately starts DEPLOYING.
- **Calm (1 Signal):** Radio a motivational cliché ("You miss 100% of the loot you don't grab"). Calms the raider and lowers immediate greed before the next check, reducing rare-loot appetite and future major-condition momentum.
- **Pressure (1 Signal):** Revoke snack privileges. Rattles the raider and raises immediate greed before the next check, increasing rare-loot appetite and future major-condition momentum.
- **CALL EXTRACT (3 Signal):** Force an extraction attempt. The panic button.
- During RAIDING, only one handler action can be pending at a time; raid action buttons stay locked until the next tick consumes it.
- On successful returns to HUB, raid pressure cools down: greed decays instead of resetting to 0, extraction state is cleared, and pending handler actions are consumed/cleared before the next raid. KNOCKED_OUT recovery outcomes reset greed to 0.
- Possible later: ping a loot stash, bless a piece of gear.

Current Handler decisions do not include HUB purchases, equipment, repair, loadout staging, field-med use, or shield-recharger use; those are autonomous Raider actions. The one-item Secret Hidden Pocket designation remains the narrow item-related exception. Any wider direct item control needs a separate design decision and cannot be inferred from autonomy or older offline UI text.

### Intended intervention experience (target, not yet validated)
- The Handler can read the current threat, HP/shield condition, available support, and haul at risk before making a survival decision.
- Support has opportunity costs: using a consumable or Signal now competes with saving it for a later threat or extraction. Increasing action count alone is not a design success.
- Comms report the actual effect of an action, including relevant HP/shield/resource changes and activity interruption. Do not claim an action guaranteed survival when the engine cannot establish that.
- Raid pacing provides decision opportunities before irreversible failure; long extraction lockouts and short rescue windows are tuning inputs to review, not untouchable product requirements.
- Calm and Pressure must have understandable risk/reward roles. Subtle statistical effects alone should not be presented as reliable rescue tools.
- Passive level/skill bonuses must not remove the need to manage threats. Equally, scarce Signal should not leave the Handler watching preventable failure with no meaningful response throughout a raid.
- Returning players need a readable outcome summary, while attending players need clear anticipation, intervention, and payoff. Neither experience should depend on reading every ambient line.

Mood therefore matters beyond flavor text: keeping the raider in a better mood gives a subtle long-run boost to item quality without overriding danger-level risk/reward tuning.

## 4. The Comms Log — diary plus active thread
**Online experience requirement:** The Handler observes their Raider from Desperanza through this log. Every gameplay action, activity transition, encounter, resource change, and outcome must be observable, alongside the Raider's parody actions and ambient commentary. This does not mean logging scheduler polls or internal bookkeeping, exposing other Raiders' private state, or requiring the Handler to read/respond to every line. Narration must describe actual server-resolved events; flavor must not invent loot, damage, social participants, or outcomes.

The UI has two coordinated readable streams backed by one committed event log:

- **Diary / Comms:** ambient jokes, Raider personality, Handler feedback, and concise summaries linked to material committed outcomes.
- **Activities/Events plus `Now`:** the authoritative current/recent surface for searches, hazards, shared events, extraction, Downed, and robot fighting. Timed activities show progress; robot fights show shared HP and the committed turning points.

Damage and fighting live in Activities/Events, not as an undifferentiated sequence of Diary jokes. A Diary line may summarize an actual robot approach or outcome and safe activity-scoped commentary may run alongside it, but the event/thread owns the progress ticks, HP/shield changes, shared participants, terminal outcome, and owner-private consequence.

The reconciled event taxonomy and privacy boundary are defined in
[SYSTEMS_CONTRACT.md](SYSTEMS_CONTRACT.md). Domain events remain authoritative;
Diary routing and pacing are presentation behavior.

Diary examples:

> 📻 *Day 12, 14:02 — Found a water bottle. That's 47 now. I have a system.*
>
> 📻 *14:09 — A Tattletale drone spotted me. I waved. That was a mistake.*
>
> 📻 *14:15 — Hiding in a locker. The robot is also waiting. We're both very patient.*
>
> 📻 *14:31 — Met another raider. We emoted at each other for 5 minutes then both ran away.*

Active-thread examples:

> 🚨 *14:33 — Extraction thread: 2 ticks remaining. Raider is negotiating with flares and panic.*
>
> 🛡️ *14:34 — Tattletale fight round 2: shield lost 6 charge, 4 HP got through. Raider called that "a learning invoice."*

## 5. Parody Content Table (legally distinct names)
The canonical expanded parody reference lives in [docs/lore/PARODY_MAPPING.md](lore/PARODY_MAPPING.md). This table is the short design-doc summary.

| Trope / inspiration | AFK Raiders version |
|---|---|
| Underground hub city | **Desperanza** |
| Small spider bots | **Anxieticks** (they're nervous too) |
| Alert drones | **Tattletales** |
| Rocket or explosive robot | **Tank of Overcompensation** / **Bomber Who Misreads the Room** |
| Heavy armored robot | **Roomba Prime** |
| Giant boss machine | **The Drama Queen** (monologues before attacking) |
| Flooded dam map | **Damp Battlegrounds** |
| Ruined city map | **Buried City (Now 30% More Buried)** |
| Camp-heavy event or hot zone | **The Staycation Celebration** (raiders hide in lockers and tents instead of extracting) |
| Safe pocket | **Secret Hidden Pocket** |
| Skill trees | **Cardio**, **Hoarding**, **Hiding in Lockers**, **Signal Handling** |
| A.R.C. acronym | **Aggressively Roaming Chassis** |

## 6. Progression & Gags
Progression should reinforce the survival-and-loot loop: a player should be able to explain what the next useful purchase or goal is and how a successful haul helps reach it. Slow autonomous XP and cosmetic titles are supporting rewards, not substitutes for that loop.

**Current progression:** Skill and Raider Level details below describe existing systems. Achievements, The Wipe, and fetch quests are planned concepts, not claims of implemented features.
- **Parody Skill System:** The Raider and Handler develop four questionable skill tracks: **Cardio**, **Hoarding**, **Hiding in Lockers**, and **Signal Handling**. The Handler does not spend points or pick builds. Each skill is discovered once, then levels from 1–5 through seeded practice gained from real outcomes:
   - **Cardio** improves from extraction attempts, successful returns, and low-HP escapes.
   - **Hoarding** improves from looting, extracting stuffed backpacks, valuable hauls, and stash-overflow pawn-shop disasters.
   - **Hiding in Lockers** improves from surviving robot encounters, botched extractions, High-danger survival, and Secret Hidden Pocket saves.
   - **Signal Handling** improves only when the Handler successfully spends Signal on Ready Up, Calm, Pressure, or CALL EXTRACT.
   Skill progression is intentionally slow because the game can run unattended: repeated real outcomes should build identity over many raids, not max a track in one evening. The normal skill XP curve is selected by the `standard` profile in `src/content/progression_config.json`; the `prototype` profile keeps smaller thresholds for faster internal testing. Skill effects stay intentionally small: tiny extraction-odds help, tiny loot/bonus-find help, tiny robot-damage mitigation, and Signal Handling as visible Handler competence/progression without a direct survival modifier for MVP. Level-ups are narrated in the comms feed because the joke is that everyone is slowly becoming good at the wrong things.
- **Raider Level:** a long-term level spine from 1–75. The label stays plain for clarity, while title bands such as **Questionable Competence** provide the in-world joke. Pacing is deliberately slow because the game runs itself: routine loot and failure grant tiny XP, every successful extraction grants a small base XP award, extracted loot adds a little more, and later levels require a much larger cumulative total. Raider XP is earned autonomously from meaningful outcomes: successful extractions, extracted loot, robot outcomes, High-danger survival, hidden-pocket saves, death recovery, stash-overflow pawn-shop lessons, and skill level-ups. Rat Rating does not drive Raider Level directly; it remains its own shame/pride metric. Level benefits are intentionally light-power: title bands, level-up comms, a small title-band extraction stipend that starts at Level 10, and a tiny title-band resilience trim that piggybacks on the existing failed-robot resilience system. Higher levels should feel like long-term identity and future unlock territory, not a combat stat that solves raids.
- **Balance contract:** Danger Level and robot deadliness are the main survival levers. A starter Raider with no meaningful skill progress should survive Low often enough to keep the comedy loop moving, but should die frequently in Medium and especially High when left alone. Medium and High add small per-tick ambient downed pressure during RAIDING so dangerous conditions matter; greed can unlock scarier robot events and bias future major conditions, but it does not directly add death chance. Nasty and deadly robots should be able to down wounded starter Raiders. A lower-tier nonlethal floor remains a possible future design constraint, but BAL-2 explicitly preserves current online Downed/KO semantics and does not add that floor; any later change needs separate approval. High danger is a Handler-intervention aspiration in the broader design, not an implemented BAL-2 rule: BAL-2 treats solo best-healing as a balance aspiration, with lesser-loadout wins legal and no equipment gate. Manual bandages, shield rechargers, and CALL EXTRACT remain proposed survival paths, not new mechanics in this slice. Raider Level must not add HP, raw damage, shield strength, broad passive damage resistance, or major extraction safety. Keep resistance simple: positive mood provides the main soft pre-shield resilience trim, Raider Level adds only a tiny visible title-band trim in that same failed-robot path, Hiding in Lockers stays a tiny explicit pre-shield skill bonus, and real survival comes from shields, consumables, and Handler intervention. Skill modifiers stay small enough that max skills still leave High danger harsher than Medium.
- **Gear with cursed flavor text** (e.g., "Helmet of Mild Confidence: +2 defense, -1 awareness of exits").
- **Rat Rating** — a stat tracking how cowardly/looty the Raider plays. Both a badge of shame and pride.
- **Achievements:** "Died to an Anxietick — Twice", "Extracted with 50 water bottles", "Befriended a vending machine."
- **The Wipe** — prestige system parodying seasonal wipes: the Raider forgets everything but keeps one sentimental item; account-level bonuses persist.
- **Quests** that parody fetch-quest absurdity ("Bring me 12 left boots. Don't ask.").

## 7. Data Model (MVP)
- **Raider** — stats, mood, Raider Level XP, Rat Rating, skills
- **Raid** — zone, zone condition, tick count, backpack contents/value, greed level, lifecycle phase, RAIDING conditions (DOWNED/EXTRACTING), optional manual Secret Hidden Pocket selection
- **Home Stash** — persistent extracted loot; stacks duplicates (×N), capped at 120 items with overflow auto-sold into coins
- **Coins** — accumulated value from stash overflow auto-sales
- **Lifetime Stats** — extracts/deaths totals and context breakdowns, robot defeats, healing usage
- **Shield Layer** — owned shield tier and current-raid charge/durability state
- **EventLog** — the diary/comms feed entries
- **ActivityLog** — active-thread entries for multi-tick tasks, damage, fighting, extraction, and DOWNED progress
- **ActiveRaidActivity** — current-raid task state for searches, robot
  encounters, and other multi-tick actions; the current cross-system contract
  is in [SYSTEMS_CONTRACT.md](SYSTEMS_CONTRACT.md)
- **Inventory / Gear** — hub stash, equipped items
- **Quest** — planned parody fetch-quest concept; narrative arcs are a separate existing story system
- *(Planned multiplayer: shared encounters and player relationships; schema not yet selected)*

## 8. Social Encounters (PvP/theft parked)

**Selected current direction:** actual same-world Raiders can continue to meet
through separately approved cooperation, contests, shared combat and shared
extraction. **PvP and theft are parked — not now, maybe later.** Any future
design requires its own dated decision; this section does not authorize direct
attacks, targeting, theft or forced transfer.

### Experience requirements
- Player identity and encounter history make another Raider recognizable as a person with an owner, not an interchangeable robot or anonymous event.
- Cooperation and contests must not imply PvP stakes, theft, rescue or rivalry.
  Those later mechanics remain candidate designs requiring separate approval.
- Handler preparation and supported interventions should matter without direct aiming or a requirement that both participants respond live.
- Offline participation must have defined limits on exposure and loss. Continuous monitoring must not become the only defense against repeated targeting or griefing.
- Scripted rivals can test mechanics but must be identified as NPCs; they do not validate real-player social engagement. Leaderboards and spectating do not replace encounters.
- Shared outcomes and rewards require an authoritative resolution boundary so two clients cannot claim incompatible results, duplicate rewards, or repeatedly resolve the same encounter.

### Decisions required before implementation
| Decision | What must be specified |
|---|---|
| Participation and availability | How Raiders enter encounters; when offline Raiders are eligible; whether participation is opt-in |
| Handler influence | Precommitted behavior versus intervention windows; what happens when neither or only one Handler responds |
| Matching and fairness | Gear/progression differences, repeat encounters, targeting limits, and safeguards against farming |
| Stakes and loss | What can be stolen/lost, how much offline exposure is allowed, and how recovery works |
| Shared resolution | Authoritative state, action ordering, encounter identity, retries, disconnects, and reward settlement |
| Relationships and communication | Which cooperative/rivalry actions exist; whether communication is preset or freeform and what moderation is needed |

The original offline client is not a multiplayer authority. Its historical
storage proposal described a narrow account/save foundation, not a PvP
backend. The current online account, ownership, settlement, recovery, and
privacy contracts are recorded in the S6 entries and
[SYSTEMS_CONTRACT.md](SYSTEMS_CONTRACT.md).

## 9. Roadmap and Verification
These are delivery priorities, not claims that earlier phases are complete. Narrative enrichment supports each phase rather than blocking survival improvements or real-player experiments.

| Phase | Scope |
|---|---|
| **1 — Survival-and-loot prototype** | Retain the local autonomous engine; audit preparation, support actions, danger readability, raid pacing, and extraction payoff. Verify attended versus unattended results and playtest whether handling is enjoyable. |
| **2 — Asynchronous social vertical slice** | Resolve the multiplayer decisions in §8; build the necessary account/authoritative encounter foundation and one bounded real-player encounter loop with meaningful stakes and offline safeguards. Do not wait for a large content/progression expansion to test social fun. |
| **3 — Depth and social expansion** | Expand proven systems: goals, gear economy, achievements, story continuity, relationships, and additional encounter types. Squads, spectating, leaderboards, and The Wipe remain candidates, not substitutes for the core loop. |
| **4 — Native** | Capacitor builds, push notifications, app store release |

### Verification gates
Before balance changes, define a reproducible seed cohort, starting equipment, run length, attended action policy, and numeric acceptance thresholds. Thresholds are not yet approved; the design direction is not evidence that the current build meets them.

| Gate | Evidence required |
|---|---|
| Attention improves outcomes | Compare matched initial states/seeds with and without Handler actions by danger level. Report extraction rate, failed-raid rate, secured loot value per simulated hour, and support/preparation costs; do not count backpack value that was lost as a reward. |
| Offline play remains viable | Measure unattended Low-danger progress and failure costs over the same run length, including offline catch-up. Verify that leaving the game does not imply guaranteed failure. |
| Decisions are readable and consequential | In focused playtests, players can identify a threat, name a response and its cost, and explain the visible result. Record decisionless waiting and threats with no usable response; agree pacing/response-window targets before tuning. |
| Loot has purpose | Players can identify a useful next purchase or goal and explain how a secured haul advances it. Include failed-raid equipment loss and consumable costs when evaluating the economy. |
| Social play adds real value | Test with distinct human-owned Raiders under both one-Handler-online and neither-Handler-online conditions. Verify compatible outcomes, exactly-once reward settlement, approved offline-loss limits, and whether participants recognize a reason to cooperate, compete, or meet again. |
| Comedy strengthens the experience | Players can recall both a Raider-specific story and a consequential gameplay moment. Funny logs alone are not sufficient to ship. |

### Survival audit baseline — 2026-10-08

This is the historical **pre-tuning** descriptive baseline, **not an approved
balance target or a playtest**. Recording this baseline did not change runtime
balance; the later online tuning is measured separately. The cited prototype
survival audit exercised the original `processTick` and `useHandlerActions`
boundary, including Signal spending, amplifiers, skill practice, and action
guards; it is not an online test path.

#### Method and limits
- Single-raid cohort: seeds **1–120** for each danger level, Tea Kettle, full starter shield, 100 HP, neutral mood, no traits, zero progression, full initial Signal, no banked amplifiers. Start in RAIDING in Damp Battlegrounds with no zone condition; stop at successful HUB return or failed-recovery bookkeeping. These runs isolate danger profiles and do not represent every zone/condition.
- Two matched starting inventories: **found-only** (no staged supplies) and **prepared** (three Blue Bandages, one Panic Paddles, two Fizz Cells, bought/staged through preparation helpers for **240 coins**). Both policies in a prepared comparison receive the same loadout. Funding is supplied solely to test this purchase; it is not available to a fresh profile.
- Continuous cohort: seeds **1–24**, fresh HUB state, **960 ticks / eight hours**, natural zone/condition selection and normal progression. No purchases, repairs, Ready Up, Calm, Pressure, or pocket selection in any policy. Unattended state, RNG, outcomes, and secured wealth are checked against `catchUp` for every seed.
- **Unattended:** no actions. **Support:** after each tick, use a revive med first when DOWNED, otherwise Signal revive; use at most one smallest bandage at HP ≤75%; start the smallest recharger at shield charge ≤50% if legal. Use a banked amplifier only when needed to afford a selected Signal action.
- **Support + extract:** same support, then CALL EXTRACT with ≤6 raid ticks remaining, or with a nonempty haul when HP ≤50% or at least 20 raid ticks have elapsed. Evaluate extraction after healing and before starting recharge; retry after a failed extraction when affordable. Act immediately after each tick, without foreknowledge of RNG. This is a highly attentive policy, not a human reaction-time model.
- Secured value is the change in **home stash value + coins**, including overflow sales and any extraction stipend, excluding backpack contents, unspent field meds, and staged rechargers. Single-raid hourly rates include recovery time on failure but exclude HUB/deployment time; use continuous results for session throughput. Incomplete final raids in eight-hour runs contribute neither secured backpack loot nor a resolved outcome.
- Costs are separate: report actual preparation spend, consumed meds' catalog replacement value, consumed rechargers' catalog value, Signal/amplifier use, and lost weapons' catalog value. Found meds cost no coins; replacement values are not deducted again as actual spending. The starter weapon has zero replacement value. This baseline does not establish paid-weapon loss/repair economics.
- Matched seeds mean matched **initial** conditions, not identical later encounters: actions, differing survival time, and Signal Handling practice can change RNG consumption. These are descriptive cohort comparisons, not causal proof for one individual action, optimal strategies, or acceptance thresholds.

#### First-raid results: found-only
Each row represents 120 resolved raids. Value/hour is secured value, not loot found.

| Danger | Policy | Extract / fail | Secured value/hour | Mean RAIDING minutes |
|---|---|---|---|---|
| Low | Unattended | 16.7% / 83.3% | 271.0 | 28.9 |
| Low | Support | 20.0% / 80.0% | 309.8 | 29.0 |
| Low | Support + extract | 100.0% / 0.0% | 1,624.7 | 13.2 |
| Medium | Unattended | 14.2% / 85.8% | 741.3 | 25.4 |
| Medium | Support | 25.8% / 74.2% | 1,209.5 | 28.6 |
| Medium | Support + extract | 93.3% / 6.7% | 3,055.7 | 13.7 |
| High | Unattended | 2.5% / 97.5% | 93.0 | 23.0 |
| High | Support | 6.7% / 93.3% | 350.1 | 28.0 |
| High | Support + extract | 80.0% / 20.0% | 2,143.2 | 14.9 |

#### Prepared comparison
The net column subtracts the full 240-coin loadout purchase per run; this is not a universal optimal loadout.

| Danger | Policy | Extract / fail | Secured value/hour | Net after preparation/hour |
|---|---|---|---|---|
| Low | Unattended | 15.8% / 84.2% | 263.3 | -221.1 |
| Low | Support | 17.5% / 82.5% | 273.4 | -209.9 |
| Low | Support + extract | 100.0% / 0.0% | 1,624.7 | 534.1 |
| Medium | Unattended | 13.3% / 86.7% | 737.9 | 190.7 |
| Medium | Support | 17.5% / 82.5% | 688.0 | 208.5 |
| Medium | Support + extract | 99.2% / 0.8% | 3,441.2 | 2,290.0 |
| High | Unattended | 2.5% / 97.5% | 93.0 | -508.2 |
| High | Support | 6.7% / 93.3% | 219.1 | -252.3 |
| High | Support + extract | 98.3% / 1.7% | 2,958.9 | 1,837.5 |

#### Eight-hour natural sessions
Each policy covers 24 profiles / 192 simulated hours. Supplies are found-only and Signal scarcity carries between raids.

| Policy | Extracts / resolved failures | Extraction rate | Secured value/hour | Meds / rechargers used | Signal spent / amplifiers used |
|---|---|---|---|---|---|
| Unattended | 42 / 248 | 14.5% | 259.8 | 0 / 0 | 0 / 0 |
| Support | 62 / 203 | 23.4% | 396.9 | 367 / 142 | 480 / 83 |
| Support + extract | 364 / 68 | 84.3% | 1,549.1 | 113 / 46 | 1,150 / 28 |

Consumed meds' replacement values were 7,149 (support) and 2,496 (support + extract); consumed recharger values were 3,384 and 1,214 respectively. Actual purchase spend and starter-weapon loss value were zero. None of these figures include a paid-weapon progression strategy.

#### Findings and next decisions
1. **Survival often ends in timer loss, not a secured haul.** Found-only Low support eliminated downed-expiry losses, yet 96 of 120 runs still failed at timeout. High support produced 92 timeout losses and 20 downed-expiry losses. More healing alone is unlikely to fix the loop.
2. **CALL EXTRACT dominates these policies.** In natural eight-hour sessions, support + extract secured about 3.9× the value/hour of support alone while consuming fewer meds/rechargers. On found-only Low first raids, the extraction policy used no meds or rechargers at all. This demonstrates meaningful intervention, but does not yet demonstrate engaging survival management.
3. **Recharge cannot currently rescue the ongoing fight that triggered its use.** Blocking robot rounds advance before the recharge branch; recharge remains pending during those rounds. The High prepared support cohort accumulated 3,059 such combat ticks across 258 recharger uses. This is an implementation observation to review, not an approved change to sequencing.
4. **Some danger bypasses the visible damage budget.** Medium/High ambient pressure can start DOWNED directly instead of draining HP/shields. In the found-only High support cohort, 56 of 74 downings came from ambient pressure. The eight-hour extraction policy encountered 62 downings with no med/Signal/amplifier rescue available; imminent extraction can still save some of these. Threat readability needs human evaluation.
5. **Stocking supplies is not sufficient, and can worsen the tested outcome.** Prepared High support still failed 93.3% of raids and had negative net return after purchase cost. Bandages also suppress the low-HP/no-bandage natural extraction bonus while they remain in inventory. The prepared policy can survive longer without securing more loot; compare alternative policies before concluding that preparation is inherently bad.
6. **Offline progress exists, but success is infrequent in this baseline.** Catch-up parity passed and unattended sessions gained secured value, but 85.5% of resolved raids failed. Whether that feels acceptable requires an approved target and a playtest, not merely the existing broad balance guardrails.

**Decision prompted by this baseline:** the Handler approved rising deadline extraction urgency, not guaranteed forced extraction. "Most extract" applies to surviving Raiders; Medium/High combat failures should still punish unattended runs. The resulting implementation and measurements follow below. Recharge sequencing and warnings/response windows still need review. The asynchronous social decisions in §8 remain open.

To reproduce the complete JSON report in PowerShell:

```powershell
$env:SURVIVAL_AUDIT_REPORT = '1'
Historical prototype command; not available in this online repository.
Remove-Item Env:SURVIVAL_AUDIT_REPORT
```

### Approved extraction and elapsed-time risk/reward tuning

- **Reserve countdown time:** urgency starts when raid time remaining minus the zone's extraction countdown is at most 12 ticks (6 minutes). Per-check extraction chance starts at 10% and rises to 75% at zero margin, less up to 1.8 percentage points for greed. It overrides the ordinary minimum-duration guard and can interrupt a blocking robot encounter. Forced Handler extraction still wins immediately; DOWNED Raiders cannot start natural extraction. Failed rolls, combat/downing, and extraction failure still allow losses. No new natural extraction starts after timer expiry.
- **Reward and punish staying longer:** exposure rises linearly from 0 to 1 over the 60-tick raid. Ambient downing pressure, robot encounter odds, and risky extraction-event weights gain up to a 1.5x multiplier. Diary-loot target value gains up to 1.5x; SEARCH and robot-reward pools increasingly favor their valuable items (up to 3x the highest-value item's selection weight). This changes expected reward, not a guarantee for any individual roll. Named danger level remains the zone condition's label; elapsed exposure does not rewrite it.
- **Keep loot prices stable:** reward growth selects more valuable catalog items, rather than changing an item's stored price. Backpack/stash stacking, sale prices, and older saves remain compatible. Exposure is derived from the existing timer, so no new saved field or migration is needed.
- **Readable exit:** deadline-driven extraction emits a priority comms line explaining the closing exit window and actual zone countdown. Ordinary/Handler extraction retains its existing narration.

Re-running the same 120-seed, found-only first-raid cohorts:

| Danger | Unattended extraction, before -> after | Support-only extraction, before -> after | After secured value/hour, unattended / support |
|--------|----------------------------------------|------------------------------------------|------------------------------------------------|
| Low | 16.7% -> 98.3% | 20.0% -> 100.0% | 2,631.8 / 2,656.8 |
| Medium | 14.2% -> 70.8% | 25.8% -> 94.2% | 3,773.9 / 4,884.4 |
| High | 2.5% -> 64.2% | 6.7% -> 87.5% | 3,631.4 / 4,166.8 |

No timer-only knockouts occurred in these measured cohorts; this is not a guarantee. Forced missed-roll tests still produce timeout loss. Longer supported runs averaged about 25 minutes of RAIDING and secured 1,121 / 2,200 / 1,935 value per extraction on Low / Medium / High, compared with 396 / 943 / 892 for the tested early-extraction policy. Surviving longer now offers a meaningful haul tradeoff rather than mostly postponing timeout.

In the same 24-seed eight-hour natural-zone cohorts, unattended resolved-raid extraction rose from 14.5% to **68.8%**, and support-only from 23.4% to **94.6%**. Secured value/hour rose to **2,230.6 unattended** and **3,506.7 supported** (about 57% more with support). Early extraction secured 2,081.3/hour: it is no longer the universally dominant throughput strategy. These deterministic policies are comparison tools, not evidence that humans find the game fun or final economy targets.

Tests verify deadline misses, combat interruption, actual zone countdowns, existing timeout races, higher elapsed-time risk, and higher **actual catalog-item** rewards. Matched-seed samples require at least a 5% SEARCH mean-value increase and a 2% increase in the narrower Tank robot reward pool, from full timer to 10 ticks remaining; reward growth depends on the pool's value spread. Broad raid guardrails now require at least 80% Low extraction and a failure-rate increase of at least five percentage points for each danger step, rather than preserving the old timeout-heavy failure minima. Catch-up parity accounts separately for a final knockout whose recovery/stat bookkeeping has not yet completed.

**Next validation:** human playtest threat anticipation, rescue timing, and secured-loot payoff. More valuable late loot is not progression by itself; useful spending/progression and the unresolved asynchronous PvP design still matter.

The mobile usability walkthrough found that a DOWNED countdown was visible on Comms, but both rescue paths were hidden on separate tabs. A persistent DOWNED rescue prompt now appears above every mobile tab: it shows time to knockout, any competing extraction countdown, Signal revive cost/current resources, and revive-med dose count, with shortcuts to the existing controls. It explicitly reports when neither rescue is currently available. This removes a navigation/discoverability barrier; it does not change rescue timing, cost, or balance, and is not a substitute for a human fun/readability playtest.

Extraction payoff now has a non-blocking **latest-success receipt** in HUB, available on desktop and every mobile tab. Expand it to see secured loot units/value, net stash-value change, overflow sales, and the extraction stipend. The timestamp and extraction number distinguish this historical success from a later failed return. Overflow can sell older stash items, so the receipt reports net stash change rather than pretending every incoming item remained unsold. Staged supplies and unused field meds are not counted as earned loot. Receipts persist through reload/catch-up; older saves begin with no receipt.

Receipt shortcuts open the stash for **manual selling** or preparation to choose a **next purchase goal**. The goal shows the real item's benefit, catalog cost, current spendable coins, and coin shortfall, explicitly distinguishing unsold stash value. An unowned weapon is the initial suggestion; the Handler may choose a med or recharger instead. Goals are session-local UI choices, not quests or automatic transactions. Buying remains HUB-only, with existing confirmation, equipment-loss, and loadout rules. This makes the existing economy easier to understand; it does not add progression or rebalance rewards.

The full-tick starter cohort also requires at least 95% of successful Raiders at each danger level to extract strictly before the timer-zero tick, rather than relying on the expiry race to satisfy the pacing goal.

### Extraction timing and economy measurement — 2026-10-09

**Historical pre-consumption baseline:** This measurement used reusable purchased supplies. The 2026-10-10 rerun below supersedes its current-economy interpretation; retain these results for comparison.

The historical prototype survival audit compared **24 matched seeds, eight
hours each**, for five exit policies with and without paid preparation. Those
results are evidence from the prior offline implementation, not an online
acceptance command.

All profiles start in HUB with the same **500-coin experimental capital**, Tea Kettle, full Signal, and no progression or stock. No capital is added later. This tests a funded strategy, not first-session affordability. Natural zones/conditions, progression, Signal scarcity, HUB/deployment/recovery time, and incomplete final raids remain in the simulation.

- Exit requests use elapsed raid ticks: early **20**, mid **36**, deep **50**, overextended **58**. Support uses the existing audit policy. All attended policies may extract early at HP ≤50% after healing with a nonempty haul; early/mid/deep also attempt extraction at ≤6 ticks remaining. Overextended omits that fallback. Requests require legal, affordable CALL EXTRACT; autonomous extraction is never suppressed. Names describe requested policies, not guaranteed actual raid durations.
- Paid preparation runs once on arrival in HUB: sell stash through the real Handler action, buy/rebuy Aspperigo if affordable, repair it if damaged and affordable, then top stock up to three Blue Bandages, one Panic Paddles, and two Fizz Cells in that order. Stage available stock using preparation helpers. Purchases never exceed coins; no Ready Up, Calm, Pressure, or pocket action is used.
- The paid "unattended" row is **preparation-only**: HUB management but no field intervention. The found-only unattended row is the fully hands-off control.
- Current purchased loadout stock remains in persistent inventory across deployments; deployed copies are not charged as another purchase by the game. The measurement preserves that behavior rather than silently introducing consumable depletion.

#### Accounting
**Gross secured/hour:** sum each tick's increase in stash value + coins, before Handler transactions. This includes successful loot, overflow conversion, stipends, and failure-pocket recovery if present, but excludes unextracted backpack loot. Selling stash into coins preserves value rather than adding another reward.

**Retained net/hour:** `(ending retained wealth - starting retained wealth) / 8 hours`. Retained wealth includes stash, coins, purchased stock at catalog replacement cost, and owned equipment. Equipment is valued at catalog replacement cost less one repair-cost liability if damaged, floored at zero. This is an explicit retained-utility proxy, not a weapon resale price or linear durability depreciation. Unextracted backpack/field-med copies and Signal are not assets in this calculation. Purchases reduce coins and add assets; do not subtract purchase/loss costs again.

**Replacement proxy/hour:** `(gross secured - full staged supply replacement cost for every deployment - actual repairs - weapon purchases + ending equipment value - starting equipment value) / hours`. This separate conservative scenario charges the entire staged loadout even if unused and excludes unspent stock purchases. It asks what returns would look like if deployed supplies had to be replaced each raid; it is **not the current economy** or an implemented consumption rule. Found meds have no purchase cost; found rechargers consumed cannot enter secured loot, so do not deduct their value again.

The report also lists supply purchases, weapon purchases, repairs, lost-weapon replacement value, deployed supply replacement value, median profile net/hour, nearest-rank 10th-percentile profile net/hour, successful haul size, and actual successful raid duration. Costs are diagnostic breakdowns, not additional deductions from retained net. Tests reconcile gross gains with coins/stash changes and purchase spend, check asset retention/repair accounting, deterministic paid replay, affordability, and finite report values. No new balance acceptance threshold is asserted.

| Preparation | Exit policy | Extraction rate | Retained net/hour | Replacement proxy/hour | Mean successful haul | Mean successful RAIDING minutes |
|---|---|---|---|---|---|---|
| Found-only | Unattended | 67.5% | 2,374.2 | 2,374.2 | 2,072.0 | 25.5 |
| Found-only | Early | 84.8% | 2,300.9 | 2,300.9 | 1,217.0 | 14.9 |
| Found-only | Mid | 86.6% | 2,583.8 | 2,583.8 | 1,498.8 | 18.4 |
| Found-only | Deep | 94.1% | 2,927.3 | 2,927.3 | 1,687.8 | 19.9 |
| Found-only | Overextended | 95.2% | 2,950.9 | 2,950.9 | 1,696.3 | 20.1 |
| Paid | Preparation-only | 68.5% | 2,485.2 | 2,061.5 | 2,197.3 | 25.5 |
| Paid | Early | 97.5% | 2,631.9 | 2,111.9 | 1,335.7 | 16.0 |
| Paid | Mid | 99.2% | 3,159.3 | 2,690.5 | 1,717.6 | 19.0 |
| Paid | Deep | 100.0% | 3,585.9 | 3,162.1 | 2,136.4 | 22.4 |
| Paid | Overextended | 100.0% | 3,488.6 | 3,069.8 | 2,091.7 | 22.7 |

Paid early/deep median profile returns were **2,399.4 / 3,811.8** per hour; 10th-percentile returns were **1,899.0 / 2,314.4**. These small-cohort distributions are descriptive, not confidence intervals or proof of optimal strategies.

**Interpretation:** Deep handling earns more than early handling in this cohort, even under the replacement-cost scenario. However, paid deep and overextended policies had no resolved failures. Their actual successful durations are shorter than the requested exit tick because emergency and autonomous extraction remain active. The measurement therefore does not establish that deliberately staying near the deadline incurs the intended highest risk. Nor do offline successful hauls look uniformly "modest": unattended successes are relatively large, but much less frequent. Before tuning, review actual exposure, offline reward goals, supply-stock semantics, and alternative resource budgets; do not treat a 100% sample success rate as a guarantee.

To reproduce this measurement independently of the original JSON report:

```powershell
$env:SURVIVAL_ECONOMY_REPORT = '1'
Historical prototype command; not available in this online repository.
Remove-Item Env:SURVIVAL_ECONOMY_REPORT
```

### Finite-supply economy rerun — 2026-10-10

Historical snapshot: this 2026-10-10 rerun implemented the agreed equipment/supply contracts before changing balance. Broken weapons stayed owned at zero durability and required repair; only usable weapons could equip or contribute combat damage. A working fallback was selected, with a narrated free starter restoration/supply only if no usable weapon remained. Successful raids cost one weapon durability; failure lost the equipped weapon. Shield mitigation, recharge and healing were unchanged in that rerun; its free MVP shield restoration at HUB was later superseded by BAL-1S.

Purchased loadouts now **transfer out of storage once at deployment** and clear their selections. Used supplies are permanently consumed; unused purchased meds/rechargers return to supply storage on successful extraction. Failure loses deployed supplies, not unselected stock. Found meds remain field-only, and found rechargers still extract as loot. Mixed stacks track purchased quantities separately; returned supplies do not inflate receipts, XP, stash value, or gross rewards.

Reran the same ten cohorts (24 seeds each, eight hours, 500 starting coins, identical support/extraction policies and affordable preparation order). No enemy, reward, timer, repair-price, or wear-rate tuning was added. The paid preparation loop still repairs on every HUB arrival and stages available stock for each deployment; it now buys replacements when necessary.

| Preparation | Exit policy | Extraction rate | Retained net/hour | Supply purchases/hour | Repairs/hour |
|---|---|---|---|---|---|
| Found-only | Unattended | 67.5% | 2,374.2 | 0 | 0 |
| Found-only | Early | 84.8% | 2,300.9 | 0 | 0 |
| Found-only | Mid | 86.6% | 2,583.8 | 0 | 0 |
| Found-only | Deep | 94.1% | 2,927.3 | 0 | 0 |
| Found-only | Overextended | 95.2% | 2,950.9 | 0 | 0 |
| Paid | Preparation-only | 68.3% | 2,390.0 | 157.7 | 20.6 |
| Paid | Early | 97.5% | 2,454.7 | 179.7 | 36.0 |
| Paid | Mid | 99.2% | 2,972.8 | 197.7 | 33.5 |
| Paid | Deep | 100.0% | 3,396.3 | 202.0 | 30.5 |
| Paid | Overextended | 100.0% | 3,303.4 | 200.2 | 30.3 |

The retained-net definition above remains unchanged: only secured stock/equipment are assets; supplies still in the field at the eight-hour cutoff are excluded. For paid deep play, the mean ending at-risk supply value was **122 coins/profile**. The report now separates deployed, returned, used/lost, and ending at-risk supplies and verifies `ending stock = starting stock + purchases - deployed + returned`. The full-deployment replacement proxy remains a conservative scenario that discards unused supplies, not the agreed return-on-success economy.

Paid early/deep median net/hour is now **2,237.0 / 3,598.5**; p10 is **1,683.5 / 2,150.1**. Paid deep play purchases **202.0** supply value/hour, uses or loses **174.3**/hour, and returns **234.2**/hour from deployed stock. These are accounting breakdowns, not extra deductions from net. All paid cohorts recorded **zero weapon breaks** because their policy repairs every return; zero-durability correctness is exercised by focused engine/UI/save tests, not claimed from this strategy.

**Decision:** Keep finite supplies and repairable broken equipment. Deep handling still rewards support (about **38%** more net/hour than paid early play), but paid deep/overextended resolved extraction remains 100% in this sample, with actual successful raids averaging **22.4 / 22.7 minutes**. This is not evidence of guaranteed survival or of mandatory full-duration exposure. Before implementing combat-based wear, compare repair-every-return, low-durability repair, and repair-at-zero policies against actual encounter counts, fallback time, breaks, losses, and net returns. A flat repair fee makes delaying repairs potentially much cheaper; do not assume the current frequent-repair audit represents optimal upkeep. Only then test combat-based wear as an explicit risk/cost experiment, rather than raising enemy damage to compensate for former reusable supplies.

The reproduction command above emits this latest measurement. Save version 13 migrates legacy active duplicated supply stock once; completed raid history is not charged retroactively.

## 10. Legal Positioning
Parody enjoys some protection, but we do **not** use the "ARC Raiders" trademark, logos, names, lore text, or assets — especially important for app-store distribution. Branding is original; positioning is "affectionate parody of extraction shooters" generally. All names in the parody table above are original to this project. See [docs/lore/content-guidelines/LEGAL_GUARDRAILS.md](lore/content-guidelines/LEGAL_GUARDRAILS.md) before adding new lore or content.
