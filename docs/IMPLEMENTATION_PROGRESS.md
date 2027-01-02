# Implementation progress

New here? Start with the documentation index: [START-HERE.md](START-HERE.md).

Last updated: 2027-01-01

Historical dated entries are retained without editorial changes in [the 2026 progress archive](archive/progress-2026.md); relative links were adjusted for the archive folder, and recent merged-slice status/release lines were corrected on 2026-12-19.

### LIFE-1A - Raid brain and unified raid stream (2027-01-01)

- **Status:** **Correctness remediation and measurement verified locally on
  `life-1a` / PR #72 (2027-01-01).** LIFE remains default off. The search
  eligibility defect is corrected and both required reviewers are clear; the
  broader Hub, post-raid and map phases remain proposals.
- **PR #71 revision:** the review pass removes higher-danger movement from
  LIFE-1A, retains the current five-location graph, fixes 0-1/permille/0-100
  normalization, uses increasing health-risk and nuke-urgency inputs, skips
  Downed/terminal Raiders, separates LIFE content from ACTIVITY-1, splits
  LIFE-1A/B/C and MAP-1, adds the proposed below-10%-health GAMEPLAY arm,
  retains raid events in Activities & Events through LIFE-1A, defers any later
  consolidation to separate approval, requires matched 24-hour and 96-hour
  evidence, and grounds Diary decision/outcome lines in choice plus reason
  tokens. ACTIVITY-KO-1 is current merged authority through PR #69; only its
  separate balance acceptance remains.
- **Scope:** [LIFE-1-plan.md](LIFE-1-plan.md) audits the existing Hub, raid,
  extraction, tube and Medical Wing choices; proposes a deterministic 30-second
  utility brain; defines stay-vs-go safety; and describes a unified server-event
  source for the Current Action and first-person Diary.
- **Frozen behavior:** the KO-1 rules version and current S6-1 parity remain
  unchanged. One authoritative server timeline, exact-location social
  participation, once-only settlement/ownership, weapon-only outgoing damage,
  trader-only Temptrest, no PvP/theft and no Handler economy controls remain.
- **Bounded scope:** raid-only seeded choices among search, adjacent movement,
  exact-location encounter joining and begin-extraction on the existing graph;
  8-point stay/go hysteresis; G6 and nuke guards; the separately flagged
  below-10%-health attempt arm; and one Current Action + Diary raid stream.
- **Frozen behavior:** `Life:Enabled` and `Life:Below10Retreat` default off.
  Flag-off behavior, rules version and S6-1 parity remain byte-identical. Hub,
  combat, loot/ownership, settlement, tube, Medical Wing, zones and topology
  remain unchanged.
- **Verification:** the current correction passed the full post-review
  `node tools\copilot\verify-change-set.mjs` gate: Full server tier, the old
  S6-1 parity hash and UI surface guard. Focused SQL integration tests compile
  but cannot run without `AFK_SQL_INTEGRATION_CONNECTION`; the effective rules
  version is covered by focused server assertions and the production SQL test
  will run in its configured environment. The prior PR implementation also
  passed 36 UI checks/2 skips and the web build. The old S6-1 parity hash remains
  `EDA9EFE1492108DB8190EE8A663DEE6396939DC630ACAAA474C5B6F64AD3958D`.
- **Limitations:** the corrected 64-seed G6-only arm preserves raids/day at
  39.50 versus
  control 39.75, carry-out at 15,070 versus 14,713, and Medium KO at 12.16%
  versus 12.65%, but median Credits/day remains 74.75 versus 92.25, outside the
  proposed 90-110% band. The corrected below-10% arm passes Credits/day at
  94.75, but its Medium KO rate is 13.79%, 9.0% above control and outside the
  strict 5% relative guard. Mature 48-96h KO medians remain 7 for control,
  G6-only and below-10%, but the below-10% lower tail increases. Do not enable
  or tune from this slice.
- **Next action:** push the verified correction to PR #72 and stop without
  merging. No further tuning is authorized.

### TEST-FIX-1 - ACTIVITY-KO-1 test baseline remediation (2026-12-20)

- **Status:** Implemented and verified locally on `activity-ko-1`; no runtime,
  rules, catalog, transport, persistence or gameplay behavior changed.
- **Scope:** corrected the terminal settlement test to the 1-hour Medical Wing
  deadline plus paced preparation, pinned the real bundled activity catalog
  fingerprint, and refreshed the post-KO1 8-hour Diary hash and G6 recurring
  cohort baselines.
- **Verification:** focused fingerprint/settlement tests passed 3/3,
  the post-KO1 8-hour Diary theory passed 12/12, the isolated G6 recurring
  cohort passed 1/1, and the complete server suite passed 969/969. The
  CI 239 manifest mismatch was corrected by mapping the existing A3-47
  Spend/Save entry to `handler-action-card`; the complete UI surface guard
  passed 32/32 with 2 viewport-duplicate skips.
- **Parity:** the Full verifier found the earlier KO-1 pin
  `2CE0035A3B94230A01EE9A48A203D90949E25D449DDC5FE9F6F1EBD4B91757F7`
  stale; the current implementation report is
  `EDA9EFE1492108DB8190EE8A663DEE6396939DC630ACAAA474C5B6F64AD3958D`,
  with 55,262-byte regenerated evidence.
- **Limitations:** replay-safe matched-sweep and distinct recovery-ID evidence
  is complete. The later 2027-01-01 ruling accepts the replay-safe at-KO arm at
  46 raids/day, matching the KO-0b result and 4.2% below the 48-raid control;
  the superseded 41/day result is not current evidence, and no tuning remains
  authorized.
- **Next action:** PR #69 merged on 2026-12-21. Continue LIFE-1A on its bounded
  raid-only implementation branch.

### PR #69 review remediation - ACTIVITY-KO-1 (2026-12-21)

- **Status:** Implemented and verified locally on `activity-ko-1`; all PR
  review threads were addressed and PR #69 merged on 2026-12-21.
- **Scope:** restored the 240-second direct-coordinator pacing hard cap,
  used the Medical Wing deadline for late timeout settlement, preserved
  Medical Wing boundary entries through Diary presentation, kept recovery
  restricted to `Arm3Baseline`, replaced the shared-patient line with
  solo-safe wording, appended attribution evidence when the report marker
  is absent, and advanced the Shield fixture through recovery and paced
  preparation. The KO exporter now derives acceptance status and disposition
  from the measured medians, and the Vue Discharge flow clears each intent
  after a server response or HTTP rejection while retaining it only for
  transport/unknown outcomes.
- **Verification:** focused KO/shield/pacing tests passed 119/119, the
  Arm 3-only guard passed, the updated fingerprint and catalog tests
  passed, 61 focused KO/content tests passed, the Vue build passed,
  both 390px/1280px Medical Wing UI checks passed, and
  `node tools/copilot/verify-change-set.mjs` passed the
  repository hygiene, full server-test tier, S6-1 parity hash and UI surface
  guard.
- **Content:** the Hub activity catalog is now
  `desperanza-activities-ko1-v2`; the narration fingerprint is
  `F6EC244093A122816A04F8C2D73DEC3566BA6BBC7DB676569F5A07FAF9F18E32`.
- **Limitations:** the 2027-01-01 designer ruling accepts the replay-safe
  46-raids/day at-KO arm versus the 48-raid control, matching KO-0b; no
  further tuning is authorized.
- **Next action:** treat ACTIVITY-KO-1 as current merged authority and preserve
  its implementation while completing LIFE-1A.

### DOCS-ALIGN-1 - documentation authority alignment (2026-12-19)

- **Status:** **Merged through PR #66** on 2026-12-19 after final verifier,
  documentation-review and inline-review remediation. It is not an active
  implementation step.
- **Authority:** documentation-only alignment of the systems contract,
  implementation ledger, proposals and active report; no gameplay, rules,
  UI, runtime content or persistence behavior changed.
- **Outcome:** reconcile ACTIVITY-1/G6 status, Discharge/Revive terminology,
  proposal banners and the documentation reading order. PR #66 is merged;
  ACTIVITY-KO-0b and its separate gating remain unchanged.

### DOCS-SIZE-1 - Readable reports and bounded evidence (2026-12-19)

- **Status:** **Implemented and verified locally** on `docs-size-1`, based
  from latest `main`; PR #65 is open and contains the review remediation
  below.
- **Authority:** the explicit DOCS-SIZE-1 implementation request authorizes documentation restructuring and verifier size enforcement only; it does not authorize product, gameplay, rules, content, persistence, UI, deployment or runtime changes.
- **Bounded scope:** keep `ACTIVITY-KO-0-report.md` under 100 KB with summary-first nine-arm cumulative-24h tables; move unchanged aggregate, per-checkpoint and per-KO rows to evidence CSVs under 1 MB; archive dated progress entries; reject oversized Markdown and evidence CSV; update the Copilot workflow and `/afk-slice`; run Fast and create the requested PR.
- **Prerequisites:** the ACTIVITY-KO-0 measurement is merged, latest `main` is the branch base, and the existing changed-set verifier and Fast tier remain authoritative.
- **Frozen behavior:** rules `desperanza-bal-4-arm3-econ3b-v1`; S6-1 parity `520134135BB01B42CA6597C3F106EC36FA7B467232033CD4A13AD671DA62EA74`; all simulation, ownership, economy, settlement, content, UI, transport and persistence behavior.
- **Unresolved decisions:** none for this docs/tooling slice. The ACTIVITY-KO timeout, Revive cost and request interpretation remain pending designer selection.
- **Stop conditions:** any numeric evidence drift, broken authority link, file above its new limit, runtime/rules change, or Fast-tier failure.
- **Implemented:** the KO-0 report now starts with cumulative-24h nine-arm
  p5/p50/p95 summary tables and the unchanged recommendation table; all
  aggregate, checkpoint and per-KO rows are linked CSV evidence split by
  timeout. Dated ledger entries moved to the 2026 archive, merged-slice release
  lines were corrected, and the current checkpoint keeps stable deep-link
  stubs. The verifier now enforces 200 KB normal Markdown, 1 MB archive
  Markdown and 1 MB evidence CSV limits with focused boundary tests.
  COPILOT workflow and `/afk-slice` now require summary-first reports and
  `docs/evidence/` bulk data.
- **Verification (2026-12-19):** exact comparison to `origin/main` preserved
  all 33 profiles, 12,672 per-Raider checkpoint rows, 14,622 per-KO rows and
  the unchanged recommendation table. Local links and Markdown table columns
  passed. KO report size moved from 4,737,517 to 12,702 bytes; current
  progress moved from 512,609 bytes to about 23.7 KB. The archive is 508,157 bytes,
  and the largest evidence CSV is 771,979 bytes.
  Verifier tests passed **25/25**; `node tools\copilot\verify-change-set.mjs
  --fast` passed hygiene, whitespace and customization checks; the explicit
  Fast Release server tier passed **918/918**.
- **Limitations:** the archived ledger is historical; use this checkpoint for active status.
- **Review remediation (2026-12-19):** the KO exporter now regenerates the summary and CSV evidence together, the report distinguishes per-Raider and per-KO populations, and all moved historical heading fragments have compatibility stubs.
- **Next action:** rerun the focused exporter smoke check and changed-set verifier, resolve addressed PR threads, then keep PR #65 open for final review. No `ACTIVITY-KO-1` implementation is authorized.

## Agent handoff checkpoint

This ledger is the source of truth for implementation progress across agents. Update this checkpoint when work starts, pauses, is blocked, or is verified; chat summaries and session-local todos are not substitutes.

| Field | Current value |
|---|---|
| Last verified step | **ACTIVITY-KO-1 merged through PR #69 (2026-12-21).** TEST-FIX-1's post-KO1 fingerprint, settlement recovery, 8-hour Diary hashes and G6 cohort baselines passed focused checks and the complete server suite 969/969. PR #69 review remediation added 119/119 focused KO/shield/pacing tests, Vue build, 390/1280 Medical Wing checks and the final verifier. The prior DOCS-SIZE-1 verification remains 918/918. |
| Active implementation | **None after local verification.** PR #72 review remediation now removes authored LIFE Diary duplication, sanitizes owner-private search facts, rejects duplicate catalog families, keeps loser results in Diary, preserves ordinary extraction probability for below-10% eligibility, and carries line recency across admissions. LIFE remains default off. The retained authoritative Activities & Events stream makes the old timestamp-identity deduplication complaint obsolete. The Full verifier passed and no tuning is authorized. |
| Decision authority (LIFE-1A / ACTIVITY-KO-1, 2027-01-01) | Authorize LIFE-1A §9.1 on the existing graph, 8-point stay/go hysteresis, the separate default-off `Life:Below10Retreat` measurement arm, raid Current Action + Diary, and authoritative Activities & Events retention. The PR-review correction makes exact-location unresolved search actions authoritative, treats the three residence beats as that search, blocks movement during search, applies a 15-minute revisited-location penalty, prefers reachable unsearched loot and emits one visible factual result/interruption line per search. Accept ACTIVITY-KO-1 at-KO Discharge at the replay-safe 46 raids/day result, matching KO-0b and 4.2% below the 48-raid control. Neither ruling authorizes Hub/post-raid changes or LIFE enablement. |
| Decision authority (SYSTEMS ALIGNMENT, 2026-12-11; clarified 2026-12-12) | Keep coordinated ambient Diary and authoritative Activities/Events streams, with concise committed outcome summaries allowed in Diary. Preserve weapon-only outgoing damage and exact same-location shared-event eligibility. Deterministic robot attack selection was initially approved as direction and, on 2026-12-12, clarified as approved for the fixed-equivalent 1A catalog at unchanged 8/12/18 values. Value-varying 1B, stronger robots and per-robot loot remain separately gated. |
| Decision authority (DIARY VARIETY, 2026-11-11) | Designer approves a content-only first slice: presentation and selection only, no new event types or gameplay changes. Experimental per-trait representative 8h targets: <=10% exact quotes repeat a previous-20 quote; second proposed target <=20% repeat a previous-50 quote. Pilot size: eight candidate lines per event family per trait, sized after Part A. Keep every mechanical number visible in a concise suffix or expandable detail; hide recurring no-effect/co-presence boilerplate from the main sentence, retaining it in the event record. All four traits require dedicated voices, with Cautious explicitly defined; event fit precedes trait colour. Offline AI drafting with human review is approved; live AI narration and Hub resident references are out of scope. Only narration compatibility fingerprints/content version may change, with explanations. The required Part B review gate was met by the designer's 2026-11-13 instruction “Proceed to Part C”; drafts remain unloaded pending line-by-line review. |
| Decision authority (DIARY VARIETY C2, 2026-11-13) | Revise the draft only: split incompatible committed outcomes, use at least three shapes, at least 60% grounded concrete-noun lines, at most 15% hedge-word lines, at most one false-optimism line per eight in each set, content stems at most twice/set and eight/trait, and office/record metaphors at most 12% by content. Size high-volume PersonalityChanged at least 16/trait, medium pools eight and rare/unmeasured pools three to four with explicit audit limitations. Retain one human decision/note pair and named sub-family fit per candidate; document reproducible counts and uncovered repeat drivers. This task authorizes no catalog/runtime, code, gameplay, rules-version or fingerprint change. |
| Decision authority (DIARY VARIETY C3, 2026-11-14) | Draft-only revision: location alone is not concrete; physical objects, fact-supported canon names and actually used committed non-location slots qualify. Target at least 60% strict grounding; rewrite PersonalityChanged and screen change synonyms together (at most three per trait/family set). My and I openers each at most 12% per trait; each of six actual modes 6%-22% per trait; office/record at most 12%. Preserve named strongest lines, add ActivityInterrupted, prioritize about 150 lines for human review and report all before/after set checks. Commit/push only pilot and ledger to main after documentation validation. No loading or runtime authorization. |
| Decision authority (DIARY VARIETY C4, 2026-11-15) | Designer designates the twelve protected event-generic lines generic by design and eligible for human review, capped at two per eight-line set or four per sixteen-line set; exceeding sets require a designer choice, never silently drop protected lines. Retire the C2 two-per-set ordinary-stem screen, retain at most three per set and eight per trait per content stem, and apply the 12% office/record cap per trait only. Report machine-flagged and human-unverified event specificity honestly. C4 remains draft-only; no catalog, code, gameplay, version or fingerprint changes. Commit and push only the pilot and this ledger after documentation verification. |
| Decision authority (DIARY VARIETY C5, 2026-11-15) | Polish the named trait-voice and fact issues, audit all 624 lines for unsupported claims, document slot forms and dependent lines, improve unclear jokes, and add measurable voice/frame repetition checks. Caps: colon-slot endings at most 4% overall, appetite at most three per trait, any single sentence frame at most three overall, exit or route at most 15% per trait. Preserve all 14 KEEP and 12 generic-by-design lines verbatim; no approvals or runtime/code/gameplay/version/fingerprint changes. Verify documentation, then commit and push only the pilot and ledger. |
| Decision authority (DIARY VARIETY D, 2026-11-15) | Infrastructure only; load new lines later only after line-by-line designer approval. Eligibility requires every committed fact and correctly formed slot before recency; missing values are never guessed. When no new candidate is eligible, retain the existing pool and governor exactly; empty pools must produce byte-identical output. Reuse the Part B governor, not a second one. The office/record cap is a trait-level screen only. D1 and D2 each stop for designer review; gameplay contracts, payloads, outcomes, rules versions and fingerprints are frozen. Narration-only version or fingerprint changes require an actual schema or content-version change and an explanation. |
| Decision authority (DIARY VARIETY D2, 2026-11-16) | Resume D2 only; stop for review before D3. Opportunity names remain unapproved: support an empty ID-to-lowercase-noun-phrase-with-article mapping, not activity titles. Prefer SI retargeting to private `ItemAllocated` over parsing shared receipts; list exact proposed wording changes, do not edit the pilot. Trait-voiced new-pool lines are private-event only; shared events keep their existing shared aside. Per-recipient shared asides require future journal/snapshot/thread work and are not authorized. |
| Decision authority (DIARY VARIETY D3, 2026-11-23) | Selection is enabled only by an opt-in setting that is off by default; only approved fixture lines may be selected during D3 and the production pool remains empty. Private singleton events evaluate event/trait, status, committed slots, outcome/fact/sign gates and the existing Part B governor before seeded selection. Missing slots and failed gates are ineligible without placeholders. Shared events retain the current shared aside. Empty or ineligible new pools fall back exactly to the current path. SI uses private `ItemAllocated` and structured `ItemName` only in the test fixture; the pilot wording stays unchanged pending approval. |
| Decision authority (DIARY VARIETY E1, 2026-11-29) | Human review approves exactly 114 priority lines as written and 38 with supplied replacement text, all with `Human review 2026-11-29`; the other 472 remain unapproved. Load those 152 lines to the versioned production aside pool, keep the production flag off, and run local-only on/off measurements. Keep `EL-B-03` protected with its new wording and `SX-C-01` on `{location}` with the opportunity mapping empty. Preserve D3 private-event/approved-only selection and leave S/G/U and item/robot-gated lines selection-ineligible until their missing dependencies are approved/built. Report rather than fix any content check failure; stop uncommitted for review. |
| Decision authority (DIARY VARIETY E2 Part A, 2026-11-29) | Apply E1 review rulings exactly: approve Cautious office/record 19/156 and Brawler `My` 19/156 exceptions; replace DL-G-01 only with the supplied text; relabel the 12 J-shape failures without wording changes and verify set-shape coverage; update the EL-B-03 protected baseline and `{activity}` grounded-slot checker. Remove exact item gates from SI-B-02/SI-C-05/SI-G-05/SI-H-05 while retaining private ItemAllocated/{item} eligibility. Blend sparse eligible new pools with the legacy pool per event kind/trait using the existing governor, keeping the flag off and stopping after measurement/checks. Part B slot building is not authorized. |
| Decision authority (DIARY VARIETY F3, 2026-11-30) | Record the designer's line-by-line review of all 128 F2 rows: 40 approved as written, 14 approved with exact rewrites, 73 rejected, and `AD2-B-05` undecided/draft. Load only the 54 approved lines, preserve each row's existing Gate, remove slots from and relabel the 14 rewritten lines as Shape O, and keep rejected/undecided rows as history but never load them. Add `Activity = <value>` gating only for the three Area event kinds by exact committed `Activity`; missing or different activity is ineligible. Keep production selection off and K=8, private-only trait voice and all frozen contracts unchanged. Approved sets may be smaller than eight or lack shapes; report counts/shapes rather than treating that as failure. Measure locally against E2B and stop for designer review. |
| Decision authority (DIARY PACING P1+P2, 2026-11-30) | Pause F4 line approval. Approve proposal pressure weights/parameters, pacing, the separate seed substream, `ActivityThreadView`, the five effect-free Hub activities, and the placeholder outpost name as a single constant. With pacing enabled only, demote 20-second AreaDiary beats, non-threshold PersonalityChanged, and minute HubActivity receipts to active-thread logs/ticks; retain authoritative events and every material fact. Short Thoughts are deferred and Part 6 remains design-only. Implement presentation-only P1/P2, measure the requested 24-hour cohort, write the report and stop uncommitted. |
| Decision authority (DIARY PACING P3, 2026-11-30) | Keep the P1/P2 frozen scope and default-off flag. Authorize a three-tier event router: material outcomes as diary rows, routine events as thread-only logs/ticks, and purely mechanical data in Event details; ambiguous kinds go to Tier 2 and are reported. Add presentation-only coverage states so non-trivial spans have one server-owned thread. Remeasure, then if asides exceed 400/day allow only these bounded changes: ordinary threshold up to 3.0, ordinary gap up to 60s, soft quiet gap up to 60-180s, burst maximum down to 2/90s. Keep the 120s hard cap but judge it as no diary AND no thread log, not diary-only. |
| Clarification (DIARY PACING P3, 2026-12-01) | Special committed facts may add diary rows outside any single-message expectation. Healing/consumable use, item allocations, found weapons and hidden-pocket salvage are explicit Tier 1 exceptions; pressure/burst limits affect optional Raider asides only and never merge or suppress the committed factual rows. Multiple special facts at the same server timestamp remain separate diary entries. |
| Decision authority (2026-11-06) | Designer decision: remove the categorical rule that AI cannot decide outcomes, direct systems, or act as agents; future AI participation, including AI-controlled Handlers or Raiders, is allowed subject to approved designs. Remove the offline/zero-cost/no-API-key constraint; cloud-hosted models and paid APIs are allowed. This is permission, not implementation approval. This supersedes the earlier “no AI outcome authority,” “deterministic utility policy,” and “AI voices but never decides” constraints, which remain in the dated ledger history only. Everything else in the frozen list remains unchanged, including trader-only Temptrest, once-per-raid weapon wear, ownership/allocation, once-only settlement, no PvP/theft, no saved opponents as live participants, extraction/KO/pocket semantics, and no Handler economy controls. |
| Current implementation note (ECON-1/2) | The Raider economy still uses deterministic utility scoring. The superseded rule was that all future decisions must use that policy or that AI could never make decisions. |
| Decisions still open (AI) | Specific AI roles, designs, model/provider, and deployment remain unselected; these are design choices, not blockers. The former AI-decision and offline/zero-cost constraints are no longer open project rules. |
| Current phase | Microsoft S6-2, S6-3, S6-4 and OPS-2 are approved and deployed on Azure SQL S1. Live Production runs `Gameplay__Mode=AllowList`; the designer verified solo play. S6-5 is locally verified and stopped for designer review; no migration/deploy occurred. The separately scoped S6-4b bounded-shard redesign is still required before gameplay expands. |
| Next proposed step | Review the corrected default-off LIFE-1A PR #72. The corrected G6-only option shape matches intent but Credits/day remains below the proposed band; LIFE-1B/C, MAP-1 and any future tuning remain separately gated. |
| Prerequisites satisfied | S1-S5 bounded slice, G1 Comms journal, G2 loot catalog & opportunity tables, G3 cumulative home stash & coins, AI-1 async AI spine with Post-Raid AAR debriefs, G4/AI-3 equipment, shop, repair, staging, item appraisal, G5/AI-4 survival lifecycle, secret pocket, Handler support & combat comms, ECON-1 autonomous preparation, HUB-3 residence, HUB-4 Ready Up and HUB-5 paced errands, ECON-3 nudges and measurements |
| Next action | Push the verified LIFE-1A correctness correction to PR #72 and stop without merging. Do not enable or tune LIFE under this slice. |
| Additional proposal (2026-11-07) | [World activity proposal](WORLD_ACTIVITY_PROPOSAL.md) drafted for designer review; **proposed, awaiting approval**. Documentation only. No implementation is active or authorized, and the current balance-review checkpoint is unchanged. |
| Additional proposal (2026-11-08; decision 2026-11-11) | [Diary variety proposal](DIARY_VARIETY_PROPOSAL.md): slice 1 A/B authorized and technically verified; broader options remain proposals. Part C is gated on review and will be draft-only. No balance scope was expanded. |
| Additional proposal (2026-11-28) | [Diary pacing and activities proposal](DIARY_PACING_AND_ACTIVITIES_PROPOSAL.md): measured uneven-pacing/activity baseline plus proposed default-off pacing, Hub thread, visits, short thoughts, future perks and story-only leveling. **Proposal only, awaiting designer review.** Part 6 perks/outcome-economy values and XP state are unapproved future work; no code, catalog, gameplay, balance, rules-version or fingerprint change and no implementation is active. |
| Decision authority (BAL-4, 2026-11-04) | Designer decisions: (1) accept 25% overflow sell-back as standing experimental value; a no-cash sink is a possible later arm, not this task; (2) keep High robot HP/raw/rounds 45/18/4 and cap four; (3) mature High KO about 24-25% counts as in band even when the interval straddles the 25% floor; do not tune mature High risk and do not chase differences under ~2 percentage points; (4) [0,8) High KO 55-61% is unacceptable; test the Arm 5 early-High block; (5) run the Arm 4 jackpot re-check as one lever, in independent candidates 4A and 4B; (6) Medium stats, shields and Arm 3 kit gate stay unchanged except Arm 5's explicit age rule; Medium hazard work remains BAL-3; (7) each arm is a separate delta from Arm 3, not stacked. Frozen: trader-only Temptrest, once-per-raid weapon wear, deterministic ownership/allocation, once-only settlement, two shared defeat-reward slots/world, 12% single-weapon slot chance and weapon rules, no Handler economy controls, no PvP/theft, no AI outcome authority, and extraction/KO/pocket semantics. |
| Decision authority | **2026-11-03 historical decision:** designer set the BAL-4 follow-up contract: (1) KO targets use two experimental bands — mature play (settlement time 48h+): Low <=10%, Medium 15-25%, High 25-40%; onboarding (first 24h, softer): High <=45%, Medium <=30%, Low <=10%; a 20-30% High participant-fight defeat rate over 96h is the accepted provisional target. (2) Medical ranges stay Low 0-1, Medium 1-2, High 2-4 per raid in the mature window. (3) "Value order" means secured loot value per raid (High > Medium > Low) in the mature window, with a report-only guardrail that High mean net asset change must not stay negative in the mature window (report, do not tune to it yet). (4) Medium robot stats are not staged or retuned in BAL-4; Medium's hazard-driven early/late conflict is deferred to BAL-3; Medium stays 22/12/3. (5) Shields held (price 300, 60% curve, wear x1/x1.5/x2). (6) Keep the four-weapon cap and deterministic ranking. (7) Keep High reward weights 25/25/15/35 and re-measure after Arm 1 before judging them. (8) One lever per experiment arm; no bundling. The later 2026-11-06 AI decision supersedes the dated “AI voices but never decides” wording. The later S6-2/S6-3/S6-4 verified entries supersede the historical “S6 remains design-only” statement. Exact numbers remain unvalidated balance; the previously recorded BAL-1/BAL-1S, ownership, settlement, Temptrest, wear, no-PvP/theft and autonomous-economy contracts remain frozen. |
| Decisions still open | The Production allowlist/private-ingress model, wider gameplay population, S6-5 review and the S6-4b concurrency design remain separate operator/designer gates. Balance/F2 decisions remain unchanged. S6-2/S6-3/S6-4 durable identity/state/ledger recovery is implemented and deployed; Production persistence must still be verified and mechanically required by OPS hardening. |
| Known technical blockers | The server still enforces one active raid world and a two-Raider cap, so S6-4b blocks wider shared-population claims. OPS-SYS-1 implements the Production persistence/diagnostic/player-projection boundary; release configuration and deployed-state verification remain operator work. Durable identity/state/recovery no longer waits on the S6 foundation; S6-5 review and multi-world fairness remain open. |
| Latest evidence | OPS-1 deployed live-test verification (2026-11-30): 620/620 Release server tests and 28/28 web tests passed; combined artifact and workflow/Bicep checks passed. Azure subscription 1 hosts one 0.5 CPU / 1 GiB Container App replica at `https://afk-raiders-live-test.graysky-c3b9c7e8.eastus2.azurecontainerapps.io`, protected by an exact operator IPv4 `/32` ingress allowlist. Two independent browser sessions enrolled different development identities, joined one actual two-Raider raid, reported `Connected live`, advanced through autonomous revisions, and owner-authenticated snapshot polling returned 200 for the same shared raid. App Service B1/F1 were blocked by zero operational quota in tested subscriptions/US regions, so the live fallback is Container Apps rather than the reviewed App Service Bicep. F2 evidence is unchanged. |


## Archived entry links

Existing deep links remain valid in this file; the entry bodies and historical evidence are in the archive.

<a id="docs-align-1---documentation-authority-alignment-2026-12-19"></a>
[DOCS-ALIGN-1 - documentation authority alignment (2026-12-19)](archive/progress-2026.md#docs-align-1---documentation-authority-alignment-2026-12-19)

<a id="activity-ko-0b---true-baseline-medical-wing-timeout-comparison-2026-12-19"></a>
[ACTIVITY-KO-0b - true-baseline Medical Wing timeout comparison (2026-12-19)](archive/progress-2026.md#activity-ko-0b---true-baseline-medical-wing-timeout-comparison-2026-12-19)

<a id="tooling-s61-compare-1---local-advisory-detail-comparison-2026-12-19"></a>
[TOOLING-S61-COMPARE-1 - local advisory detail comparison (2026-12-19)](archive/progress-2026.md#tooling-s61-compare-1---local-advisory-detail-comparison-2026-12-19)

### Known balance issues

[Read the archived entry](archive/progress-2026.md#known-balance-issues).

### BAL-1S - Shield tiers, wear, and paid autonomous repair (2026-11-01)

[Read the archived entry](archive/progress-2026.md#bal-1s---shield-tiers-wear-and-paid-autonomous-repair-2026-11-01).

### BAL - Danger difficulty, weapon relevance and robot loot plan (proposed 2026-10-22)

[Read the archived entry](archive/progress-2026.md#bal---danger-difficulty-weapon-relevance-and-robot-loot-plan-proposed-2026-10-22).

### BAL-1 - Weapons matter (2026-11-01)

[Read the archived entry](archive/progress-2026.md#bal-1---weapons-matter-2026-11-01).

### C5 - Bounded reviewed legacy loot intake (2026-10-14)

[Read the archived entry](archive/progress-2026.md#c5---bounded-reviewed-legacy-loot-intake-2026-10-14).

### S6 design checkpoint (2026-10-12; proposal only)

[Read the archived entry](archive/progress-2026.md#s6-design-checkpoint-2026-10-12-proposal-only).

### Main-game design coverage map (2026-10-12)

[Read the archived entry](archive/progress-2026.md#main-game-design-coverage-map-2026-10-12).

### G6. Autonomous risk/reward, conditions and broader parody content

[Read the archived entry](archive/progress-2026.md#g6-autonomous-riskreward-conditions-and-broader-parody-content).

### Additional archived heading compatibility stubs

<a id="content-kit-1---safe-activity-content-authoring-2026-12-19"></a>
[CONTENT-KIT-1 - safe activity content authoring (2026-12-19)](archive/progress-2026.md#content-kit-1---safe-activity-content-authoring-2026-12-19)

<a id="activity-1b---staged-display-only-hub-activities-2026-12-18"></a>
[ACTIVITY-1b - staged display-only Hub activities (2026-12-18)](archive/progress-2026.md#activity-1b---staged-display-only-hub-activities-2026-12-18)

<a id="activity-ko-0---medical-wing-knockout-lockout-measurement-2026-12-18"></a>
[ACTIVITY-KO-0 - Medical Wing knockout lockout measurement (2026-12-18)](archive/progress-2026.md#activity-ko-0---medical-wing-knockout-lockout-measurement-2026-12-18)

<a id="extract-recipient-1---exact-extraction-platform-recipients-2026-12-17"></a>
[EXTRACT-RECIPIENT-1 - Exact extraction-platform recipients (2026-12-17)](archive/progress-2026.md#extract-recipient-1---exact-extraction-platform-recipients-2026-12-17)

<a id="activity-1a---feature-off-content-infrastructure-2026-12-17"></a>
[ACTIVITY-1a - Feature-off content infrastructure (2026-12-17)](archive/progress-2026.md#activity-1a---feature-off-content-infrastructure-2026-12-17)

<a id="activity-1---staged-data-driven-activity-plan-2026-12-17"></a>
[ACTIVITY-1 - Staged, data-driven activity plan (2026-12-17)](archive/progress-2026.md#activity-1---staged-data-driven-activity-plan-2026-12-17)

<a id="repo-hygiene-2---retire-slice-evidence-media-2026-12-16"></a>
[REPO-HYGIENE-2 - Retire slice-evidence media (2026-12-16)](archive/progress-2026.md#repo-hygiene-2---retire-slice-evidence-media-2026-12-16)

<a id="live-test-cap-1---expanded-livetesting-raid-capacity-2026-12-15"></a>
[LIVE-TEST-CAP-1 - Expanded LiveTesting raid capacity (2026-12-15)](archive/progress-2026.md#live-test-cap-1---expanded-livetesting-raid-capacity-2026-12-15)

<a id="dev-cohort-1---five-development-observation-raiders-2026-12-15"></a>
[DEV-COHORT-1 - Five Development observation Raiders (2026-12-15)](archive/progress-2026.md#dev-cohort-1---five-development-observation-raiders-2026-12-15)

<a id="activity-life-1---continuous-home-activity-and-slower-presentation"></a>
[ACTIVITY-LIFE-1 - Continuous Home activity and slower presentation](archive/progress-2026.md#activity-life-1---continuous-home-activity-and-slower-presentation)

<a id="repo-hygiene-1---stop-tracking-generated-build-and-test-output-2026-12-15"></a>
[REPO-HYGIENE-1 - Stop tracking generated build and test output (2026-12-15)](archive/progress-2026.md#repo-hygiene-1---stop-tracking-generated-build-and-test-output-2026-12-15)

<a id="ux-motion-ci-1---repair-merged-motion-test-harness-2026-12-15"></a>
[UX-MOTION-CI-1 - Repair merged motion test harness (2026-12-15)](archive/progress-2026.md#ux-motion-ci-1---repair-merged-motion-test-harness-2026-12-15)

<a id="ux-motion---light-animation-pass-2026-12-15"></a>
[UX-MOTION - Light animation pass (2026-12-15)](archive/progress-2026.md#ux-motion---light-animation-pass-2026-12-15)

<a id="actions-cost-1---conditional-ci-and-runner-cost-controls-2026-12-15"></a>
[ACTIONS-COST-1 - Conditional CI and runner cost controls (2026-12-15)](archive/progress-2026.md#actions-cost-1---conditional-ci-and-runner-cost-controls-2026-12-15)

<a id="ui-fix-5---diary-filters-fight-receipts-and-thread-summary-2026-12-14"></a>
[UI-FIX-5 - Diary filters, fight receipts and thread summary (2026-12-14)](archive/progress-2026.md#ui-fix-5---diary-filters-fight-receipts-and-thread-summary-2026-12-14)

<a id="g6-determinism---reproducible-recurring-cohort-totals-2026-12-14"></a>
[G6-DETERMINISM - Reproducible recurring cohort totals (2026-12-14)](archive/progress-2026.md#g6-determinism---reproducible-recurring-cohort-totals-2026-12-14)

<a id="ui-fix-3---gear-detail-trader-and-appraise-2026-12-14"></a>
[UI-FIX-3 - Gear detail, trader and Appraise (2026-12-14)](archive/progress-2026.md#ui-fix-3---gear-detail-trader-and-appraise-2026-12-14)

<a id="ui-fix-4---records-and-settlement-depth-2026-12-14"></a>
[UI-FIX-4 - Records and settlement depth (2026-12-14)](archive/progress-2026.md#ui-fix-4---records-and-settlement-depth-2026-12-14)

<a id="test-speed---server-test-suite-under-12-minutes-2026-12-14"></a>
[TEST-SPEED - Server test suite under 12 minutes (2026-12-14)](archive/progress-2026.md#test-speed---server-test-suite-under-12-minutes-2026-12-14)

<a id="ui-fix-2-ui-fix-2b---shared-world-deadline-parity-drift-and-branch-split-2026-12-1314"></a>
[UI-FIX-2 / UI-FIX-2b - Shared world, deadline, parity drift and branch split (2026-12-13/14)](archive/progress-2026.md#ui-fix-2-ui-fix-2b---shared-world-deadline-parity-drift-and-branch-split-2026-12-1314)

<a id="pr36-review---interrupted-thread-status-and-visible-activity-restart-fixes-2026-12-13"></a>
[PR36-REVIEW - Interrupted thread status and visible activity restart fixes (2026-12-13)](archive/progress-2026.md#pr36-review---interrupted-thread-status-and-visible-activity-restart-fixes-2026-12-13)

<a id="pr35-review---production-projection-and-durable-event-review-fixes-2026-12-12"></a>
[PR35-REVIEW - Production projection and durable event review fixes (2026-12-12)](archive/progress-2026.md#pr35-review---production-projection-and-durable-event-review-fixes-2026-12-12)

<a id="combat-attack-1a---fixed-equivalent-robot-attack-profiles-2026-12-12"></a>
[COMBAT-ATTACK-1A - Fixed-equivalent robot attack profiles (2026-12-12)](archive/progress-2026.md#combat-attack-1a---fixed-equivalent-robot-attack-profiles-2026-12-12)

<a id="main-sync---merge-latest-main-into-pr-35-2026-12-12"></a>
[MAIN-SYNC - Merge latest main into PR #35 (2026-12-12)](archive/progress-2026.md#main-sync---merge-latest-main-into-pr-35-2026-12-12)

<a id="systems-align---final-verification-and-handoff-2026-12-11"></a>
[SYSTEMS-ALIGN - Final verification and handoff (2026-12-11)](archive/progress-2026.md#systems-align---final-verification-and-handoff-2026-12-11)

<a id="world-schema-1---map-zone-and-location-contract-2026-12-11"></a>
[WORLD-SCHEMA-1 - Map, zone and location contract (2026-12-11)](archive/progress-2026.md#world-schema-1---map-zone-and-location-contract-2026-12-11)

<a id="combat-attack-0---seeded-robot-attack-profile-design-2026-12-11"></a>
[COMBAT-ATTACK-0 - Seeded robot attack profile design (2026-12-11)](archive/progress-2026.md#combat-attack-0---seeded-robot-attack-profile-design-2026-12-11)

<a id="ui-events-1---coordinated-diary-and-activitiesevents-2026-12-11"></a>
[UI-EVENTS-1 - Coordinated Diary and Activities/Events (2026-12-11)](archive/progress-2026.md#ui-events-1---coordinated-diary-and-activitiesevents-2026-12-11)

<a id="event-sys-1---authoritative-event-and-activity-contract-2026-12-11"></a>
[EVENT-SYS-1 - Authoritative event and activity contract (2026-12-11)](archive/progress-2026.md#event-sys-1---authoritative-event-and-activity-contract-2026-12-11)

<a id="ops-sys-1---production-projection-and-persistence-boundary-2026-12-11"></a>
[OPS-SYS-1 - Production projection and persistence boundary (2026-12-11)](archive/progress-2026.md#ops-sys-1---production-projection-and-persistence-boundary-2026-12-11)

<a id="align-0---systems-contract-reconciliation-2026-12-11"></a>
[ALIGN-0 - Systems contract reconciliation (2026-12-11)](archive/progress-2026.md#align-0---systems-contract-reconciliation-2026-12-11)

<a id="ui-fix-1---home-truth-and-ui-parity-guard-2026-12-11"></a>
[UI-FIX-1 - Home truth and UI parity guard (2026-12-11)](archive/progress-2026.md#ui-fix-1---home-truth-and-ui-parity-guard-2026-12-11)

<a id="fix-1b---orphaned-visit-recovery-2026-12-11"></a>
[FIX-1b - Orphaned visit recovery (2026-12-11)](archive/progress-2026.md#fix-1b---orphaned-visit-recovery-2026-12-11)

<a id="ui-audit-1---ui-regression-inventory-2026-12-11"></a>
[UI-AUDIT-1 - UI regression inventory (2026-12-11)](archive/progress-2026.md#ui-audit-1---ui-regression-inventory-2026-12-11)

<a id="fix-1---stuck-gate-hub-life-and-encounter-time-2026-12-11"></a>
[FIX-1 - Stuck gate, Hub life and encounter time (2026-12-11)](archive/progress-2026.md#fix-1---stuck-gate-hub-life-and-encounter-time-2026-12-11)

<a id="copilot-1---cli-workflow-customizations-2026-12-10"></a>
[COPILOT-1 - CLI workflow customizations (2026-12-10)](archive/progress-2026.md#copilot-1---cli-workflow-customizations-2026-12-10)

<a id="ux-3---core-comprehension-2026-12-10"></a>
[UX-3 - Core comprehension (2026-12-10)](archive/progress-2026.md#ux-3---core-comprehension-2026-12-10)

<a id="ux-1b---diary-rhythm-tuning-2026-12-09"></a>
[UX-1b - Diary rhythm tuning (2026-12-09)](archive/progress-2026.md#ux-1b---diary-rhythm-tuning-2026-12-09)

<a id="voice-2---exposure-ranked-comedy-and-restored-punchlines-2026-12-09"></a>
[VOICE-2 - Exposure-ranked comedy and restored punchlines (2026-12-09)](archive/progress-2026.md#voice-2---exposure-ranked-comedy-and-restored-punchlines-2026-12-09)

<a id="voice-1---diary-voice-guide-and-template-rewrite-2026-12-09"></a>
[VOICE-1 - Diary voice guide and template rewrite (2026-12-09)](archive/progress-2026.md#voice-1---diary-voice-guide-and-template-rewrite-2026-12-09)

<a id="ux-2---information-design-for-the-five-tab-handler-console-2026-12-09"></a>
[UX-2 - Information design for the five-tab Handler console (2026-12-09)](archive/progress-2026.md#ux-2---information-design-for-the-five-tab-handler-console-2026-12-09)

<a id="ux-1---follow-the-raider-redesign-2026-12-08"></a>
[UX-1 - Follow the Raider redesign (2026-12-08)](archive/progress-2026.md#ux-1---follow-the-raider-redesign-2026-12-08)

<a id="narrator-spike---blind-offline-model-sample-2026-12-08"></a>
[NARRATOR-SPIKE - blind offline model sample (2026-12-08)](archive/progress-2026.md#narrator-spike---blind-offline-model-sample-2026-12-08)

<a id="ai-2b---ai-narrator-design-2026-12-07"></a>
[AI-2b - AI Narrator design (2026-12-07)](archive/progress-2026.md#ai-2b---ai-narrator-design-2026-12-07)

<a id="ui-1---truthful-production-enrichment-and-connection-status-2026-12-07"></a>
[UI-1 - Truthful Production enrichment and connection status (2026-12-07)](archive/progress-2026.md#ui-1---truthful-production-enrichment-and-connection-status-2026-12-07)

<a id="ops-2---production-gameplay-for-the-operator-account-only-2026-12-07"></a>
[OPS-2 - Production gameplay for the operator account only (2026-12-07)](archive/progress-2026.md#ops-2---production-gameplay-for-the-operator-account-only-2026-12-07)

<a id="s6-4---durable-ledger-settlement-and-raid-checkpoints-2026-12-07"></a>
[S6-4 - Durable ledger, settlement and raid checkpoints (2026-12-07)](archive/progress-2026.md#s6-4---durable-ledger-settlement-and-raid-checkpoints-2026-12-07)

<a id="s6-5---private-event-journalcursor-and-reconnect-verified-2026-12-07"></a>
[S6-5 - Private event journal/cursor and reconnect (verified 2026-12-07)](archive/progress-2026.md#s6-5---private-event-journalcursor-and-reconnect-verified-2026-12-07)

<a id="s6-3---azure-sql-foundation-durable-accountsraider-state-and-live-cap-2026-12-05"></a>
[S6-3 - Azure SQL foundation, durable accounts/Raider state and live cap (2026-12-05)](archive/progress-2026.md#s6-3---azure-sql-foundation-durable-accountsraider-state-and-live-cap-2026-12-05)

<a id="s6-2e---ingress-https-and-production-identity-2026-12-05"></a>
[S6-2e - Ingress HTTPS and Production identity (2026-12-05)](archive/progress-2026.md#s6-2e---ingress-https-and-production-identity-2026-12-05)

<a id="s6-2c---microsoft-only-azure-identity-2026-12-04"></a>
[S6-2c - Microsoft-only Azure identity (2026-12-04)](archive/progress-2026.md#s6-2c---microsoft-only-azure-identity-2026-12-04)

<a id="s6-2---handler-race-and-identity-2026-12-04"></a>
[S6-2 - Handler race and identity (2026-12-04)](archive/progress-2026.md#s6-2---handler-race-and-identity-2026-12-04)

<a id="live-test-ip-allow-rule-gate-removal-2026-12-04"></a>
[Live-test IP allow-rule gate removal (2026-12-04)](archive/progress-2026.md#live-test-ip-allow-rule-gate-removal-2026-12-04)

<a id="s6-1-pr-rollback-hardening-2026-12-04"></a>
[S6-1 PR rollback hardening (2026-12-04)](archive/progress-2026.md#s6-1-pr-rollback-hardening-2026-12-04)

<a id="ci-release-and-automatic-live-test-deployment-2026-12-03"></a>
[CI Release and automatic live-test deployment (2026-12-03)](archive/progress-2026.md#ci-release-and-automatic-live-test-deployment-2026-12-03)

<a id="s6-1---storage-interfaces-and-in-memory-parity-2026-12-03"></a>
[S6-1 - Storage interfaces and in-memory parity (2026-12-03)](archive/progress-2026.md#s6-1---storage-interfaces-and-in-memory-parity-2026-12-03)

<a id="deployment-gate-diagnosis-2026-12-03"></a>
[Deployment gate diagnosis (2026-12-03)](archive/progress-2026.md#deployment-gate-diagnosis-2026-12-03)

<a id="mobile-handler-tabs-and-component-extraction-2026-12-03"></a>
[Mobile Handler tabs and component extraction (2026-12-03)](archive/progress-2026.md#mobile-handler-tabs-and-component-extraction-2026-12-03)

<a id="handler-channel-newest-first-presentation-2026-12-02"></a>
[Handler Channel newest-first presentation (2026-12-02)](archive/progress-2026.md#handler-channel-newest-first-presentation-2026-12-02)

<a id="econ-3-implementation-and-measurement-2026-12-01-econ-3b-verified-2026-12-02"></a>
[ECON-3 implementation and measurement (2026-12-01; ECON-3b verified 2026-12-02)](archive/progress-2026.md#econ-3-implementation-and-measurement-2026-12-01-econ-3b-verified-2026-12-02)

<a id="bal-open-1-medium-tier-too-safe-at-maturity"></a>
[BAL-OPEN-1 — Medium tier too safe at maturity](archive/progress-2026.md#bal-open-1-medium-tier-too-safe-at-maturity)

<a id="bal-open-2-extreme-wealth-inequality-from-high-jackpots"></a>
[BAL-OPEN-2 — Extreme wealth inequality from High jackpots](archive/progress-2026.md#bal-open-2-extreme-wealth-inequality-from-high-jackpots)

<a id="ci-fingerprint-compatibility-fix-2026-12-01"></a>
[CI fingerprint compatibility fix (2026-12-01)](archive/progress-2026.md#ci-fingerprint-compatibility-fix-2026-12-01)

<a id="ci-inference-cancellation-test-fix-2026-12-01"></a>
[CI inference-cancellation test fix (2026-12-01)](archive/progress-2026.md#ci-inference-cancellation-test-fix-2026-12-01)

<a id="ops-1-private-live-test-hosting-2026-11-29"></a>
[OPS-1 private live-test hosting (2026-11-29)](archive/progress-2026.md#ops-1-private-live-test-hosting-2026-11-29)

<a id="diary-variety-f3-review-handoff-2026-11-30"></a>
[DIARY VARIETY F3 review handoff (2026-11-30)](archive/progress-2026.md#diary-variety-f3-review-handoff-2026-11-30)

<a id="diary-variety-f2-high-volume-redraft-review-handoff-2026-11-29"></a>
[DIARY VARIETY F2 high-volume redraft review handoff (2026-11-29)](archive/progress-2026.md#diary-variety-f2-high-volume-redraft-review-handoff-2026-11-29)

<a id="diary-variety-f1-high-volume-draft-review-handoff-historical-2026-11-29"></a>
[DIARY VARIETY F1 high-volume draft review handoff (historical, 2026-11-29)](archive/progress-2026.md#diary-variety-f1-high-volume-draft-review-handoff-historical-2026-11-29)

<a id="diary-variety-e2-part-b-review-handoff-2026-11-29"></a>
[DIARY VARIETY E2 Part B review handoff (2026-11-29)](archive/progress-2026.md#diary-variety-e2-part-b-review-handoff-2026-11-29)

<a id="diary-variety-e2-part-a-review-handoff-2026-11-29"></a>
[DIARY VARIETY E2 Part A review handoff (2026-11-29)](archive/progress-2026.md#diary-variety-e2-part-a-review-handoff-2026-11-29)

<a id="diary-variety-e1-review-handoff-2026-11-29"></a>
[DIARY VARIETY E1 review handoff (2026-11-29)](archive/progress-2026.md#diary-variety-e1-review-handoff-2026-11-29)

<a id="diary-variety-d3-review-handoff-2026-11-28"></a>
[DIARY VARIETY D3 review handoff (2026-11-28)](archive/progress-2026.md#diary-variety-d3-review-handoff-2026-11-28)

<a id="diary-variety-d2-review-handoff-2026-11-16"></a>
[DIARY VARIETY D2 review handoff (2026-11-16)](archive/progress-2026.md#diary-variety-d2-review-handoff-2026-11-16)

<a id="diary-variety-d1-review-handoff-2026-11-15"></a>
[DIARY VARIETY D1 review handoff (2026-11-15)](archive/progress-2026.md#diary-variety-d1-review-handoff-2026-11-15)

<a id="diary-variety-slice-1---parts-abcc2c3-2026-11-14"></a>
[DIARY VARIETY slice 1 - Parts A/B/C/C2/C3 (2026-11-14)](archive/progress-2026.md#diary-variety-slice-1---parts-abcc2c3-2026-11-14)

<a id="part-c3---draft-only-designer-correction-2026-11-14"></a>
[Part C3 - Draft-only designer correction (2026-11-14)](archive/progress-2026.md#part-c3---draft-only-designer-correction-2026-11-14)

<a id="bal-4-independent-follow-up-arms-4a-4b-and-5-2026-11-04"></a>
[BAL-4 independent follow-up arms 4A, 4B and 5 (2026-11-04)](archive/progress-2026.md#bal-4-independent-follow-up-arms-4a-4b-and-5-2026-11-04)

<a id="bal-4-experiment-arms-1-3-2026-11-03"></a>
[BAL-4 experiment arms 1-3 (2026-11-03)](archive/progress-2026.md#bal-4-experiment-arms-1-3-2026-11-03)

<a id="bal-4-experimental-implementation-and-measurement-2026-11-02"></a>
[BAL-4 experimental implementation and measurement (2026-11-02)](archive/progress-2026.md#bal-4-experimental-implementation-and-measurement-2026-11-02)

<a id="documentation-cleanup-2026-11-02"></a>
[Documentation cleanup (2026-11-02)](archive/progress-2026.md#documentation-cleanup-2026-11-02)

<a id="web-client-arm-3-rules-version-alignment-2026-11-08"></a>
[Web-client Arm 3 rules-version alignment (2026-11-08)](archive/progress-2026.md#web-client-arm-3-rules-version-alignment-2026-11-08)

<a id="historical-web-client-rules-version-alignment-2026-11-02"></a>
[Historical web-client rules-version alignment (2026-11-02)](archive/progress-2026.md#historical-web-client-rules-version-alignment-2026-11-02)

<a id="bal-2---danger-robot-tiers-and-defeat-rewards-approved-2026-11-01"></a>
[BAL-2 - Danger robot tiers and defeat rewards (approved 2026-11-01)](archive/progress-2026.md#bal-2---danger-robot-tiers-and-defeat-rewards-approved-2026-11-01)

<a id="ui-r6---backpack-action-group-layout-regression-2026-10-22"></a>
[UI-R6 - Backpack action-group layout regression (2026-10-22)](archive/progress-2026.md#ui-r6---backpack-action-group-layout-regression-2026-10-22)

<a id="comms-6---grounded-possessive-names-in-ambient-asides-2026-10-22"></a>
[COMMS-6 - Grounded possessive names in ambient asides (2026-10-22)](archive/progress-2026.md#comms-6---grounded-possessive-names-in-ambient-asides-2026-10-22)

<a id="loss-1---carried-equipment-lost-on-defeat-2026-10-22"></a>
[LOSS-1 - Carried equipment lost on defeat (2026-10-22)](archive/progress-2026.md#loss-1---carried-equipment-lost-on-defeat-2026-10-22)

<a id="bal-1s-shield-tier-proposal-2026-10-23"></a>
[BAL-1S shield tier proposal (2026-10-23)](archive/progress-2026.md#bal-1s-shield-tier-proposal-2026-10-23)

<a id="bal-0---raider-stats-balance-report-and-supply-staging-fix-verified-2026-10-22"></a>
[BAL-0 - Raider stats, balance report and supply staging fix (verified 2026-10-22)](archive/progress-2026.md#bal-0---raider-stats-balance-report-and-supply-staging-fix-verified-2026-10-22)

<a id="scheduled-identity-onboarding---s6-2026-10-22"></a>
[Scheduled identity onboarding - S6 (2026-10-22)](archive/progress-2026.md#scheduled-identity-onboarding---s6-2026-10-22)

<a id="econ-2-follow-up---damaged-found-weapons-2026-10-22"></a>
[ECON-2 follow-up - Damaged found weapons (2026-10-22)](archive/progress-2026.md#econ-2-follow-up---damaged-found-weapons-2026-10-22)

<a id="comms-5---double-ambient-character-headroom-2026-10-19"></a>
[COMMS-5 - Double ambient character headroom (2026-10-19)](archive/progress-2026.md#comms-5---double-ambient-character-headroom-2026-10-19)

<a id="direction-econ---autonomous-raider-economy-confirmed-2026-10-17"></a>
[DIRECTION-ECON - Autonomous Raider economy confirmed (2026-10-17)](archive/progress-2026.md#direction-econ---autonomous-raider-economy-confirmed-2026-10-17)

<a id="econ-1---autonomous-desperanza-preparation-verified-2026-10-18"></a>
[ECON-1 - Autonomous Desperanza preparation (verified 2026-10-18)](archive/progress-2026.md#econ-1---autonomous-desperanza-preparation-verified-2026-10-18)

<a id="hub-5---paced-desperanza-errands-verified-2026-10-18"></a>
[HUB-5 - Paced Desperanza errands (verified 2026-10-18)](archive/progress-2026.md#hub-5---paced-desperanza-errands-verified-2026-10-18)

<a id="econ-2---trader-rotation-and-weapon-loot-verified-2026-10-19-econ-3-verified-2026-12-01"></a>
[ECON-2 - Trader rotation and weapon loot (verified 2026-10-19; ECON-3 verified 2026-12-01)](archive/progress-2026.md#econ-2---trader-rotation-and-weapon-loot-verified-2026-10-19-econ-3-verified-2026-12-01)

<a id="outfitter-2---purchased-supplies-and-field-staging-historical-superseded-by-econ-1"></a>
[OUTFITTER-2 - Purchased supplies and field staging (historical; superseded by ECON-1)](archive/progress-2026.md#outfitter-2---purchased-supplies-and-field-staging-historical-superseded-by-econ-1)

<a id="loot-1---expanded-field-activities-and-loot-variety-2026-10-17"></a>
[LOOT-1 - Expanded field activities and loot variety (2026-10-17)](archive/progress-2026.md#loot-1---expanded-field-activities-and-loot-variety-2026-10-17)

<a id="hub-4---ready-up-signal-cost-2026-10-17"></a>
[HUB-4 - Ready Up Signal cost (2026-10-17)](archive/progress-2026.md#hub-4---ready-up-signal-cost-2026-10-17)

<a id="hub-3---hub-residence-parody-comms-and-ready-up-2026-10-16"></a>
[HUB-3 - Hub residence, parody Comms and Ready Up (2026-10-16)](archive/progress-2026.md#hub-3---hub-residence-parody-comms-and-ready-up-2026-10-16)

<a id="ui-r5---continuous-comms-bottom-spacing-2026-10-16"></a>
[UI-R5 - Continuous Comms bottom spacing (2026-10-16)](archive/progress-2026.md#ui-r5---continuous-comms-bottom-spacing-2026-10-16)

<a id="ui-r4---panel-spacing-and-comms-placement-2026-10-16"></a>
[UI-R4 - Panel spacing and Comms placement (2026-10-16)](archive/progress-2026.md#ui-r4---panel-spacing-and-comms-placement-2026-10-16)

<a id="ui-r3---collapsible-handler-panels-2026-10-16"></a>
[UI-R3 - Collapsible Handler panels (2026-10-16)](archive/progress-2026.md#ui-r3---collapsible-handler-panels-2026-10-16)

<a id="ui-r2---manifest-and-armament-presentation-2026-10-16"></a>
[UI-R2 - Manifest and armament presentation (2026-10-16)](archive/progress-2026.md#ui-r2---manifest-and-armament-presentation-2026-10-16)

<a id="c6---lore-guided-hub-narration-and-prompt-style-2026-10-16"></a>
[C6 - Lore-guided Hub narration and prompt style (2026-10-16)](archive/progress-2026.md#c6---lore-guided-hub-narration-and-prompt-style-2026-10-16)

<a id="comms-4---longer-ai-asides-and-rejection-previews-2026-10-16"></a>
[COMMS-4 - Longer AI asides and rejection previews (2026-10-16)](archive/progress-2026.md#comms-4---longer-ai-asides-and-rejection-previews-2026-10-16)

<a id="outfitter-1---outfitter-action-api-repair-2026-10-16"></a>
[OUTFITTER-1 - Outfitter action API repair (2026-10-16)](archive/progress-2026.md#outfitter-1---outfitter-action-api-repair-2026-10-16)

<a id="comms-3---structured-activity-specific-raider-aside-prompts-2026-10-15"></a>
[COMMS-3 - Structured activity-specific Raider aside prompts (2026-10-15)](archive/progress-2026.md#comms-3---structured-activity-specific-raider-aside-prompts-2026-10-15)

<a id="hub-2---shared-extraction-and-visible-hub-residency-2026-10-15"></a>
[HUB-2 - Shared extraction and visible Hub residency (2026-10-15)](archive/progress-2026.md#hub-2---shared-extraction-and-visible-hub-residency-2026-10-15)

<a id="comms-2---offline-ai-diagnostics-and-journal-category-badges-2026-10-15"></a>
[COMMS-2 - Offline AI diagnostics and journal category badges (2026-10-15)](archive/progress-2026.md#comms-2---offline-ai-diagnostics-and-journal-category-badges-2026-10-15)

<a id="hub-1---desperanza-deployment-and-staged-extraction-2026-10-15"></a>
[HUB-1 - Desperanza deployment and staged extraction (2026-10-15)](archive/progress-2026.md#hub-1---desperanza-deployment-and-staged-extraction-2026-10-15)

<a id="ui-r1---consistent-item-rarity-bars-2026-10-15"></a>
[UI-R1 - Consistent item rarity bars (2026-10-15)](archive/progress-2026.md#ui-r1---consistent-item-rarity-bars-2026-10-15)

<a id="c4---bundled-narration-content-and-ai-editable-flavor-2026-10-14"></a>
[C4 - Bundled narration content and AI-editable flavor (2026-10-14)](archive/progress-2026.md#c4---bundled-narration-content-and-ai-editable-flavor-2026-10-14)

<a id="c3---shared-category-resolved-loot-pool-2026-10-14"></a>
[C3 - Shared category-resolved loot pool (2026-10-14)](archive/progress-2026.md#c3---shared-category-resolved-loot-pool-2026-10-14)

<a id="c2---reviewed-content-and-category-based-loot-tables-2026-10-14"></a>
[C2 - Reviewed content and category-based loot tables (2026-10-14)](archive/progress-2026.md#c2---reviewed-content-and-category-based-loot-tables-2026-10-14)

<a id="c1---bundled-json-catalogs-2026-10-14"></a>
[C1 - Bundled JSON catalogs (2026-10-14)](archive/progress-2026.md#c1---bundled-json-catalogs-2026-10-14)

<a id="g6-journal-clarity-and-inference-admission-follow-up-2026-10-14"></a>
[G6 journal clarity and inference admission follow-up (2026-10-14)](archive/progress-2026.md#g6-journal-clarity-and-inference-admission-follow-up-2026-10-14)

<a id="g4ai-3-appraisal-client-repair-2026-10-13"></a>
[G4/AI-3 appraisal client repair (2026-10-13)](archive/progress-2026.md#g4ai-3-appraisal-client-repair-2026-10-13)

<a id="pre-g6-live-lifecycle-and-parody-follow-up-historical-2026-10-13"></a>
[Pre-G6 live lifecycle and parody follow-up (historical, 2026-10-13)](archive/progress-2026.md#pre-g6-live-lifecycle-and-parody-follow-up-historical-2026-10-13)

<a id="pre-g6-repair-implementation-and-verification-2026-10-13"></a>
[Pre-G6 repair implementation and verification (2026-10-13)](archive/progress-2026.md#pre-g6-repair-implementation-and-verification-2026-10-13)

<a id="pre-g6-raider-comms-and-pacing-review-historical-observations-superseded-above"></a>
[Pre-G6 Raider Comms and pacing review (historical observations, superseded above)](archive/progress-2026.md#pre-g6-raider-comms-and-pacing-review-historical-observations-superseded-above)

<a id="marked-implementation-steps"></a>
[Marked implementation steps](archive/progress-2026.md#marked-implementation-steps)

<a id="s3-completion-checklist"></a>
[S3 completion checklist](archive/progress-2026.md#s3-completion-checklist)

<a id="s4-completion-checklist"></a>
[S4 completion checklist](archive/progress-2026.md#s4-completion-checklist)

<a id="completed-s4-checkpoint-2026-10-12"></a>
[Completed S4 checkpoint (2026-10-12)](archive/progress-2026.md#completed-s4-checkpoint-2026-10-12)

<a id="s4-handler-console-usability-follow-up-2026-10-12"></a>
[S4 Handler-console usability follow-up (2026-10-12)](archive/progress-2026.md#s4-handler-console-usability-follow-up-2026-10-12)

<a id="s5-approved-scope-and-implementation-checkpoint-2026-10-12"></a>
[S5 approved scope and implementation checkpoint (2026-10-12)](archive/progress-2026.md#s5-approved-scope-and-implementation-checkpoint-2026-10-12)

<a id="main-game-continuity-and-sequencing-clarification-2026-10-12"></a>
[Main-game continuity and sequencing clarification (2026-10-12)](archive/progress-2026.md#main-game-continuity-and-sequencing-clarification-2026-10-12)

<a id="purpose-and-document-roles"></a>
[Purpose and document roles](archive/progress-2026.md#purpose-and-document-roles)

<a id="milestone-ledger"></a>
[Milestone ledger](archive/progress-2026.md#milestone-ledger)

<a id="earlier-verified-slice-independent-autonomous-journeys"></a>
[Earlier verified slice: independent autonomous journeys](archive/progress-2026.md#earlier-verified-slice-independent-autonomous-journeys)

<a id="scope-and-experimental-decisions"></a>
[Scope and experimental decisions](archive/progress-2026.md#scope-and-experimental-decisions)

<a id="verification-evidence"></a>
[Verification evidence](archive/progress-2026.md#verification-evidence)

<a id="remaining-limitations"></a>
[Remaining limitations](archive/progress-2026.md#remaining-limitations)

<a id="earlier-verified-slice-m1-autonomous-salvage-synchronized-itinerary-superseded"></a>
[Earlier verified slice: M1 autonomous salvage (synchronized itinerary superseded)](archive/progress-2026.md#earlier-verified-slice-m1-autonomous-salvage-synchronized-itinerary-superseded)

<a id="implementation-map"></a>
[Implementation map](archive/progress-2026.md#implementation-map)

<a id="recorded-verification-evidence"></a>
[Recorded verification evidence](archive/progress-2026.md#recorded-verification-evidence)

<a id="known-limits-and-experimental-assumptions"></a>
[Known limits and experimental assumptions](archive/progress-2026.md#known-limits-and-experimental-assumptions)

<a id="multiplayer-adaptations-and-decisions"></a>
[Multiplayer adaptations and decisions](archive/progress-2026.md#multiplayer-adaptations-and-decisions)

<a id="proposed-main-game-implementation-sequence"></a>
[Proposed main-game implementation sequence](archive/progress-2026.md#proposed-main-game-implementation-sequence)

<a id="g1-complete-comms-for-the-existing-s5-loop-recommended-first"></a>
[G1. Complete Comms for the existing S5 loop (recommended first)](archive/progress-2026.md#g1-complete-comms-for-the-existing-s5-loop-recommended-first)

<a id="completed-g1-checkpoint-2026-10-12"></a>
[Completed G1 checkpoint (2026-10-12)](archive/progress-2026.md#completed-g1-checkpoint-2026-10-12)

<a id="g2-reviewed-loot-catalog-and-finite-table-backed-generation"></a>
[G2. Reviewed loot catalog and finite table-backed generation](archive/progress-2026.md#g2-reviewed-loot-catalog-and-finite-table-backed-generation)

<a id="completed-g2-checkpoint-2026-10-12"></a>
[Completed G2 checkpoint (2026-10-12)](archive/progress-2026.md#completed-g2-checkpoint-2026-10-12)

<a id="g3-cumulative-home-stash-coins-and-secured-haul-payoff"></a>
[G3. Cumulative home stash, coins and secured-haul payoff](archive/progress-2026.md#g3-cumulative-home-stash-coins-and-secured-haul-payoff)

<a id="completed-g3-checkpoint-2026-10-12"></a>
[Completed G3 checkpoint (2026-10-12)](archive/progress-2026.md#completed-g3-checkpoint-2026-10-12)

<a id="g4-preparation-useful-spending-and-equipmentsupply-custody"></a>
[G4. Preparation, useful spending and equipment/supply custody](archive/progress-2026.md#g4-preparation-useful-spending-and-equipmentsupply-custody)

<a id="g5-consequential-survival-with-handler-support-ai-step-4-combat-banter-terminal-debriefings"></a>
[G5. Consequential survival with Handler support & AI Step 4: Combat banter & terminal debriefings](archive/progress-2026.md#g5-consequential-survival-with-handler-support-ai-step-4-combat-banter-terminal-debriefings)

<a id="experimental-implementation-contract-2026-10-14-recorded-before-tuning"></a>
[Experimental implementation contract (2026-10-14, recorded before tuning)](archive/progress-2026.md#experimental-implementation-contract-2026-10-14-recorded-before-tuning)

<a id="actual-implementation"></a>
[Actual implementation](archive/progress-2026.md#actual-implementation)

<a id="frozen-final-evidence"></a>
[Frozen final evidence](archive/progress-2026.md#frozen-final-evidence)

<a id="reviewed-content-and-optional-model"></a>
[Reviewed content and optional model](archive/progress-2026.md#reviewed-content-and-optional-model)

<a id="g7-outcome-driven-identity-progression-and-continuity"></a>
[G7. Outcome-driven identity, progression and continuity](archive/progress-2026.md#g7-outcome-driven-identity-progression-and-continuity)

<a id="s6-and-social-milestones-remain-separate-gates"></a>
[S6 and social milestones remain separate gates](archive/progress-2026.md#s6-and-social-milestones-remain-separate-gates)

<a id="mapping-verification-and-resume-point"></a>
[Mapping verification and resume point](archive/progress-2026.md#mapping-verification-and-resume-point)

<a id="content-reuse-handoff-2026-10-12"></a>
[Content reuse handoff (2026-10-12)](archive/progress-2026.md#content-reuse-handoff-2026-10-12)

<a id="proposed-recovery-and-social-sequence-after-main-game-contract-mapping"></a>
[Proposed recovery and social sequence (after main-game contract mapping)](archive/progress-2026.md#proposed-recovery-and-social-sequence-after-main-game-contract-mapping)

<a id="s6-durable-identity-settlement-and-recovery"></a>
[S6. Durable identity, settlement, and recovery](archive/progress-2026.md#s6-durable-identity-settlement-and-recovery)

<a id="consequential-social-options-design-required-before-implementation"></a>
[Consequential social options (design required before implementation)](archive/progress-2026.md#consequential-social-options-design-required-before-implementation)

<a id="s7-social-playtests-and-expansion"></a>
[S7. Social playtests and expansion](archive/progress-2026.md#s7-social-playtests-and-expansion)

<a id="agent-start-and-handoff-protocol"></a>
[Agent start and handoff protocol](archive/progress-2026.md#agent-start-and-handoff-protocol)

<a id="maintenance-checklist-for-each-slice"></a>
[Maintenance checklist for each slice](archive/progress-2026.md#maintenance-checklist-for-each-slice)
