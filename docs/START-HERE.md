# START HERE — AFK Raiders Online documentation index

AFK Raiders Online is the online, multiplayer rebuild of an offline zero-player autonomous parody game — a deadpan extraction-shooter parody. The Raider deploys, fights, trades, and extracts autonomously on an authoritative server; the Handler cannot control it directly and can only nudge it with spendable Signal actions.

Reference repo: https://github.com/DanJ210/AFK-Raiders-Online (branch main). Read docs/, docs/balance/ and docs/lore/ as needed.

## Required reading order

1. Start with this index (`START-HERE`).
2. Read [SYSTEMS_CONTRACT.md](SYSTEMS_CONTRACT.md) for the reconciled authority,
   terminology and current-versus-future boundary.
3. Read only the active
   [Agent handoff checkpoint](IMPLEMENTATION_PROGRESS.md#agent-handoff-checkpoint)
   for current status, decisions, blockers and next action. Do not infer
   current authority from the historical archive below it.
4. Read the plan and report documents for the active slice, then the
   supporting design/reference documents as needed.

## Reference index

| File | What it is | Link |
|---|---|---|
| [SYSTEMS_CONTRACT.md](SYSTEMS_CONTRACT.md) | Reconciled current contract for authoritative events, Diary versus Activities/Events, shared participation, combat, ownership, privacy, maps, staged activities and future expansion. Read this before the historical design/proposal set. | Local cross-system authority |
| [IMPLEMENTATION_PROGRESS.md](IMPLEMENTATION_PROGRESS.md) | The progress ledger and handoff checkpoint; the source of truth for status, decisions, and open questions. Use the named "Agent handoff checkpoint" table, not the archive, for current authority. | [GitHub](https://github.com/DanJ210/AFK-Raiders-Online/blob/main/docs/IMPLEMENTATION_PROGRESS.md) |
| [archive/progress-2026.md](archive/progress-2026.md) | Archived 2026 dated implementation entries. Use the current checkpoint for active state and deep-link headings for historical context. | Historical ledger |
| [ui-reference/](ui-reference/) | Curated 390 px WebP references for Home, Raid, Diary, Records and Gear. Slice evidence belongs on PR attachments, not in the repository. | Current UI reference |
| [COPILOT_WORKFLOW.md](COPILOT_WORKFLOW.md) | Repository-level Copilot CLI skill, read-only reviewer, verification hook, prompt structure and programmatic command patterns. | Workflow customization |
| [CONTENT_AUTHORING.md](CONTENT_AUTHORING.md) | Safe activity JSON layout, fields, line/caption limits, voice/context rules, worked example and lint fixes. | Content workflow |
| [GAME_DESIGN.md](GAME_DESIGN.md) | The original offline game design document; the main-game design baseline (autonomous loop, Comms Log, loot, stash, survival, Handler interactions). | [GitHub](https://github.com/DanJ210/AFK-Raiders-Online/blob/main/docs/GAME_DESIGN.md) |
| [MULTIPLAYER_REBUILD_BRIEF.md](MULTIPLAYER_REBUILD_BRIEF.md) | The confirmed product direction and milestone brief for the server-authoritative shared-world rebuild. | [GitHub](https://github.com/DanJ210/AFK-Raiders-Online/blob/main/docs/MULTIPLAYER_REBUILD_BRIEF.md) |
| [AI_SYSTEMS_DESIGN.md](AI_SYSTEMS_DESIGN.md) | AI architecture decisions and current implementation: local ONNX narration with authored fallback. | [GitHub](https://github.com/DanJ210/AFK-Raiders-Online/blob/main/docs/AI_SYSTEMS_DESIGN.md) |
| [COMBAT_ATTACK_PROFILES.md](COMBAT_ATTACK_PROFILES.md) | Implemented COMBAT-ATTACK-1A contract for deterministic fixed-equivalent robot attack names, durable replay, receipts and future value-changing gates. | Current runtime contract |
| [WORLD_MAP_SCHEMA.md](WORLD_MAP_SCHEMA.md) | Current World/Map/Zone/Location vocabulary, explicit projection fields, exact-location participation and future one-map expansion gates. | Data-model contract |
| [STORY_SYSTEM_PROPOSAL.md](STORY_SYSTEM_PROPOSAL.md) | **Proposal, awaiting approval:** shared moments, Raider memory, story direction, and narration architecture. | [GitHub](https://github.com/DanJ210/AFK-Raiders-Online/blob/main/docs/STORY_SYSTEM_PROPOSAL.md) |
| [WORLD_ACTIVITY_PROPOSAL.md](WORLD_ACTIVITY_PROPOSAL.md) | **Proposal, awaiting approval:** crossing metrics, ambient/solo events, maps, and AI activity options. | [GitHub](https://github.com/DanJ210/AFK-Raiders-Online/blob/main/docs/WORLD_ACTIVITY_PROPOSAL.md) |
| [ACTIVITY-1-plan.md](ACTIVITY-1-plan.md) | **Partially approved plan:** staged activity architecture, HUB implementation and future RAID/EXTRACTING gates. ACTIVITY-KO-1 implements 1-hour Medical Wing recovery and Discharge; the replay-safe at-KO result is 46 raids/day, matching KO-0b. | Plan and decision record |
| [LIFE-1-plan.md](LIFE-1-plan.md) | Autonomous Raider decision brain and one-story-stream plan. LIFE-1A §9.1 is locally verified/default-off and stopped for PR review; LIFE-1B/C and MAP-1 remain separately gated. | LIFE-1A plan and remaining proposal phases |
| [LIFE-1A-report.md](LIFE-1A-report.md) | LIFE-1A raid-brain/stream implementation, 64-seed control and two-arm evidence, 20-minute Diary excerpt, parity disclosure and balance stop. | Implementation report; enabled arms fail proposed balance guardrails |
| [ACTIVITY-KO-0-report.md](ACTIVITY-KO-0-report.md) | Historical matched overlay measurements for 24h/8h/4h timeout and no/3-Signal/5-Signal arms. Historical “Revive” labels refer to the future post-KO Discharge action; 24h/8h are rejected and ACTIVITY-KO-0b supplies the remaining 30m/1h/2h/4h comparison. | Measurement only |
| [DOCS-ALIGN-1-report.md](DOCS-ALIGN-1-report.md) | DOCS-ALIGN-1 verifier and read-only documentation-alignment reviewer evidence. | Documentation review |
| [ACTIVITY-KO-0b-report.md](ACTIVITY-KO-0b-report.md) | True-current-behavior control versus 30m/1h/2h/4h Medical Wing lockouts with no action, 3-Signal at-KO and 3-Signal never; historical “Revive” means the future Discharge action. Includes the 24h summary and bounded raw evidence. | Measurement only |
| [ACTIVITY-KO-1-report.md](ACTIVITY-KO-1-report.md) | Real-implementation 1-hour KO recovery measurement and the accepted at-KO arm with linked evidence. | Accepted at 46 raids/day, matching KO-0b; 4.2% below the 48-raid control |
| [ACTIVITY-1a-report.md](ACTIVITY-1a-report.md) | Feature-off embedded activity schema, strict loader, content linter/verifier integration and deterministic selector tests. | Implementation report |
| [ACTIVITY-1b-report.md](ACTIVITY-1b-report.md) | Six display-only staged Hub activities, existing-deadline Now presentation, Diary ownership, restart and Playwright evidence. | Implementation report |
| [EXTRACT-RECIPIENT-1-report.md](EXTRACT-RECIPIENT-1-report.md) | Exact committed extraction-platform recipients for events, Now, Around me, shared-world presentation, restart replay and parity/fingerprint evidence. | Implemented and merged through PR #59 |
| [DIARY_VARIETY_PROPOSAL.md](DIARY_VARIETY_PROPOSAL.md) | Original proposal; slice 1 Parts A/B authorized, Part C gated on designer review. | [GitHub](https://github.com/DanJ210/AFK-Raiders-Online/blob/main/docs/DIARY_VARIETY_PROPOSAL.md) |
| [DIARY_VARIETY_AUDIT.md](DIARY_VARIETY_AUDIT.md) | Slice 1 audit, before/after per-trait/kind/pool measurements, preserved outcomes and Part B review gate. | [GitHub](https://github.com/DanJ210/AFK-Raiders-Online/blob/main/docs/DIARY_VARIETY_AUDIT.md) |
| [DIARY_SELECTION_DESIGN.md](DIARY_SELECTION_DESIGN.md) | D1 narration slot sources, privacy rules, and proposed opportunity display mapping. | [GitHub](https://github.com/DanJ210/AFK-Raiders-Online/blob/main/docs/DIARY_SELECTION_DESIGN.md) |
| [DIARY_VARIETY_E2B_REPORT.md](DIARY_VARIETY_E2B_REPORT.md) | E2 Part B slot/gate unlocks, fixed-seed measurements, grammar audit, blockers, and review-stop evidence. | [GitHub](https://github.com/DanJ210/AFK-Raiders-Online/blob/main/docs/DIARY_VARIETY_E2B_REPORT.md) |
| [DIARY_VARIETY_F1_REPORT.md](DIARY_VARIETY_F1_REPORT.md) | F1/F2 high-volume draft inventory, activity reach, lexical results, rejection redraft and review-stop evidence. | [GitHub](https://github.com/DanJ210/AFK-Raiders-Online/blob/main/docs/DIARY_VARIETY_F1_REPORT.md) |
| [DIARY_VARIETY_F3_REPORT.md](DIARY_VARIETY_F3_REPORT.md) | F2 review decisions, 54-line load, exact activity gate, fixed-seed repetition measurement and contextual samples. | [GitHub](https://github.com/DanJ210/AFK-Raiders-Online/blob/main/docs/DIARY_VARIETY_F3_REPORT.md) |
| [DIARY_PACING_AND_ACTIVITIES_PROPOSAL.md](DIARY_PACING_AND_ACTIVITIES_PROPOSAL.md) | Original uneven-pacing/activity design. P1/P2 are authorized and implemented default-off; Short Thoughts and Part 6 remain proposal-only. | [GitHub](https://github.com/DanJ210/AFK-Raiders-Online/blob/main/docs/DIARY_PACING_AND_ACTIVITIES_PROPOSAL.md) |
| [DIARY_PACING_P1P2_REPORT.md](DIARY_PACING_P1P2_REPORT.md) | P1/P2 implementation, default-off pacing/thread contracts, 24-hour measurement, frozen-outcome identity, mobile check, and designer-review target gaps. | [GitHub](https://github.com/DanJ210/AFK-Raiders-Online/blob/main/docs/DIARY_PACING_P1P2_REPORT.md) |
| [DIARY_PACING_P3_REPORT.md](DIARY_PACING_P3_REPORT.md) | P3 event-tier diagnosis/routing, complete Hub-thread coverage, bounded pacing retune, 24-hour metrics, and remaining volume/repetition review blockers. | [GitHub](https://github.com/DanJ210/AFK-Raiders-Online/blob/main/docs/DIARY_PACING_P3_REPORT.md) |
| [UX-1-report.md](UX-1-report.md) | Follow-the-Raider unified diary, Godville-style pacing, five-tab shell, 24-hour measurements, responsive screenshots and designer-review gates. | Local, uncommitted |
| [UX-1b-report.md](UX-1b-report.md) | Seed-101 before/after rhythm targets, priority lanes, burst merging, `Now` silence fill, ID removal and OIDC test-harness investigation. | UX-1b; local implementation, review pending |
| [UX-2-information-design.md](UX-2-information-design.md) | Information architecture, wording, screen specifications, help, visual system, data gaps and 390px mockups for the five-tab console. | Design only; review pending |
| [UX-3-report.md](UX-3-report.md) | Core-comprehension implementation, Diary outcome restoration, seed-101 rhythm evidence, DTO mappings, responsive/state captures, test results and review-stop gaps. | Local implementation; designer review |
| [FIX-1-report.md](FIX-1-report.md) | Stuck-gate diagnosis, restart-safe watchdog/scheduler behavior, quiet pacing, shared presence, moving Now, encounter timing, designer-approved completed-as-is orphan recovery, and deploy/verify steps. | Local implementation verified; deployment not authorized |
| [UI-AUDIT-1-report.md](UI-AUDIT-1-report.md) | BASELINE/main desktop-mobile regression inventory, lost/moved/disconnected classifications, root causes, 54 screenshots, proposed UI-FIX slices and parity guard. | Documents-only audit complete; live checks remain |
| [UI-FIX-1-report.md](UI-FIX-1-report.md) | Home historical Condition, `hubResidents` roster, 390 px Diary settlement fix, seed-101 surface manifest/Playwright guard, screenshots, parity and read-only deployed check. | Locally verified and uncommitted; authenticated live check blocked |
| [UI-FIX-2-report.md](UI-FIX-2-report.md) | Deadline-at-`deadlineAt` investigation, Around me card and compact Now version, approved The Courtesy Flash name and 5% deadline bars, Diary stage beats and landing catalog, already-Downed fix, manifest v2, screenshots, parity and fingerprints. | UI-FIX-2 merged through PR #37; UI-FIX-2b verified locally; stop for review |
| [UI-FIX-3-report.md](UI-FIX-3-report.md) | Restored weapon/shield/supply detail, read-only Temptrest stock, committed first-person preparation thoughts, owner-validated Stash/Backpack Appraise, responsive screenshots and manifest evidence. | PR #41; review pending |
| [UI-FIX-4-report.md](UI-FIX-4-report.md) | Records and matching latest Diary settlement depth, full payout/secured manifest/appraisal details, per-danger career summary, full stats behind More, screenshots and guard evidence. | Merged through PR #40 |
| [UI-FIX-5-report.md](UI-FIX-5-report.md) | Diary filter persistence, committed inline fight receipts, qualitative shared contribution, raid/Home thread summaries, B-1 guard, screenshots and frozen-parity evidence. | Local implementation; review |
| [UX-MOTION-report.md](UX-MOTION-report.md) | Committed-state-only light motion for Now, Condition/gear, robot combat, Backpack, extraction/deadline, Knockout and Diary; reduced-motion, hidden-state and 390 px evidence. | Implementation on `ux-motion`; PR pending |
| [TEST-SPEED-report.md](TEST-SPEED-report.md) | Server test profiling (slow classes: what they simulate and assert), Fast/Full tiers, parallel deterministic batches, Release + Server GC, verifier tier selection, before/after timings, parity and fingerprints. | Local, uncommitted; review |
| [VOICE_GUIDE.md](VOICE_GUIDE.md) | Testable first-person Raider diary voice, comedy toolkit, running bits, tone boundaries and naming guidance. | VOICE-1; review pending |
| [VOICE-1-report.md](VOICE-1-report.md) | Voice audit, before/after scores, variant/frequency report, rewritten examples, placeholders and verification evidence. | VOICE-1; review pending |
| [VOICE-2-report.md](VOICE-2-report.md) | Seed-101 exposure ranking, top-40 rewrite, restored punchlines, random 30-minute visible-diary comparison, fingerprints and parity evidence. | VOICE-2; local implementation, review pending |
| [SYS-1-systems-review.md](SYS-1-systems-review.md) | Read-only systems review of current events, shared events, combat, Diary routing, seed-101 1/2/5-Raider measurements, representative tapes, ranked problems and proposed SYS slices. | Design only; review pending |
| [S6_DECISION_PACK.md](S6_DECISION_PACK.md) | S6-D0 architecture decision pack for durable identity, state, settlement, restart recovery, reconnect and deployment. Design only; no implementation authorization. | [GitHub](https://github.com/DanJ210/AFK-Raiders-Online/blob/main/docs/S6_DECISION_PACK.md) |
| [S6-1-report.md](S6-1-report.md) | Designer-approved storage interfaces, in-memory stores, transaction boundaries, contract tests and byte-identical balance parity. | [GitHub](https://github.com/DanJ210/AFK-Raiders-Online/blob/main/docs/S6-1-report.md) |
| [S6-2-report.md](S6-2-report.md) | Microsoft S6-2 complete after designer-verified live sign-in, sign-out, revoke-all and delete; Google deferred. | Verified and deployed |
| [S6-2-identity-setup.md](S6-2-identity-setup.md) | S6-2c/S6-2e Microsoft-only registration, Container Apps secrets, bounded HTTPS ingress trust, Production identity-only runtime, smoke, rotation and designer verification; Google/Key Vault deferred. | Setup record for deployed Microsoft identity |
| [S6-3-setup.md](S6-3-setup.md) | Azure SQL S1 portal, Entra/managed-identity grants, public/Azure-services networking, env names, migration and explicit alpha reset steps. | Local, uncommitted |
| [S6-3-report.md](S6-3-report.md) | Designer-approved S6-3 Azure SQL S1 deployment, active-raid void policy, live restart persistence, SQL/container evidence and frozen/production limits. | Verified and deployed |
| [S6-4-report.md](S6-4-report.md) | Approved durable ledger/checkpoint release, live migration/deploy evidence, and the one-global-active-world review gate. | Approved; merged, migrated and deployed |
| [S6-4-live-S1-load-test.md](S6-4-live-S1-load-test.md) | Gated operator procedure for a synthetic-namespace Azure S1 gameplay load test. Not executed. | Plan only; blocked by multi-world design review |
| [S6-4b-concurrency-options.md](S6-4b-concurrency-options.md) | 3/10/200 queue measurements, multi-world schema/lock/fairness options and the recommended shard design. | Design measured; implementation deferred |
| [S6-5-report.md](S6-5-report.md) | Private journal/cursor/reconnect implementation and verification report. | Locally verified; designer review |
| [OPS-2-report.md](OPS-2-report.md) | Production gameplay gate (`Off`/`AllowList`/`Everyone`), operator account-ID discovery, server enforcement, solo-play behavior and Container App steps. | Approved, deployed; designer AllowList gameplay verified live |
| [ACTIVITY-LIFE-1-report.md](ACTIVITY-LIFE-1-report.md) | Continuous server-owned activity lifecycle, slower optional pacing, exactly-once Canteen charge, deterministic/restart evidence and limitations. | Implementation and verification |

### docs/balance/

| File | What it is | Status |
|---|---|---|
| [BAL-0-baseline.md](balance/BAL-0-baseline.md) | Generated baseline measurements under the pre-tuning rules (`desperanza-bal-0-v1`). | Historical |
| [BAL-1-measurements.md](balance/BAL-1-measurements.md) | Generated measurements after BAL-1 "weapons matter" (`desperanza-bal-1-v1`). | Historical |
| [BAL-1S-measurements.md](balance/BAL-1S-measurements.md) | Generated 64-seed/96h measurements after BAL-1S shields and repair (`desperanza-bal-1s-v1`). | Historical |
| [BAL-1S-post-BAL-1-gate.md](balance/BAL-1S-post-BAL-1-gate.md) | Record of the BAL-1S prerequisite gate rerun after BAL-1, with documented departures. | Historical |
| [BAL-2-proposal.md](balance/BAL-2-proposal.md) | Approved BAL-2 robot-tier and defeat-loot proposal; preserved for reasoning and approval history, current values live elsewhere. | Historical |
| [BAL-2-measurements.md](balance/BAL-2-measurements.md) | Matched before/after BAL-2 measurement diagnostics. | Historical |
| [BAL-4-proposal.md](balance/BAL-4-proposal.md) | The BAL-4 tuning proposal and first-arm results; superseded in part by the measured follow-up arms. | Superseded |
| [BAL-4-arms.md](balance/BAL-4-arms.md) | Measured BAL-4 experiment arms 1-3, 4A, 4B and 5 (one lever per arm), with recommendations and open designer decisions. | Current |
| [ECON-3-report.md](balance/ECON-3-report.md) | Matched Spend/Save measurement before Signal scarcity: served Arm 3 plus combined Arm 4B+5. | Historical |
| [ECON-3b-report.md](balance/ECON-3b-report.md) | ECON-3b Signal scarcity, 3-Signal nudge cost, outcome, balance distribution and ECON-3 delta measurements. | Current |

## Roadmap/backlog: open balance issues

- **BAL-OPEN-1 — Medium tier too safe at maturity.** Mature 48-96h Medium KO remains below the 15-25% target across ECON-3b served Arm 3 and combined Arm 4B+5 measurements. Suspected causes are progression outpacing threat and no Medium threat scaling. **Open — do not fix without designer approval.** Target: future BAL-5 balance pass.
- **BAL-OPEN-2 — Extreme wealth inequality from High jackpots.** ECON-3b confirms high coin/asset concentration and a disproportionate 900-value High-jackpot contribution; poorer Raiders also receive slightly more `insufficient_signal` outcomes. Suspected causes are oversized jackpot value and no proportional wealth sink. **Open — do not fix without designer approval.** Target: future BAL-5 balance pass.

See the complete evidence and remeasurements in [ECON-3b-report.md](balance/ECON-3b-report.md#pre-existing-issues-observed) and the tracked entries in [IMPLEMENTATION_PROGRESS.md](IMPLEMENTATION_PROGRESS.md#known-balance-issues).

### docs/lore/

The lore wiki is the source of truth for parody canon and the legal guardrails.

| File | What it is |
|---|---|
| [README.md](lore/README.md) | Lore wiki index and online reuse context. |
| [PARODY_MAPPING.md](lore/PARODY_MAPPING.md) | Canonical trope-to-AFK-equivalent mapping table. |
| [BACKLOG.md](lore/BACKLOG.md) | AFK-original concepts tracked through lore intake and runtime seeding. |
| [content-guidelines/LEGAL_GUARDRAILS.md](lore/content-guidelines/LEGAL_GUARDRAILS.md) | Legal distinctness rules for all parody content. |
| [content-guidelines/TONE_VOICE.md](lore/content-guidelines/TONE_VOICE.md) | Deadpan tone and voice guide. |
| [entities/](lore/entities/) | desperanza.md, factions-and-brands.md, field-phenomena.md, robots.md, skills.md, traders.md, weapons.md, world-history.md, zones.md — per-topic AFK-original canon. |

## Raw links

Raw URLs are easier for tools and assistants to read than the normal GitHub pages. Pattern: `https://raw.githubusercontent.com/DanJ210/AFK-Raiders-Online/main/docs/<path>`

- https://raw.githubusercontent.com/DanJ210/AFK-Raiders-Online/main/docs/IMPLEMENTATION_PROGRESS.md
- https://raw.githubusercontent.com/DanJ210/AFK-Raiders-Online/main/docs/CONTENT_AUTHORING.md
- https://raw.githubusercontent.com/DanJ210/AFK-Raiders-Online/main/docs/GAME_DESIGN.md
- https://raw.githubusercontent.com/DanJ210/AFK-Raiders-Online/main/docs/MULTIPLAYER_REBUILD_BRIEF.md
- https://raw.githubusercontent.com/DanJ210/AFK-Raiders-Online/main/docs/AI_SYSTEMS_DESIGN.md
- https://raw.githubusercontent.com/DanJ210/AFK-Raiders-Online/main/docs/STORY_SYSTEM_PROPOSAL.md
- https://raw.githubusercontent.com/DanJ210/AFK-Raiders-Online/main/docs/WORLD_ACTIVITY_PROPOSAL.md
- https://raw.githubusercontent.com/DanJ210/AFK-Raiders-Online/main/docs/DIARY_VARIETY_PROPOSAL.md
- https://raw.githubusercontent.com/DanJ210/AFK-Raiders-Online/main/docs/DIARY_VARIETY_E2B_REPORT.md
- https://raw.githubusercontent.com/DanJ210/AFK-Raiders-Online/main/docs/DIARY_VARIETY_F1_REPORT.md
- https://raw.githubusercontent.com/DanJ210/AFK-Raiders-Online/main/docs/DIARY_VARIETY_F3_REPORT.md
- https://raw.githubusercontent.com/DanJ210/AFK-Raiders-Online/main/docs/DIARY_PACING_AND_ACTIVITIES_PROPOSAL.md
- https://raw.githubusercontent.com/DanJ210/AFK-Raiders-Online/main/docs/DIARY_PACING_P1P2_REPORT.md
- https://raw.githubusercontent.com/DanJ210/AFK-Raiders-Online/main/docs/DIARY_PACING_P3_REPORT.md
- https://raw.githubusercontent.com/DanJ210/AFK-Raiders-Online/main/docs/UX-2-information-design.md
- https://raw.githubusercontent.com/DanJ210/AFK-Raiders-Online/main/docs/UX-3-report.md
- https://raw.githubusercontent.com/DanJ210/AFK-Raiders-Online/main/docs/VOICE_GUIDE.md
- https://raw.githubusercontent.com/DanJ210/AFK-Raiders-Online/main/docs/VOICE-1-report.md
- https://raw.githubusercontent.com/DanJ210/AFK-Raiders-Online/main/docs/SYS-1-systems-review.md
- https://raw.githubusercontent.com/DanJ210/AFK-Raiders-Online/main/docs/S6_DECISION_PACK.md
- https://raw.githubusercontent.com/DanJ210/AFK-Raiders-Online/main/docs/S6-1-report.md
- https://raw.githubusercontent.com/DanJ210/AFK-Raiders-Online/main/docs/balance/BAL-0-baseline.md
- https://raw.githubusercontent.com/DanJ210/AFK-Raiders-Online/main/docs/balance/BAL-1-measurements.md
- https://raw.githubusercontent.com/DanJ210/AFK-Raiders-Online/main/docs/balance/BAL-1S-measurements.md
- https://raw.githubusercontent.com/DanJ210/AFK-Raiders-Online/main/docs/balance/BAL-1S-post-BAL-1-gate.md
- https://raw.githubusercontent.com/DanJ210/AFK-Raiders-Online/main/docs/balance/BAL-2-proposal.md
- https://raw.githubusercontent.com/DanJ210/AFK-Raiders-Online/main/docs/balance/BAL-2-measurements.md
- https://raw.githubusercontent.com/DanJ210/AFK-Raiders-Online/main/docs/balance/BAL-4-proposal.md
- https://raw.githubusercontent.com/DanJ210/AFK-Raiders-Online/main/docs/balance/BAL-4-arms.md
- https://raw.githubusercontent.com/DanJ210/AFK-Raiders-Online/main/docs/balance/ECON-3-report.md
- https://raw.githubusercontent.com/DanJ210/AFK-Raiders-Online/main/docs/balance/ECON-3b-report.md
- https://raw.githubusercontent.com/DanJ210/AFK-Raiders-Online/main/docs/lore/README.md
- https://raw.githubusercontent.com/DanJ210/AFK-Raiders-Online/main/docs/lore/PARODY_MAPPING.md
- https://raw.githubusercontent.com/DanJ210/AFK-Raiders-Online/main/docs/lore/BACKLOG.md
- https://raw.githubusercontent.com/DanJ210/AFK-Raiders-Online/main/docs/lore/content-guidelines/LEGAL_GUARDRAILS.md
- https://raw.githubusercontent.com/DanJ210/AFK-Raiders-Online/main/docs/lore/content-guidelines/TONE_VOICE.md
- https://raw.githubusercontent.com/DanJ210/AFK-Raiders-Online/main/docs/lore/entities/desperanza.md
- https://raw.githubusercontent.com/DanJ210/AFK-Raiders-Online/main/docs/lore/entities/factions-and-brands.md
- https://raw.githubusercontent.com/DanJ210/AFK-Raiders-Online/main/docs/lore/entities/field-phenomena.md
- https://raw.githubusercontent.com/DanJ210/AFK-Raiders-Online/main/docs/lore/entities/robots.md
- https://raw.githubusercontent.com/DanJ210/AFK-Raiders-Online/main/docs/lore/entities/skills.md
- https://raw.githubusercontent.com/DanJ210/AFK-Raiders-Online/main/docs/lore/entities/traders.md
- https://raw.githubusercontent.com/DanJ210/AFK-Raiders-Online/main/docs/lore/entities/weapons.md
- https://raw.githubusercontent.com/DanJ210/AFK-Raiders-Online/main/docs/lore/entities/world-history.md
- https://raw.githubusercontent.com/DanJ210/AFK-Raiders-Online/main/docs/lore/entities/zones.md

## Ground rules for any assistant

- The ledger's handoff checkpoint is the authority on status; do not trust older chat summaries.
- Use the systems contract to separate current behavior, approved future direction and proposal-only work.
- Check the ledger's "Last updated" date and the latest commit before advising, and say if something might be stale.
- Frozen contracts are listed in the ledger and balance proposals (for example trader-only Temptrest, once-per-raid weapon wear, deterministic ownership, once-only settlement, no Handler economy controls, no PvP/theft). Do not suggest changing them without flagging it.
- Cloud models, paid APIs, and AI decision-making are allowed design options; specific roles and implementations still need an approved design.
- Balance values are experimental until a human approves them.
- Follow docs/lore/content-guidelines (use "A.R.C." with periods, never raw "ARC"; original AFK names only; deadpan tone). Shield names are placeholders pending approval.
- Do not commit, push or restart user-managed services unless asked.

## Current status

See the Agent handoff checkpoint in [IMPLEMENTATION_PROGRESS.md](IMPLEMENTATION_PROGRESS.md). ACTIVITY-KO-1 is merged through PR #69 with replay-safe 1-hour/3-Signal Medical Wing behavior; the 2027-01-01 ruling accepts its at-KO arm at 46 raids/day, matching KO-0b and 4.2% below the 48-raid control. LIFE-1A is locally verified/default-off and stopped because both enabled arms failed the proposed balance guardrails. DOCS-ALIGN-1 is merged documentation authority. ACTIVITY-KO-0b remains the historical 30m/1h/2h/4h true-control measurement. COMBAT-ATTACK-1A implements fixed-equivalent deterministic robot attack identity with durable receipts at unchanged 8/12/18 values. Microsoft S6-2 is complete; S6-3, S6-4 and OPS-2 are approved and deployed on Azure SQL S1. Production uses `Gameplay__Mode=AllowList`, and the designer's account has verified solo gameplay. S6-4 still permits only one active raid world for the whole server; S6-4b concurrency redesign is required before access expands. S6-5 private journal/cursor/reconnect is locally verified and stopped for designer review.

## Starter message for a new chat

```text
Reference repo: https://github.com/DanJ210/AFK-Raiders-Online (main). Start with docs/START-HERE.md, then docs/SYSTEMS_CONTRACT.md, then only the Agent handoff checkpoint in docs/IMPLEMENTATION_PROGRESS.md, then the active slice plan/report docs. Use docs/balance/ and docs/lore/ as needed. Tell me if anything looks stale.
```

## Keeping this file current

Update START-HERE.md only when files are added, renamed, or retired in docs/, docs/balance/ or docs/lore/. List the file names here, not their contents.
