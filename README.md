# AFK Raiders Online

Documentation entry point: [docs/START-HERE.md](docs/START-HERE.md).

## Product direction

AFK Raiders Online is an autonomous zero-player RPG inspired by extraction shooters, expanding the [original solo concept](https://github.com/DanJ210/afk-raiders) with live social integration.

You are the Handler, not the Raider. The intended game plays itself: Raiders carry out their activities and resolve encounters without requiring the Handler to move, aim, click first, or respond to every event. Social integration adds encounters between real, human-owned Raiders within the same server-owned raid; it does not replace autonomy with mandatory live participation.

Raiders act autonomously; encounters are resolved by server-owned rules rather than Handler click speed. Experimental encounter factors and broader Handler intervention rules are not validated or approved beyond the bounded slice below.

**Confirmed product direction:** Raiders reside in **Desperanza** between raids, autonomously join ongoing shared raids, organically meet other actual Raiders, return home, and repeat without invites or a Handler redeploying them. The Handler monitors comms and influences the Raider only through spendable Signal actions, without mandatory moment-to-moment input.

**Autonomous Raider economy (confirmed 2026-10-17):** Like Godville, the Raider runs its own economy. **Current implementation (ECON-1/2/3b)** uses deterministic, trait-weighted preparation once per Desperanza arrival and seeded shared finite trader stock with owned Aspperigo/Vernerider field weapons. Purchases commit at the Raider's paced trader stops, and the read-only Loadout & Inventory projection shows the current cycle's stock and committed decisions. The Handler's shop, sell, equip, repair, and staging controls are retired. The free Tea Kettle is always available; Temptrest AR remains trader-only. Spend/Save Signal nudges are available as one-pass reserve shifts under a scarce 3-Signal budget; starting economy values and balance remain experimental, not validated. The current AI implementation voices committed decisions; this is current behavior, not a permanent ban on AI decision-making. The designer decision dated 2026-11-06 also permits cloud-hosted models and paid APIs as future options. See the [brief](docs/MULTIPLAYER_REBUILD_BRIEF.md#autonomous-raider-economy-confirmed-2026-10-17), [ECON-3b measurements](docs/balance/ECON-3b-report.md), and [decision authority](docs/IMPLEMENTATION_PROGRESS.md#agent-handoff-checkpoint).

**Main-game design baseline (clarified 2026-10-12):** The full [original game design](docs/GAME_DESIGN.md) remains the intended game, not just social-encounter inspiration. The Handler sits in Desperanza and observes every Raider gameplay action, encounter, and outcome through a parody Comms Log with diary and active-thread presentation. Loot tables/value, home stash/economy, preparation, survival, progression, and Handler interactions remain design scope. The server rebuild enables that game and real social encounters; it does not import the old client simulation or saves. Legacy "current implementation" descriptions are not claims about this checkout, and exact tuning remains unvalidated.

**Current implementation boundary:** G1-G6 extend the S5 loop with the frozen
two-Raider-per-world gameplay cap. Microsoft S6-2 is complete; the S6-3 Azure
SQL S1 foundation is approved and deployed with durable accounts, sessions,
home/Raider state, assets, balances and request receipts behind a configurable
live-Raider cap (default 200). S6-4 is approved, migrated and deployed with an
append-only SQL domain ledger, database-enforced exactly-once settlement,
authoritative active-world checkpoints and deterministic restart completion.
Its SQL index and coordinator currently allow only one active raid world for
the whole server, so the 200-Raider cap is not a concurrency claim; S6-4b must
land before Production expands beyond a few testers. OPS-2 adds a server-enforced Production
gate: `Off` (application default), `AllowList` and `Everyone`. The live service is
currently `AllowList`, and the designer's account has completed solo gameplay.
A single Raider can start
and complete a world without waiting for a second. Access wider than the
approved designer AllowList remains disabled. Admission cadence, capacity and home interval are
experiment settings, not public matchmaking policy or validated balance.
Denied accounts receive identity-only sessions and do not autonomously prepare or
enter new raids; already-committed raids continue to settlement.

Field opportunities now have three authored variants at each of Market, Salvage Yard, and Service Depot. A world seed selects one per location, so the world still has three shared opportunities and six finite draws; the selected activity and event text differ without changing ownership or settlement. The expanded loot and opportunity weights remain experimental pending human review and broader distribution sampling.

See the [multiplayer rebuild brief](docs/MULTIPLAYER_REBUILD_BRIEF.md) for the product contract, proposed rules, architecture, and milestones.

## Implementation handoff

- [Systems contract](docs/SYSTEMS_CONTRACT.md): reconciled authority and
  terminology for Diary versus Activities/Events, shared participation, combat
  pipelines, ownership, privacy, Production boundaries, maps and future
  proposal status.

**VOICE-2 (2026-12-09, pending designer review):** the active Diary now
prioritizes the lines seen most in the 24-hour seed-101 run. Main-feed facts are
first-person, short and UI-friendly; combat has no per-round stat report; and
economy receipts retain one fact plus one joke. VOICE-1 punchlines such as the
limb count, Gear Weirdos' theoretical shield and the liquid-asset promotion
are restored. FIX-1 adds the phase-split quiet catalog
`desperanza-narration-fix1-v1`; COMBAT-ATTACK-1A advances the active narrated
catalog to `desperanza-narration-combat-attack-1a-v1`. Raw committed
Details, material routing, gameplay, RNG and rules remain unchanged; FIX-1
changes quiet-pacing cadence and presentation only. See
[docs/VOICE-2-report.md](docs/VOICE-2-report.md) for the exposure ranking,
top-40 comparison, 30-minute sample, fingerprints and parity evidence.

**VOICE-1 (2026-12-09, pending designer review):** diary writing now follows the
first-person contract in [docs/VOICE_GUIDE.md](docs/VOICE_GUIDE.md). The versioned
catalog previously became `desperanza-narration-voice1-v1`, with 4-variant Handler reactions,
12-variant settlement pools, expanded high-frequency event voice, template
guardrail tests and UX-2 first-person/no-prefix/inline-summary reconciliation.
Template selection remains presentation-only; gameplay, rules version and the
frozen outcome parity hash are unchanged. See
[docs/VOICE-1-report.md](docs/VOICE-1-report.md) for the before/after audit,
variant/frequency report and verification evidence.

**DIARY VARIETY slice 1 (2026-11-12):** Parts A/B change presentation and authored
line selection only. The continuous diary moves personality deltas, extraction
odds/greed, travel ETA and activity durations into expandable **Event details**;
the original full record is retained. AreaDiary's recurring no-effect/co-presence
suffixes are hidden only in the main sentence. Damage/shield/combat receipts stay
visible. Event-fit subsets reuse approved lines, and per-Raider narration-only
least-recently-used selection persists across raids and Hub stays without gameplay
RNG or timing changes. Narration content is `desperanza-narration-voice1-v1`, adding
authored in-world Handler-action diary reactions without enabling new AI
generation; gameplay
remains `desperanza-bal-4-arm3-econ3b-ko1-v1`. No new lines or live-AI features were loaded.
See the [audit and per-trait/pool measurements](docs/DIARY_VARIETY_AUDIT.md).
Part C draft-only content awaits designer review; repetition targets are not met
for all traits.

**DIARY VARIETY D3/E2 (2026-11-29, pending review):** private singleton events
can select approved asides behind the default-off
`DiaryVariety:NewPoolEnabled`; shared events retain the existing shared aside.
E1 loaded 152 approved production rows for local measurement, and E2 Part B
brought committed location/activity/source, extraction-outcome and positive
shield-loss gates to 87 selection-ready rows with 65 still dependency-blocked.
F3 records the 2026-11-30 F2 review and loads 54 approved Area
diary/activity/personality rows, bringing the off-by-default production pool
to 206 approved rows with 141 selection-ready and 65 dependency-blocked.
The blend keeps `NewPoolLegacyWeight` at 8, missing facts or failed exact
activity gates fall back, and gameplay/rules/fingerprints are unchanged. See the
[D3 report](docs/DIARY_VARIETY_D3_REPORT.md) and
[E2 Part B](docs/DIARY_VARIETY_E2B_REPORT.md) and
[F3 reports](docs/DIARY_VARIETY_F3_REPORT.md).

- [Implementation progress](docs/IMPLEMENTATION_PROGRESS.md): authoritative agent handoff checkpoint, marked step checklists, milestone status, verification evidence, and next actions.
- [Main-game coverage map](docs/IMPLEMENTATION_PROGRESS.md#main-game-design-coverage-map-2026-10-12): implemented/partial/missing original systems, multiplayer adaptations, and proposed G1-G7 delivery beginning with complete Comms and the loot/value/home loop. This is a roadmap, not new runtime behavior.
- [BAL-2 proposal](docs/balance/BAL-2-proposal.md): approved experimental robot profiles, replacement defeat rewards, allocation/extraction contract, weapon-inventory deferral, paired-measurement plan and self-contained implementation prompt. The [ledger](docs/IMPLEMENTATION_PROGRESS.md#agent-handoff-checkpoint) tracks implementation and verification.
- [BAL-4 tuning proposal](docs/balance/BAL-4-proposal.md) and [BAL-4 experiment arms](docs/balance/BAL-4-arms.md): the measured first arm, the 2026-11-03 designer decisions and bands, and the three measured follow-up arms (High HP 45 restored, 25% overflow sell-back, first-24h High readiness gate) with comparison tables and open accept/hold decisions.
- [Copilot instructions](.github/copilot-instructions.md): project-wide implementation guardrails and progress-maintenance workflow.
- [Copilot CLI workflow](docs/COPILOT_WORKFLOW.md): reusable `/afk-slice` and `/afk-content` skills, read-only invariant reviewer, release hook, prompt template and one-shot CLI examples.
- [Activity content authoring](docs/CONTENT_AUTHORING.md): JSON layout, field meanings, line/caption limits, context tags, voice rules, worked example and lint fixes.

Read these alongside this README before extending the game. The progress ledger distinguishes completed technical work from unimplemented proposals and unvalidated balance.

## Current implementation: Desperanza duty and shared autonomous raids

This is a clean server-owned implementation. It does not load prototype saves or run the prototype's browser simulation. In Development, seven fixed identities can enroll for autonomous duty. The sign-in page can idempotently start five additional observation accounts (`raider-003` through `raider-007`) without creating duplicate Raiders. Development retains the two-Raider world limit. Explicitly enabled LiveTesting raises the world participant limit to `LiveTesting:WorldRaidCapacity` (default 200), allowing a single active test world to admit the eligible Raiders up to that configured limit. LiveTesting remains private and in-memory and does not change Production's configured gameplay policy. Raiders hang out in Desperanza for **10 minutes on enrollment and after every return**, then queue automatically for free when duty is enabled. The optional **Ready Up (2 Signal)** button spends 2 Signal to skip the remaining stay and resume paused duty. Queueing does not bypass the 30-second admission pulse or world availability. Deployment begins in a single-person pod for a 60-second tunnel-to-surface trip. The Development-only cohort action and synthetic identities remain unavailable in Production and LiveTesting.

Load probes preserve the Production two-Raider world topology by default. Expanded-world benchmarking is opt-in through `--expanded-world --world-capacity=<capacity>` in `AFKRaiders.LoadProbe` and `--expanded-world --world-capacity=<capacity>` in the Live S1 probe; probe output reports the enforced world capacity.

**BAL-2/BAL-4 danger robots and defeat rewards (experimental):** Low/Medium/High robots use 12/8/3, 22/12/3, and 45/18/4 HP/raw-damage/round profiles at five-second rounds (BAL-4 Arm 1 restored High 45 HP after the first arm's 40 HP measurement). A committed robot defeat replaces the selected Service Depot opportunity's two generic draws with exactly two shared world rewards. Positive capped-damage actual participants are ranked deterministically and allocated the two items round-robin at defeat; the Depot's 10-second search and its +2 greed/+1 mood completion gain no longer occur. No claim is created on escape or without an eligible contributor. High cargo uses experimental weights 25/25/15/35 for item values 35/60/150/900, respectively; the existing 12% slot-B weapon chance and two-slot structure are unchanged. Rewards remain subject to current extraction, KO, and single designated pocket behavior. Raiders retain at most four distinct owned weapons; overflow is deterministically liquidated at **25% of catalog value** (floor; Kettle 0) after securing or before autonomous preparation, with private receipts (BAL-4 Arm 2). During a Raider's first 24 hours (server-owned enrollment age clock), it is not offered or admitted to a High raid unless it deploys with a usable weapon, a carried medical supply, and an unbroken shield; blocked Raiders fall back to the next Low/Medium world and mature Raiders are unaffected (BAL-4 Arm 3). BAL-1 weapon behavior, BAL-1S shield values, once-per-raid weapon wear, trader-only Temptrest, deterministic allocation and once-only settlement remain unchanged. Best healing for solo High is an aspiration only: lesser-loadout wins remain legal, with no mature-play equipment gate or nonlethal floor. These values remain experimental, not balance-certified. See the [BAL-2 proposal](docs/balance/BAL-2-proposal.md), [BAL-4 proposal](docs/balance/BAL-4-proposal.md), [BAL-4 arms](docs/balance/BAL-4-arms.md), and [checkpoint](docs/IMPLEMENTATION_PROGRESS.md#agent-handoff-checkpoint).

**COMBAT-ATTACK-1A fixed-equivalent profiles:** normal worlds use one
deterministically selected AFK-original attack name for each shared robot
round. Anxietick uses 8 raw damage, Passive-Aggressor Drone 12 and Roomba
Prime 18; the selected name is the only round-level variation, while outgoing
weapon damage, HP, rounds, shields, supplies, KO, extraction and BAL-2 rewards
remain unchanged. The durable checkpoint pins the profile and completed
selections, and killing rounds retain the attack receipt with no retaliation.
Reviewed names and raw values appear in Activities & Events without exposing
selection keys or weights. The versioned catalog is documented in
[COMBAT_ATTACK_PROFILES.md](docs/COMBAT_ATTACK_PROFILES.md). Test-only
fast-pacing fixtures retain their historical 8/10/10 generic fallback.

A knockout settlement runs once, returns the Raider to a persisted Desperanza
Medical Wing and withholds raids, trade nudges and Home preparation for the
one-hour recovery. The Handler can spend 3 Signal for one idempotent
**Discharge**; natural timeout wins an exact tie and resumes paced
preparation at the recovery instant. Restart replay preserves the start,
deadline and exit state.

The Hub roster shows actual enrolled residents. Home life advances through
lore-backed visits at Last Call Canteen, Hatch Outpost, the Water Ration Desk, Hydroponic
Arguments and the existing preparation stops; a paused or offline Raider
continues the same cycle. Display-only staged activities wrap those existing
Hub deadlines at the Medbay, Coupon Barons, Gear Weirdos, A.R.C. paperwork
queue, rumor board and gate queue. The bundled catalog now also contains the
effect-free “Arguing with the vending machine” and “Locker inspection”
alternatives. `Now` shows the server-confirmed activity header, changing stage
caption and 5%-step progress; the browser never owns or completes the timer.
Captions do not add Diary rows. A staged activity starts and finishes/interrupts
with one Diary line and owns the Hub silence window, so legacy quiet filler
yields until the final line. The catalog has no gameplay effects, and it does
not imply healing, a trade or a repair without a separate committed receipt. A paused Raider may autonomously visit the Canteen
for 5 coins, charged once when the visit begins; active-duty visits and
minute-level Comms are
effect-free. Raiders with fewer than 5 coins choose another activity rather
than spending into debt. These activities do not grant health, Mood, Greed,
gear, readiness or raid advantages, and browser reads/countdowns cannot start
or finish them. Optional Diary reactions now use a 120-second ordinary
minimum, 120-180-second quiet range and 180-second Home silence cap while
material gameplay facts remain immediate. Ready Up is authenticated and
retry-deduplicated, cannot interrupt an active raid, and costs 2 Signal but no
coins. The server applies existing Signal regeneration before checking funds,
charges once on success, and rejects insufficient Signal without changing duty
or queue eligibility. The button shows the cost and is disabled when
unaffordable. Waiting for automatic admission never spends Signal. Focused
client validation: `node --test web\tests\readyUp.test.mjs`.

The Handler console shows home, paused, queued and in-raid status through one mobile-first shell. A pinned bar keeps **Signal**, the current raid's **Backpack** and **Credits** visible. **Condition** is live during a raid; at Home it is muted and explicitly historical (`Last raid: Knocked out` or the committed terminal value), with no synthesized recovery or `40/40` fallback. Tapping a stat opens plain-language help. The `Now` strip labels Hub, Gate, Deploying, Searching, Encounter, Extracting, Returning or Recovering; shows elapsed "for 3 min" time and a Deploy → Search → Extract rail; and displays committed robot, Raider Condition and shield bars during a five-second-round fight. **UX-MOTION** replays only accepted state with short CSS-first bar, loot, receipt and Diary motion; the Inbound deadline is red, extraction is amber, and Knockout orders the grey/strikethrough/Diary moment. Initial/reconnect catch-up and inactive panels snap to state, hidden tabs do not animate, and reduced-motion mode makes every change static. It names actual stationary same-location or Hub Raiders by callsign only and never advances simulation from the browser. At Home, `In the hub` comes from current `hubResidents` and includes each resident's plain current errand/status; in a raid, the Raider roster lists only current co-present callsigns. **UI-FIX-2:** during a live raid, the Raider tab adds an **Around me** card (all Raiders in the same world by callsign with location and plain-words activity, a per-location occupancy list, opportunities with plain status and participants, the current robot with its attack name, Condition bar and participants, hazard warnings in words only) and the Now strip shows a compact version. Both show the raid deadline as **The Courtesy Flash**, with stage words plus a 5% bar (`Sky clear` → `Siren testing` → `Warheads warming` → `Inbound`), never exact seconds, odds, IDs or damage numbers. The Diary gets at most one beat per Raider per stage crossing (Inbound uses the Fast lane) plus an authored landing line when the deadline clears a still-deployed Raider. An already-Downed Raider keeps its original `CauseOfDefeat` and gets no second deadline-expiry event; clearing and KO settlement are unchanged. A Raider in transit appears under "On the way", Home never shows raid players, and no Around me card renders at Home. A 30-minute admission watchdog logs and displays an overdue gate wait but never forces a solo world or mutates a preparation plan. The background clock records a failed tick and retries instead of stopping autonomous time. During a raid only, the loadout card immediately below Now shows shield **Charge**, separate gear condition, weapon condition and automatically used supplies; its collapsed/full choice is device-local. `Handler`, `Diary`, `Raider`, `Gear` and `Records` are the same tabs on mobile and desktop. Handler uses one card per existing Signal action with committed availability/reason copy and accepted, pending, applied, rejected or expired receipts. **Diary** is the default ambient/personality stream. With LIFE disabled, the coordinated **Activities & Events** view inside that tab shows current/recent authoritative search, hazard, shared-outcome, robot-round/final-turn, extraction and settlement facts; LIFE-enabled raid rows move to Diary/details and remain retired after return Home, while Hub/non-raid rows stay in Activities & Events. Common results include recipient/count or damage credit without another Raider's private item details. Concise material outcomes can also receive Diary summaries. **UI-FIX-5** adds device-persisted exclusive **All / Raids / Fights / Loot / Hub / Handler** chips that only hide rows. Tapping a combat beat expands a committed inline receipt for attacks, rounds, robot HP, owner Condition/shield start-to-end, callsigns, qualitative cumulative participation, outcome and dropped loot; unavailable older receipts stay collapsed with the A.R.C. Records message and are never reconstructed. The Raider tab adds **This raid so far** during a raid and an explicitly historical **Last raid** at Home. **Gear** remains economy read-only while showing weapon/shield detail, owned and staged supplies with limits, current Temptrest stock and first-person committed preparation thoughts. Stash and Backpack items can be Appraised through the authenticated request only when the item is currently owned; no buy, sell, equip, repair or staging controls are available. Records and the matching latest inline Diary settlement show the committed outcome, knockout cause, lost Backpack value, pocket-saved item, payout, post-settlement balances, full secured manifest and top-item appraisal; career totals are summarized by danger tier with the full committed table behind **More**. Development alone can open raw diagnostics; normal play exposes no internal IDs, hidden modifiers, odds or model status. Each Desperanza arrival runs one serialized preparation pass before admission: sells eligible stash loot at G3 value (Hoarder retains its three most valuable items), repairs/equips the best usable weapon, buys/stages supplies within existing limits, and records owner-private committed decisions. It runs without Handler presence; repeated scheduling cannot repeat its transactions or race raid admission. **HUB-5 paced errands (experimental timing):** after a raid return, the decisions are fixed at arrival but committed gradually as the Raider walks the Hub. It spends one minute collecting themselves, then visits one desk at a time, at most 45 seconds apart: Pawn Desk, Coupon Barons, and OopsAll Claims Window for sales; Gear Weirdos for repairs and weapons; Stitch-It Aid Window or Bravado Battery Kiosk for supplies; and Field Depot Counter for staging. It then rests at Last Call Canteen or the Hatch Outpost, finishing at least two minutes before the 10-minute deadline. Coins and stock change only when each stop commits, and the current errand is summarized in the Now view. Ready Up skips the rest and hurries any remaining stops into an immediate commit before queueing. Enrollment and fast pacing still prepare instantly. Hub idle activities resume one minute after the rest. The Handler cannot mutate Raider inventory or sell Stash contents. An extraction call creates a shared vehicle event; a second Raider must independently commit to extracting and be at the exact platform during its active call/boarding window to join. Shared extraction events, `Now`, Nearby Raiders and Around me `With me` use only those server-committed participants; the world roster still shows all admitted Raiders and their public locations. Each Raider departs and settles their own haul independently. Pausing stops future admissions only. Existing journeys, searches, the salvage encounter, robot combat, and extraction continue if the Handler closes the browser or does not respond. There is no invite or mandatory per-raid deployment decision; autonomous admission starts the pod trip.
If a durable restart finds an interrupted preparation visit whose errand plan is
already empty, startup completes that visit as-is: it replays no purchase, sale,
Credit, Signal, item or RNG action, writes one owner-private Details fact, and
then leaves normal admission eligibility unchanged. Valid persisted errands are
restored instead; the recovery path never substitutes for them.

Both the Diary and Activities & Events lists are newest-first. If the Handler
scrolls into older Diary entries, a new arrival is announced without moving the
viewport; the jump control returns to the newest entry.

S6-5 stores private journal rows in Azure SQL in the same transaction as the
state they describe. Each account has a monotonic cursor; the Vue client pages
missed entries after reconnect and receives an explicit snapshot reset when a
cursor is older than the 30-day retention window. SignalR sends invalidations,
not private journal payloads. Recent owner-filtered Activities/Events receipts
and shared-recipient metadata are also retained in the durable Handler state,
so a restart does not erase the current event history or require replaying
loot, economy or settlement effects. Production projections do not use the
legacy `Comms` collection as a fallback; the paged private journal is the
player-safe source. Pre-S6-5 process-local history is not backfilled.

Diary pacing and the unified raid/Hub presentation are controlled by
`DiaryVariety:PacingEnabled`, default `true`. Its release threshold and jitter
cadence live under `DiaryVariety:Pacing`. Pacing stores only released visible
entries in the private journal; raw committed events remain available through
Development diagnostics. Result-bearing searches, contests/cooperation and
robot-cargo allocations outrank starts and silence filler. Multiple item
allocations in one search or fight are merged into one line with the
highest-value item first. Filler is used only when no committed outcome/start
is queued. Quiet pools are separate for Hub, Gate, in-raid lulls and recovery;
they never paraphrase Now or use a "waiting at..." family. A quiet line has no
exact repeat in the previous 30 entries, its template family is absent from the
previous five, and the next quiet line waits a presentation-only 6-10 minutes.
Priority outcomes bypass
ordinary gaps. The setting is presentation-only: it
does not advance simulation, consume gameplay RNG, select outcomes or add
Handler-controlled gameplay. The released visible entries use the S6-5 durable
private journal/cursor path so reconnect pages the same feed.

The Handler Outfitter mutation surface has been removed. The Raider Loadout & Inventory panel shows committed equipment, owned and staged supplies, coins, primary trait, latest preparation decisions, and current shared trader stock. Trader inventory rotates every ten-minute Hub cycle: the Tea Kettle is always free; one non-starter weapon and three supply types have finite stock at catalog prices. Trader commits are serialized and deduplicated. Preparation values are experimental, not validated balance. Route-retirement and read-only UI assertions run from the workspace root with `node --test web\tests\outfitter.test.mjs`.

**ECON-3b Signal nudges (experimental):** Handlers start with 3 Signal, receive 1 per 60 minutes, and bank at most 9. Ready Up costs 2; Call Extract costs 3; Calm and Pressure cost 1. Spend and Save each cost 3 and may be requested while the Raider is on a raid or at the Hub. Spend lowers the trait-based cash reserve by 20 percentage points; Save raises it by 20, clamped to 0-80%, for the next autonomous economy decision pass only. Insufficient Signal is rejected before charge as `insufficient_signal`, idempotently per request ID, without consuming the pending slot. A second pending nudge is rejected before charge; retries with the same request ID are idempotent. If admission happens before the next decision pass, the nudge expires there and its 3-Signal cost is refunded once with a journal entry. Spend intentionally leaves repair affordability exposed. Signals never select a specific item or bypass purchase validation. The separate [ECON-3b balance report](docs/balance/ECON-3b-report.md) measures scripted Handler policies; served rules remain Arm 3 and combined Arm 4B+5 results are measurement-only.

**ECON-2 timing assumptions are experimental:** the cycle index is the floor of UTC server time divided into ten-minute intervals from the Unix epoch. Plans remain fixed at arrival; a purchase is revalidated at its trader stop against the cycle active at that stop, then the next legal policy-ranked stocked option is tried if the planned item is gone. A stop after a cycle boundary uses the new cycle's stock. Aspperigo and Vernerider together are weighted for about 5% of field draws; this is not validated balance.

Owned supplies and staged field quantities are displayed from the server's committed projections. Preparation uses owned stock before buying; admission moves staged units into the raid once, unused supplies return on safe extraction, and used supplies stay consumed. Existing limits remain four medical items and two shield rechargers.

Equipped weapon and shield cards use the committed condition percentage and the UX-2 condition words. Charge is always labeled separately from condition. The in-raid card shows empty/broken and low-state warnings without exposing mitigation, damage ranges or multipliers. The same values feed Gear, and reconnect takes the committed live projection rather than client prediction. Focused loadout tests run with `node --test web\tests\armament.test.mjs`.

## Run locally

**Microsoft S6-2 is complete after live designer verification.** S6-3, S6-4 and OPS-2
are approved, migrated and deployed on Azure SQL S1; the live Microsoft
account survived a Container App restart. Production `AllowList` gameplay was
verified by the designer. S6-5 journal/cursor/reconnect is locally verified and
stopped for designer review; the S6-4b multi-world design remains a
prerequisite for wider access. The current implementation requires HTTPS. Without a named SQL
connection it uses the in-memory Development store; with
`Persistence:ConnectionStringName` set it uses EF Core/Azure SQL for accounts,
durable sessions, home/Raider state, inventory, balances, request receipts, the
append-only domain ledger and active-world checkpoints. SQL recovery resumes
the last committed in-flight raid and uses void/fallback only when its
checkpoint is corrupt or unreadable. Google and Key Vault are deferred.
Setup and limitations are recorded in [the S6-2 report](docs/S6-2-report.md)
and [the S6-3 setup/report pair](docs/S6-3-setup.md).
S6-2c targets Microsoft-only sign-in; Google and Key Vault are deferred.
Providers are independently optional. Hosted credentials use Container Apps
secrets referenced by `Identity__Microsoft__ClientSecret`, not
`Authentication__Microsoft__ClientSecret`; the client ID key is
`Identity__Microsoft__ClientId`. See the
[identity setup checklist](docs/S6-2-identity-setup.md) for local user-secrets,
the approved Azure callback, bounded ingress trust and rotation/manual checks.
S6-2e selects Production for the hosted identity app, blocks fake identities and
volatile gameplay, and renders the actual `/health` environment with identity-only
account controls. Proxy trust is the documented `100.100.0.0/17` platform range
plus the managed loopback hop; see the checklist for evidence and restrictions.

1. Prepare a trusted .NET development certificate, then export its PEM
   certificate and unencrypted private key to a private local directory
   outside the repository. For example, after creating the directory:

   ```powershell
   dotnet dev-certs https --trust
   dotnet dev-certs https --export-path "$env:USERPROFILE\afk-local-cert\localhost.pem" --format PEM --no-password
   ```

   Protect the private key and remove the exported files when no longer needed.

2. Start the server in Development mode:

   ```powershell
   $env:AFK_AI_MODEL_PATH = 'C:\Users\DanJ2\Models\Phi-3.5-mini-onnx'
   $env:Identity__PublicOrigin = 'https://localhost:5173'
   dotnet run --project server\AFKRaiders.Server --launch-profile https
   ```

3. In a second terminal, start the HTTPS browser client:

   ```powershell
   cd web
   $env:VITE_HTTPS_CERT = "$env:USERPROFILE\afk-local-cert\localhost.pem"
   $env:VITE_HTTPS_KEY = "$env:USERPROFILE\afk-local-cert\localhost.key"
   $env:VITE_API_PROXY_TARGET = 'https://localhost:7027'
   $env:VITE_ALLOW_UNTRUSTED_LOCAL_PROXY = 'true'
   npm run dev -- --host localhost --port 5173 --strictPort
   ```

   The proxy certificate bypass is permitted only for an HTTPS loopback
   target and is for local development only. Install dependencies with
   `npm ci` if they are missing.

4. Open `https://localhost:5173`, select a development identity, sign in and
   confirm the draft age gate. Wait ten minutes or use Ready Up to queue
   early. Use a second independent browser session for the other identity.
   The browser uses a secure, HttpOnly cookie referencing a server-side
   session rather than a bearer token in local storage.

The fake sign-in is available only in Development with its explicit
configuration flag enabled; gameplay endpoints are additionally available
in explicitly enabled `LiveTesting`, but unavailable in Production. Do not
expose either in-memory environment without the approved private-ingress gate.

The model path is local configuration, not a bundled model. Set it in the same terminal that launches the backend (or use `AI:ModelPath` configuration). Without an available model the game remains authored-only. Check `http://localhost:5029/api/dev/status`: `ai.available` must be `true` for live asides. Missing configuration/directory now logs an explicit startup warning; initialization failures log their exception. A blank `AI:ModelPath` no longer masks `AFK_AI_MODEL_PATH`. Changing the launching terminal's environment does not reconfigure an already-running backend; restart it when ready. In-memory Development state is lost; SQL-configured durable state survives.

## Offline narrator spike

`NARRATOR-SPIKE` is a standalone blind evaluation tool, not a game-server or
runtime integration. It uses synthetic N01-N20 fact packets, local catalog/lore
files, six explicitly configured Foundry deployments, local Phi-3.5 and
authored templates. It never reads live Production data and does not change
rules, fingerprints or gameplay. See the
[setup guide](docs/NARRATOR-SPIKE-setup.md) for exact Foundry portal, Entra
keyless access and scoring steps.

```powershell
dotnet run --project tools\NarratorSpike\NarratorSpike.csproj -c Release -- --self-test
dotnet run --project tools\NarratorSpike\NarratorSpike.csproj -c Release -- --config tools\NarratorSpike\narrator-spike.example.json --estimate
```

## Combined artifact and private Azure live-test hosting

OPS-1 packages the existing bounded game as one same-origin
ASP.NET artifact. The Vue/Vite app uses the existing relative `/api` and `/hubs`
requests; no second browser-side simulation is introduced. `dotnet publish`
builds `web/dist`, copies it into the publish output's `wwwroot`, and the ASP.NET
host serves the SPA at `/` with static-file/default/fallback behavior. Service
metadata moved to `/health`; it reports the service name, environment, current
rules version, persistence type and whether gameplay endpoints are
enabled, without player state.

From the repository root:

```powershell
npm --prefix web ci
node --test web\tests\*.test.mjs
npm --prefix web run build
dotnet test tests\AFKRaiders.Server.Tests\AFKRaiders.Server.Tests.csproj -c Release
dotnet publish server\AFKRaiders.Server\AFKRaiders.Server.csproj -c Release -o artifacts\combined
node tools\verify-combined-artifact.mjs artifacts\combined
```

The publish target also runs the Vue build and installs locked web dependencies
only when `web/node_modules` is absent, so a standalone publish does not omit the
SPA. The verifier rejects a missing Vue entry point/static asset, a
server/client/README rules-version mismatch, or a bundled ONNX/GGUF model.

The normal Development experience remains unchanged. A separate
`LiveTesting` environment enables real-provider identities and
in-memory SignalR/gameplay only when `LiveTesting:Enabled` is explicitly true.
For isolated local checks:

```powershell
$env:ASPNETCORE_ENVIRONMENT = 'LiveTesting'
$env:LiveTesting__Enabled = 'true'
dotnet artifacts\combined\AFKRaiders.Server.dll
```

Do not expose that local command over an unprotected network. In `Production`,
development enrollment, `/api/dev/status`, `/api/dev/catalog`, and
technical-journal transport are unavailable. Player gameplay remains closed
when `Gameplay__Mode=Off`; when `AllowList` or `Everyone` enables it, the server
requires a configured durable `AfkRaidersSql` connection and fails startup
instead of falling back to in-memory state. Normal clients use the
authenticated `/api/gameplay/status` route. The release guards are covered by
focused ASP.NET integration tests.

The preferred Azure target is a Linux .NET 10 App Service. The Bicep in
[infra/live-test/main.bicep](infra/live-test/main.bicep) remains the reviewed
App Service definition. During the 2026-11-30 deployment, all available
subscriptions/US regions reported zero operational App Service quota for both
B1 and F1 and no self-service quota request path was available. The actual live
test therefore uses one **Azure Container App** replica on one Container Apps
environment, with external HTTPS ingress restricted to the operator's single
public IPv4 `/32`. This preserves one in-process server, private ingress and
WebSocket-capable live traffic. S6-3 and S6-4 are deployed with Azure SQL S1
durability. S6-5 remains blocked on a multi-world design; no autoscale,
multi-replica deployment or model upload is enabled.
Structured Container Apps/Log Analytics logging is enabled without gameplay or
secret-management coupling. See
[infra/live-test/README.md](infra/live-test/README.md) for the required Azure
inputs, current resource names and deployment commands.

CI runs full validation for `main` pushes and ready pull requests when files
outside `docs/**`, Markdown and editor-only configuration change. Draft pull
requests are skipped until marked ready for review. The workflow uses one
runner for the SQL contract tests, web checks, server suite, publish and
migration bundle, caps the job at 20 minutes and retains the combined artifact
for seven days. The live-test deployment workflow automatically downloads the
artifact from every qualifying successful same-repository `main` CI push
rather than rebuilding. It verifies the SQL migration bundle,
external ingress, one
minimum/maximum replica and port 8080, builds
and pushes a container image from the exact tested artifact on the GitHub
runner. A protected `live-test-database` job applies the exact tested EF
migration bundle before the image update. The application update then merges
the image and approved Production, persistence and capacity non-secret
environment values, preserving secrets and unrelated environment references.
Its HTTPS post-deploy smoke requires Production/gameplay disabled and provider
discovery HTTP 200 with Microsoft enabled/fake sign-in disabled. It fails without
widening ingress if the runner is not allowlisted; failure does not undo the
updated revision. The workflow does not query or require
ingress access-restriction rules; those remain an infrastructure/operator
concern. The GitHub `live-test` environment keeps the dedicated OIDC subject
and branch policy, but does not require a manual reviewer; failed or
pull-request CI runs do not deploy.

The repository's OIDC customization was read before this configuration was
documented: `use_immutable_subject=true` and the prefix is
`repo:DanJ210@16159685/AFK-Raiders-Online@1421607075`. The federated credential
subject for the environment job is therefore exactly
`repo:DanJ210@16159685/AFK-Raiders-Online@1421607075:environment:live-test`.
The deployment identity receives only Container Apps Contributor on the target
app, AcrPush on the existing registry, and Reader on the environment. Azure
client secrets are not used by GitHub; a separate app-only Entra secret is not
required for the active IP-restricted ingress model.

From an allowlisted operator network, run the operational smoke:

```powershell
$env:AFK_LIVE_TEST_URL = 'https://<approved-live-test-host>'
$env:AFK_LIVE_TEST_MODE = 'ip-allowlist'
node tools\live-test-smoke.mjs
```

`ip-allowlist` runs the functional SPA, health, two-identity, SignalR, polling
and autonomous-cycle checks without sending Easy Auth cookies. Rejection checks
are intentionally separate: run `ip-allowlist-blocked` only from a network that
should receive HTTP 403, and run `easy-auth-rejection` anonymously against an
Easy Auth-protected host to verify HTTP 401 or a login redirect.

The preferred future App Service path uses:

```powershell
$env:AFK_LIVE_TEST_MODE = 'easy-auth'
$env:AFK_LIVE_TEST_EASY_AUTH_COOKIE_ONE = '<first-session-cookie>'
$env:AFK_LIVE_TEST_EASY_AUTH_COOKIE_TWO = '<second-session-cookie>'
node tools\live-test-smoke.mjs
```

A separate focused server test confirms an access token from one in-memory
process receives `401` after an isolated process restart.

This is restart-destructive staging, not Production readiness. A process
restart, deployment, revision recycle or scale operation invalidates every
development access token and erases Raiders, Hub duty, inventory, raid state,
results and statistics. Reconnect restores nothing and must not be presented as
recovery. Durable accounts, authoritative state, production identity, crash recovery and
public matching remain S6 release prerequisites.

## G6: autonomous risk, residence and shared conditions (2026-10-14)

Current rules version: **`desperanza-bal-4-arm3-econ3b-ko1-life1a-v1`**. LIFE-1A is
the separately gated raid policy; `Life:Enabled` defaults off, in which case
new worlds retain `desperanza-bal-4-arm3-econ3b-ko1-v1` byte-for-byte. Core
mechanics and return settlement run on the server without inference or
mandatory Handler input.

LIFE-1A is controlled by `Life:Enabled` (default `false`). With it on, raids
choose server-owned search, adjacent movement, exact-location encounter join or
extraction decisions every 30 seconds, apply 8-point stay/go hysteresis, and
preserve the existing graph and resolution paths. The three
Surveying/Checking/Rummaging beats implement one exact-location search and are
not separate pre-steps; movement waits for its completion or an approved
interrupt. A 15-minute recent-search penalty and reachable unsearched-loot
preference discourage ping-pong movement. One Diary result/interruption line
describes each search with the actual place and committed result.
`Life:Below10Retreat` is a second default-off measurement flag and is invalid
unless LIFE itself is on. Neither flag adds Handler economy controls, Hub
choices, zones or JSON effects.

Terminal raid defeat loses the equipped gun, unprotected backpack loot and all remaining carried supplies. The one designated Secret Hidden Pocket item is still secured. Weapons, supplies, stash and coins left at home are not death penalties; subsequent autonomous preparation can still spend or sell them normally. Successful extraction retains the equipped weapon with the existing one-point wear and returns unused carried supplies. Loss settlement happens once and appears in owner-private Comms and the return report; autonomous recovery can equip a home weapon or obtain the free Tea Kettle rather than restoring the lost instance.

**BAL-0 measurement (2026-10-22):** the home dashboard's **Raider stats** panel shows committed-event counts for the owner's Raider in total and by danger (raids, knockout rate, HP lost to robots vs hazards, medical/revive/recharger use, robot fights and outcomes, crossed paths, shared searches, contests, loot secured/lost, weapons found/lost) plus autonomous economy totals. Stats count each settlement and trade once, are never advanced by polling, and live in server memory: they reset on restart. Preserve the deterministic [BAL-0 baseline report](docs/balance/BAL-0-baseline.md) for comparison; keep the [BAL-1 measurements](docs/balance/BAL-1-measurements.md) and regenerate current [BAL-1S measurements](docs/balance/BAL-1S-measurements.md) (64 seeds x 96h) with the same harness:

```powershell
$env:AFK_BALANCE_REPORT_PATH = "$PWD\docs\balance\BAL-1S-measurements.md"
# Optional: $env:AFK_BALANCE_SEEDS = 64; $env:AFK_BALANCE_HOURS = 96
dotnet test tests\AFKRaiders.Server.Tests\AFKRaiders.Server.Tests.csproj --filter "FullyQualifiedName~WriteBalanceReportWhenRequested"
```

BAL-0 also fixes autonomous packing: Raiders stage medical supplies and rechargers they already own, instead of hoarding them at home and raiding without healing.

**BAL-1 weapons matter (experimental):** `desperanza-bal-1-v1` snapshots the usable equipped weapon's catalog damage on admission. Each robot round rolls an inclusive integer in `damageMin..damageMax`, multiplies it by `damageMultiplier`, then rounds to nearest (ties away from zero). Independent seed/raid/robot/round/Raider keys make replay, scheduling and retries stable. Tea Kettle rolls 3-6 damage; Aspperigo 4-8; Vernerider 6-11; Temptrest AR 9-15. BAL-1 initially used Low/Medium/High HP 12/19/25; BAL-2 set Medium/High to 22/45 HP; the BAL-4 first arm briefly measured High at 40 HP, and BAL-4 Arm 1 restored 22/45 HP, keeping three/four rounds respectively. Contribution remains capped to remaining shared HP in stable identity order. Successful extraction still wears the weapon once; defeat still loses it. The solo-High best-healing condition is a balance aspiration, not an equipment gate.

**BAL-1S shields (experimental):** `desperanza-bal-1s-v1` makes shields owned Raider equipment. Each Raider gets one free Light. Light / Medium / Heavy (green / blue / pink) have charge 40 / 70 / 100 and mitigation 42.1 / 46.2 / 49.6%, and cost 30 / 90 / 300 coins at the Gear Weirdos shield desk (unlimited standing offers, placeholder names Courtesy / Reasonable / Excessive Bubble). While charge and durability remain, a hit is mitigated in full with a per-raid permille remainder carry; charge spent is `min(charge, damage)`. Durability (100 points) persists between raids and wears by charge spent x danger (x1 / x1.5 / x2). Admission refills charge only; a knockout removes the equipped shield and nothing recreates it for free. During Desperanza errands the Raider autonomously upgrades to the best tier affordable above its reserve, otherwise repairs at its trait threshold (cost rises with points restored). If a replacement is unaffordable it buys an emergency Light or deploys unshielded. Each purchase, repair and loss is journaled once and never overdraws. The home view shows the shield read-only; the Stats panel and balance report add shield counters. The Handler has no shield controls. Measurements: [BAL-1S](docs/balance/BAL-1S-measurements.md) and the [gate note](docs/balance/BAL-1S-post-BAL-1-gate.md); balance is untuned until BAL-4.

- One world-scoped zone/condition/danger profile: Light Fog (Low), Apology Weather (Medium), or Overtime Red (High). Greed carried by eligible Raiders affects the next world's condition pool, not individual weather copies. Forecasts precede environmental impacts by 10 seconds; only actual living, nontraveling occupants at impact time are affected.
- Greed grows while staying and searching; mood changes with damage/healing/support. Positive mood trims up to 5 raw damage before shields. Calm lowers greed by 12 and raises mood by 3; Pressure raises greed by 10 and lowers mood by 2. These change extraction willingness, valuable-item appetite and resilience, not just dialogue.
- Natural extraction rolls every 30 seconds, ordinarily after 900/960/1020 seconds on Low/Medium/High. Distress and deadline urgency can bypass the ordinary guard. Raiders can still ignore urgency and fail. The world closes at 1320 seconds; admission stops after 300 seconds. CallExtract interrupts unfinished activities/search without inventing rewards, follows connected paths and finishes existing travel before rerouting. At the extraction platform, calling a train or service elevator takes 60 seconds; its doors open on all four sides. A Raider who independently commits to extracting can join an already-called vehicle when they reach the platform during the active call or its 30-second boarding window. A Handler can confirm their Raider's departure once the vehicle arrives, or that Raider leaves autonomously at the window's end. The vehicle sequence therefore takes 60-90 seconds and never waits for a connected Handler.
- **Hub travel and vehicle timing are experimental:** only the initial pod ride to the surface takes 60 seconds; in-zone route legs retain their existing seeded timings. The extraction-platform route is separate from the 60-90-second vehicle sequence.
- **Development timing is not fast-forwarded in the application:** the coordinator uses its default full-speed rules. Admission pulses are 30 seconds, Hub stays are ten minutes on enrollment and return, the pod ride is 60 seconds, and the ordinary extraction checks begin after 15/16/17 minutes depending on danger. Test-only fixtures may explicitly enable fast pacing (immediate first entry and a 60-second return stay); that setting is not used by the normal Development server.
- **Long stays are retained:** three 60-65-second nonreward activities at each arrival, including Market revisits, with diary beats every 20 seconds. At the exit, an unready Raider stays and writes diary entries rather than magically finding more loot. Actual co-present Raiders may be mentioned; fictional visitors are not generated. Movement still follows the connected seeded itinerary; random wandering/revisits are explicitly deferred, not forgotten.
- Elapsed world exposure and danger increase both environmental risk and the weighted chance of valuable items from still-finite shared opportunities. Catalog prices and item counts do not inflate. Robots vary by danger but remain one shared state per world. Early extraction or knockout can be much shorter than the experimental 15-20-minute ordinary target.
- Authored medical, robot, condition and ambient pools rotate without replacement; per-Handler voice continuity survives returns. Shared asides are identical for actual recipients. Phi now uses compact object cues and an `I consider` prefill to reduce fragment/opening rejections, without weakening factual guards.

**Historical G6 verification:** 157 server tests, 5 frontend journal/lifecycle tests and production TypeScript/Vite build passed. Frozen seed/policy audits and full accounting are in the [G6 ledger](docs/IMPLEMENTATION_PROGRESS.md#g6-autonomous-riskreward-conditions-and-broader-parody-content). Low starter unattended extracted 100%; Medium improved from 88.33% to 97.08% with the fixed attended policy. **High remains severe experimental tuning:** starter unattended extracted only 1.67%, attended 53.33%; staged High unattended mean net was -13.49. Sparse ordinary High successes do not establish robust pacing. Passing the frozen slice thresholds is not general balance approval. The [C5 ledger](docs/IMPLEMENTATION_PROGRESS.md#c5---bounded-reviewed-legacy-loot-intake-2026-10-14) records the current expanded-catalog rerun: all 290 server tests passed, but staged High mean net remains negative (-16.06 unattended).

The final six-output native Phi smoke accepted six distinct sentences in 12.60-23.48 seconds after 32.58 seconds initialization; earlier candidates accepted 0/6 and 1/6. This is a small local sample, not a promised acceptance rate, latency or comedy quality. Authored fallback remains essential. **The human comedy/pacing playtest gate is still open.**

Journal badges show **Authored** or **AI-enhanced**. Expand the badge for exact source/status, an explanation and any diagnostic reason. `NotRequested` means no optional AI request was made, not a rejected output. By default, only activity starts, searches, robot rounds, travel and extraction starts are candidates for live enrichment; frequent residence diaries and other receipts intentionally remain authored. C4 makes this reviewed candidate list explicit in the [narration catalog](server/AFKRaiders.Server/Content/narration-catalog.json); diary/downed/knockout candidates are supported but not enabled. At most one live request per world may be pending. Events arriving while it is busy remain authored with `LiveBudgetBusy`, without later retrying an obsolete event. This intentionally trades enrichment coverage for freshness and bounded CPU demand; it is not counted as successful generation.

Accepted live requests use a structured, server-built prompt describing what the Raider is actually doing: place plus a short reviewed lore cue, the activity category (area task, searching, travelling, robot round, shared robot round with other Raiders present, waiting at the exit, area diary, downed), the shared condition and danger level, the robot name only during robot rounds, and an anonymous "company nearby" flag. Player names and IDs are never sent. Output is validated against terms derived from the same context: robot names and robot words are accepted only in robot contexts, and outcome, reward, discovery and combat-result words are always rejected. Desperanza resting and Hub-crowd prompts are not implemented yet.

**Current implementation:** Eligible live events observed while the ONNX model is unavailable show `NotRequested / ModelUnavailable`, with an explicit unavailable-model explanation rather than a generic "not requested." This is not a rejected generation. Intentional template-only test generators still make no live requests. Every journal entry carries the **Diary** presentation badge plus contextual badges: **Hub**, **Encounter** for crossed paths/shared encounter resolution, **Encounter + Combat** for robot events, or the existing **Support** channel. Filters use the same categories; Diary includes the entire journal, and Encounters includes actual encounter/robot event kinds even when the stored server channel is Diary. Ordinary searches are not automatically labeled encounters.

New failed live requests distinguish `Rejected:<validation reason>`, `InferenceDeadlineExceeded`, `ModelGateDeadlineExceeded`, `QueueFull`, model/worker errors and stale callbacks. Historical entries cannot acquire reasons that the old server did not retain. The total native deadline remains 25 seconds including model-gate wait; factual guards are unchanged. Model generation can still fail under load or contend with AAR/appraisal requests.

**Current aside limits (COMMS-5):** Accepted asides may contain **up to 400 characters**, in one complete first-person sentence with at least four words. There is no separate 20-word maximum. Both prompt builders request at most 400 characters; the completion budget remains **96 output tokens**, stopping at the first sentence ending or the existing 25-second total deadline. Doubling the character cap removes length-only rejections for complete 201-400-character sentences; it does not guarantee acceptance under the other guards or improve native latency. Rejection previews retain up to **400 characters**, with the original raw length and explicit truncation flag. Preview truncation affects only logging; it never cuts accepted journal text or causes a rejection.

**Actor/outcome word configuration:** These safeguards are code-owned in [OnnxGenAiNarrativeGenerator.cs](server/AFKRaiders.Server/AI/OnnxGenAiNarrativeGenerator.cs), not the authored narration JSON or appsettings. `DeniedWords` contains outcome/discovery/reward/combat terms (for example `found`, `won`, `hurt`, `loot`) and other-actor terms/pronouns (for example `raider`, `someone`, `they`, `we`). `AllowedTermsFor` derives proper nouns from authoritative location/condition context and grants robot-vocabulary/name exemptions only for robot events. `ValidateAmbientCore` checks the list, and `ForbiddenOutcomeOrActorWord:<word>` names the exact blocked token. A harmless metaphor can still hit this conservative word filter; length changes do not remove that guard. Generation and delivery use the same validation. Specific false-positive policy changes need reviewed examples rather than disabling all actor/outcome checks.

**Grounded possessives (COMMS-6):** Name and denied-word checks compare the base of ASCII `'s` possessives without changing accepted prose. For example, `Entry Tunnel's` is allowed when the server context contains `Entry Tunnel`; an unknown `Rosa's` still fails, and `robot's` remains blocked outside robot contexts. The reported 226-character tunnel aside passes intact at generation validation and journal delivery. This fixes a name-validation false positive, not a length or inference-budget problem; all existing limits remain.

**Narration follow-up verification:** 157/157 server regressions passed (excluding the unchanged, previously verified eight-hour mechanics audit), 7/7 frontend tests and production build passed. Installed-model smoke accepted 6/6 distinct asides in 5.99-9.29s; native cancellation returned an explicit reason in 0.19s. An isolated live-model browser verified actual AI-enhanced/Ready journal delivery and expanded details. These samples do not prove the cause of the historical 41 failures or guarantee future acceptance. Restart your development backend to load the changes; this clears its existing in-memory sessions/results.

Reviewed original content at `f62d088a41da951a1fbe9ed7215d2957a933ce50`: `src/content/zones/zone_conditions.json`, `zones/zones.json`, `robots.json`, `healing_items.json`, `raiding-events/ambient_events.json`, and `robot_encounter_activities.json`. Adapted themes/names under the tone/legal rules; no legacy simulation, saves or balance imported.

HUB-3/HUB-4 implement Ready Up as an optional 2-Signal shortcut into recurring admission; automatic admission remains free. G7 progression, persistence/authentication, public matchmaking and direct PvP/theft remain outside G6.

**Load these changes:** the existing user server was not stopped or restarted. Stop it yourself with Ctrl+C in its terminal, then restart:

```powershell
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:AFK_AI_MODEL_PATH = 'C:\Users\DanJ2\Models\Phi-3.5-mini-onnx'
dotnet run --project server\AFKRaiders.Server
```

Reload and re-enroll after startup; with `Life:Enabled=true`, check for
`desperanza-bal-4-arm3-econ3b-ko1-life1a-v1`. Flag-off development reports the
old rules version above. Restart clears in-memory duty, inventory and results.
Model initialization may take a minute; authored gameplay/narration does not
wait on inference.

### Historical pre-G6 Comms and area residence (2026-10-13)

The following records the earlier repair; the G6 section above supersedes its condition/risk boundary and prompt wording.

- **Experimental normal target: 15–20 minutes**, not validated balance. Every arrival at Market (including the return visit), Salvage Yard, Service Depot, and Extraction Platform includes three server-deadlined nonreward activities after any finite search/combat: surveying approach/exit markings, checking footing/straps/cover, and rummaging empty fittings for route clues. Each takes 60–65 seeded seconds. Travel, finite opportunity cutoffs, robot rounds, and extraction retain their existing timings. Emergency extraction and knockout can finish earlier.
- Activities have real start/completion records and active threads; they do **not** mint loot, reroll opportunities, modify stats, add enemies, or enable G6 conditions. The old fast demonstration pacing is now an explicit **test-only constructor fixture**, never the runtime default.
- Every committed event passes through the immediate canon fallback narrator. Its original receipt is retained in `factsText`; first-person Raider commentary is supplementary. The diary and active-thread logs show the same authoritative activity. Optional generated mood is labeled separately, never allowed to rewrite inventory, rewards, health, encounters, or outcomes.
- **Current implementation:** Available local ONNX inference enriches selected live Comms once per source event. A shared event receives one shared aside; private events retain their recipient filter. Journals and the browser **upsert** updates by source ID without duplicates. Full snapshots carry updates to existing entries; the paged journal's sequence cursor is for append/history reads.
- Provenance is explicit: `CanonFallback` for immediate narration, `Generated` only for accepted mood; enrichment status is `NotRequested`, `Pending`, `Ready`, `Fallback`, or `Expired`. AAR/appraisal fallback stays `ArchivalLog`. Model failure or queue saturation does not interrupt play.
- Phi uses its instruction chat tokens, a **32 output-token** budget added to the encoded prompt length, one serialized model gate, and a **25-second total inference deadline** including gate wait. Native `terminate_session` cancellation interrupts started inference rather than abandoning a `Task.Run`. The eight-request nonblocking queue declines overflow with explicit fallback; live requests older than 90 seconds or for completed worlds are discarded. All fact-bearing AAR/appraisal text remains deterministic; the model may append only validated subjective mood.
- Local Phi-3.5 CPU prerequisite benchmark supplied on 2026-10-13: initialization **70.04s**, cold short output **13.42s**, warm **8.29s**. The old 1.5-second target was not feasible. The benchmark also produced quote/voice artifacts; the implementation therefore accepts only a strict first-person subjective sentence guard and falls back on all other output. Initialization availability is not proof of useful generation.
- Initial changed-code native smoke (2026-10-13): init 59.19s; Market Surveying ambient took 25.18s and fell back to ArchivalLog (prompt too long, closed ~28-option grammar); 100ms cancellation returned fallback in 0.20s. The current compact Phi prompt uses first-person "I" prefill, a 32 output-token cap, early stop at first sentence end, and an open but strict subjective guard (single first-person sentence, 4-20 words, letters/basic punctuation only, denylist of loot/outcome/combat/actor/third-person words, no unknown proper nouns). Subsequent native Generated success and live delivery are recorded in the progress ledger; authored fallback remains the baseline.
- Verification: **128 server tests passed** (after the ambient fix; previously 110) (including six normal seeded solo/shared duration fixtures, finite ownership/repeated ticks, narration wiring, private/shared callback delivery, stale/invalid callback rejection, bounded cancellation and fallback provenance); browser journal merge test passed; Vue/TypeScript + Vite build passed. New live-server/native cancellation/browser observation remains a separate smoke check, not claimed by deterministic tests.
- Follow-up parody pass: six distinct opening lines per residence activity, four distinct completion lines, and expanded travel/search/item/combat/extraction/disposition pools. Stable mixed-sequence selection avoids the old short-pool modulo cadence. Local SLM prompts receive compact activity-specific, sequence-varied metaphor themes instead of only a generic mood instruction. These are curated C# content pools, matching the existing bounded server content approach; importing the legacy JSON runtime remains outside this repair.
- Live lifecycle repair: intentional end-of-raid, session cleanup, and raid-switch stops release connection ownership before stopping. Stale callbacks cannot change a replacement connection's UI; successful recovery clears only the live-close warning. Genuine unexpected closure still reports the warning and snapshot polling continues.
- Follow-up verification: **133 full-suite server tests**, **5 frontend journal/lifecycle tests**, Vue/TypeScript + Vite build, and editor diagnostics passed. Cancellation tests now synchronize with actual inference start and separately check queued deadline expiry, avoiding the previous assumption that inference starts within 50ms on a shared machine. An isolated, mocked-transport browser check verified Connected live -> At home - polling with zero false close warnings and rendered the zipper joke in the journal. Actual local Phi generated "I'm zipping through the legal landscape, unzipping loopholes with a grin." Other smoke samples timed out or failed the guard; authored parody remains the dependable baseline, not a guarantee of generated comedy.
- Rejection tuning: prompt requests a complete 6–12-word dry first-person complaint, opinions rather than actions/discoveries, grounded in the physical wasteland. The 32-token cap gives completion headroom; it does not guarantee adherence to the requested length. Guard limits remain unchanged. Rejection warnings include the reason, raw character count, and whether the 120-character preview was truncated; unfinished outputs are never completed artificially. Final three-sample native smoke accepted Checking and Surveying (21.36s / 11.06s), while Rummaging safely fell back with `MissingSentenceTerminator` (18.59s). This is smoke evidence, not a measured acceptance-rate guarantee.

Existing running servers are **not** hot-patched by a build. To use these changes, in the terminal owning the old server press **Ctrl+C** yourself (restart clears in-memory duty, credentials and stash), then from this workspace:

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"
$env:AFK_AI_MODEL_PATH = "C:\Users\DanJ2\Models\Phi-3.5-mini-onnx"
dotnet run --project server\AFKRaiders.Server\AFKRaiders.Server.csproj
```

Allow roughly a minute or more for model initialization, check `/api/dev/status`, reload the browser, and enroll afresh. No existing user process was stopped by this repair.

Lock-safe verification while a server is running:

```powershell
dotnet test tests\AFKRaiders.Server.Tests\AFKRaiders.Server.Tests.csproj --no-restore -p:OutputPath=bin\Verification\ -p:UseAppHost=false
Set-Location web
node --experimental-strip-types --test tests\journal.test.mjs
npx playwright install chromium
npm run test:ui-surface
npm run build
```

`web/tests/ui-surface-manifest.json` is the reviewed UI surface contract
(version 5, 92 entries through UI-FIX-5's filters, receipts and raid/Home
summaries). The
Playwright guard uses the committed seed-101 Home/in-raid fixture, checks every
manifested tab surface at 390 px and 1280 px, and is selected automatically by
`node tools\copilot\verify-change-set.mjs` for presentation-sensitive changes.

## Historical S5 behavior and experimental rules

This is the networking/journey baseline, not a current G6 mechanics specification. G2-G6 supersede its fixed loot/robot, health, support and extraction descriptions.

- One server clock runs independently of requests and browser connections. A 250ms scheduler processes explicit deadlines and a 30-second autonomous-admission pulse.
- Enrolling for duty is a one-time opt-in, enabled by default for the two development slots. The first eligible Raider starts a solo world immediately. Each world admits at most two actual Raiders. If no other eligible Raider is available, a Raider proceeds alone; no synthetic participant is created.
- Each Raider is eligible to re-enter after a 60-second home interval. Pausing duty affects only future admissions; it does not interrupt an active raid or return an already-admitted Raider early. Closing a browser does not pause duty or withdraw the Raider.
- At each admission pulse, due world deadlines are advanced first, returned Raiders are refreshed, and a world closes only after all admitted Raiders settle; eligible Raiders are then admitted to the ongoing world or a new one. The server uses stable deadline/identity ordering, and repeated scheduling does not settle the same outcome twice.
- The web client now checks the Development API's `desperanza-g6-v1` rules version before enabling enrollment. Enrollment is idempotent for a repeated request ID. Vite may select another local port when its default is occupied; Development CORS is limited to loopback origins.
- The graph connects Entry Tunnel to Market; Market to Salvage Yard, Service Depot, and Extraction Platform; and each branch to Extraction Platform. Each Raider chooses a seed-derived first branch, visits Market -> first branch -> Market -> other branch -> Extraction Platform, and extracts. Edge travel takes 8-12 seed-derived seconds. This is a bounded route policy, not free exploration or adaptive risk-based routing.
- Market and Salvage Yard have one finite opportunity with two unique items each. Service Depot has two more unique items, but the locker is accessible only after defeating its robot; if the robot escapes, both items are lost for that raid. Depot salvage uses new instances of two already-reviewed scrap catalog entries.
- The first arrival starts an opportunity's shared search window: ten seconds for Market/Depot, twelve for the humming crate. Later eligible arrivals through the exact closing instant join without resetting the deadline. Traveling Raiders are not present at their origin for encounter eligibility. Once searching, a participant remains until resolution; no separate pending search continues or awards later.
- One Roomba Prime guards the Service Depot. Its single server-owned 70-HP state becomes active when the first actual Raider arrives. Every five seconds, each actual engaged Raider deals 20 damage in stable development identity order; any surviving robot deals 10 damage to each fighter. Raiders start with 40 health. A maximum of three rounds prevents a full-health Raider from being knocked out by this slice.
- Raiders who arrive while the robot is active join its next due round. Raiders in transit, elsewhere, or already extracting do not participate. Defeating it unlocks the existing finite Depot search for actual Raiders present; no duplicate robot loot is minted. If it survives three rounds, it escapes and the Depot items are forfeited; the Raider continues its route with carried loot. Solo Raiders can still complete the rest of the journey, but cannot defeat the robot alone under these experimental values.
- At each due timestamp, all travel arrivals are admitted first, then a due robot round resolves, then due searches, recovery/extraction, and ready-Raider scheduling. Raiders use stable development identity order and opportunities use stable opportunity ID order within each phase. Browser packet order and scheduler frequency never decide a tie, and robot rounds do not pause unrelated Raider deadlines.
- Arrival after an opportunity resolves yields an explicit exhausted-opportunity event, no item, and immediate continuation. Revisiting Market as transit does not start another search.
- Before ECON-1, each Raider received a seed-derived Cautious or Hoarder disposition. Current Raiders instead receive one of four seed-derived primary traits: Cautious, Hoarder, Brawler, or Gadgeteer. Greed, salvage aptitude (4-8), and initiative (0-5) remain demonstration profile values; these traits and economy numbers are not validated balance.
- Only actual eligible co-present humming-crate search participants enter its encounter. A single participant searches alone; no opponent is invented. Two cautious participants cooperate over the crate's two items. Lower backpack value receives the higher-value item, then the other receives the second; equal backpack values use stable development identity order. Market and Depot searches use the same allocation without contests.
- If either Raider is a hoarder, both contest. Score = greed + aptitude * 3 + initiative - backpack value / 5 (integer division). Highest score receives both items; exact score ties use stable development identity order, never request arrival. The receipt exposes the factors and actual allocations to both participants.
- Robot damage persists in each Raider's private health projection. Robot encounter receipts show only actual participants and their damage. Cooperation can defeat the robot sooner and unlock the locker; solo exposure can cost health and let the robot escape. Health is not yet used for incapacitation, healing, or later encounters. Cooperation, ordinary searches, and solo searching take two seconds to pack; contesting takes eight seconds to recover. Each Raider then continues its own remaining route and extracts for ten seconds.
- Loot has unique server-owned instance IDs. Each Raider independently moves items out of its backpack into an in-memory extracted result exactly once. Its Handler sees that result while other Raiders are still active. The raid completes only when all admitted Raiders have extracted; this is not persistent account inventory.
- SignalR sends revision notifications, and clients fetch filtered projections. Three-second snapshot polling covers missed notifications; countdowns are display-only estimates of server time. Own health, backpacks, and extracted loot are private; robot health is shared, while detailed robot receipts are visible only to actual participants.
- Access is stored per identity in browser local storage; enrollment request IDs are session-scoped for retry safety. The server keeps identity, duty, worlds, credentials, and results only in memory. There is no persistence, restart recovery, or offline replay.
- The console shows home/in-raid status, current activity and countdown, comms and filtered shared encounter receipts, and the Handler's private health/loot/result. A shared encounter names only actual participants in the same authoritative world. Shared robot/opportunity state does not expose another Raider's private inventory.
- No direct PvP combat, theft, target selection, pair cooldown, or broader repeat-target fairness system is included. Two development identities and the capacity limit bound this test; they do not validate fairness in a public population. Handler influence is limited to monitoring and pausing future admissions.

The `desperanza-duty-v1` admission settings and the existing `journeys-robot-v1`/`salvage-v1` journey, robot, and salvage rules are experimental slice settings, not validated balance or approval of broader mechanics. No new sibling-repository content was reused for S5.

### S5 verification snapshot (2026-10-12)

- `dotnet test tests\AFKRaiders.Server.Tests\AFKRaiders.Server.Tests.csproj --no-restore --verbosity minimal`: **30 passed, 0 failed**. An isolated output path was used because the normal output was locked by an existing server process.
- `npm run build` from `web`: Vue/TypeScript checks and the Vite production build passed.
- Two independent browser clients enrolled as the two development identities and showed the same live world and revision, same actual participants, and identical shared Salvage Yard contest and Service Depot robot receipts. The browser projections showed different private inventories consistent with the shared allocation. A separate observed cycle showed Raiders returning home independently and the world closing after the final return.
- The browser check is manual, not a committed end-to-end suite. It did not verify public matching, restart recovery, repeat-pair fairness, or a production identity lifecycle. Server tests cover enrollment retries, admission pulse ordering/repetition, home interval and re-entry, pause/resume, offline progression/settlement, authorization, late actual admission, private results, and unique shared-reward ownership.
- This is a bounded S5 Development slice, not completion of M2, M3, or the social PvP loop. No accounts, persistence, public pool, direct PvP combat, theft, target-selection/fairness controls, or Handler encounter commands are present. Server restart erases the whole slice.

**Next proposed step:** define S6's bounded durable identity, inventory settlement, reconnection, and restart-recovery scope before adding production account or recovery code. The S5 experimental admission rules do not approve broader population, PvP, fairness, or Handler-intervention mechanics.

## Content provenance

The curated names/callsigns, scrap catalog items, values, and flavor lines, and search-opening lines were reviewed from the original repository at commit `f62d088a41da951a1fbe9ed7215d2957a933ce50`; the inspected source files had no working-tree changes:

- `src/content/raider_identity.json`
- `src/content/loot-tables/scrap_components.json` (eight existing scrap items plus C2's `battery_half_full`, selectively adapted into the server catalog)
- `src/content/loot-tables/personal_junk.json` (`single_sock`, selectively adapted into the server catalog)
- `src/content/loot-tables/arc_tech.json` (`arc_data_shard_corrupted`, selectively adapted into the server catalog)
- `src/content/raiding-events/search_activities.json`
- `src/content/robots.json` (Roomba Prime name and one warning-tone flavor line only)
- `src/content/flavor.json` (pre-G6 review of hoarder justification, mood, extraction, and Handler-distance patterns, selectively adapted in `RaiderCommsContent.cs`; no reward-bearing or unverifiable gossip lines imported). New surveying/checking/rummaging commentary follows the copied lore tone, legal guardrails, mapping, and zone themes at the same original revision.
- `src/content/raiding-events/ambient_events.json` (follow-up adaptations of zipper legal standing, clipboard bias, machine performance reviews, timer small talk, optional panic, and dignity paperwork). Search/activity and flavor themes inform the expanded authored pools and short SLM style hints; factual discoveries, named encounters, and reward claims are not imported into nonreward residence beats.

C6 adds original AFK Raiders lines to existing narration pools and Hub-focused AI style cues using the online lore in [PARODY_MAPPING.md](docs/lore/PARODY_MAPPING.md), [Desperanza](docs/lore/entities/desperanza.md), [Factions And Brands](docs/lore/entities/factions-and-brands.md), [Traders](docs/lore/entities/traders.md), [World History](docs/lore/entities/world-history.md), [Robots](docs/lore/entities/robots.md), and the [tone guide](docs/lore/content-guidelines/TONE_VOICE.md). No sibling runtime prose or source-specific names were imported. The enrichment candidate set remains unchanged; Hub readiness and return events are not connected to the live raid-event enrichment pipeline.

FIX-1 reviewed the original content at revision
`f62d088a41da951a1fbe9ed7215d2957a933ce50` in
`src/content/hub_events.json`, `src/content/raiding-events/ambient_events.json`
and `src/content/robots.json`. The new Hub/Gate/in-raid/recovery quiet pools
adapt only broad AFK-original desk, bureaucracy, backpack, corridor and machine
tone; no legacy sentence, weight, condition or event rule is imported. The
sibling worktree's unrelated untracked `docs/MULTIPLAYER_REBUILD_BRIEF.md` was
not used. Runtime lines remain in
`server/AFKRaiders.Server/Content/narration-catalog.json`.

HUB-3 adds `hub.activities` in [narration-catalog.json](server/AFKRaiders.Server/Content/narration-catalog.json), content version `desperanza-narration-v3`. Six non-reward lines (gear check, synth-coffee boots, judgmental cot, terminal error, crate dream and mirror pep talk) are selectively reused from `src/content/hub_events.json` at `f62d088a41da951a1fbe9ed7215d2957a933ce50`; that source file was clean when inspected on 2026-10-16. Legacy weights, mood/health effects and unverifiable reward claims are not imported. Four new lines use the versioned Desperanza lore above. Hub activities remain authored-only, not new AI enrichment candidates. Existing raid narration and its compatibility fingerprint are unchanged.

ACTIVITY-1a added the strict embedded loader, and ACTIVITY-1b enables its
six display-only Hub definitions at
`server/AFKRaiders.Server/Content/Activities/hub/hub-arc-paperwork.json`.
The original `hub_events.json`, `prep_events.json` and
`knocked_out_events.json` were reviewed only for broad AFK-original
Hub/medical/bureaucracy tone at
`f62d088a41da951a1fbe9ed7215d2957a933ce50`; none of the authored runtime
lines, weights, conditions, effects or timing was imported. The definitions
contain no gameplay effects and wrap existing server-owned Hub deadlines.

CONTENT-KIT-1 adds the two original effect-free alternatives
“Arguing with the vending machine” and “Locker inspection” to that bundled
catalog as content version `desperanza-hub-activities-v2`. For broad AFK-original
Hub concepts it reviewed `src/content/hub_events.json`,
`src/content/flavor.json` and `src/content/arcs/arcs.json` at sibling revision
`f62d088a41da951a1fbe9ed7215d2957a933ce50`; no legacy sentence, weight,
condition, timer, balance value or effect was imported. The authored activity
narration fingerprint intentionally changes from
`64AB90291E3A1814116B8413C66A5E0588876AD37F063CB13D4FF8668881DDBE` to
`9264B8DF89C973DC26DFBE9E9D79F6317BADE4A920C05BE336FBCD414B609587`; raid
narration compatibility fingerprints and S6-1 gameplay parity remain frozen.

BAL-1S adds three original placeholder shield names (Courtesy Bubble, Reasonable Bubble, Excessive Bubble) and six hub shield narration lines; no source-game shield names or wiki prose are used ([PARODY_MAPPING.md](docs/lore/PARODY_MAPPING.md), [traders.md](docs/lore/entities/traders.md)). The upgrade line reuses only the phrase "mostly theoretical, emotionally proven" from `hub_gear_weirdo_shield_pitch` in the original `src/content/hub_events.json` at revision `4deaef9fb3dc678a38bdc9637bf44bbb78f3ea10` (verified 2026-11-01); its weight, conditions and effects are not imported. Recharge amounts +20 / +35 / +50 match the reference values previously recorded from the original `shield_rechargers.json`; tier charge/mitigation/prices are accepted online experimental defaults, not imported balance.

Only selected original content is bundled in the server slice. No prototype saves, engine code, or balance are imported. Robot profiles and reward tables are local experimental rules; new narration follows committed server events.

WORLD-SCHEMA-1 adopts the stable zone IDs `damp_battlegrounds`, `arc_ruins`,
and `stella` from this repository's reviewed AFK-original
[zones.md](docs/lore/entities/zones.md) at the pre-slice revision
`bbbd0e7dfc15491039164083355a75f9b1b3896e`. The player-facing zone names and
route graph were already present; no new lore content, map, route, robot, loot
or balance was imported.

For the C2 intake, the sibling repository was at the same recorded commit above. The three loot-table files listed for C2 were clean; the only sibling worktree difference was the unrelated untracked `docs/MULTIPLAYER_REBUILD_BRIEF.md`, which was not used or changed.

C3 imports no additional item definitions or flavor. The existing `scrap_metal_twisted` entry now participates in weighted selection; its shared weight of 25 was checked against `src/content/loot-tables/scrap_components.json` at the same revision above, with that source path clean. The other shared weights retain their C2 values. These are experimental online distribution settings, not approval of legacy balance.

C4 relocates existing online authored text without importing new lines. Its source correspondence review used the same original revision above and these clean paths: `src/content/downed_events.json`, `src/content/knocked_out_events.json`, `src/content/raiding-events/robot_encounter_activities.json`, `src/content/raiding-events/ambient_events.json`, `src/content/raiding-events/search_activities.json`, and `src/content/flavor.json`. This records the review revision, not proof that every earlier online adaptation was copied verbatim from that revision. The legacy robot-progress pool is preserved but remains unused by authoritative robot resolution; moving it to JSON does not invent combat events or drops.

COMBAT-ATTACK-1A adds the versioned
`desperanza-robot-attacks-v1` catalog for the existing Anxietick,
Passive-Aggressor Drone and Roomba Prime roles. AFK-original identity, tier and
tone were reviewed from clean `src/content/robots.json` at
`f62d088a41da951a1fbe9ed7215d2957a933ce50`; the current canon is recorded in
[robots.md](docs/lore/entities/robots.md). On 2026-12-12, the ARC Raiders
wiki's ARC index and Tick, Wasp, Snitch, Rocketeer, Bastion and Bombardier
pages were inspected only for broad role/attack-function intake (movement,
volley, survey pulse, heavy sweep/strike, and area pressure). No source-machine
name, copied prose, attack damage, imagery or loot value/table was imported.
The nine implemented attack names are AFK-original; future per-robot loot
translation is a separate intake and balance slice.

C5 adds eight ordinary sellable items from the same original revision `f62d088a41da951a1fbe9ed7215d2957a933ce50`, rechecked on 2026-10-14 with no working-tree differences under `src/content/loot-tables/`:

| Source path under `src/content/loot-tables/` | Imported IDs | Online eligibility |
|---|---|---|
| `personal_junk.json` | `lost_diary_page`, `crumpled_memo` | Residential |
| `apparel_accessories.json` | `left_boot`, `fingerless_gloves` | Residential |
| `valuables.json` | `rusted_spork`, `vintage_comic_book` | Residential |
| `arc_tech.json` | `energy_core_spent`, `prototype_chip_faulty` | Robot, Technology |

Selected names, flavor, values (10-20), rarity (1-2) and weights are retained from those specialized documents; legacy `weight` becomes shared-pool `dropWeight`. Overlapping `loot.json` definitions are not imported (in particular, memo/boot weights come from their specialized files). `stackSize` is intentionally omitted: each draw is a unique item instance. Apparel remains sellable loot, not equipment; cores/chips add no charge, healing, crafting or other effects. No legendary, cursed or new usable-supply definitions are enabled. Source weights are experimental online tuning, not inherited balance approval.

LOOT-1 adds six ordinary items and three seed-selected opportunity variants per existing location. The selected activities vary across worlds, but there is still exactly one shared opportunity at each location and two draws per opportunity. The new items were reviewed at original AFK source revision `f62d088a41da951a1fbe9ed7215d2957a933ce50`:

| Source path under `src/content/loot-tables/` | Imported ID |
|---|---|
| `apparel_accessories.json` | `right_boot` |
| `personal_junk.json` | `single_sock_fancy`, `old_photograph` |
| `scrap_components.json` | `broken_servo` |
| `arc_tech.json` | `arc_encrypted_drive_broken` |
| `valuables.json` | `collector_plate_shattered` |

ECON-2 reuses the AFK-original Aspperigo and Vernerider names and short flavor from `src/content/weapons.json`, reviewed at the same original revision `f62d088a41da951a1fbe9ed7215d2957a933ce50` with no source working-tree changes. Legacy weapon weights and balance are not imported; the online catalog's settled prices and equipment definitions remain authoritative. The loot-table and search/preparation references were inspected but do not supply new runtime rules. The Gear Weirdos finite-stock counter and owner-private sold-out/substitution narration use the versioned AFK-original trader archetype in [Traders](docs/lore/entities/traders.md); no new vendor character is introduced. Field weapon loot uses the existing shared opportunity/unique-item ownership path, then becomes damaged owned equipment on settlement rather than stash loot. Per the 2026-10-22 revision, finds have 5%-60% durability; trader purchases remain full. Experimental condition selection is uniform across representable integer points from `ceil(max * 5%)` to `floor(max * 60%)`, deterministically keyed by the shared item instance ID (Aspperigo 1-6/10, Vernerider 1-7/12). Repeated settlement cannot reroll condition or overwrite later repairs. Existing trait thresholds and affordability still decide when the Raider repairs; balance is unvalidated.

The source is the read-only sibling project `afk-raiders`; no legacy simulation, save data, or per-item gameplay behavior was imported. New drop weights, values, and activity cadence are experimental, not validated balance.

BAL-2 selectively reviewed three additional definitions in `src/content/loot-tables/arc_tech.json` at revision `f62d088a41da951a1fbe9ed7215d2957a933ce50`:

| Legacy source ID | Online item ID | Online value / rarity | Transformation |
|---|---|---:|---|
| `arc_data_shard` | `arc_data_shard` | 60 / 3 | Online display name and flavor adapted locally |
| `energy_core_overcharged` | `energy_core_overcharged` | 150 / 4 | Online display name and flavor adapted locally |
| `arc_data_shard_legendary` | `arc_data_shard_legendary` | 900 / 5 | Online display name and flavor adapted locally |

These are defeat-bundle-only definitions and are deliberately absent from the
generic weighted pool. Legacy drop weights, stack behavior, prose, and balance
are not imported. The fixed BAL-2 reward table and its values are online
experimental tuning, not legacy behavior.

### Editing bundled catalogs

- [Loot and opportunities](server/AFKRaiders.Server/Content/loot-catalog.json) use schema version 4 and content version `desperanza-shared-loot-v7` (BAL-2 adds three selective defeat-only definitions). The catalog has 30 item definitions and 27 generic weighted-pool entries; the ordered S5 fixed fixture remains unchanged. Weighted generation uses one shared catalog-level `pool`, not duplicated per-opportunity item lists.
- [Weapons and supplies](server/AFKRaiders.Server/Content/shop-catalog.json) contain the ordered catalog used by autonomous preparation. Purchases use cycle-specific finite stock at catalog value. The zero-price `tea_kettle` is always available; staging limits and all resolution rules remain C#.
- The loot file's `eligibilityCategories` vocabulary is `Residential`, `Salvage`, `Robot`, `Technology`, and `Weapons`. Each opportunity declares `eligibleCategories` and a finite `drawCount`. The shared pool defines each candidate's `catalogId` and `dropWeight` once; both generators filter it by category intersection, retaining shared-pool order. Eligibility, drop weight, item rarity, and value are distinct fields. Supply behavior still uses the separate `Medical` and `ShieldRecharger` categories.
- Experimental category mappings retained from C2: Market allows Residential/Salvage; Salvage Yard allows Salvage/Technology (with Robot included for `yard-parts-salvage`); Service Depot variants allow Robot/Technology or Salvage/Technology. Location is placement only, never a loot-selection conditional. Each world deterministically selects one of three authored opportunities at each location. Market and Salvage Yard draw from the shared pool; under BAL-2 the selected Service Depot opportunity is resolved on robot defeat without its generic draws, which are replaced by the two fixed defeat rewards.
- To add ordinary reviewed loot, add its catalog definition with eligibility categories and one shared pool entry. It is then eligible in every matching opportunity without editing those opportunities. LOOT-1 appends six entries without changing existing definitions, weights, or pool order. The generic opportunity definitions retain their existing candidate counts; BAL-2's three selective tech definitions are intentionally absent from that pool and are referenced only by the robot-defeat table. Relative probabilities and value-sensitive autonomous decisions can change even with unchanged old weights; do not treat distributions as balance approval.
- Catalog fields are case-sensitive camelCase and required. Schema 1/2/3 and per-opportunity `pool` fields are rejected rather than migrated silently. Unknown/duplicate properties or categories, duplicate IDs/shared-pool entries, missing references, empty category-filtered pools, invalid draw counts, and non-positive/overflowing drop weights fail startup with catalog context. Invalid tables do not fall back to fixed loot.
- All catalog files are embedded into the server assembly at build time. Edit source JSON, validate, then rebuild and redeploy. There is no file watching, hot reload, client-supplied content or community-package loader. Published execution does not depend on the working directory or loose JSON files.
- Staged activity definitions under [Content/Activities](server/AFKRaiders.Server/Content/Activities) use schema 1. The Node linter runs before server compilation and in the changed-set verifier; `Program` independently validates the embedded catalog at startup. `Activities:Enabled` is `true` for the six Hub presentations only, while `Activities:GameplayEffectsEnabled` remains `false`; non-Hub contexts are not wired and no JSON effect can execute.
- Array order is significant for deterministic loot selection and presentation; do not sort during loading. The C1 pre-expansion fingerprint `52392C0BB009F79A680F03AAC5C9C46BF2387CB4AD98B7F7D9A39EDD3A4540C0` remains recorded as a legacy baseline, not a target for later intentionally changed content and outcomes. The exact fixed S5 compatibility fixture remains unchanged.
- C1 itself introduced no additional legacy content. C2's three selected item definitions and their source paths are recorded above; the sibling revision and C2-relevant worktree state are explicit. Older weapon/supply definition comments still do not establish an exact source revision for those imports.

Focused validation from the workspace root:

```powershell
dotnet test tests\AFKRaiders.Server.Tests\AFKRaiders.Server.Tests.csproj --filter "FullyQualifiedName~ReviewedLootIntakeTests|FullyQualifiedName~CatalogContentTests|FullyQualifiedName~CatalogCompatibilityTests|FullyQualifiedName~LootCatalogTests|FullyQualifiedName~RaiderEconomyTests"
```

### Editing authored narration and AI cues

[Narration and flavor](server/AFKRaiders.Server/Content/narration-catalog.json) use schema 1. C4 introduced content version `desperanza-narration-v1` with 32 pools and 108 templates; subsequent Hub work added templates. C6 advanced authored content to `desperanza-narration-v2` and added `style.hub`; ECON-1 advanced to `desperanza-narration-v4` and added original Brawler/Gadgeteer voice pools; ECON-2 advanced to `desperanza-narration-v5` with truthful trader-substitution, sold-out, and found-weapon templates. Weapon liquidation advanced to v6. DIARY VARIETY advances to **v7** for narration-only route/selection semantics, with no new lines or templates:

- `pools` contain survival lines, residence tasks, rotating Comms voice lines, phase-split quiet lines and short `style.*` object cues for the existing guarded AI prompt. VOICE-1 introduced the first-person baseline; VOICE-2 advanced exposure-ranked rendering and restored punchlines, FIX-1 loaded `desperanza-narration-fix1-v1`, and COMBAT-ATTACK-1A advanced it to `desperanza-narration-combat-attack-1a-v1` for named robot-round narration. Pool order affects deterministic presentation selection. Keep at least two distinct nonblank, single-line entries per pool; duplicates and control characters are rejected.
- `templates` contain authored narrator messages and simulation presentation, with numbered placeholders such as `{0}`. Keep every declared argument index; do not introduce named tokens, alignment or arbitrary format suffixes. Existing `HH:mm:ss`, `P0` and `F2` formats retain their original argument meaning. The unused `survival.robot-progress` pool alone retains its existing named robot tokens.
- Required IDs and argument counts live in [NarrationContracts.cs](server/AFKRaiders.Server/Content/NarrationContracts.cs). Wording edits need no C# changes; new keys or argument contracts require reviewed call-site changes. Unknown/duplicate IDs or properties, missing keys/arguments, malformed placeholders, unsupported versions and invalid candidate configuration fail startup explicitly.
- `style.*` entries must be short lowercase object phrases (40 characters maximum), not instructions. `style.hub` is selected for ambient prompts whose location is Desperanza, including appraisal and post-raid asides. Shape validation is not semantic approval: review cues for tone and suitability before using them in prompts.
- `enrichmentEventKinds` preserves the five default candidates above. Optional `AreaDiary`, `Downed` and `KnockedOut` may be deliberately enabled after review; an empty array disables live-event candidates, not item appraisal or post-raid debriefs. Hub transitions such as `HubReady` are coordinator-owned journal events, not candidates in the raid-simulation enrichment path; adding one requires event dispatch, freshness/privacy handling and tests, not a JSON-only candidate. This change does not alter the one-pending-request limit, 90-second freshness, 25-second model budget, privacy checks or fallback handling.
- UI-FIX-2 adds [deadline-beat-catalog.json](server/AFKRaiders.Server/Content/deadline-beat-catalog.json) (content version `desperanza-deadline-beats-ui-fix-2-v1`): original first-person A.R.C.-deadpan lines for the three deadline stage crossings (8 lines each plus 4 "someone else is at the Extraction Platform" lines each) and 10 landing lines for a Raider still deployed when the deadline clears the raid. Nothing was imported from the legacy `afk-raiders` project, so there is no source revision to record. Lines are chosen statelessly from the raid and Raider IDs, carry no digits, never name the nuke, and describe only committed facts; the nuke's name is a `[DESIGNER PICK]` and never reaches player text.
- LIFE-1A adds [life-decision-catalog.json](server/AFKRaiders.Server/Content/life-decision-catalog.json) (content version `desperanza-life-decisions-v2`) as a separate strict raid-only catalog. It contains at least eight original first-person lines per decision family plus committed choice/reason metadata, real-place tokens and 30-minute per-Raider exact-line recency. Nothing was imported from the legacy project, so there is no source revision to record. The JSON cannot carry gameplay effects, routes, random outcomes, or item/health changes.
- Mechanics, event dispatch, actor/instance IDs, compact status labels, factual receipt assembly and facts/aside delivery wrappers remain C#. Authored templates describe already-committed events; changing their text must not assert additional rewards, damage, actors or actions. JSON cannot select new gameplay effects.

**Current implementation:** AI-assisted offline drafting of these pools/templates is reviewed against the [tone guide](docs/lore/content-guidelines/TONE_VOICE.md), [legal guardrails](docs/lore/content-guidelines/LEGAL_GUARDRAILS.md), placeholder contracts and committed-event truth before editing the source catalog. No automatic model-to-catalog writing or live generated gameplay is currently implemented. Runtime AI supplies validated optional asides; this describes current behavior, not a permanent restriction on future approved AI decision-making. Existing wording has not been rewritten or declared funnier by C4.

Focused narration validation:

```powershell
dotnet test tests\AFKRaiders.Server.Tests\AFKRaiders.Server.Tests.csproj --filter "FullyQualifiedName~NarrationContentTests|FullyQualifiedName~NarrationCompatibilityTests|FullyQualifiedName~NarrativeEnrichmentTests|FullyQualifiedName~CommsAndPacingTests"
```

The historical pre-migration text/simulation fingerprint was `20E1569D4BB57C2A4038EC9C38B47074921DA48677763CE5127ED9CDECC5CC69`. Current [narration compatibility fixtures](tests/AFKRaiders.Server.Tests/NarrationCompatibilityTests.cs) cover all four experimental balance arms and retain the explicit original 11-item C3 inputs in [CatalogCompatibilityTests.cs](tests/AFKRaiders.Server.Tests/CatalogCompatibilityTests.cs); later loot expansion does not redefine those inputs. DIARY VARIETY updates only the narration-bearing compatibility hashes, explained individually in the [audit](docs/DIARY_VARIETY_AUDIT.md). Separate [pre-slice gameplay outcome gates](tests/AFKRaiders.Server.Tests/DiaryVarietyTests.cs) retain matched clocks, KO/loot/coins/shields/ownership and factual event/thread records. Current expanded-catalog behavior is also covered by [ReviewedLootIntakeTests.cs](tests/AFKRaiders.Server.Tests/ReviewedLootIntakeTests.cs). Future intentional wording changes require an explicitly reviewed compatibility update, not blindly replacing hashes.

See the [implementation progress ledger](docs/IMPLEMENTATION_PROGRESS.md) for C2-C5 status, verification evidence, and limitations. Weights and category mappings are experimental; automated coverage is not human comedy or balance approval.

### Comparing existing S6-1 detail exports

`tools/compare-s61-details.mjs` is a local, read-only advisory command for two
existing `AFK_S61_DETAIL_PATH` JSON files. It does not run the S6-1 simulation,
generate either report, change the frozen parity hash or call Git:

```powershell
node tools/compare-s61-details.mjs path\to\before.json path\to\after.json `
  --seeds 1-8 `
  --hours 24 `
  --arm Arm3Baseline `
  --rules-version desperanza-bal-4-arm3-econ3b-ko1-v1 `
  --policies None,AlwaysSpend,AlwaysSave,Alternate
```

The detail export contains `Policy`, seed, aggregate statistics, per-Raider
settlement telemetry and Signal-policy outcomes, but it does **not** encode the
simulated-hour horizon, experiment arm, rules version or a completeness
marker. Every option above is therefore a caller declaration: missing
declarations, a wrong matrix, duplicate/missing cohorts, unsupported fields or
internally inconsistent data return `comparison-incomplete` rather than a
match.

The command pairs Raiders by policy, seed and slot. It compares extractions,
knockouts, secured value and final coins from committed settlement telemetry,
then reports all other measured field differences. Per-cohort rows are printed
before aggregate totals, so changes in opposite cohorts remain visible even
when their totals cancel. Only `Records[].Sample.KnockOutCause` is classified
as label-only; label-only-only drift is shown as
`no-measured-differences`.

| Result | Exit code | Meaning |
|---|---:|---|
| `no-measured-differences` | 0 | Supported measured fields match; label-only drift, if any, is listed separately. |
| `differences-found` | 1 | At least one measured field changed. This is advisory, not a release verifier result. |
| `comparison-incomplete` | 2 | Inputs are missing, invalid, incompatible or cannot be classified completely. |

Focused tests:

```powershell
node --test tools/compare-s61-details.test.mjs
```

Run the server tests with `dotnet test AFKRaidersOnline.slnx -c Release`. TEST-SPEED adds two tiers. Fast is `dotnet test tests\AFKRaiders.Server.Tests\AFKRaiders.Server.Tests.csproj -c Release --filter "Category!=Full"`. Full runs every test plus the S6-1 parity hash check through `node tools\copilot\verify-change-set.mjs --full`. Without a flag, the verifier picks the tier from the changed files. See [COPILOT_WORKFLOW.md](docs/COPILOT_WORKFLOW.md#server-test-tiers-test-speed) and [TEST-SPEED-report.md](docs/TEST-SPEED-report.md).
