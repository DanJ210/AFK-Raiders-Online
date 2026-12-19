# Implementation progress

New here? Start with the documentation index: [START-HERE.md](START-HERE.md).

Last updated: 2026-12-19

### Main additions retained during rebase (2026-12-19)

- **DOCS-ALIGN-1:** implemented and reviewed on `docs-align-1`; PR #66 is
  open. It aligns the documentation authority map without changing runtime
  behavior or rules.
- **ACTIVITY-KO-0b:** implemented and verified locally on `activity-ko-0b`;
  PR creation is pending. It compares 30m/1h/2h/4h lockouts against the true
  no-lockout control and remains a measurement-only slice.

### DOCS-ALIGN-1 - documentation authority alignment (2026-12-19)

- **Status:** **Implemented and reviewed on `docs-align-1`; PR #66 is open**
  after the final changed-set verification.
- **Authority:** the explicit documentation-only DOCS-ALIGN-1 implementation
  request and the reconciled direction recorded in this entry. It authorizes
  dated supersession notes, proposal banners, a read-only documentation
  reviewer, workflow updates and the slice report. It does not authorize
  gameplay, rules, UI, runtime content or persistence work.
- **Bounded scope:** align `GAME_DESIGN.md`, `SYSTEMS_CONTRACT.md`,
  `START-HERE.md`, the ACTIVITY-1 plan/KO measurement report and overlapping
  proposals; add `.github/agents/afk-docs-reviewer.agent.md`; require that
  reviewer in `/afk-slice` and `COPILOT_WORKFLOW.md`; then run the verifier and
  reviewer before creating the requested PR.
- **Prerequisites:** the ACTIVITY-1 and ACTIVITY-KO-0 evidence exists; the
  existing G6 extraction seams and UX-2 deadline wording can be documented
  without changing runtime behavior; branch `docs-align-1` starts from latest
  `main`; and the expected rules version remains
  `desperanza-bal-4-arm3-econ3b-v1`.
- **Frozen behavior:** all server/client behavior, timing, outcomes,
  ownership, settlement, content catalogs, rules versions and S6-1 parity.
  The Medical Wing/Discharge flow is approved direction only and remains
  unimplemented; the exact natural timeout remains pending ACTIVITY-KO-0b.
- **Unresolved decisions:** only the future Medical Wing natural-timeout
  constant and final request-timing interpretation remain pending. The
  post-KO action is named **Discharge**; **Revive** is reserved for a possible
  future in-raid Downed rescue.
- **Stop conditions:** any runtime or rules change; a proposal presented as
  implemented; unsourced current gameplay wording; a stale `Revive` collision;
  PvP/theft implied by existing cooperation/contest/shared-combat slices; a
  verifier failure; or any blocker/high reviewer mismatch left unresolved.
- **Implemented and reviewed:** added the 2026-12-19 GAME_DESIGN supersession
  notes, reconciled ACTIVITY-1/G6 exit/current-status contracts, supersession
  banners for overlapping proposals/plans, the START-HERE reading order,
  `afk-docs-reviewer`, and mandatory pre-PR workflow wiring. The final
  documentation review found **0 blocker, 0 high and 0 lower mismatches**.
  `DOCS-ALIGN-1-report.md` records the complete output and file-size evidence.
- **Verification (2026-12-19):** the verifier passed repository hygiene,
  unstaged/staged whitespace, Copilot customization syntax and verifier tests.
  The changed-set is documentation/agent-only, so no server or web suite was
  selected. Rules version remains
  `desperanza-bal-4-arm3-econ3b-v1`.
- **PR review remediation (2026-12-19):** accepted four inline comments on PR
  #66 and corrected the reviewer checkpoint cutoff, deadline-all-nonterminal
  wording, the two G6 minimum-age exceptions and the Hub-versus-future Diary
  cadence boundary. The slice remains documentation-only and rules-neutral.
- **Limitations:** Medical Wing/Discharge and low-health retreat remain
  unimplemented; the exact Medical Wing timeout/request timing waits for
  ACTIVITY-KO-0b. The repository's local Copilot CLI could not load models
  because its API DNS was unavailable, so the exact checked-in docs-reviewer
  specification was executed by the available read-only reviewer agent.
- **Next action:** review and land PR #66. The verifier, documentation review
  and release diff review are complete, and the DOCS-ALIGN-1 report is the
  durable review evidence.

### ACTIVITY-KO-0b - true-baseline Medical Wing timeout comparison (2026-12-19)

- **Status:** **Implemented and verified** on `activity-ko-0b`, based from
  latest `main`; PR creation is pending.
- **Authority:** the explicit ACTIVITY-KO-0b implementation request and the
  designer rulings that reject 24h/8h timeouts and fix the future post-KO
  Discharge action at 3 Signal (the historical measurement label is Revive).
  This authorizes measurement tooling, the report and raw evidence only; it
  does not authorize `ACTIVITY-KO-1`, served Medical Wing/Discharge behavior,
  UI, content, persistence, migration, deployment or a rules/version change.
- **Bounded scope:** compare the current no-lockout Arm 3 behavior with 30m,
  1h, 2h and 4h lockouts using Revive none, 3-Signal at-KO and 3-Signal never.
  Reuse seeds 1-64, two Raiders/seed and fresh state/profile; report only
  cumulative 24h p5/p50/p95 raids/day, Credits/day, net assets/day, Medical
  Wing h/day, Revive success/KOs and raids/Credits percentage change versus
  the true control. Keep all checkpoint and per-KO evidence in bounded CSVs.
- **Prerequisites:** the ACTIVITY-KO-0 overlay, real Signal regeneration/spend
  probe, recurring Arm 3 coordinator, deterministic pinned seeds/IDs and
  unchanged S6-1 parity target remain authoritative.
- **Frozen behavior:** rules
  `desperanza-bal-4-arm3-econ3b-v1`; gameplay, settlement, ownership,
  autonomous economy, Signal regeneration, UI, content, transport,
  persistence and S6-1 parity
  `520134135BB01B42CA6597C3F106EC36FA7B467232033CD4A13AD671DA62EA74`.
- **Unresolved decisions:** no timeout is selected and `ACTIVITY-KO-1` remains
  separately gated. If implemented later, that slice should read the timeout
  from one server-side rules constant so the value can be re-tuned after
  combat/encounter slices reduce the KO rate.
- **Stop conditions:** any served-code/UI/content/rules change; a baseline
  that still uses a lockout overlay; S6-1/rules/narration drift; exact
  deadline or deterministic-sweep mismatch; lost/changed evidence rows; report
  at or above 100 KB; or evidence CSV at or above 1 MB.
- **Implemented:** true unmodified no-lockout control; 13-profile matrix;
  exact TimeSpan deadlines including 30 minutes; 24h-only summary writer;
  control checkpoint/KO evidence plus split timeout recovery CSVs; focused
  control, natural-timeout and five-second parity coverage; generated
  [ACTIVITY-KO-0b-report.md](ACTIVITY-KO-0b-report.md).
- **Verification (2026-12-19):** focused KO measurement selection passed
  **12/12**. The 64-seed generation passed with 13 profiles, 832 seed runs and
  1,664 Raider records in 1h06m. The report remains under 100 KB and the
  largest evidence CSV is 283,278 bytes. The changed-set Full tier passed and
  the exact S6-1 parity hash remained
  `520134135BB01B42CA6597C3F106EC36FA7B467232033CD4A13AD671DA62EA74`.
  After the subsequent terminology/EOF corrections, the final release
  verifier passed hygiene, whitespace and the Fast server tier.
- **Limitations:** the five-second comparison is representative rather than
  full-matrix: control plus 30m none/never, 1h none/never, 2h 3-Signal at-KO
  and 4h 3-Signal/never on seed 11. The report is counterfactual evidence,
  not served Medical Wing state or a runtime design approval.
- **Next action:** commit/push `activity-ko-0b` and create the PR.

### CONTENT-KIT-1 - safe activity content authoring (2026-12-19)

- **Status:** **Implemented, verified locally and PR review feedback addressed**
  on
  `content-kit-1`, based from merged `main`
  `8e7e373` after ACTIVITY-1b.
- **Authority:** the explicit CONTENT-KIT-1 implementation request. It
  authorizes authoring documentation, the `/afk-content` Copilot skill,
  content-only verifier tier selection and exactly two new effect-free Hub
  activities in the existing bundled activity catalog.
- **Bounded scope:** add `docs/CONTENT_AUTHORING.md`; add the repository
  `/afk-content` skill with `context + theme + count` input and JSON-only
  output; classify pure `Content/Activities` additions/updates as Fast while
  retaining linter and narration fingerprint coverage; use the skill to add
  “Arguing with the vending machine” and “Locker inspection”; update workflow,
  index, provenance and this handoff, then create the requested PR.
- **Prerequisites:** ACTIVITY-1a/1b are merged, the embedded loader and
  selector remain unchanged, all new content uses existing server-owned Hub
  deadlines and allowed Hub contexts, and Fast retains the activity linter plus
  the pinned activity/raid narration fingerprint tests.
- **Frozen behavior:** rules
  `desperanza-bal-4-arm3-econ3b-v1`; Home/admission timing; deterministic
  selection; autonomous economy; Canteen and service charges; ownership;
  settlement; extraction/KO; UI/transport/persistence; and S6-1 parity
  `520134135BB01B42CA6597C3F106EC36FA7B467232033CD4A13AD671DA62EA74`.
- **Unresolved decisions:** none. The two demonstrations are live-selectable
  display-only alternatives in existing Hub contexts; they do not add
  contexts, effects, timers or runtime capability.
- **Stop conditions:** any loader/schema/selector/domain change; new effects
  or Handler action; unsupported context; copy claiming uncommitted healing,
  trade, repair, ownership or raid facts; rules/S6-1 drift; Fast skipping the
  linter/fingerprint checks; or failure to lint exactly two new activities.
- **Implemented:** `CONTENT_AUTHORING.md`, `/afk-content`, explicit Copilot
  workflow entries, a pure `Content/Activities` Fast-tier exception with
  loader/schema still Full, and the two live-selectable catalog alternatives
  `hub-office-vending-argument` and `hub-gear-locker-inspection`. Every new
  stage remains effect-free and both contexts retain their existing fallback.
  Vending eligibility is Gadgeteer-only and locker eligibility is
  Brawler-only, so the existing fallback remains reachable for other valid
  traits; both paths are proven through the live coordinator. This is content
  eligibility only, not a rotation or selector change.
  The catalog version is `desperanza-hub-activities-v2`.
- **Verification (2026-12-19):** the activity linter passed; its fixture suite
  passed **47/47**; Copilot verifier tests passed **23/23**; focused
  activity/coordinator/hosting selection passed **125/125** after the second
  review fix; and the automatic changed-set verifier selected **Full** because
  the coordinator regression suite contains Full-tier fixtures. It passed
  hygiene, customization syntax, the linter, verifier tests, the complete
  server tier and the frozen S6-1 parity hash, including pinned Hub-activity
  and narration compatibility fingerprints. The activity
  narration fingerprint changed intentionally from
  `64AB90291E3A1814116B8413C66A5E0588876AD37F063CB13D4FF8668881DDBE` to
  `9264B8DF89C973DC26DFBE9E9D79F6317BADE4A920C05BE336FBCD414B609587`.
- **Limitations:** this slice does not add multi-file runtime catalog loading.
  The skill updates the existing bundled Hub JSON because a standalone
  catalog file would lint but would not be live.
- **Next action:** run the final verifier on the completed documentation
  handoff, then commit/push `content-kit-1` and create the requested PR.

### TOOLING-S61-COMPARE-1 - local advisory detail comparison (2026-12-19)

- **Status:** **PR #64 review fixes implemented and locally verified.**
- **Authority:** the approved S6-1 comparison plan. This authorizes only the
  standalone comparator, focused tests and command documentation; it does not
  authorize gameplay, export, verifier, CI, deployment or rules-version work.
- **Bounded scope:** compare two existing `AFK_S61_DETAIL_PATH` JSON files and
  report measured per-policy/seed/slot differences, label-only
  `KnockOutCause` changes and incomplete inputs. The command will not simulate
  raids, generate S6-1 reports or perform Git checkouts.
- **Prerequisites:** current frozen Arm 3 S6-1 export contract; caller
  attestation for seeds, hours, arm, rules version and Signal policies because
  the detail JSON does not encode those run settings; no changes to the
  authoritative harness or report.
- **Frozen behavior:** rules
  `desperanza-bal-4-arm3-econ3b-v1`; gameplay, ownership, economy, settlement,
  timing, RNG, the S6-1 exporter, the verifier and parity hash
  `520134135BB01B42CA6597C3F106EC36FA7B467232033CD4A13AD671DA62EA74`.
- **Unresolved decisions:** none for this implementation. v1 treats only
  `KnockOutCause` as label-only, treats identity/schema drift as incomplete,
  and returns label-only-only comparisons as no measured differences.
- **Stop conditions:** any rules-version, gameplay, hash, exporter, verifier or
  CI change; automatic report generation or checkout; or a schema/input that
  cannot be classified completely.
- **Implemented:** `tools/compare-s61-details.mjs` with caller-declared matrix
  validation, closed-shape current-export validation, positional
  `Stats`-to-slot pairing, per-policy/seed/slot measured differences, explicit
  label-only `KnockOutCause` classification and exit codes 0/1/2; focused
  fixtures in `tools/compare-s61-details.test.mjs`; and the README command
  contract.
- **Verification (2026-12-19):** the focused Node suite passed **18/18**
  after review fixes.
  `node --check`, the `--help` path and `git diff --check` passed. The
  changed-set verifier passed repository hygiene plus unstaged/staged
  whitespace. No gameplay, export, report, verifier or CI file changed.
- **Limitations:** no harness simulation or real `AFK_S61_DETAIL_PATH` report
  was generated in this slice. The command validates the current exported
  shape and each declared matrix, but it cannot independently prove that the
  caller's hours, arm, rules version or Signal-policy implementation were
  actually used; those remain explicit caller attestations. Real-export smoke
  is a separate manual step.
- **Review-fix scope:** reject negative settlement counters, render structured
  differences, preserve complete inline option values and repair two inconsistent
  test fixtures. No gameplay, exporter, verifier, CI or hash changes.
- **Next action:** update PR #64 and resolve the addressed threads. If useful,
  run the documented manual smoke with two existing real harness exports outside
  this slice; do not wire the advisory command into the verifier or CI without
  separate approval.

### ACTIVITY-1b - staged display-only Hub activities (2026-12-18)

- **Status:** **Implemented and verified locally; PR #61 review feedback
  addressed** on `activity-1b`.
- **Authority:** the explicit ACTIVITY-1b implementation request, the approved
  `ACTIVITY-1-plan.md` amendments, and sections 5 and 6. This display-only
  slice authorizes the six Hub catalogs, existing-deadline presentation,
  Now/ActivityView, Diary cadence, Playwright guards and the report.
- **Bounded scope:** wrap existing Hub visit, preparation, coverage and gate
  deadlines with server-selected staged captions and lines. Add no timer,
  gameplay effect, Handler economy control, persistence migration, SQL schema,
  production restart or rules-version change.
- **Frozen behavior:** rules
  `desperanza-bal-4-arm3-econ3b-v1`; Home/admission timing; autonomous
  purchase/sale/repair/staging; Canteen charging and rollback; ownership;
  settlement; extraction/KO; and S6-1 parity
  `520134135BB01B42CA6597C3F106EC36FA7B467232033CD4A13AD671DA62EA74`.
- **Unresolved decisions:** none for this slice. Catalog duration is a
  presentation-only server-owned adapter of the existing Hub deadline;
  existing Hub lifecycle event kinds remain authoritative, and the staged
  start/final cadence is an explicit presentation release.
- **Stop conditions:** any rules-version or S6-1 change; gameplay/effect
  execution; changed admission/economy/ownership outcomes; client-owned
  progress; restart reroll; Diary flooding; or stale/competing quiet-cap rows.
- **Implemented:** six original effect-free Hub catalogs; server-owned deadline
  wrapping; persisted deterministic run/stage lines and restart recovery;
  `Now.activity`; start/completion/interruption Diary ownership; quiet-cap
  suppression; 5%-step Vue presentation; and 390/1280 Playwright fixtures and
  guards.
- **Verification (2026-12-18):** activity content **37/37**, Node content
  lint **47/47**, focused activity/restart/cadence checks passed, the Diary
  pacing class **61/61**, the web production build passed, the Playwright
  suite passed **30 tests** with two existing 1280 motion skips, and the Full
  server tier passed **947/947** after the PR-review cadence and recency fixes. S6-1 parity remained
  `520134135BB01B42CA6597C3F106EC36FA7B467232033CD4A13AD671DA62EA74`; the
  authored activity catalog fingerprint changed intentionally from
  `388DCA501CC3BD3EE77EDFF71362110BC3FB8879D1D69C3123B91DF2165993ED` to
  `64AB90291E3A1814116B8413C66A5E0588876AD37F063CB13D4FF8668881DDBE`.
  The final restart-control-flow review fix passed its focused test and the
  post-review changed-set Full tier with the same S6-1 parity hash; no
  unresolved review threads remain.
- **Limitations:** no RAID, extraction, tube, Medical Wing or gameplay-effect
  runtime is included; this slice uses start/final cadence plus active-run
  silence ownership, not a new long-filler timer.
- **Next action:** commit/push the verified review fix to PR #61, then stop at
  final merge review with the 390/1280 screenshots attached.

### ACTIVITY-KO-0 - Medical Wing knockout lockout measurement (2026-12-18)

- **Status:** **Implemented and verified locally; PR #60 review feedback
  addressed** on `activity-ko-0`.
- **Authority:** the explicit ACTIVITY-KO-0 implementation request. This slice
  authorizes measurement tooling and `ACTIVITY-KO-0-report.md` only; it does not
  authorize `ACTIVITY-KO-1` runtime behavior, served rules, content, UI,
  persistence, migrations, deployment or a service restart.
- **Bounded scope:** overlay the `ACTIVITY-1-plan.md` Medical Wing/Revive matrix
  against the existing authoritative recurring Arm 3 coordinator for fresh
  64-seed, two-Raider, four-trait profiles using 30-second aligned measurement
  sweeps plus exact recovery/checkpoint instants at cumulative 4h/8h/24h and separate
  `[0,4)`, `[4,8)` and `[8,24)` windows. Measure
  24h/8h/4h timeout x no Revive/3 Signal/5 Signal; submit one explicit request
  per KO at the configured immediate/2h/6h/12h/never profile and report p5/p50/p95
  throughput, economy, idle, recovery, Signal and danger/trait outcomes.
- **Prerequisites:** current Arm 3 balance harness, the ACTIVITY-1 amendment,
  the coordinator autonomy gate, real 1-per-60-minute Signal state and test-only
  once-only Signal spend instrumentation. S6-1 parity must remain unchanged.
- **Frozen behavior:** rules
  `desperanza-bal-4-arm3-econ3b-v1`, authoritative raid/KO/extraction
  settlement, one shared world, ownership, stock allocation, RNG stream,
  autonomous economy, five-second scheduler, Hidden Pocket, once-only
  settlement, production content/UI/persistence and S6-1 hash
  `520134135BB01B42CA6597C3F106EC36FA7B467232033CD4A13AD671DA62EA74`.
- **Measurement assumptions:** each KO is a separate recovery instance;
  requests run at the exact profile deadline; natural timeout wins an exact tie;
  a request due after recovery is not attempted; insufficient Signal is one
  terminal rejection with no retry or debt; and affordability is observed only
  during the active Medical Wing interval. KO-to-next-raid delay ends at the
  next authoritative admission.
- **Stop conditions:** any rules-version, S6-1, narration or served-behavior
  drift; any Medical Wing trade, repair, supply staging or admission before
  recovery; a second simulation engine or alternate gameplay RNG; synthetic
  opponents; duplicate settlement/Signal debit; or inability to retain the
  per-seed/profile/checkpoint evidence.
- **Implemented:** default-inert coordinator measurement snapshots, paced Home
  resume and Signal-spend probes; a pure test overlay that blocks Home
  preparation, trader errands and admission before recovery; exact real-Signal
  request handling; 33 fresh profiles; cumulative and separate-window
  p5/p50/p95 tables; corrected sale-transaction, shield-repair-point and
  revive-supply counters; danger/trait and per-KO evidence; and the
  pending-decision report.
- **Verification (2026-12-18):** after PR review correction, the full 64-seed
  report completed in 33m49s
  with 2,112 seed cohorts, 4,224 Raider runs and 12,672 checkpoints. The
  focused selection passed **5/5**; the 30-second accelerated sweep matched
  the original five-second harness byte-for-byte only for the 8h/3-Signal/2h
  seed-11 deterministic parity profile; full-matrix five-second equivalence is
  not claimed. The final post-review changed-set verifier
  passed repository hygiene, whitespace, the Full server suite, the exact S6-1
  hash and the UI surface guard.
- **Limitations:** this is counterfactual test evidence, not served Medical
  Wing state. Sweep parity is proven for one named profile; no timeout or
  Revive cost is selected, and future `ACTIVITY-KO-1` work remains separately
  gated.
- **Next action:** run the final post-review change-set verifier, address any
  failure, then push the review fix to PR #60 and resolve the five threads.

### EXTRACT-RECIPIENT-1 - Exact extraction-platform recipients (2026-12-17)

- **Status:** **Implemented and PR review feedback addressed** on
  `extract-recipient-1`; PR #59 is open for final merge review.
- **Authority:** the approved ACTIVITY-1 prerequisite and the explicit
  EXTRACT-RECIPIENT-1 implementation request. This is a server-authoritative
  contract correction only, not ACTIVITY-1c content or presentation work.
- **Bounded scope:** extraction event narration, Around me and shared-world
  projections must identify only Raiders in the same live world at the exact
  extraction-platform `LocationId` during the overlapping platform/boarding
  interval. Correct future committed events, thread delivery and current `Now`
  projections from committed participation data; preserve stable identity
  ordering and do not reconstruct prior durable events from current state.
- **Prerequisites:** the active ACTIVITY-1 plan's exact-location ruling;
  committed event `ParticipantIds`; the existing extraction-platform state and
  deadlines; exact-location presentation; durable checkpoint/restore and replay
  fixtures; focused projection/narration/parity tests; and Full verification.
- **Frozen behavior:** extraction arrival, boarding, completion, deadlines,
  route/travel timing, robot interruption, Downed/KO, hidden pocket, stash,
  item ownership, stock, settlement and Handler actions. ACTIVITY-1 content,
  client simulation/timing, diary routing/catalog, persistence/runtime policy
  and `desperanza-bal-4-arm3-econ3b-v1` remain unchanged. S6-1 parity must stay
  `520134135BB01B42CA6597C3F106EC36FA7B467232033CD4A13AD671DA62EA74`.
- **Unresolved decisions:** none. The active interval is the existing
  platform/boarding state, and exact platform `LocationId` plus actual committed
  participation defines the recipient set.
- **Stop conditions:** any rules-version or S6-1 hash change; a change to
  extraction timing/outcomes/settlement/ownership; client-owned recipient
  inference; historical event reconstruction; false ACTIVITY/runtime enabling;
  or inability to keep the world roster distinct from extraction-platform
  participants.
- **Implemented:** extraction call, join and vehicle-arrival events now receive
  only exact platform Raiders committed to the active call/boarding interval.
  Deadline and area narration, including `ExtractionStarted` enrichment,
  current `Now`, Nearby Raiders and Around me use the same committed participant
  authority. Historical event rows are not reconstructed.
- **PR review fixes (2026-12-17):** `ExtractionStarted` enrichment now counts
  its committed recipients; deadline tests reconstruct the active interval and
  participant set at each beat sequence, including a deterministic
  same-timestamp late join; and restart coverage restores a post-arrival
  checkpoint into a world with materially different participation. The
  affected server classes passed **125/125**.
- **Verification (2026-12-17):** the original focused
  extraction/arrival-boundary/fingerprint tests **5/5**, extraction Around me
  tests **21/21**, and frozen eight-hour outcome checks **12/12** passed. The
  review-remediation changed-set verifier selected Full and passed repository
  hygiene, whitespace, the **934-test Full server tier**, expected S6-1 parity
  and the UI surface guard. The original PR verification also passed the
  production web build before these server/test/docs-only review fixes. The
  exact S6-1 hash remains
  `520134135BB01B42CA6597C3F106EC36FA7B467232033CD4A13AD671DA62EA74`.
  Existing narration compatibility and focused projection fingerprints changed
  intentionally; old/new values are recorded in
  [EXTRACT-RECIPIENT-1-report.md](EXTRACT-RECIPIENT-1-report.md).
- **Limitations:** the full world roster still intentionally shows all admitted
  Raiders and their public current locations; only co-presence/with-me/recipient
  presentation is platform-window gated. Already-durable event rows retain their
  original committed IDs and text and are not retroactively rewritten.
- **Next action:** push the verified review commit, update PR #59 and resolve
  its addressed threads, then stop at merge review. Do not treat the
  ACTIVITY-1c prerequisite as landed until PR #59 merges.

### ACTIVITY-1a - Feature-off content infrastructure (2026-12-17)

- **Status:** **Implemented and verified locally**; PR #58 is the rebased
  `main` pull request and remains under review. No runtime selection or
  presentation is enabled.
- **Authority:** the approved ACTIVITY-1 plan and the explicit ACTIVITY-1a
  request. Scope is the strict embedded loader/schema, sample catalog, Node
  linter/verifier integration and pure deterministic selection tests only.
- **Bounded scope:** ship only `hub-arc-paperwork.json`; validate content at
  startup and in the changed-set verifier; keep `Activities:Enabled` and
  `Activities:GameplayEffectsEnabled` off by default; add no Now, Diary,
  ActivityView, effect execution, gameplay, persistence or UI wiring.
- **Prerequisites:** the ACTIVITY-1 docs review recorded in PR #56, existing
  strict catalog-loading conventions, the verifier Fast/Full machinery and
  frozen narration/parity fixtures.
- **Frozen behavior:** rules
  `desperanza-bal-4-arm3-econ3b-v1`, gameplay, economy, extraction/KO, ownership,
  all existing content and narration fingerprints, and S6-1 parity
  `520134135BB01B42CA6597C3F106EC36FA7B467232033CD4A13AD671DA62EA74`.
- **Stop conditions:** any selected/shown runtime activity, gameplay/effect
  execution, rules or fingerprint drift, cross-context fallback, weak parsing
  defaults, or invalid catalog accepted as live fallback.
- **Implemented:** embedded JSON Schema and one original A.R.C. paperwork
  catalog; strict required/duplicate/unmapped `System.Text.Json` loading;
  startup and MSBuild validation; semantic, voice, 390px, reference, 8-line and
  two-minute effect lint; default-off pure selection with 30-line/5-family
  recency; verifier wiring and focused fixtures.
- **Verification (2026-12-17):** after rebasing onto current `main` and fixing
  stage-specific candidate filtering, loader/selector/startup **51/51**, Node
  linter/verifier **69/69** and the changed-set Full verifier passed. Exact
  S6-1 parity remained
  `520134135BB01B42CA6597C3F106EC36FA7B467232033CD4A13AD671DA62EA74`; all
  narration compatibility fingerprints remained unchanged.
- **Limitations:** the only shipped catalog is the A.R.C. paperwork sample and
  it is not selectable. No UI, Diary, effect, coordinator, simulation or
  persistence integration exists.
- **Next action:** resolve PR #58 review feedback, verify the rebased branch and
  stop for merge review.

### ACTIVITY-1 - Staged, data-driven activity plan (2026-12-17)

- **Status:** **Docs-only proposal; awaiting designer review.** No runtime,
  gameplay, rules, persistence, migration, content-loading or deployment work
  is implemented or authorized by this entry.
- **Authority:** the bounded request to write
  [ACTIVITY-1-plan.md](ACTIVITY-1-plan.md), update the documentation index and
  progress ledger, validate it, and open a docs-only pull request on
  `activity-1-plan`. The implementation remains gated on later slice approvals.
- **Bounded scope:** map the existing Hub/raid/extraction/KO activity surfaces;
  define exactly-one-context selection; draft strict JSON Schema and content
  lint; list whitelisted effect policies and hard server bounds; plan
  presentation and 390/1280 Playwright guards; provide six starter Hub
  activities and one complete A.R.C. paperwork example; define parity-aware
  slices and isolate Medical Wing/Revive as `ACTIVITY-KO`.
- **Prerequisites:** the implemented continuous activity lifecycle, preparation
  watchdog/recovery, durable ledger/checkpoint paths, current world/map schema,
  Diary routing, Now projection and UI surface manifest remain authoritative.
- **Frozen behavior:** rules version `desperanza-bal-4-arm3-econ3b-v1`, S6-1
  gameplay parity `520134135BB01B42CA6597C3F106EC36FA7B467232033CD4A13AD671DA62EA74`,
  current extraction/KO/pocket rules, ownership, finite stock, once-only
  settlement, trader-only Temptrest, once-per-raid wear, exact-location shared
  participation, no Handler economy controls and no client simulation.
- **Approved planning amendments:** the existing-state adapter, one-minute
  post-return tube mapping without extended lifecycle, section 2.3 effect
  ceilings, exact-location eligibility, starter names and line quotas, and
  `EXTRACT-RECIPIENT-1` before ACTIVITY-1c are recorded as approved in the
  plan. Medical Wing Diary cadence is 6-9 minutes. The Medbay ruling permits
  only existing medical consumption, but there is no live Home healing target;
  Home healing is blocked pending a separately approved GAMEPLAY design.
  Starter content also includes A.R.C./voice/legal checks.
- **Unresolved decisions:** Medical Wing timeout (24h, 8h or 4h) and Revive
  cost (3 or 5 Signal) remain deferred to the nine-arm `ACTIVITY-KO-0`
  comparison: each timeout with no Revive, 3 Signal and 5 Signal. The report
  includes raids/day, Credits/day, idle hours/day and Signal before and after
  Revive. Home healing's target, supply ownership and recovery/admission
  behavior require separate design and approval; ACTIVITY-1e policies and
  individual ceilings also remain deferred.
- **Review fixes, 2026-12-17:** [the plan](ACTIVITY-1-plan.md) requires an
  explicit `oncePerRun`, excludes multi-item settlements from the one-item
  activity loot policy, and records the Home healing blocker. Its cadence
  contract now gives an active staged activity exclusive Diary filler
  ownership, disables competing legacy quiet-cap rows, resets pacing on
  completion/interruption and preserves the 10-minute Medical Wing safeguard.
  The `ACTIVITY-KO-0` cohort is pinned to seeds 1-64, two Raiders per seed,
  balanced 32-Raider samples for all four traits, fresh state per profile and
  cumulative 4h/8h/24h measurements plus half-open windows. The embedded
  schema parsed, the nine-arm matrix and cross-document claims were checked,
  and the change-set verifier passed. No runtime tests were run for these
  documentation-only corrections.
- **Stop conditions:** any implementation without a separately approved named
  slice; cross-context fallback; a JSON-defined item/Credit/Condition write;
  a client-owned progress tick; changed extraction or KO duration without a
  GAMEPLAY rules/hash plan; or Medical Wing work before its matched simulation.
- **Next action:** review the docs-only PR, select ACTIVITY-1a boundaries and
  order the ACTIVITY-KO simulation. Do not implement, migrate, deploy, restart
  or change rules from this planning entry.

### REPO-HYGIENE-2 - Retire slice-evidence media (2026-12-16)

- **Status:** **Implemented and verified locally** on branch
  `repo-hygiene-2`; PR #55 is open for review.
- **Authority:** the explicit REPO-HYGIENE-2 implementation request authorizes
  repository-evidence cleanup, verifier/workflow documentation and a PR after
  verified completion. No product, gameplay, rules, persistence, deployment or
  history-rewrite work is authorized.
- **Bounded scope:** retain a curated `docs/ui-reference/` set for Home, Raid,
  Diary, Records and Gear at 390 px in WebP below 300 KiB each; remove other
  tracked slice PNG/WebM evidence; replace report links with PR-archive notes;
  reject tracked WebM/MP4 additions and image additions over 500 KiB outside
  the reference directory; update Copilot workflow guidance and report exact
  tracked size and duplicate-capture evidence.
- **Prerequisites:** clean branch from `main`
  `55654c630bcff73decc2e70420549291e9dfec92`; REPO-HYGIENE-1's generated-path
  and 5 MiB verifier guard is present; current tracked snapshot is
  52,241,796 bytes (49.82 MiB), including 192 PNG/WebM/MP4 files.
- **Frozen behavior:** rules version `desperanza-bal-4-arm3-econ3b-v1`,
  S6-1 parity, authoritative gameplay, all runtime behavior and existing
  product UI semantics.
- **Unresolved decisions:** none. The 300 KB and 500 KB policies use decimal
  byte limits (`300,000` and `500,000` bytes); the curated files are below
  300,000 bytes. Report archive numbers are updated to the REPO-HYGIENE-2 PR
  after it is created.
- **Stop conditions:** ambiguous evidence that cannot be classified without
  changing product scope; missing/broken report provenance; any curated image
  above 300 KiB; verifier or Fast-tier regression; any history rewrite.
- **Implemented:** removed 190 PNGs and one WebM from tracked evidence, while
  retaining the intentional `web/src/assets/hero.png` and the non-media
  motion performance JSON. Added five current-main 390 px WebP references
  (Home 61,866; Raid 108,732; Diary 58,924; Records 103,120; Gear 105,736
  bytes), routed UI-test captures into ignored `web/test-results/ui-evidence/`,
  replaced report-media links with PR-archive notes, added video/image-size
  policy to the verifier and documented PR-attachment evidence workflow in
  Copilot guidance.
- **Duplicate review (2026-12-16):** seven mobile/desktop-labelled
  UI-AUDIT-1 pairs were byte-identical: Home Raider, Home Diary, Home Gear,
  Home Records, Raid Diary, Raid Gear and Raid Records. Three other pairs were
  also identical: UI-FIX-1 before Diary/Home-extraction, before empty/populated
  Hub roster, and populated Hub/post-raid Home.
- **Verification (2026-12-16):** focused verifier tests **21/21**; 390 px UI
  surface tests **15/15**; the staged changed-set verifier passed repository
  hygiene, customization syntax, whitespace, UI guard and production web
  build; Fast Release server tier passed **857/857**. The staged tree falls
  from **52,241,796 bytes (49.82 MiB)** to **6,948,282 bytes (6.63 MiB)**, a
  **45,293,514-byte (43.20 MiB)** reduction. No tracked WebM/MP4 remains, and
  all five curated references are under 300 KB.
- **Limitations:** PR attachments are outside Git's object database and
  depend on the pull request remaining available. No history was rewritten.
- **Next action:** review PR #55, then stop. No history rewrite, deployment or
  runtime change is included.

### LIVE-TEST-CAP-1 - Expanded LiveTesting raid capacity (2026-12-15)

- **Status:** **Implemented and review fixes verified locally**; PR #50 remains
  open with CI and unresolved-thread checks pending, and no deployment or
  LiveTesting restart is included.
- **Authority:** the user's request to use this as live testing and remove the
  raid participant cap for that environment.
- **Bounded scope:** an environment-bounded world participant capacity.
  LiveTesting defaults to 200 participants through
  `LiveTesting:WorldRaidCapacity`; Development and Production keep the existing
  two-Raider world limit. No multi-world support or rules/balance change.
- **Prerequisites:** one active world, actual server-owned identities,
  private ingress and the existing LiveTesting runtime guard.
- **Frozen behavior:** rules version `desperanza-bal-4-arm3-econ3b-v1`,
  S6-1 parity, ownership, once-only settlement, private projections,
  Production gameplay policy and one-world architecture.
- **Unresolved decisions:** whether to retain the configured 200 ceiling or
  raise it beyond the account cap after live measurements. No extra
  participant cap is implied above 200 by the account limit.
- **Stop conditions:** multi-world work, fake opponents, private-data leakage,
  rules/fingerprint drift, or enabling Production/LiveTesting synthetic
  Development identities.
- **Implemented:** `RaidSimulation` now accepts an explicit world participant
  capacity, while `RaidCoordinator` forwards that capacity to new worlds and
  restores. The default remains two; LiveTesting receives
  `LiveTesting:WorldRaidCapacity` (default 200) through its runtime policy.
  `/health` and the client expose the configured world capacity.
- **Verification (2026-12-15):** a deterministic seven-Raider coordinator test
  passed, 75 focused Hub/hosting/identity tests passed, and the production web
  build passed. The changed-set verifier ran the Full server tier, S6-1 parity
  hash guard, UI surface guard and web build successfully.
- **Review-fix verification (2026-12-16):** LiveTesting capacity is snapshotted
  in the runtime policy; 25 focused Hub/hosting tests pass, including seven-raider
  admission, eighth-raider rejection, default two-raider rejection and a
  three-raider fast lifecycle with unique extracted-item IDs and repeat-advance
  balance/loot stability. 57 narration/catalog tests pass and the Vue production
  build passes. Load probes now require an explicit expanded-world opt-in and
  report their enforced world capacity. Salvage Yard cooperation uses the
  existing two-Raider receipt exactly for two participants and a
  participant-count-aware receipt for larger groups.
- **Limitations:** LiveTesting is still one world per server and no multi-world
  sharding was added. Actual live-provider enrollment and Azure browser smoke
  remain separate deployment checks.
- **Next action:** deploy or restart LiveTesting only if separately authorized,
  then enroll multiple real identities and verify shared projections, private
  journals and settlement. No commit or deployment is included here.

### DEV-COHORT-1 - Five Development observation Raiders (2026-12-15)

- **Status:** **Implemented and verified locally**; uncommitted with no push,
  PR, deployment or server restart.
- **Authority:** the bounded request to create five more Raiders that can run
  autonomously in the local game for multi-Raider observation.
- **Bounded scope:** five fixed Development-only identities, an idempotent local
  cohort-start action, sign-in options, focused tests and documentation. These
  are distinct server-owned accounts using the existing autonomous lifecycle;
  no rules, pacing, combat, economy, ownership, world capacity or admission
  behavior is changed.
- **Prerequisites:** the existing Development identity and autonomous-duty
  paths. The current S6-4b checkpoint still permits only one active world and
  the frozen two-Raider raid cap.
- **Frozen behavior:** rules version `desperanza-bal-4-arm3-econ3b-v1`,
  S6-1 parity, Home timing, admission ordering, two-Raider shared-world
  participation, settlement, narration and all Production/LiveTesting
  identity guards.
- **Unresolved decisions:** none. The five extras are local observation
  accounts (`raider-003` through `raider-007`); all seven can be enrolled and
  only two can occupy the current active raid at once. They are not presented
  as simulated live opponents.
- **Stop conditions:** any need to change `RaidSimulation.MaxRaiders`, create
  additional active worlds, bypass identity or gameplay guards, fabricate
  participant projections, alter outcomes or expose the cohort outside
  Development.
- **Implemented:** the Development sign-in page now offers the five fixed
  slots and a single idempotent **Start 5 observation Raiders** action. The
  server creates ordinary Development identity accounts with distinct
  autonomous state, while exact slot validation keeps the cohort bounded.
- **Verification (2026-12-15):** focused identity suite **53/53** passed,
  including five distinct accounts, idempotent repeated starts, bounded slot
  rejection and Production/LiveTesting 404 guards. The complete changed-set
  verifier passed whitespace checks, the Fast server tier, UI surface guard and
  production web build.
- **Limitations:** the five accounts begin in Desperanza and use the normal
  ten-minute Home interval; only two actual Raiders can occupy the current one
  active raid at once. No live server or deployment was changed.
- **Next action:** use the Development-only action in a local run to observe
  the enlarged Hub roster and normal admission rotation. Active
  implementation is cleared.

### ACTIVITY-LIFE-1 - Continuous Home activity and slower presentation
(2026-12-15)

- **Status:** **Implemented, merged with current main and review fixes verified
  locally on 2026-12-16; PR #51 review remains open.**
- **Authority:** the bounded request to slow activity pacing, keep a readable
  current activity active throughout the Raider lifecycle, and make Hub place
  visits autonomous with meaningful time and a Canteen cost during paused duty.
- **Bounded scope:** existing Hub-thread presentation, additional canon place
  choices, an exactly-once 5-credit Last Call Canteen charge, slower optional
  Diary pacing and focused deterministic tests.
  No item, health, Mood, Greed, gear, readiness, raid outcome or perk is added.
- **Prerequisites:** the existing server-owned Hub activity thread, paced
  `Now` projection, committed domain ledger and durable Raider checkpoint.
- **Frozen behavior:** rules version `desperanza-bal-4-arm3-econ3b-v1`, raid
  timing, admission, combat, ownership, settlement, privacy, S6-1 parity and
  Handler Signal controls.
- **Unresolved decisions:** none for this bounded slice. The paid Canteen path
  is limited to paused duty so the verified active-raider economy remains
  unchanged.
- **Stop conditions:** duplicate or replayed charge, Canteen debt, client-driven
  activity completion, a required rules-version change, or a material economy
  regression.
- **Implemented:** Paid Canteen visits are limited to paused-duty Home life,
  current Home-preparation completion and active gameplay authorization so the
  approved 5-credit cost cannot perturb pending preparation, active raids or
  removed/unauthorized accounts. The charge, ledger marker, visit state and
  private receipt roll back together; insufficient funds select another
  eligible activity. Paused Home activity has a rolling visit horizon and place
  rotation independent of admission deadlines. Missing/expired threads,
  minute receipts and readiness schedule through one paced-independent path;
  unpaced interruptions retain private Details. Service charges have explicit
  owner-private activity routing, and runtime/durable commit history is bounded
  to 200 entries. Water Ration Desk, Hydroponic Arguments and Hatch Outpost
  board activities expand the current Home cycle. Optional narration defaults
  to 120-second ordinary, 120-180-second quiet and 180-second Home silence
  pacing; authoritative gameplay timing is unchanged.
- **Review-fix verification (2026-12-16):** **58/58** pacing/lifecycle tests,
  **16/16** Hub errand/residence tests and **53/53** diary-variety/fingerprint
  tests pass after merging current main. The active-duty 12-case 24-hour matrix
  remains gap/balance stable; a separate four-trait paused-duty matrix requires
  unique Canteen charges and exact 5-credit balance deltas. Rollback/retry,
  durable restart, account revocation, renewable paused visits, private
  interruption receipt and 200-entry retention coverage pass. The post-review
  Full changed-set run passed **892/892 server tests**, the exact S6-1 parity
  hash and the production Vue build. Verifier-driven UI capture hit four
  90-second fixture timeouts after the Full run and one on a later build-only
  retry; the exact isolated UI command passed **28 tests with 2 expected skips**.
  The twelve eight-hour gameplay fingerprints remain unchanged. This leaves a
  verifier-only capture flake, not a reproduced UI assertion failure.
- **Limitations:** the 5-credit visit is an experimental paused-duty economy
  sink, not balance certification. No live server, deployment or restart was
  changed.
- **Next action:** update PR #51 with the verified merge/review commit and stop
  for review. No deploy, migration or restart is included.

### REPO-HYGIENE-1 - Stop tracking generated build and test output (2026-12-15)

- **Status:** **Implemented and verified locally** on branch
  `repo-hygiene-1`; PR #49 open.
- **Authority:** the explicit REPO-HYGIENE-1 implementation request authorizes
  repository hygiene only, plus a PR after verified completion.
- **Bounded scope:** remove `artifacts/` from the index; ignore build/test
  output; move the historical `artifacts\hub1` isolated build recipe to the
  temporary directory; reject staged or branch-new generated-output paths and
  files larger than 5 MiB in the changed-set verifier. No runtime, gameplay,
  rules, narration, persistence or deployment behavior changes.
- **Prerequisites:** the worktree started clean on commit
  `b03de0d30cc6dc0f73c6c32aaeb159e2bc8f9bea`; TEST-SPEED verification is
  complete; the tracked `artifacts/hub1` tree is the 2026-10-15 isolated
  build output recorded in the HUB-1 verification entry, not TEST-SPEED
  parallel-run output.
- **Frozen behavior:** rules version
  `desperanza-bal-4-arm3-econ3b-v1`, S6-1 parity, authoritative outcomes and CI
  publication to the ignored ephemeral `artifacts/combined` path.
- **Unresolved decisions:** "5 MB" is implemented as 5 MiB
  (`5,242,880` bytes), with exactly 5 MiB allowed. History is not rewritten.
- **Stop conditions:** any product-code/rules change, generated-path ambiguity,
  full server-suite regression, or need to alter intentional versioned evidence
  such as `docs/screenshots/`.
- **Implemented:** removed 123 `artifacts/hub1` files from the index; added
  generated-output and large-file guards to the changed-set verifier; redirected
  the durable HUB-1 isolated-build recipe to `%TEMP%`; expanded `.gitignore`;
  documented the release gate and added focused verifier coverage. After PR
  review, aligned committed-file hygiene and whitespace checks with the
  last-commit branch fallback used when neither `origin/main` nor `main` is
  available.
- **Verification (2026-12-15):** focused verifier tests **18/18**; the
  changed-set verifier passed hygiene, whitespace and tooling checks; the full
  Debug server suite passed **875/875** in 17m05s. The current index contains no
  tracked path under the prohibited generated-output classes. The tree snapshot
  drops from **486,421,268 bytes (463.89 MiB)** to approximately
  **49.44 MiB**, a **414.45 MiB** tracked-content reduction.
- **Limitations:** `git rm --cached` intentionally leaves the old 414.46 MiB
  `artifacts/hub1` working copy ignored on this machine. The packed Git history
  remains **303.17 MiB** because no history was rewritten.
- **History cleanup assessment:** a later `git filter-repo` cleanup is not yet
  worth the coordination cost for this small repository: it would make future
  clones/object downloads smaller, but would rewrite every affected commit and
  require force-pushes, fresh clones, rebased/fixed PRs and retargeted external
  references. Do not run it as part of this slice; reconsider only if clone/CI
  cost is measurably material and all collaborators coordinate.
- **Next action:** review PR #49, then stop.

### UX-MOTION-CI-1 - Repair merged motion test harness (2026-12-15)

- **Status:** **Implemented and verified locally**; uncommitted with no
  push, PR, deployment or restart.
- **Authority:** the merged UX-MOTION implementation exposed CI-only failures
  in `sessionAccess.test.mjs`; this bounded correction restores the test
  harness after the production motion dependencies were added.
- **Bounded scope:** extracted `App.vue` test dependencies and focused
  regression validation. No production code, gameplay, rules, pacing,
  narration, ownership, persistence or deployment behavior is changed.
- **Prerequisites:** UX-MOTION is merged; CI failures are reproducible locally
  as missing `motionReconciliationRequired` in the test harness.
- **Frozen behavior:** rules version `desperanza-bal-4-arm3-econ3b-v1`, S6-1
  parity and all authoritative outcomes.
- **Unresolved decisions:** none.
- **Stop conditions:** any production-code change or additional failure that
  indicates the motion implementation, rather than its isolated test
  harness, is incorrect.
- **Implemented:** added `motionReconciliationRequired` to both extracted
  session harnesses and `motionJournalEligible` to the real-function harness,
  matching the motion refs now read by `App.vue`.
- **Verification (2026-12-15):** focused session suite **26/26**; complete web
  suite **115 passed, 9 expected skips, 0 failed**; production web build and
  `node tools\copilot\verify-change-set.mjs` passed.
- **Limitations:** the GitHub-hosted workflow has not rerun because the fix is
  not committed or pushed.
- **Next action:** review the uncommitted test-harness repair and separately
  decide whether to commit/open a PR.

### UX-MOTION - Light animation pass (2026-12-15)

- **Status:** **Implemented and verified locally** on branch `ux-motion`, from
  `main` merge commit
  `943372b0cbd807eb5bdeb195978328a20081e04b` after PR #44.
- **Authority:** the approved UX-MOTION implementation request and designer
  rulings dated 2026-12-15. Presentation-only, committed-state replay after
  UI-FIX-5 is merged; PR creation is explicitly authorized after verification.
- **Bounded scope:** CSS-first motion for the existing Now rail, owner gear and
  Condition surfaces, shared robot HP/attack, Backpack count/value, extraction
  and deadline state, knockout settlement, Diary insertion and committed fight
  receipt expansion. No gameplay data, simulation or server projection field is
  added. The red ghost fade and KO moment are the only approved exceptions to
  the otherwise sub-400 ms animation budget.
- **Prerequisites:** UI-FIX-5/PR #44, including the Fights/Run-ins correction,
  is merged to `main`; work is isolated in a fresh `ux-motion` worktree.
- **Frozen behavior:** rules version `desperanza-bal-4-arm3-econ3b-v1`,
  S6-1 parity hash
  `520134135BB01B42CA6597C3F106EC36FA7B467232033CD4A13AD671DA62EA74`,
  narration, pacing, RNG, authoritative outcomes, ownership and settlement.
- **Unresolved decisions:** none. Initial/reconnect/snapshot state snaps;
  animations arm only on the active visible panel; shared motion exposes only
  robot HP/public state; KO order is settlement, grey moment, strikethrough,
  Diary KO row; attack-name motion is limited to the shared robot label and an
  open receipt.
- **Stop conditions:** any required server field, predicted/timer-derived state,
  hidden private value, rules, pacing, narration, ownership or settlement
  change; any replay of stale/reconnected state; any 390 px layout shift.
- **Verification (2026-12-15):** web units **111 passed, 9 expected skips**;
  production build passed; focused 390 px motion tests **2/2**; full Playwright
  surface guard **28 passed, 2 expected 1280 px project skips**; no unexpected
  console errors in the motion fixture; no 390 px overflow; the complete
  changed-set verifier passed whitespace, UI guard and web build. Motion
  evidence is archived in
  [PR #55](https://github.com/DanJ210/AFK-Raiders-Online/pull/55), with the
  original binaries in the
  [pre-deletion `55654c6` evidence tree](https://github.com/DanJ210/AFK-Raiders-Online/tree/55654c630bcff73decc2e70420549291e9dfec92/docs/screenshots/ux-motion),
  and the committed-state/replay report is
  [UX-MOTION-report.md](UX-MOTION-report.md).
  The refreshed screenshot-inclusive development measurement recorded a
  141 ms maximum long task and no task above 200 ms or 1 s.
- **Next action:** create the explicitly authorized PR from `ux-motion`, then
  stop for review. No merge, deployment, migration or restart is authorized.

### ACTIONS-COST-1 - Conditional CI and runner cost controls (2026-12-15)

- **Status:** **Implemented and verified locally** on the current worktree;
  uncommitted with no push, PR, deployment or restart.
- **Authority:** the user's request to change GitHub Actions triggers after the
  CI-heavy workflow exhausted the available Actions allowance.
- **Bounded scope:** CI event filters, draft-PR gating, runner consolidation,
  job timeout and artifact retention. No product, gameplay, API, rules,
  schedule, persistence or deployment behavior is authorized to change.
- **Prerequisites:** the automatic deployment still requires a successful
  same-repository `main` CI push and its exact tested artifact.
- **Frozen behavior:** rules version `desperanza-bal-4-arm3-econ3b-v1`,
  authoritative gameplay, SQL migrations and the existing validation suite.
- **Unresolved decisions:** none. Documentation-only pushes and draft PRs should
  not consume full CI; ready, runtime-affecting PRs and qualifying `main`
  pushes retain the full validation/deployment path.
- **Implemented:** `CI` now ignores documentation-only, Markdown and editor-only
  changes, explicitly reruns for `ready_for_review`, skips full validation while
  a PR is draft, uses one runner for the SQL/web/server/publish sequence, caps
  the job at 20 minutes and retains the deployment artifact for seven days.
  The existing successful `main`-push artifact handoff remains unchanged for
  qualifying runtime changes.
- **Verification (2026-12-15):** focused workflow regression tests passed
  **7 runnable / 9 platform skips**; production web build and
  `node tools\copilot\verify-change-set.mjs` passed. Workflow syntax and
  behavior have not been exercised by a hosted GitHub Actions run yet.
- **Limitations:** a runtime-affecting file in the same change still triggers
  full CI; the one-runner sequence may take longer wall-clock than parallel
  jobs while avoiding the second billed runner. A future hosted run is needed
  to measure actual Actions minutes.
- **Next action:** review the uncommitted workflow change and decide separately
  whether to commit or open a PR.

### UI-FIX-5 - Diary filters, fight receipts and thread summary (2026-12-14)

- **Status:** **Post-review corrections implemented and verified** on branch
  `ui-fix-5`; PR #44 is updated and stopped for final designer review.
- **Authority:** the approved 2026-12-14 implementation request restoring
  UI-AUDIT-1 L-1, L-10 and L-11, with the planner rulings for exclusive
  filters, device persistence, cumulative qualitative shared contribution,
  committed presentation-only receipts and historical receipt expiry copy.
- **Bounded scope:** Diary chips; committed inline robot-fight receipts;
  current/last raid thread summaries; post-review corrections to robot-only
  fight counts, Salvage Yard run-ins, diary bucket parity and receipt terminal
  values; B-1 receipt/settlement layout regression; manifest, fixtures,
  screenshots and `UI-FIX-5-report.md`. No gameplay, scheduler, pacing, balance,
  narration or rules change.
- **Prerequisites:** the clean `ui-fix-5` branch starts from the
  `g6-determinism` merge commit. The unrelated worktree is not modified.
  Receipt and summary data are stored in existing JSON payload/checkpoint
  shapes; no SQL migration is authorized.
- **Frozen behavior:** rules version
  `desperanza-bal-4-arm3-econ3b-v1`, S6-1 parity hash
  `520134135BB01B42CA6597C3F106EC36FA7B467232033CD4A13AD671DA62EA74`,
  all narration fingerprints, authoritative outcomes and pacing.
- **Unresolved decisions:** none after the amended designer review. Fights mean
  committed robot-combat participation only; Salvage Yard resolutions are loot,
  with multi-participant contests/cooperations summarized separately. Receipts
  and summaries are owner-safe server projections only; shared contribution is
  qualitative and cumulative; unavailable historical receipts are not
  reconstructed.
- **Stop conditions:** any required SQL migration; event/RNG/outcome/scheduler
  input; pacing or narration-text change; parity/fingerprint drift; third-party
  private values, IDs, odds or factors; or loss of the prior dirty worktree.
- **Verification (2026-12-14 post-review refresh):** full server suite
  **875/875**; all web units **107 passed, 9 expected skips**; Playwright guard
  **26/26** at 390 and 1280; focused summary captures **2/2**; production build
  passed. All five narration compatibility fingerprints are unchanged.
  `node tools\copilot\verify-change-set.mjs` passed the Full server tier, UI
  guard, build and exact S6-1 parity hash
  `520134135BB01B42CA6597C3F106EC36FA7B467232033CD4A13AD671DA62EA74`.
  Existing JSON payload/checkpoint shapes round-trip the receipt/summary; no
  SQL schema or migration changed. Exact `0/1` and `1/1` fight/run-in tests and
  the shared client/server bucket fixture pass. See
  [UI-FIX-5-report.md](UI-FIX-5-report.md).
- **Next action:** final designer review of PR #44; no merge, deploy, migration
  or restart is authorized.

### G6-DETERMINISM - Reproducible recurring cohort totals (2026-12-14)

- **Status:** **Implemented and verified locally** on branch
  `g6-determinism`; PR creation is pending. Test and documentation code only.
  No product code, gameplay, balance, rules or fingerprint changed.
- **Authority:** the user's implementation request to resolve the deferred
  TEST-SPEED nondeterminism by replacing random cohort IDs with seeded/fixed
  test IDs, update the expected totals once, prove three identical class runs,
  preserve S6-1/fingerprints and create a PR.
- **Bounded scope:** [G6RiskRewardTests.cs](../tests/AFKRaiders.Server.Tests/G6RiskRewardTests.cs)
  recurring-cohort ID injection and exact aggregate expectations, plus
  [TEST-SPEED-report.md](TEST-SPEED-report.md) and this checkpoint evidence.
  Every existing seed, policy, polling cadence, horizon and assertion remains.
- **Prerequisites:** TEST-SPEED is merged; the measured nondeterminism is
  documented as the `RaidCoordinator` default `Guid.NewGuid()` ID tie-breaker.
- **Frozen behavior:** rules version `desperanza-bal-4-arm3-econ3b-v1`,
  authoritative settlement/economy, S6-1 parity hash
  `520134135BB01B42CA6597C3F106EC36FA7B467232033CD4A13AD671DA62EA74`, the five
  narration fingerprints and the twelve frozen EightHour hashes.
- **Unresolved decisions:** none. The fixed IDs intentionally select one
  reproducible ordering from the prior random-ID sample space; the cohort no
  longer measures random identity ordering.
- **Implemented:** `RecurringCohort` now uses IDs containing policy, seed and a
  zero-padded monotonic counter. The test freezes the printed unattended and
  attended aggregate lines rather than only order-independent invariants.
- **Verification (2026-12-14):** three separate class processes each
  passed **18/18** and produced byte-identical aggregate lines (unattended
  800 returns / 680 extracts / 120 KO / 62,382 net; attended 775 / 683 / 92 /
  62,693). The five narration fingerprint checks and all twelve EightHour
  hashes passed unchanged. The full changed-set verifier passed the server
  suite and preserved S6-1 parity
  `520134135BB01B42CA6597C3F106EC36FA7B467232033CD4A13AD671DA62EA74`.
- **Stop conditions:** any product-code, rules, gameplay, settlement,
  ownership, polling, Signal, parity or fingerprint drift; or any difference
  among the three class outputs.
- **Next action:** review the final diff, commit/push and open the authorized
  PR; stop for review.

### UI-FIX-3 - Gear detail, trader and Appraise (2026-12-14)

- **Status:** **Post-review correction implemented and verified locally** from
  branch `ui-fix-3`; the original UI-FIX-3 scope was merged through PR #41 and
  verified before this follow-up.
  - **Review correction:** replace synthetic preparation fallbacks with
    grammar-only first-person mappings that retain each committed item's
    factual detail.
  - **Original status:** **Implemented and verified on PR #41** from branch `ui-fix-3`;
  created after the separate UI-FIX-4 PR #40 was merged.
- **Authority:** the user's implementation request restoring UI-AUDIT-1 L-5,
  L-6, L-7 and D-4, with PR creation explicitly authorized.
- **Bounded scope:** Gear presentation for committed weapon, shield, supply,
  trader and preparation data; read-only 4/2 limit presentation and bounded
  first-person voice mapping;
  authenticated Appraise interaction for owner-visible Stash/Backpack items;
  manifest, 390/1280 screenshots and report.
- **Frozen behavior:** rules version `desperanza-bal-4-arm3-econ3b-v1`,
  authoritative economy decisions, finite stock, ownership, settlement, RNG
  and S6-1 parity hash `520134135BB0…EA74`. No buy, sell, equip, repair or
  staging Handler control is added.
- **Assumptions:** Home omits the non-authoritative current shield charge and
  explains that charge refills on admission; damage and mitigation receive
  qualitative copy alongside allowed player-safe values; trader cycle is a
  display count, not a countdown; preparation lines map committed fact text
  to first-person copy only; Appraise blocks concurrent repeats and stale
  responses.
- **Stop conditions:** any economy/balance/rules change, trader allocation
  change, ownership reconstruction, UX-2 section 1.8 leak, or Handler
  buy/sell/equip/repair/staging control.
- **Implemented:** authoritative owner-visibility validation in Appraise;
  weapon/shield/supply/trader/preparation Gear detail; client state-generation
  invalidation for stale appraisal responses; manifest F3-01..F3-06 and
  responsive captures.
- **Verification (2026-12-14):** full server suite **870/870**; S6-1 parity
  hash passed; web unit suite **103 passed, 9 expected skips**; production
  build passed; combined Playwright guard **20/20** at 390/1280, including a delayed
  Home→raid Appraise response; final changed-set verifier passed. Four Home/raid,
  two trader and two appraisal captures were reviewed.
- **Post-review verification (2026-12-14):** focused Gear preparation unit
  tests **23/23**; full web tests **105 passed, 9 expected skips**; combined
  Playwright guard **20/20** at 390/1280; production build and changed-set
  verifier passed. Home/raid, trader and appraisal captures were regenerated
  and reviewed. Rules and parity remain unchanged.
- **Next action:** publish the follow-up PR for the committed preparation
  truthfulness correction. No merge, deploy, migration or restart is
  authorized by this slice.

### UI-FIX-4 - Records and settlement depth (2026-12-14)

- **Status:** **Merged through PR #40**.
- **Authority:** the user's implementation request to restore UI-AUDIT-1 L-8,
  L-9 and D-3, with PR creation explicitly authorized.
- **Bounded scope:** presentation-only wiring of the latest committed
  `lastReturnSummary` into Records and its matching Diary settlement row;
  summarized career statistics by danger tier with the existing full table
  behind `More`; fixture/manifest/Playwright coverage; extraction and KO
  screenshots; report and handoff updates.
- **Frozen behavior:** rules version `desperanza-bal-4-arm3-econ3b-v1`,
  authoritative settlement/ownership/payout, RNG, S6-1 parity hash
  `520134135BB0…EA74`, and every server mutation. No Handler control is added.
- **Resolved scope:** inline depth applies to the latest settlement whose
  `raidId` matches `lastReturnSummary`; older journal rows retain the compact
  committed result because the retained journal does not contain full payout
  history. UX-2 section 1.8 fields remain omitted.
- **Stop conditions:** any server projection/domain change, historical
  settlement reconstruction, rules/hash drift, hidden/internal field exposure,
  or new Handler action. None is authorized.
- **Implemented:** latest matching Diary and Records settlement depth; named KO
  cause, lost haul, pocket salvage, payout, balances, full manifest, appraisal,
  AAR bullets, per-danger career summary and a full `More` table. The manifest
  advanced to version 3 with F4-01..F4-08 and four new screenshots.
- **Verification (2026-12-14):** web unit suite **102 passed, 9 expected skips**;
  production build passed; Playwright guard **16/16** at 390/1280; screenshots
  reviewed; `node tools/copilot/verify-change-set.mjs` passed. No server files,
  rules or parity hash changed.
- **Limitations:** full inline depth is latest-summary-only; older journal rows
  do not carry full payout history. Credits earned is career-wide because the
  committed stats do not break economy earnings down by danger tier.
- **Next action:** complete no further UI-FIX-4 work in this slice. See
  [UI-FIX-4-report.md](UI-FIX-4-report.md).

### TEST-SPEED - Server test suite under 12 minutes (2026-12-14)

- **Status:** **Implemented locally; stopped for review** on local branch
  `TEST-SPEED` (from merged `main` `b4c0cf2`), uncommitted. No commit, push or
  PR. Test infrastructure only; no product code changes.
- **Authority:** the user's TEST-SPEED brief: Fast/Full tiers, shared or
  parallel deterministic runs, xUnit parallelism tuning; no test deleted or
  weakened without a listed reason.
- **Frozen behavior:** rules version `desperanza-bal-4-arm3-econ3b-v1`,
  gameplay/RNG, S6-1 parity hash `520134135BB0…EA74`, the five narration
  fingerprints and the twelve EightHour hashes.
- **Baseline (2026-12-14, Debug, 12 cores):** 864 passed, 23m14s wall.
- **Implemented:**
  - Fast/Full trait tiers via `TestTier.Full`.
  - A shared longest-first `ParallelRuns` pool in
    [TestTier.cs](../tests/AFKRaiders.Server.Tests/TestTier.cs).
  - Class-level `Lazy<Task>` batches in the G6, High Readiness and Diary
    Variety classes; the S6-1 parity matrix runs as one flattened batch.
  - Server GC; the verifier runs tests in Release.
  - Automatic Fast/Full selection in `verify-change-set.mjs`, with a parity
    SHA-256 check and the `--full`/`--fast`/`--build-only` flags. The hook
    runs Fast with `timeoutSec` 300.
  - Docs: [COPILOT_WORKFLOW.md](COPILOT_WORKFLOW.md), the afk-slice skill,
    README and START-HERE.
  - No seed, hour, policy or assertion was removed. The reasons for each
    change are in [TEST-SPEED-report.md](TEST-SPEED-report.md).
- **Verification (2026-12-14, i7-1255U laptop):**
  - Fast: 831 passed in 1m03s; after review fixes, 834 passed (with 3 new
    `ParallelRunsTests`) in 1m05s.
  - Full like-for-like (parity body env-gated off, as in the baseline): 864
    passed in 7m04s.
  - Full with the S6-1 parity matrix: 12m18s (measurement run), then 10m35s
    and 9m45s through `node tools\copilot\verify-change-set.mjs`. Both
    verifier runs auto-selected Full, passed every check and matched the
    parity hash `520134…EA74` (55,767 B, unchanged). Final Full count: 867
    (864 + 3 new; `--list-tests`).
  - Narration fingerprints and the EightHour hashes passed.
  - TRX stdout matches the baseline except for the pre-existing
    nondeterministic G6 eight-hour line.
  - `node --test tools\copilot\verify-change-set.test.mjs`: 14/14 passed.
  - `git diff --stat b4c0cf2 -- server web .github/workflows` is empty.
  - Final `afk-invariant-reviewer`: **Approve with nits**. M1 is documented;
    L1-L3 and L5-L7 are fixed; L4 is partly covered. Dispositions are in the
    report.
- **Limitations:**
  - Full with parity is about 10-12 minutes on this laptop, depending on
    thermal state; one of three runs missed 12 minutes by 18 s. The parity
    matrix is about 5 minutes of CPU-bound simulation that cannot be cut.
  - Running one Full test runs its class's whole cached batch.
  - The parity hash check is Windows-only (CRLF).
  - Hook behavior on timeout is unverified.
- **Deferred follow-up:** `G6RiskRewardTests.RecurringCohort` uses the default
  `Guid.NewGuid()` IDs of `RaidCoordinator`, so its printed eight-hour
  aggregates vary between runs. This predates the slice, and the test asserts
  only order-independent invariants. Pinning `nextId` changes what the test
  measures, so it needs its own decision.
- **Next action:** reviewer and user review of the uncommitted change set; then
  commit and open a PR if approved.

### UI-FIX-2 / UI-FIX-2b - Shared world, deadline, parity drift and branch split (2026-12-13/14)

- **Status:** **Phase-2b investigation and branch split complete locally;
  stopped for PR #38 review.** UI-FIX-2b is implemented locally and the
  review findings for cargo-neutral landing copy and handoff/report consistency
  are addressed. No push, PR update, deploy, migration or restart occurred.
- **Authority:** the user's UI-FIX-2 brief (restore UI-AUDIT-1 L-2/L-3/L-4;
  deadline as a parody nuke; UX-2 §1.8 amendment designer-approved).
  Stage thresholds, line content and layout are **experimental**. The nuke
  name is a **designer pick**: no placeholder is shown to players.
- **Bounded scope:** one responsive "Around me" card on the Raider tab (whole
  raid roster, per-location occupancy list, opportunities, current robot with
  attack name and condition bar, word-only hazard warnings; Home keeps the
  Hub-resident roster and empty state) plus a compact version on the Now strip
  during raids; deadline shown as four stage words plus a coarse bar with no
  seconds or exposure; at most one Diary beat per stage crossing and a
  deadline-landing line. Server additions are projection/presentation only
  (`deadlineStage`, `robot.attackName`, `DeadlineStage` Diary events).
- **Frozen behavior:** rules version `desperanza-bal-4-arm3-econ3b-v1`,
  gameplay/RNG, ownership, settlement, scheduling (`NextActivityAt` is not
  changed), Signal costs and Handler controls. Gameplay parity must stay
  byte-identical to the same-machine baseline `520134135BB01B42CA6597C3F106EC36FA7B467232033CD4A13AD671DA62EA74`
  (55,767 bytes). Designer approved on 2026-12-13 as the documented S6-1
  gameplay parity hash. UI-FIX-2b bisection proved that COMBAT-ATTACK-1A commit
  `349a5c0` changed the parity report from FIX-1b's `7048D6B5…CB98` / 53,575
  bytes to `52013413…EA74`; all 86 detailed JSON differences are only
  `KnockOutCause` strings (`kinetic swipe` to selected attack names), with no
  numeric/gameplay-result drift. The old FIX-1/S6-1 hash remains historical
  evidence; it is no longer the documented current parity hash.
- **Deadline investigation:** at `DeadlineAt` every Raider not Extracted or
  Knocked out is Downed and knocked out in the same instant; the Backpack is
  cleared and only the Hidden Pocket item survives. This matches "clears
  everything still deployed"; no GAMEPLAY proposal is needed.
- **Stop conditions:** any rules/hash/parity drift, hidden-field or private
  recipient leak, new Handler control, or a need to change deadline behavior.
  None occurred.
- **Implemented:** server `deadlineStage` projection (four stages, 5% bar steps,
  no seconds) and `robot.attackName`; `DeadlineStage` Diary beats (one per
  stage crossing per deployed Raider, Inbound on the Fast lane) from the new
  `deadline-beat-catalog.json` (8 own lines and 4 shared-exit lines per stage,
  10 landing lines); a guard so an already-Downed Raider gets no authored
  "still deployed" landing line. Web: new `SharedWorldCard.vue` (Raider tab,
  full) plus a compact Around me on the Now strip, stage word plus bar with
  `aria-valuetext`, words-only hazards. UX-2 §1.8a amendment added. UI surface
  manifest is version 2 with 72 entries (F2-01..F2-08 new).
- **Changed files:** server `Content/CatalogContent.cs`,
  `Content/deadline-beat-catalog.json` (new), `Domain/DeadlineBeatCatalog.cs`
  (new), `DiaryEventRouting.cs`, `DiaryPacingState.cs`, `PresentationViews.cs`,
  `RaidConditions.cs`, `RaidCoordinator.cs`, `RaidSimulation.cs`; tests
  `DeadlineStageTests.cs` (new), `DiaryVarietyTests.cs`,
  `NarrationCompatibilityTests.cs`; web `SharedWorldCard.vue` (new),
  `NowStrip.vue`, `RaiderTab.vue`, `App.vue`, `style.css`, `ux3.ts`,
  `ux3.test.mjs`, `ui-surface.spec.ts`, `ui-surface-manifest.json`,
  `fixtures/ui-surface-fixture.json`; docs `UI-FIX-2-report.md` (new),
  `UX-2-information-design.md`, `README.md`, `START-HERE.md` and 26 PNGs
  archived in
  [PR #55](https://github.com/DanJ210/AFK-Raiders-Online/pull/55), with the
  original binaries in the
  [pre-deletion `55654c6` evidence tree](https://github.com/DanJ210/AFK-Raiders-Online/tree/55654c630bcff73decc2e70420549291e9dfec92/docs/screenshots/ui-fix-2).
  Residual PR36 review corrections are now only on local `pr36-review`.
- **Verification (2026-12-13/14):** gameplay parity byte-identical to the
  same-machine baseline (`520134135BB01B42CA6597C3F106EC36FA7B467232033CD4A13AD671DA62EA74`,
  55,767 bytes; 8 seeds, 24 h). Narration fingerprints changed (the new
  Diary beats shift `raid:{id}:{seq}` ids): Arm3Baseline
  `5035D951…7B7`, Arm4A `0B00ABA5…1DF`, Arm4B `40BD6A66…17D`, Arm5
  `BC491C46…5AD`, Arm4B+Arm5 `DCA55BD3…25D`; full values and old values are in
  the report. The UI-FIX-2 normalizer only drops deadline presentation and
  closes sequence gaps; the temporary `Interrupted` -> `Completed` mapping was
  removed.
  `DeadlineStageTests` 28 cases, Playwright UI guard 14/14 (390 and 1280 px),
  `ux3` 16/16, production build, and the full `verify-change-set.mjs` run
  (whitespace, full server suite, UI guard, build) all passed. Final
  `afk-invariant-reviewer`: Proceed with changes; fixes applied and recorded in
  the report. Screenshots: solo, 2-Raider shared, robot mid-HP, each deadline
  stage, home after raid. The split verifiers passed on both local branches.
- **Limitations and open designer decisions:** nuke name is
  `[DESIGNER PICK]` and never rendered; bar granularity (about 66 s); the
  authored landing line bypasses the default-off `DeadlineExpired` aside pool;
  already-Downed Raiders preserve `CauseOfDefeat` and emit no second
  `DeadlineExpired` event; "Extraction Platform" vs "lift" wording and
  `aria-valuenow` vs `aria-valuetext` are resolved experimentally. Existing,
  out of scope:
  `hazardWarnings[].resolvesAt` and `robotAttackRawDamage` are not in
  `ProductionHiddenJsonFields`. No Playwright spec covers the owner
  KO/Extracted Around me state, and Pacing may drop Normal-tier stage beats.
- **Next action:** run the changed-set verifier, address any remaining PR #38
  threads, and stop before commit/push/PR/merge/deploy/restart. Later UI-FIX
  slices remain separate.

### PR36-REVIEW - Interrupted thread status and visible activity restart fixes (2026-12-13)

- **Status:** Core PR #36 is merged as `edc639a`. The residual review follow-up
  is locally committed on `pr36-review` as `4583d18` and stopped for review.
- **Bounded scope:** mark exit-interrupted activity threads `"Interrupted"` only;
  retain the newest 200 committed `Activity`/`SharedEvent`/`Outcome` receipts
  in durable Handler state instead of the newest 200 raw raid events.
- **Prerequisites:** `main` at `edc639a`; UI-FIX-2 remains on its separate branch.
- **Frozen behavior:** rules version, gameplay/RNG, ownership, settlement,
  robot damage, trader economy, Signal costs and Handler controls remain
  unchanged.
- **Stop conditions:** stop before rules/hash/version changes, private
  recipient/item leaks, migration, replay, settlement changes or commit/push.
- **Verification (2026-12-13):** focused regressions passed 15/15 (including
  the 12 EightHour cases, narration fingerprints, interrupted status and
  durable receipt retention); the full `verify-change-set.mjs` passed server
  tests and UI surface guard. Cautious seed 202 now has the honest
  `F534814C…2CCD` hash because its completed thread is `Interrupted`.
- **Next action:** designer opens/reviews/merges the `pr36-review` branch before
  `UI-FIX-2` is rebased.

### PR35-REVIEW - Production projection and durable event review fixes (2026-12-12)

- **Status:** Implementation and full local verification complete. The final
  `afk-invariant-reviewer` verdict is **PASS**, and all nine PR #35 review
  threads are resolved on GitHub. Commit/push remains a separate action.
- **Bounded scope:** resolve the seven unresolved PR #35 comments on legacy
  Production Comms, current/recent thread redaction, completed shared-outcome
  matching, ActivityEvents restart durability, player-safe action receipt
  correlation, distinct hazard warning/impact copy and authored Diary asides.
  No new gameplay, robot profile, map, loot, rule, balance or Handler control
  change is authorized.
- **Prerequisites:** the clean branch is fast-forwarded to PR #35 head
  `622dc9f`; COMBAT-ATTACK-1A remains fully verified and fixed-equivalent at
  rules version `desperanza-bal-4-arm3-econ3b-v1`.
- **Frozen behavior:** authoritative event/RNG, ownership, settlement, robot
  damage, trader/economy decisions, Signal costs, exact-location participation,
  once-only receipt handling and the three synchronized rules-version surfaces.
- **Implementation boundary:** all fixes must be projection/copy/persistence
  receipt work. Retained Activity receipts may be added to the existing
  durable Handler state JSON, but no SQL migration, settlement replay,
  browser-side authority or reconstruction of ownership from prose is allowed.
- **Stop conditions:** stop before any rules/hash/parity change, private
  recipient/item leak, repeated Signal refund/economy commit, migration,
  deployment, commit or push, or nondeterministic restart reconstruction.
- **Implemented:** Production omits legacy Comms and sanitizes current/recent
  thread summaries/logs by matching raw events to owner-safe committed text;
  the last 200 committed Activity receipts (including shared-recipient counts)
  are restored from optional backward-compatible Handler-state JSON; support
  actions and Ready Up carry player-safe correlation/outcome fields; the client
  reconciles lost pending/applied/rejected responses by those fields; hazard
  warning/impact copy is distinct and authored asides retain their structured
  marker.
- **Verification (2026-12-12):** focused privacy/restart/receipt selection
  **89/89** including all **12/12** frozen gameplay hashes; full web unit
  suite **97 passed, 9 expected skips, 0 failed**; production web build passed;
  Playwright UI guard **10/10** at 390/1280 through the changed-set verifier.
  The 12-file `node tools\copilot\verify-change-set.mjs` passed whitespace,
  full server tests, UI guard and web build. Final invariant review **PASS**.
- **Next action:** stop before commit/push/deployment. The reviewed local
  changes and resolved GitHub threads are ready for a separate operator handoff.

### COMBAT-ATTACK-1A - Fixed-equivalent robot attack profiles (2026-12-12)

- **Status:** Implemented and fully verified. The user clarified that
  deterministic robot attack profiles were an approved correction, not merely
  a future direction.
- **Bounded scope:** add 2-3 reviewed AFK-original attack names for each existing
  Anxietick / Passive-Aggressor Drone / Roomba Prime profile; select one attack
  per shared round with a separate deterministic key; record the name and
  raw-damage receipt; keep raw damage exactly 8/12/18 and all gameplay,
  ownership, loot, HP, round, shield, supply, extraction and settlement
  outcomes byte-identical.
- **Frozen behavior:** rules version
  `desperanza-bal-4-arm3-econ3b-v1`; weapon-only outgoing damage; exact
  same-location participation; one shared attack per active round; killing
  rounds have no retaliation; BAL-2 two-slot defeat rewards remain unchanged.
- **Prerequisites:** the combined main/SYSTEMS-ALIGN tree is verified; current
  AFK robot lore and sibling `robots.json` were inspected at
  `f62d088a41da951a1fbe9ed7215d2957a933ce50`; ARC wiki pages were treated only
  as broad attack-function intake and no source names/prose/balance were
  copied.
- **Stop conditions:** any change to 8/12/18 incoming values, HP/rounds,
  weapon damage, defeat reward contents, selection eligibility, RNG streams,
  active-checkpoint recovery, rules version or owner-private effects.
- **Implemented:** added the strict
  `desperanza-robot-attacks-v1` embedded catalog, a separate deterministic
  raid/robot/round key, pinned profile/completed-selection checkpoint state,
  legacy checkpoint fallback, killing-round receipts, named attack fields in
  player-safe Activities/Events and Diary, and UI display for round/final-round
  facts. Normal worlds keep 8/12/18; test-only fast pacing retains 8/10/10.
- **Verification (focused, 2026-12-12):** **16/16** robot-attack test cases
  passed; the combined **135-test** attack/privacy/combat/narration/parity
  selection passed;
  all **12/12** frozen eight-hour gameplay hashes remained unchanged; five
  narration fingerprints changed intentionally for reviewed RobotRound copy;
  **19/19** journal tests, the production web build and **10/10** populated
  UI-surface checks at 390/1280 px passed.
- **Final verification (2026-12-12):**
  `node tools\copilot\verify-change-set.mjs` passed the unstaged/staged
  whitespace checks, the full server suite, the UI surface guard and the web
  production build for the final changed set.
- **Limitations:** no stronger robots, per-robot loot tables, variable attack
  damage, status effects, targeting or progression modifiers were added.
  The rules version remains `desperanza-bal-4-arm3-econ3b-v1`.
- **Next action:** commit and push the verified correction to PR #35.

### MAIN-SYNC - Merge latest main into PR #35 (2026-12-12)

- **Status:** Complete. Merge commit `38f76b1` was pushed to
  `agents/game-systems-alignment-review`; PR #35 is the active handoff.
- **Bounded scope:** merge `origin/main` at `4b60dc2` into
  `agents/game-systems-alignment-review` after PR #35 commit `17becd4`;
  preserve UI-FIX-1's historical Home Condition/Hub roster contract while
  retaining SYSTEMS-ALIGN's Diary/Activities, Production privacy, event,
  combat-design and world-schema work.
- **Conflict resolution:** README and checkpoint text combine both verified
  slices; `HandlerCommsPanel` keeps the Diary/Activities switch plus UI-FIX
  surface markers; the gameplay fingerprint exclusion list retains both
  SYSTEMS-ALIGN presentation fields and UI-FIX terminal fields.
- **Verification (2026-12-12):** changed-set verifier passed for **42 merged
  files** including unstaged/staged whitespace, Copilot customization syntax,
  verifier tests, the full server suite, the **10/10** UI surface guard at
  390/1280 px and the web production build. The incoming Playwright dependency
  was restored with `npm ci`; no package versions or lock data were changed
  beyond the already merged main dependency update.
- **Next action:** add the COMBAT-ATTACK-1A correction to the same PR.

### SYSTEMS-ALIGN - Final verification and handoff (2026-12-11)

- **Status:** Implemented and fully verified locally on 2026-12-11. At that
  checkpoint COMBAT-ATTACK-1 remained proposal-only; the 2026-12-12
  COMBAT-ATTACK-1A clarification and implementation above supersede that
  single limitation.
- **Bounded scope:** run the full server/web/verifier checks, finish the
  documentation evidence, record the pre-existing package advisory and visual
  validation, and stop without commit/push/deployment.
- **Implemented:** ALIGN-0 authoritative documentation reconciliation;
  OPS-SYS-1 durable-Production/diagnostic/player-projection boundary;
  EVENT-SYS-1 presentation classes, stable Activity/Events projection, shared
  recipient truth and terminal robot receipt; UI-EVENTS-1 coordinated Diary and
  Activities/Events; COMBAT-ATTACK-0 design gate; and WORLD-SCHEMA-1 explicit
  map/zone/location metadata.
- **Verification (2026-12-11):** final `afk-invariant-reviewer` verdict
  **PASS**; `node tools\copilot\verify-change-set.mjs` passed unstaged/staged
  whitespace, the full server suite and web production build. The complete web
  runner passed **90/99 with 9 expected skips, 0 failed**. All 12/12
  eight-hour gameplay hashes and five narration compatibility fingerprints
  remained unchanged. Populated 1280px and CDP-emulated 390x844 screenshots
  rendered; mobile measured `innerWidth=scrollWidth=390`. Thirteen changed
  Markdown files had no broken relative links, and `git diff --check` passed.
- **Limitations:** At this historical checkpoint, COMBAT-ATTACK-1 was not
  implemented. S6-4b still blocks multi-world/population expansion. The
  original slice was committed and opened as PR #35; the later main sync and
  COMBAT-ATTACK-1A correction are recorded above. No migration, deployment,
  Production query or service restart occurred. Restore emitted a pre-existing
  Microsoft.Bcl.Cryptography 10.0.2 advisory `GHSA-jhxf-6qff-p2jg`; no
  dependency version was changed.
- **Next action:** designer review of the implemented alignment and, only as a
  separate operator/product decision, review deployment of prior FIX-1b work.
  Value-varying robot attacks, stronger robots and per-robot loot remain
  separately gated.

### WORLD-SCHEMA-1 - Map, zone and location contract (2026-12-11)

- **Status:** Implemented and focused verification complete. No map expansion
  occurred.
- **Bounded scope:** distinguish world/map/zone/location, map the current
  five-location graph without widening exact shared-location eligibility, and
  identify validated data boundaries for future routes/content. No second map,
  new route, content, admission, rules or population change.
- **Frozen:** one active two-Raider world, current route graph, exact
  co-location, S6-4b as the multi-world prerequisite, and current rules.
- **Implemented:** added `RaidProjection.MapId`, `ZoneId`, `ZoneName` and
  `ExactLocation` while preserving the legacy zone-name field; mapped current
  stable lore IDs (`damp_battlegrounds`, `arc_ruins`, `stella`); added
  [WORLD_MAP_SCHEMA.md](WORLD_MAP_SCHEMA.md) for the current graph, migration,
  exact-location rule and S6-4b expansion gate.
- **Verification (2026-12-11):** focused projection/co-presence tests passed
  **2/2** and the Vue production build passed. No route, timing, condition,
  admission, content or rules behavior changed.
- **Next action:** final changed-set verification.

### COMBAT-ATTACK-0 - Seeded robot attack profile design (2026-12-11)

- **Status:** Design and review gate complete; superseded on 2026-12-12 by the
  approved fixed-equivalent COMBAT-ATTACK-1A implementation.
- **Bounded scope:** define deterministic named attack profiles, committed event
  receipts, stable replay keys, shield-to-Condition pipeline, data schema,
  one-lever balance arms and stop conditions. No runtime catalog, damage,
  timing, rules-version or combat implementation is authorized.
- **Frozen:** outgoing weapon-only damage, current fixed incoming profiles,
  exact shared participation, one active world and the no-AI/model authority
  rule for combat selection.
- **Implemented:** [COMBAT_ATTACK_PROFILES.md](COMBAT_ATTACK_PROFILES.md)
  records the stable-selection key, profile schema, incoming pipeline,
  fixed-equivalent parity arm, one-lever balance arms, replay matrix, versioning
  and stronger-robot separation.
- **Verification (2026-12-11):** relevant AFK-original robot identity, copied
  lore, legal guardrails and tone guidance were inspected. No runtime content,
  catalog, damage value, timing, rules version or implementation changed.
- **Next action:** keep value-varying 1B, stronger robots and per-robot loot
  separately gated.

### UI-EVENTS-1 - Coordinated Diary and Activities/Events (2026-12-11)

- **Status:** Implemented and locally verified.
- **Bounded scope:** keep the existing five tabs and current `Now`; add a
  segmented Diary/Activities & Events surface using the new player-safe event
  projection, shared recipient facts, final-round receipt and hazard/combat
  details without changing gameplay.
- **Frozen:** rules version, event order, combat/damage/ownership, admission,
  Pacing cadence and private journal behavior.
- **Implemented:** added a Diary/Activities & Events switch inside the existing
  Diary tab; the Activities view renders shared world facts, public recipient
  counts, final-round shared damage/credit, current/private committed effects
  and current/recent authoritative events. Internal IDs stay hidden.
- **Verification (2026-12-11):** focused web tests passed **57/57** including
  session, journal, five-tab and UX guards; Vue production build passed.
  Populated long/short fixture checks at 1280px and a CDP-emulated 390x844
  viewport rendered without horizontal overflow (`innerWidth=scrollWidth=390`).
- **Next action:** robot attack-profile design is separate and remains
  unimplemented.

### EVENT-SYS-1 - Authoritative event and activity contract (2026-12-11)

- **Status:** Implemented and focused verification complete.
- **Bounded scope:** classify committed events for Diary/Activities/Details,
  complete terminal combat/event receipts, define shared result truth, pin the
  one final opportunity materialization point, preserve exact same-location
  participation, and keep all gameplay/RNG/ownership/settlement outcomes
  byte-identical.
- **Frozen:** rules version
  `desperanza-bal-4-arm3-econ3b-v1`, current fixed robot incoming damage,
  weapon-only outgoing damage, finite rewards, no PvP/theft, and one active
  two-Raider world.
- **Implemented:** added `Ambient`/`Activity`/`SharedEvent`/`Outcome`/`Details`
  presentation classes and a player-safe `ActivityEvents` projection; the
  finite pre-resolution rows are now explicitly reservation-only and cannot
  be granted before the one close-time final materialization; terminal robot
  receipts retain per-round contribution, remaining HP and retaliation;
  search/robot views expose recipient identity and count without another
  Raider's private item names/value.
- **Verification (2026-12-11):** the selected event/pacing/simulation suite
  passed **100/101** before deterministic recipient ordering was corrected;
  the corrected shared-result, slot-materialization, activity-projection and
  final-round cases then passed **4/4**. No gameplay outcome, ownership or rules
  change occurred. NuGet advisory GHSA-jhxf-6qff-p2jg remains pre-existing.
- **Next action:** UI-EVENTS-1 consumes the verified projection.

### OPS-SYS-1 - Production projection and persistence boundary (2026-12-11)

- **Status:** Implemented and focused verification complete.
- **Bounded scope:** require durable persistence for enabled Production
  gameplay; remove development diagnostic/catalog/model data from player
  Production routes; keep operator/Development access explicit; add focused
  hosting and projection tests without changing gameplay.
- **Frozen:** rules version
  `desperanza-bal-4-arm3-econ3b-v1`, one server timeline, ownership,
  settlement, Signal, combat, and admission behavior.
- **Implemented:** Production gameplay now fails startup without durable
  `AfkRaidersSql`; `/api/dev/status` and `/api/dev/catalog` are restricted to
  Development/LiveTesting; normal clients use authenticated
  `/api/gameplay/status`; Production handler/comms transport omits technical
  journal data, internal source/instance identifiers and raw hidden modifier
  text while Development diagnostics remain available.
- **Verification (2026-12-11):** hosting/OIDC/Diary focused coverage passed
  **89/89 before two projection assertions were corrected**, then both
  corrected tests passed **2/2**; client session routing passed **22/22**.
  A pre-existing NuGet warning reports Microsoft.Bcl.Cryptography 10.0.2
  advisory GHSA-jhxf-6qff-p2jg. No gameplay/rules behavior changed.
- **Next action:** EVENT-SYS-1 owns the separate authoritative event contract.

### ALIGN-0 - Systems contract reconciliation (2026-12-11)

- **Status:** Complete. The bounded read-only systems preflight returned
  **CONDITIONAL** and identified no duplicate ownership, false participant, or
  settlement evidence. Conditions were presentation/event granularity,
  materialization terminology, public projection boundaries, and Production
  persistence/diagnostic exposure.
- **Bounded scope:** establish a canonical event/Diary/Activities/combat/shared
  world contract; reconcile stale G6/S6/manual-control status; document the
  exact-location, weapon-only, and future seeded robot-attack decisions; do not
  change gameplay or rules.
- **Decision authority (systems alignment, 2026-12-11; clarified 2026-12-12):** use coordinated
  ambient Diary and authoritative Activities/Events streams; keep material
  outcome summaries in Diary only when linked to committed facts; retain
  weapon-only outgoing damage; preserve exact same-location participation now;
  and implement deterministic per-robot attack identity as the fixed-equivalent
  1A slice at unchanged raw values. The clarification authorizes 1A; any
  value-varying 1B remains a separate balance/rules slice.
- **Prerequisites/frozen behavior:** rules version
  `desperanza-bal-4-arm3-econ3b-v1`; one authoritative timeline; one shared
  robot/opportunity state; actual co-present Raiders; unique ownership;
  once-only settlement; autonomous economy and no Handler economy controls.
- **Implemented:** added [SYSTEMS_CONTRACT.md](SYSTEMS_CONTRACT.md), reconciled
  the authority/current-status language across the START-HERE, brief, game
  design, progress ledger, README, AI/story/world proposals, SYS-1 and UX-2,
  and corrected historical G6/S6 and manual-economy claims.
- **Verification (2026-12-11):** changed Markdown links resolved across 11
  files and `git diff --check` passed. No gameplay or rules behavior changed.
- **Next action:** OPS-SYS-1 is the separate Production hardening gate.

### UI-FIX-1 - Home truth and UI parity guard (2026-12-11)

- **Status:** Implementation and full local verification complete. The final
  `afk-invariant-reviewer` verdict is **PASS WITH CAVEATS — Low only**; the
  only caveat is the separately blocked authenticated live check. The
  read-only preflight
  `afk-invariant-reviewer` verdict is **CONDITIONAL**; the required conditions
  are adopted below before presentation implementation.
- **Bounded scope:** fix D-1 historical Home Condition, D-2 Home Hub presence,
  B-1 nested Diary settlement bullets, and pull UI-FIX-6 forward as a
  versioned manifest/seeded-fixture/390 px + 1280 px Playwright guard wired into
  `verify-change-set`. Produce the requested before/after, local, and read-only
  deployed evidence. No LOST L-1...L-11 restoration, UI-FIX-2...UI-FIX-5
  expansion, commit, push, migration, deployment, service restart or
  Production mutation is authorized.
- **Prerequisites:** FIX-1 and FIX-1b are merged to `origin/main`; the working
  branch was rebased to the merge and the worktree was clean. UI-AUDIT-1
  supplies the D-1/D-2/B-1 evidence and reviewed option 2: historical Home
  Condition, never current or recovered Condition.
- **Frozen behavior:** no server gameplay, rules, RNG, timing, ownership,
  settlement, economy, Signal, narration or persistence behavior changes.
  Rules version remains `desperanza-bal-4-arm3-econ3b-v1`; the same-machine
  gameplay parity hash is expected to remain
  `7048D6B5E826FDB8C87160053913C902643F947A0A3A53F728BAB25A434BCB98`.
- **Preflight conditions:** D-1 terminal Condition/max are copied into the
  existing durable `ReturnSummaryView` inside settlement because a completed
  raid projection can disappear; legacy summaries without values fail closed
  rather than defaulting to 40/40. D-2 mirrors FIX-1: Home uses only
  `hubResidents` and excludes the owner, while in-raid presence retains
  co-presence/transit filtering and callsigns only.
- **Decision interpretation:** an actual full-condition extraction must not
  display the forbidden `40/40`; it will be labelled historically as
  `Last raid: Extracted` rather than synthesizing a current full meter. KO
  remains `Last raid: Knocked out`; other terminal values remain exact
  `Last raid: <condition>/<max>`. There are no unresolved gameplay choices.
- **Implemented:** Home Condition is a persisted terminal projection rather
  than the completed raid's live state; Home presence uses only current
  `hubResidents`, in-raid presence uses actual co-present players, Home stops
  completed-raid live transport, and nested Diary settlement bullets no longer
  inherit the outer Diary grid. A 64-entry versioned manifest, seed-101 Home/raid
  fixture, 390 px/1280 px Playwright guard and change-set/CI wiring cover the
  reviewable surfaces.
- **Verification (2026-12-11):** server **806/806 in 18m32s**; web **91 passed,
  9 expected skips** plus production build; Playwright **10/10** with 5 tests
  at each width; verifier/tooling **9/9**. The changed-set verifier passed 41
  files including whitespace, full server, UI guard and web build. Before and
  after parity are byte-identical at 53,575 bytes and SHA-256
  `7048D6B5E826FDB8C87160053913C902643F947A0A3A53F728BAB25A434BCB98`.
- **Limitations:** The Production app passed a cache-disabled 390 px hard
  reload at the expected rules version, but `/api/auth/session` was anonymous,
  so Records, a real return and the Hub roster could not be observed. No
  login, mutation, deployment or restart occurred; no stale-client-only
  Records blank was observed.
- **Next action:** stop at the authenticated live/deploy handoff; the final
  read-only review verdict is recorded above and there is no remaining local
  implementation.

### FIX-1b - Orphaned visit recovery (2026-12-11)

- **Status:** Implementation and full local verification complete. The final
  read-only invariant review verdict is **PASS**. The preflight verdict was
  **CONDITIONAL**, with no unresolved gameplay choice after the designer approved
  the exact `complete as-is` recovery rule from FIX-1: a visit whose current
  marker is started but not completed and has no remaining persisted errands
  is completed without replaying any purchase, sale, balance, item, Signal,
  stock or RNG action.
- **Bounded scope:** make visit start, plan and errand-queue writes atomic;
  recover exact orphan shapes after restored errands are rebuilt; persist one
  owner-private Details fact; log a watchdog warning; add crash/restart and
  no-op-state regression coverage; prepare read-only live before/after and
  operator deployment evidence. Normal admission eligibility and the
  30-second pulse remain unchanged.
- **Prerequisites/frozen behavior:** FIX-1 is verified locally at rules version
  `desperanza-bal-4-arm3-econ3b-v1` with gameplay parity hash
  `7048D6B5E826FDB8C87160053913C902643F947A0A3A53F728BAB25A434BCB98` and
  unchanged narration fingerprints. S6-4/S6-5 durable state and private
  journals supply the recovery surfaces.
- **Preflight conditions:** orphan detection must include both
  `PendingErrands` and `RestoredPendingErrands`; recovery must not run the
  planner, economy commits, narrator or gameplay RNG; the persisted fact must
  remain outside the visible Diary; and the recovery write must be atomic and
  idempotent.
- **Stop conditions:** no Production query/write, schema migration, commit,
  push, deployment, service restart, Handler economy control, rules-version
  change or normal-run parity/fingerprint change.
- **Implemented:** the scheduler-only preparation path now owns one
  transaction for visit start, plan, queue and immediate commits. Startup first
  restores valid persisted errands, then completes only the exact empty-queue
  orphan shape and writes one owner-private `Details` fact. The client excludes
  that fact from Diary and unread state.
- **Verification (2026-12-11):** focused recovery **15/15** plus the
  Details-tier guard; SQL integration/crash **77/77 in 59s** on disposable
  LocalDB across every `SqlCommitPhase`; full server **805/805** in
  **16m23s** runner time (**16m32.134s** wall); web **88 passed, 9 expected
  skips, 0 failed** plus
  production build. The normal eight-seed/24h/four-policy report remains
  53,575 bytes at
  `7048D6B5E826FDB8C87160053913C902643F947A0A3A53F728BAB25A434BCB98`;
  all five narration compatibility fingerprints passed unchanged, and the
  changed-set verifier passed 13-file whitespace, full server and web-build
  checks.
- **Limitations:** Production was neither queried nor changed. The report's
  live row delta is a non-Production, shape-equivalent read-only LocalDB replay;
  its exact operator query is supplied for the deployment window. No separate
  repair script is needed.
- **Next action:** no implementation remains. Stop at the documented
  deploy/verify handoff; deployment and any target-environment query require a
  separate operator decision and explicit read-only authorization.

### UI-AUDIT-1 - UI regression inventory (2026-12-11)

- **Status:** Documents-only audit complete and stopped before implementation.
  `afk-invariant-reviewer` returned **PASS WITH CAVEATS**. No commit, push,
  deployment, service restart or code/style/config/test edit occurred.
- **Bounded scope:** compare the last `main` commit before UX-1
  (`4bad3667c29dcaf0bdaf09975d43c7348fccced4`) with committed `main`
  (`acdf7fbb268c9551108d745715856d9e493b77ca`) at 390 px and 1280 px. Inventory
  Home, in-raid, shared-world, Handler, Diary, Raider, Gear, Records,
  settlement, account/sign-in and help surfaces.
- **Isolation:** both revisions were run from detached worktrees against the
  same seed-101, 48-hour coordinator-generated world. The current in-raid
  snapshot had two co-located actual Raiders, two Backpack items, completed
  raids, one prior KO, Stash items, Credits and Handler history. FIX-1's
  uncommitted files were not read as the main build and were not edited.
- **Results:** no populated current-main desktop/mobile gap or horizontal
  overflow was reproduced; Records is non-empty at both 390 px and 1280 px.
  The dominant regression is data loss from the UX-3 component split: Home
  uses stale terminal raid state for Condition and Nearby Raiders;
  Hub/shared world, trader/preparation detail, appraisal, settlement depth and
  dense records remain in the API but are no longer mounted. One responsive
  BROKEN case is confirmed: nested settlement bullets in the 390 px Diary
  inherit the outer Diary-row grid. UX-2-forbidden IDs, hidden modifiers and
  probabilities were correctly omitted.
- **Evidence:** 54 screenshots archived in
  [PR #55](https://github.com/DanJ210/AFK-Raiders-Online/pull/55), with the
  original binaries in the
  [pre-deletion `55654c6` evidence tree](https://github.com/DanJ210/AFK-Raiders-Online/tree/55654c630bcff73decc2e70420549291e9dfec92/docs/screenshots/ui-audit-1),
  the full inventory/classification/root-cause/fix plan in
  [UI-AUDIT-1-report.md](UI-AUDIT-1-report.md), and clean BASELINE/main
  coordinator fact parity. REST payloads were verified; a real deployed
  SignalR/reconnect check remains a live-only follow-up. Documentation
  whitespace and all 54 links passed, and the changed-set web build passed.
  The verifier's server phase was environment-blocked by a pre-existing
  parallel `testhost` holding the test DLL, with no server-test failure result.
- **Fix planning:** `UI-FIX-1` is state-qualified Home/shared presence;
  `UI-FIX-2` is shared-world facts; later slices restore Gear/Stash,
  settlement/Records and Diary/thread evidence, including the mobile nested
  list fix. UI-FIX-1 is blocked on an explicit Home Condition semantic
  decision; slices touching `App.vue`, Hub, Now, Diary or encounters are
  marked as conflicting with the active FIX-1.
- **Next action:** retain the report's live-check limitations and invariant
  review caveats, then schedule UI-FIX-1 only after FIX-1's overlapping
  state/presentation work is stable and the Home Condition semantics are
  selected.

### FIX-1 - Stuck gate, Hub life and encounter time (2026-12-11)

- **Status:** Implementation verified locally for the frozen scope on
  2026-12-11. Investigation reproduced the
  live admission blocker; implementation was limited to recovery/presentation
  work that preserves gameplay. No commit, push, migration, deployment or
  service restart is authorized. PR #31 review remediation is verified locally:
  idle Hub/Gate pools exceed the 30-entry recency window, traveling Raiders no
  longer count as co-present in server/AI/web projections, and FIX-1's public
  reports use synthetic evidence instead of account-linked state.
- **Bounded scope:** keep the Raider out of an unexplained gate wait, replace
  Now-paraphrase quiet filler, restore truthful Hub/shared presence, make the
  Now strip phase/progress/time-aware, and display existing combat rounds over
  server time. Combat HP/round rules and admission outcomes remain frozen.
- **Reproduction:** a synthetic durable state has a started home visit whose
  completion marker lags one visit and whose persisted errand queue is empty.
  The reproduction leaves repair, purchase, staging and readiness stops absent.
  Because the normal preparation repair path only acts when errands already
  exist, admission remains blocked after restart. Account-linked production
  evidence is retained only in a private incident record.
- **Frozen:** all gameplay/rules, ownership, settlement, the one-active-world
  cap, admission cadence, trader stock, Temptrest, once-per-raid wear, no
  PvP/theft, rules version `desperanza-bal-4-arm3-econ3b-v1` and byte-identical
  parity. The before hash is
  `7048D6B5E826FDB8C87160053913C902643F947A0A3A53F728BAB25A434BCB98`.
- **Stop condition:** repairing the already-started live economy plan could
  repeat or resume sale/repair/purchase/stage effects and can change deploy
  timing/outcomes. That recovery choice is explicitly **GAMEPLAY-gated** and
  was reported for approval rather than applied under FIX-1's frozen parity
  contract. The separate FIX-1b entry at the top resolves that gate with the
  designer's completed-as-is rule. Scheduler resilience and warning-only
  watchdog work do not force admission or mutate an economy plan.
- **Implemented:** warning-only 30-minute watchdog; clock retry after tick
  failure; durable quiet-pacing recency and 6-10 minute cadence; 96 Hub/Gate
  lines plus in-raid/recovery pools; actual Hub and stationary same-location
  callsigns; moving Now progress/elapsed time and committed encounter bars.
- **Verification (2026-12-11):** server **792/792** in **19m03s** (flagged
  over ten minutes); web **86 passed, 9 expected skips** plus production
  build; changed-set verifier passed. Before/after parity reports are
  byte-identical at
  `7048D6B5E826FDB8C87160053913C902643F947A0A3A53F728BAB25A434BCB98`;
  narration compatibility fingerprints are unchanged. SQL integration was
  discovered at 65 tests but not executed because no SQL listener/connection
  or Docker daemon was available. Review remediation focused server tests passed
  **51/51** for pacing/projection and **88/88** for narration/prompt coverage;
  the focused web guard passed **10/10**. The changed-set verifier then passed
  unstaged/staged whitespace, the full applicable server suite and the web
  production build.
- **Invariant review:** final verdict **CONDITIONAL**, with no code or invariant
  blocker after remediation. At the end of the original FIX-1 slice the only
  remaining condition was designer approval for the live orphan's GAMEPLAY
  recovery choice. That approval is recorded in FIX-1b; no Production row was
  changed.
- **Next action:** follow the completed FIX-1b implementation/review and
  operator handoff in `FIX-1-report.md`; deployment is not authorized and
  requires a separate decision.

### COPILOT-1 - CLI workflow customizations (2026-12-10)

- **Status:** Verified for the repository-tooling scope on 2026-12-10.
  This non-game tooling work does not supersede the active UX-3 product slice.
- **Bounded scope:** add a reusable AFK slice skill, a read-only invariant
  review agent, a change-sensitive verification script and release hook, plus
  concise prompt/programmatic workflow guidance.
- **Prerequisites verified:** the repository currently has project-wide Copilot
  instructions but no project skills, custom agents or hooks. UX-3's
  in-progress source and web changes are unrelated and will not be edited.
- **Frozen:** gameplay, rules, narration, persistence, infrastructure,
  deployment state and the active UX-3 checkpoint.
- **Unresolved decisions:** none; tooling is limited to local repository
  customization and validation guidance.
- **Implemented files:** `.github/skills/afk-slice/SKILL.md`,
  `.github/agents/afk-invariant-reviewer.agent.md`,
  `.github/hooks/release-quality-gates.json`, `tools/copilot/` verifier and
  focused tests, plus the workflow/index links and project instructions.
- **Verification:** the focused verifier tests passed **8/8**; hook JSON and
  customization frontmatter passed; the no-op, `git commit` and `gh pr create`
  hook paths returned valid default/guard JSON; the fast verifier passed all
  **6** selected checks, including server/test-project compilation, the web
  production build, tooling syntax/tests and both whitespace checks.
- **Limitations:** COPILOT-1 changes no server gameplay or web behavior. The
  unrelated in-progress UX-3 full server test run remained in the test host
  beyond ten minutes and was stopped without a test failure result; its
  application-level completion remains part of UX-3, not this tooling scope.
- **Next action:** reload skills and restart Copilot CLI so the new agent and
  hook are active. Start the next product slice from the current authoritative
  Agent handoff checkpoint; this tooling entry does not prescribe UX-3 work.

### UX-3 - Core comprehension (2026-12-10)

- **Status:** Implemented on PR #27 and in review-remediation; no deployment
  occurred.
- **Bounded scope:** restore committed loot and shared-outcome rows to the
  visible Diary, then add presentation-only top-bar, Now, in-raid loadout,
  Handler availability, Diary category/result and help projections to the
  existing five-tab console. Build the supplied 390 px / desktop visual basics
  and stop for designer review.
- **Prerequisites verified:** UX-1b is the active Diary pacing baseline,
  UX-2 supplies the frozen information design, and VOICE-1/2 supply
  first-person authored copy plus the 12 Extraction and 12 Knocked-out
  settlement lines. Existing raid, journal, equipment, Signal, action-receipt
  and settlement data cover every requested projection.
- **Frozen:** gameplay, RNG, settlement, Signal costs, ownership, rules version
  `desperanza-bal-4-arm3-econ3b-v1` and the same-machine parity baseline
  `fe9c19c439ae95b4ae3bec8568acceea78d01257b2fce3117055b89670f57fcb`.
  Weapon wear remains once per raid. All new DTOs are read-only projections
  of committed state; no cooldown or other simulation state is added.
- **Unresolved decisions:** none under the supplied designer rulings. If a
  requested surface proves to require unavailable settlement or simulation
  state, omit it explicitly as a data gap rather than inventing state.
- **Implemented:** result-bearing searches and shared outcomes now merge into
  visible Diary rows ahead of starts/filler; the pinned top bar, labeled `Now`
  strip, in-raid loadout, Handler availability/action receipts, Diary category
  marks/sync states and inline settlement cards are wired to committed state.
  Old journal rows derive display categories and the latest result is
  reattached on reconnect.
- **Verification (2026-12-10):** seed-101 now measures **651** rows/day,
  **27.08/hour**, **105 s** median gap, **13.69%** sub-45-second gaps,
  **345 s** active-raid silence, **6** personality rows/day and zero
  standalone `Arrived` rows. Filler fell 178 to 59/day with zero repeats in the
  previous 50 and zero back-to-back filler; search outcomes rose 6 to 58 and
  encounter outcomes 0 to 49. Full server evidence passed **775/775**; the
  final presentation-routing recheck passed **48/48**. Web passed **79** with
  9 expected skips plus production build. After final PR review remediation,
  the full server suite passed **780/780**, web passed **86** with 9 expected
  skips and verifier tests passed 8/8. PR #27 CI SQL passed 65/65. Clean `HEAD` and UX-3 parity reports
  are byte-identical at
  `7048D6B5E826FDB8C87160053913C902643F947A0A3A53F728BAB25A434BCB98`.
  Narration fingerprints are unchanged. Browser checks at 360/390 px had no
  overflow, sub-44 px targets or forbidden player-DOM terms. `git diff --check`
  passed. The local SQL rerun remains environment-blocked because no
  `AFK_SQL_INTEGRATION_CONNECTION` or local listener is available.
  PR #29 follow-up remediation passed the changed-set verifier and its full
  server suite after compact robot/cargo text, durable owner-allocation replay
  and page-local Comms sanitization were added.
- **PR remediation:** the ten original Copilot review threads were addressed: receipt
  session isolation/stale-write guards, exhausted filler reuse, settlement
  highlight/delta truth, robot-cargo consolidation, Pocket restoration,
  mobile Diary scrolling, verifier commit-form parsing and deleted-file
  validation. Final invariant follow-up also owner-filtered Search/Encounter
  cargo, factors and completed threads, and closed runtime/live-start 401
  cleanup races. The final frozen-contract correction keeps internal
  simulation/narration projections byte-identical and applies owner filtering
  only to outward handler, session, raid, journal and paged-Comms copies. The
  focused frozen/pacing/simulation selection now passes **149/149**, with
  identity/hosting/private-journal coverage passing **65/65**. The latter two
  verifier findings were already fixed in merged `c85abf4`.
  The PR #29 follow-up adds hidden, payload-compatible owner-allocation
  metadata with legacy SQL payload decoding; metadata-only updates retain the
  original journal sequence. Transport projection now preserves compact
  robot/cargo outcomes and asides, falls back to durable private allocation
  rows for missing technical groups, and sanitizes only the requested Comms
  page. Normal incremental pages do not read the full journal or construct a
  Handler snapshot; reset pages still do. Focused parity/review selection
  passed **17/17**, with the related privacy/reconnect selection passing
  **5/5**, and `node tools\copilot\verify-change-set.mjs` passed the full
  changed-set checks. No commit, push, thread resolution or deployment occurred.
- **Next action:** rerun PR #27 checks after pushing review remediation, resolve
  the ten threads, and designer reviews [UX-3-report.md](UX-3-report.md), including
  low individual clock hours, the repeat-rate trade-off, state captures and
  data/SQL gaps. For PR #29, push the follow-up and resolve its three addressed
  threads after remote checks pass.

### UX-1b - Diary rhythm tuning (2026-12-09)

- **Status:** Implemented on PR #22; review remediation complete on the
  restacked top layer. No further commit or push is pending.
- **Bounded scope:** retune the presentation-only diary scheduler toward a
  25-35 entries/hour trickle, three priority tiers, 45-second burst merging,
  4-minute raid silence fill, redundant-arrival and routine-personality
  suppression, and removal of IDs from visible diary text. Investigate the
  three failing OIDC issuer/callback tests without changing auth behavior unless
  the failure is proven test-only.
- **Prerequisites verified:** UX-1 and VOICE-2 supply the current routed
  private-journal Diary, presentation-only pacing state and first-person text
  renderer. The OIDC failures are pre-existing and scoped to the test callback
  path until the investigation establishes otherwise.
- **Frozen:** gameplay, RNG streams, settlement, ownership, rules version
  `desperanza-bal-4-arm3-econ3b-v1` and same-machine parity baseline
  `fe9c19c439ae95b4ae3bec8568acceea78d01257b2fce3117055b89670f57fcb`.
  No narration text is intended to change except presentation-removal of IDs;
  fingerprint impact will be recorded if any authored catalog text moves.
- **Unresolved decisions:** none. If a target requires gameplay changes, or OIDC
  investigation reveals a production sign-in defect requiring auth changes,
  work stops and is reported before that scope expands.
- **Verification:** the matched seed-101 run moved from 44.46 to 31.33 visible
  entries/hour, 15 s to 120 s median gap, 58.26% to 12.77% sub-45-second
  gaps, 300 s to 240 s active-raid max silence and 625 s to 340 s idle-home max
  silence. Exact UX-1b priority share is 24.04%; `Arrived` diary rows are zero
  and `PersonalityChanged` is capped at six/day. Same-machine parity before and
  after is byte-identical at `fe9c19c439ae95b4ae3bec8568acceea78d01257b2fce3117055b89670f57fcb`.
  Review-focused pacing/OIDC/frozen selection passed **76/76**, all OIDC passed
  37/37, frozen outcome and narration passed 13/13, web passed 78/78 plus build,
  SQL passed 65/65 and the full server suite passed **764/764**.
  `git diff --check` passed.
  See [UX-1b-report.md](UX-1b-report.md) for the gap histogram, hourly counts,
  lanes, OIDC root cause and test-only fix.
- **OIDC result:** the failures were in the fake provider: `AadIssuerValidator`
  independently attempted live Microsoft discovery while the OIDC test option
  used a static manager. The test factory now injects a static base
  configuration manager into that validator; production auth code is unchanged.
- **Next action:** reviewer rechecks PR #22's seven remediated threads and the
  updated [UX-1b-report.md](UX-1b-report.md); no new stack layer is started.

### VOICE-2 - Exposure-ranked comedy and restored punchlines (2026-12-09)

- **Status:** Implemented on [PR #21](https://github.com/DanJ210/AFK-Raiders-Online/pull/21);
  the review-remediation commit is prepared on the same branch.
- **Bounded scope:** rank active player-visible templates with the existing
  24-hour seed-101 measurement, rewrite the 40 highest-exposure templates and
  all remaining first-person/system-word guardrail failures, restore dropped
  punchlines in VOICE-1 rewrites, keep economy receipts factual plus funny,
  retire per-round combat reports, and produce the VOICE-2 comparison/sample
  report.
- **Prerequisites verified:** VOICE-1 is the merged authored-text baseline and
  supplies the voice guide, active catalogs and narration fingerprints. UX-1
  remains the presentation-only routing/pacing source. The gameplay parity
  SHA-256 is frozen at
  `7048D6B5E826FDB8C87160053913C902643F947A0A3A53F728BAB25A434BCB98`;
  narration fingerprints may change with old/new values recorded in the
  report.
- **Frozen:** gameplay, RNG, settlement, ownership, timing, pacing, routing,
  rules version `desperanza-bal-4-arm3-econ3b-v1` and the gameplay parity hash.
  Template selection remains on presentation streams only.
- **Unresolved decisions:** none. A line that cannot be made non-technical
  without inventing data will be listed in the report rather than guessed.
- **Verification:** the seed-101 24-hour audit rendered **1,067** entries with
  **0** first-person, forbidden-term or 25-word violations; previous-30 exact
  repetition was 3.84%. All 12 frozen 8-hour outcome fixtures passed. The
  Linux/.NET 11 parity report was `fe9c…fcb` for both an isolated clean `HEAD`
  worktree and VOICE-2, byte-identical by `cmp`. Focused narration/pacing/content
  tests passed **71/71**, web passed **78/78** plus the production build and SQL
  Server 2022 passed **65/65**. After PR #21 review remediation, the focused
  guardrail/frozen suite passed **86/86** and the full server run passed **752/755**;
  only the three pre-existing Linux Microsoft-issuer OIDC cases failed with
  `400 BadRequest` instead of redirect. Final narration fingerprints and the
  old/new tables are in [VOICE-2-report.md](VOICE-2-report.md);
  `git diff --check` passed.
- **Limitations:** the published cross-machine gameplay hash
  `7048D6B5E826FDB8C87160053913C902643F947A0A3A53F728BAB25A434BCB98`
  is not reproducible on this Linux host, so this slice records the
  byte-identical same-machine `fe9c…fcb` proof. The default-off production aside
  pool was not in the active seed-101 selection path.
- **Next action:** designer reviews the report's exposure table, top 40,
  30-minute sample, restored punchlines and the five resolved review findings.

### VOICE-1 - Diary voice guide and template rewrite (2026-12-09)

- **Status:** Implemented locally and stopped for designer review. No commit or
  push is part of this slice.
- **Bounded scope:** author the diary voice guide; inventory, score and rewrite
  player-visible authored diary/Comms templates; add Handler nudge and
  extraction/knockout summary variants; add template guardrail tests; reconcile
  the approved UX-2 first-person/no-prefix/inline-summary rulings; write the
  VOICE-1 report and update the documentation index.
- **Prerequisites verified:** UX-1 is merged and retains the three-tier diary
  router, unified newest-first feed and presentation-only selection governor.
  UX-2 is the current information-design baseline. The frozen gameplay
  SHA-256 is produced by
  `BalanceMeasurementTests.WriteS61ParityReportWhenRequested` from aggregate
  stats, settlement telemetry and nudge outcomes; it does not include narration,
  journal text, selected lines or AI/presentation fields. The narration-only
  SHA-256 is separately produced by
  `NarrationCompatibilityTests.EachBalanceArmHasAStableCompatibilityFingerprint`,
  which intentionally hashes authored text.
- **Frozen:** gameplay rules and outcomes, RNG streams, rules version
  `desperanza-bal-4-arm3-econ3b-v1`, ownership, settlement, timing, persistence
  and the gameplay-outcome parity SHA
  `7048D6B5E826FDB8C87160053913C902643F947A0A3A53F728BAB25A434BCB98`.
  Template selection remains on the existing presentation-only stream.
- **Designer authorization:** narration compatibility fingerprints may change
  only as one final, dedicated, commit-ready update after all text work, with
  old/new values and the reason “VOICE-1 authored text rewrite” recorded in the
  report. Any movement in the gameplay-outcome hash is a stop condition.
- **Verification:** final audit inventories **684** player-visible entries with
  no post-pass score at or below 4/8; the full Release server suite passed
  **752/752**, web passed **69 with 9 expected skips** plus production build,
  and disposable SQL Server 2022 passed **65/65**. The 12 frozen 8h outcome
  fixtures and all five narration compatibility assertions passed. The final
  eight-seed/four-policy gameplay report SHA is exactly
  `7048D6B5E826FDB8C87160053913C902643F947A0A3A53F728BAB25A434BCB98`.
  UX-1 pacing outcomes/event logs remain identical; the new prose increased
  measured visible entries from 903 to 1,037/day and improved prior-50 exact
  repetition from 51.31% to 25.28%, with prior-30 repetition at 0.48%.
  [VOICE-1-report.md](VOICE-1-report.md) contains the complete audit, examples,
  open questions, inventory and validation evidence.
- **Next action:** designer reviews the report, pacing tradeoff and authored
  wording. Settlement `funnyLineId` wiring and any production-aside enablement
  remain separately approved follow-up work.

### UX-2 - Information design for the five-tab Handler console (2026-12-09)

- **Status:** Design complete on `ux-2-information-design`; no application
  code, gameplay, rules, persistence, API, build or deployment work is
  authorized. Stopped for designer review.
- **Bounded scope:** audit every current/received client field; define the
  player question, ordered content, wording and visual system for Handler,
  Diary, Raider, Gear and Records; specify help, privacy-safe data gaps and
  follow-up UX slices; provide 390px static mockups and captured screenshots.
- **Frozen:** gameplay, rules version, parity SHA, ledger/settlement, identity,
  ownership, extraction/KO/pocket semantics and autonomous Raider economy. The
  design may label existing committed facts but must not expose future RNG
  state, exact roll chances or hidden opponent/simulation values.
- **Prerequisite verified:** UX-1 is merged on `main` and supplies the five-tab
  structure, one Diary, pinned stats, `Now` strip and durable cursor replay.
- **Implementation boundary:** UX-2 is a design document only. Any DTO or
  content gap is proposed as presentation-only or simulation-state work; no
  gap is silently implemented in this slice.
- **Verification:** the five direct-open 390px HTML mockups render without
  horizontal overflow; all interactive help/navigation examples meet the
  44px target; palette contrast is at least 6.8:1 on the darkest panel.
  [UX-2-information-design.md](UX-2-information-design.md) contains the audit,
  screen specs, glossary, help copy, visual system, data gaps and 2-4 proposed
  follow-up slices. `git diff --check` remains the required completion check.
- **Next action:** designer answers the questions at the top of the design
  document, then separately authorizes the first implementation slice. No
  commit, push, application edit or deployment is part of this design stop.

### UX-1 - Follow the Raider redesign (2026-12-08)

- **Status:** Implemented on PR #18 and stopped for designer review;
  presentation-layer only. The merge with latest main integrates the S6-5
  durable private journal/cursor path.
- **Bounded scope:** one visible diary for the committed raid, Hub and Handler
  action streams; seeded uneven diary release cadence; event-sequence
  compression and repetition guards; pinned Raider condition/Signal/pack/credits;
  current-activity strip; Handler/Diary/Raider/Gear/Records tabs; responsive
  screenshots; 24-hour presentation measurements and a review report.
- **Prerequisites verified:** P1-P3 pacing is implemented;
  `DiaryEventRouting` owns diary/thread/details classification; the private
  visible journal now upserts by stable source ID through S6-5's durable event
  store and cursor replay.
- **Frozen:** all gameplay rules, timers, RNG streams, rewards, ownership,
  extraction/KO/pocket semantics, trader-only Temptrest, once-per-raid weapon
  wear, no PvP/theft, the rules version
  `desperanza-bal-4-arm3-econ3b-v1`, and parity SHA
  `7048D6B5E826FDB8C87160053913C902643F947A0A3A53F728BAB25A434BCB98`.
- **Open questions for designer review:** whether the five requested tab names
  are final; whether "Level / progress" remains an unavailable placeholder
  until progression is implemented; exact compression wording and whether
  "rare" presentation uses item value as a temporary proxy pending catalog
  rarity on journal events.
- **Verification (2026-12-08):** one-Raider/24h seed-101 measurement changed
  7,800 visible rows to 903, averaging 37.6/hour (24-49 per hour); priority
  share 37.1%, repetition in the prior 30 was 0%, and matched committed event,
  Hub and gameplay outputs were identical. Focused UX/frozen-outcome selection
  passed **25/25**; web **71/71** plus production build; SQL integration/crash
  **54/54**; final `git diff --check` passed.
- **Full-suite caveat:** the final Release server run passed **738/741**. The
  only failures are the three pre-existing OIDC Microsoft issuer cases returning
  `400 BadRequest` instead of redirect; no UX-1 test failed. The published
  parity SHA `7048...98` was also not reproducible in this Linux environment:
  clean `HEAD` and the UX-1 tree both generated the same byte-identical parity
  matrix/report hash `fe9c...cb` on .NET 10, while the 12 existing per-seed
  frozen gameplay outcome fixtures passed. No gameplay fixture was changed to
  hide either discrepancy.
- **Next action:** designer reviews [UX-1-report.md](UX-1-report.md), the
  responsive captures archived in
  [PR #55](https://github.com/DanJ210/AFK-Raiders-Online/pull/55) and its
  [pre-deletion `55654c6` evidence tree](https://github.com/DanJ210/AFK-Raiders-Online/tree/55654c630bcff73decc2e70420549291e9dfec92/docs/screenshots/ux1),
  the tab/level/rare-compression questions and the parity-hash environment
  discrepancy.

### NARRATOR-SPIKE - blind offline model sample (2026-12-08)

- **Status:** Locally verified and stopped uncommitted for the designer's
  deployment/run/scoring; docs and standalone evaluation tool only.
- **Decision authority:** Designer approved the AI-2 answers as
  [Designer rulings 2026-12-08](AI-2-narrator-design.md#6-designer-rulings-2026-12-08).
- **Bounded scope:** exact Foundry portal/keyless setup, six hosted candidates,
  local Phi-3.5 and template controls, Appendix A packets, a 20-entry single-
  Raider sequence, deterministic validators, blinded Markdown review and a
  separately sealed key/metrics file.
- **Prerequisites:** no deployed Foundry models exist in this repository task;
  the designer deploys and runs after the artifacts are complete. The tool
  must use sanitized offline packets and never contact game endpoints.
- **Unresolved decisions:** none for this spike. Provider availability, quota
  and live production privacy remain explicit deployment-time checks.
- **Implemented:** [NARRATOR-SPIKE-setup.md](NARRATOR-SPIKE-setup.md) records
  exact Foundry portal deployment, Global Standard, Entra `Cognitive Services
  User`, keyless token, local Phi-3.5 and cents-level run steps.
  [NarratorSpike](../tools/NarratorSpike) reads the versioned online catalogs,
  builds N01-N20 plus N20's four trait variants and S01-S20, calls only
  explicitly configured deployments, validates facts/`A.R.C.`/proper nouns/
  safety/length and writes blinded Markdown/CSV plus a sealed key with metrics.
- **Verification (2026-12-08):** Release build passed with 0 warnings/errors;
  the self-test verified 23 blind cases, 20 consecutive cases, prompt guide
  loading, all template validators and blinded output generation. No hosted
  call was made. The no-cache planning estimate was **$0.5531**.
- **Limitations / next action:** designer deploys the six named candidates,
  supplies a local Phi directory, runs the tool, scores the blind files and
  opens the sealed key only after scoring. No production integration is
  authorized.

### AI-2b - AI Narrator design (2026-12-07)

- **Status:** Designer-approved offline design baseline (2026-12-08); the
  separate NARRATOR-SPIKE artifacts are locally verified.
- **Decision authority:** AI narration is a core pillar. A hosted model
  smarter than the measured Phi-3.5 baseline should write P4-authorized
  prose; templates are immediate automatic fallback, not the product target.
- **Bounded scope:** narrator architecture, fact packets, owner-private memory,
  callbacks/running bits, anti-repetition, safety/factual validation, hosted
  model evaluation, P4-scale costs and the `NARRATOR-3` through `NARRATOR-6`
  delivery plan.
  No code, config, infrastructure, secrets, gameplay authority, rules,
  fingerprints or balance harness changes are authorized.
- **Dependencies:** P4 must define and measure the final visible Tier 1/aside
  population; S6-5 supplies the owner-private durable journal/cursor boundary.
- **Implemented:** [AI-2-narrator-design.md](AI-2-narrator-design.md) now
  defines fact packets, trait/mood voice, short/long-term S6 SQL memory,
  callback and anti-repetition lifecycles, factual/privacy/safety validation,
  asynchronous fallback, hosted normal/quality model evaluation, the P4
  400-800 unit and 1/20/200/1,000 Raider cost tables, the `NARRATOR-3` through
  `NARRATOR-6`
  delivery plan, measurements and the 20-packet blind appendix. The
  [AI-2 options document](AI-2-enrichment-options.md) preserves its existing
  architecture/cost sources but now points recommendation decisions to the
  narrator design.
- **Verification (2026-12-07):** all local Markdown links in both AI-2
  documents resolve; editor diagnostics and `git diff --check` passed.
  No model calls, prose benchmark, deployment, code, config, infrastructure,
  secret, rules, fingerprint or balance-harness change occurred.
- **Next action:** designer deploys/runs/scores the isolated NARRATOR-SPIKE.
  Do not begin NARRATOR-3 before review and the P4/S6-5 dependencies.

### UI-1 - Truthful Production enrichment and connection status (2026-12-07)

- **Status:** Locally verified; stopped uncommitted for designer review.
- **Bounded scope:** Production must not label unavailable optional AI enrichment
  as the game being offline. Development may retain detailed enrichment
  diagnostics. The existing live-connection indicator remains a separate state,
  with `Reconnecting…` during SignalR recovery and `Offline` only after the live
  connection fails or closes.
- **Prerequisites:** OPS-2 is deployed; the Production enrichment service is
  optional, and no server gameplay, rules, parity, persistence or endpoint
  behavior is in scope.
- **Implemented:** Production suppresses the optional-enrichment header badge;
  Development keeps a responsive, sanitized diagnostic label. Live state maps
  SignalR transport to `Connecting…`, `Reconnecting…`, `Connected live`,
  `Polling` and `Offline`; at-home authentication now reports polling rather
  than an artificial offline state. Event-detail enrichment explanations no
  longer describe model unavailability as the game being offline.
- **Verification (2026-12-07):** full web suite **66 passed / 9 expected skips /
  0 failed**; Vue production build and `git diff --check` passed. Isolated
  rendered checks at 1280px and 390px had no horizontal overflow with the long
  Development diagnostic, and the Production render showed no enrichment badge
  while its separate connection badge could show `Offline`.
- **Limitations / next action:** no Production deployment, commit or push was
  performed. Designer reviews the uncommitted client-only slice, including the
  existing S6-5 handoff that remains pending.

### OPS-2 - Production gameplay for the operator account only (2026-12-07)

- **PR review remediation (2026-12-07):** Restrict autonomous
  preparation/admission for denied accounts without interrupting committed raids,
  remove gameplay data from denied sessions, refresh client gate state on mode
  changes and authorization failures, and correct the copied-ID example.
  Existing S6-4 recovery remains a prerequisite; no gameplay or deployment
  decision changed. Focused verification: four autonomous gate tests, seven
  identity/gate tests, 29 frontend tests and the Vue build passed. Three
  additional Microsoft issuer cases failed during sign-in before the changed
  session assertions. CodeQL timed out; browser and live deployment verification
  were locally recorded before the approved live rollout; designer solo play is
  now verified live.
- **Status:** Approved, merged, migrated, deployed and live. The Container App
  runs `Gameplay__Mode=AllowList`; the designer's account completed solo
  gameplay successfully. The application default remains `Off`.
- **Bounded scope:** Production gameplay modes `Off`, `AllowList` and `Everyone`;
  internal-account allowlisting; signed-in self-service account-ID visibility;
  server-side enforcement on every gameplay endpoint/projection and the
  SignalR hub; identity-only invite messaging for denied accounts; smoke/docs;
  focused gate/solo-world verification.
- **Designer prerequisite:** The operator-only enablement does not depend on
  S6-5, Raider naming, the Signal split or a live S1 load test. It retains S6-3
  SQL durability, S6-4 checkpoints/ledger/recovery and the alpha reset.
- **Frozen:** Arm 3/rules/fingerprints, ECON-3b, diary pacing off, one replica,
  200-Raider cap, two-Raider maximum and no payments/Google.
- **Solo behavior checked:** admission requires no second Raider. The first
  eligible Raider creates a world and enters immediately; the second Raider is
  capacity, not a minimum. A solo world therefore can complete autonomously.
- **Verification (2026-12-07):** Release server **733/733**; SQL integration
  **54/54**; web **47 passed/9 expected skips**; focused gate **54/54**; Vue
  build passed; parity SHA remains
  `7048D6B5E826FDB8C87160053913C902643F947A0A3A53F728BAB25A434BCB98`.
- **Operator configuration:** sign in, copy **My account** from the identity
  view or authenticated `/api/auth/session`, then set
  `Gameplay__Mode=AllowList` and
  `Gameplay__AllowedAccountIds=<internal account ID>` in the Container App.
  Later set `Gameplay__Mode=Everyone` for all authenticated accounts. The
  mode/list are config/env only.
- **Restart safety:** a Container App revision restart uses S6-4 checkpoint
  recovery to finish valid committed in-flight worlds through the server-time
  boundary, then settle/close them. Production's unconfigured default is still
  `Off`; live configuration is the approved AllowList.
- **Next action:** retain the AllowList and implement S6-4b before widening
  gameplay beyond a few testers. See [OPS-2-report.md](OPS-2-report.md).

### S6-4 - Durable ledger, settlement and raid checkpoints (2026-12-07)

- **PR #14 review remediation (2026-12-07, complete):** fixed exact
  pre-admission recovery, complete world-item checkpointing, knockout custody
  classification, journal rollback, globally unique ledger identities,
  incremental pending-ledger persistence and transaction aggregate indexing.
  Scope is limited to the seven unresolved review threads; S6-3/S6-4 deployment
  gates remain unchanged. Post-review verification passed **728/728** server
  tests, **54/54** SQL integration tests, all 12 frozen gameplay fingerprints,
  EF model drift and `git diff --check`. The refreshed 500-Raider SQL sample
  completed its first material tick in **79.79 ms**, worst material tick in
  **353.50 ms**, with **0 full-table reloads** and a **3.40 ms** no-op median.
  This evidence preceded the approved merge, migration and deployment below.
- **Status:** Designer-approved, merged, migrated and deployed. OPS-2 now
  separately exposes it only to the live designer account. S6-4b remains the
  documented one-global-active-world gate for wider access.
- **Live release evidence (2026-12-07):** PR #14 merged as `fe6980e`.
  Deployment workflow run
  [47765537971](https://github.com/DanJ210/AFK-Raiders-Online/actions/runs/47765537971)
  passed the exact-artifact protected migration, temporary firewall cleanup,
  image deployment and Production HTTPS smoke. No S6-5 migration or deployment
  was performed.
- **World concurrency finding:** the SQL filtered unique index on
  `WorldCheckpoints.IsActive = 1` permits one active checkpoint for the whole
  database; the coordinator's one global `ActiveAutonomousRaidId` enforces the
  same limit in memory. A 200-Raider, four-hour Ready-Up queue probe admitted
  only 6 unique Raiders, observed one concurrent world, and left 194 waiting.
  Observed waits for admitted Raiders were 30 seconds minimum, 17 minutes
  median and 3 hours 39 minutes 30 seconds p95/maximum, repeated exactly in a
  second Release run. Follow-up measurements at 3, 10 and 200 Raiders and the
  recommended bounded-shard design are in
  [S6-4b-concurrency-options.md](S6-4b-concurrency-options.md).
- **S1 load-test gate:** the safe, synthetic-namespace operator plan is in
  [S6-4-live-S1-load-test.md](S6-4-live-S1-load-test.md). It was not run. The
  existing SQL `LoadProbe` mode is destructive and must never target the live
  database.
- **Bounded scope:** D3 append-only SQL domain transactions/ledger and
  materialized snapshots; database-unique settlement receipts; durable
  authoritative world checkpoints at admission/material transitions/terminal
  outcome/settlement; deterministic completion of committed active raids on
  restart; keyed SQL persistence with batched admission; crash injection and
  2/50/200/500 load evidence.
- **Recovery boundary:** restart advances only already-started valid worlds
  through the current server time, then settles and closes them. It does not
  synthesize future raids or replay unrelated Home errands. The void path is
  limited to missing/corrupt/unreadable checkpoints and emits an explicit
  `RestartRaidCheckpointFallback` event.
- **Exactly-once:** settlement IDs and `(raid, Raider)` receipts are unique in
  SQL. Ledger, custody/balance deltas and materialized world/Raider/inventory
  snapshots commit together. A post-commit fault now keeps the live store
  cache aligned with SQL rather than leaving stale rowversions.
- **Hot path:** SQL admission/settlement no longer loads whole aggregate
  tables. The 500-Raider first admission sample was **102.03 ms**; worst sampled
  material tick **434.43 ms**; no-op median **3.36 ms / 0 SQL commands**; every
  sample reported **0 full-table reloads**. This is local SQL-container
  evidence, not an Azure DTU guarantee.
- **Verification (2026-12-07):** final Release server suite passed **727/727**
  in three consecutive runs (7m20s, 6m42s, 6m53s). SQL integration/crash suite
  passed **51/51**, including every explicit commit phase for admission,
  checkpoint and settlement plus corrupt-checkpoint fallback. Web suite passed
  **46 tests, 9 expected/declared skips, 0 failures**; production build,
  EF pending-model check, migration bundle, `git diff --check` and load probe
  passed. Frozen parity SHA remains
  `7048D6B5E826FDB8C87160053913C902643F947A0A3A53F728BAB25A434BCB98`.
- **Limitations:** S1 headroom is an estimate from local SQL, not live Azure
  DTU telemetry; one replica/two-Raiders-per-world remain frozen. The S6-4
  deployment has one active world per server and queue starvation risk, now
  blocking S6-5. Private event cursor/outbox, naming, Signal split, payments
  and Google stay out of scope. Live access remains designer-only AllowList.
- **Exact next action:** designer selects a multi-world topology and queue
  fairness policy from [S6-4b-concurrency-options.md](S6-4b-concurrency-options.md).
  S6-5 proceeds as a separate approved slice; S6-4b must land before wider
  access or a meaningful 200/500 live load run.

### S6-5 - Private event journal/cursor and reconnect (verified 2026-12-07)

- **Status:** Implemented and locally verified; PR-review remediation is **Verified**. This slice implements the D7/D8
  private outbox/cursor/reconnect behavior and keeps S6-4b multi-world changes,
  Gameplay mode, rules and balance out of scope.
- **Active review scope (2026-12-08):** resolve the active PR's eleven unresolved
  comments covering durable journal deduplication/paging/retention, atomic Hub
  activity persistence, per-consumer cursor buffering, workflow input safety
  and the S6-4b live-load isolation gate. No migration, deployment, gameplay,
  rules-version or balance change is authorized.
- **Review prerequisites:** the existing S6-5 local implementation, S6-3/S6-4
  SQL contracts and the frozen S6-4b prerequisite remain authoritative.
- **Unresolved decisions:** none for this remediation. The existing production
  `AllowList` mode means the protected live-S1 workload must refuse to run
  until a separately approved isolation prerequisite is satisfied.
- **Review verification (2026-12-08):** affected server contracts **15/15**;
  full SQL integration/crash suite **65/65**; web **67 passed / 9 expected
  skips**; Vue production build, isolated live-S1 tool build, editor diagnostics
  and `git diff --check` passed. The monolithic server baseline was not awaited
  to completion because its unrelated parity cohorts include multi-minute cases
  on this machine; the changed contracts and full SQL/server-edge coverage were
  run directly.
- **Review outcome:** reset snapshots replay bounded retained pages; per-tab
  cursors stay paired with their applied buffer; committed sources do not
  redeliver; SQL counts/paging avoid full payload reads and pre-limit
  supersession; Home events and retention copies persist atomically; retained
  account reprovisioning clears prior journal state; workflow input and SQL
  transaction/live-isolation prerequisites are enforced.
- **Next action:** resolve the eleven addressed review threads, then resume the
  separate designer review/commit decision. No migration or deployment occurred.
- **Implemented follow-up:** release/live facts are corrected; 3/10/200
  in-memory and SQL queue waits are measured; the bounded-shard recommendation
  is documented; the safe live-S1 workflow/tool exists but was not run.
- **Volume estimate:** diary pacing is frozen off, whose measured full-journal
  volume is 7,786-7,937 rows/Raider/day, or 233,580-238,110 rows over 30 days.
  At 200 Raiders this is 46.72-47.62 million retained rows before indexes.
  S6-5 compresses each journal payload and will report reserved SQL bytes from a
  fixed-seed 24-hour run once measurement completes.
- **Verification:** Release server **741/741** in three consecutive runs;
  SQL integration/crash **59/59**; web **63 passed/9 skipped**; Vue build,
  EF pending-model check, isolated tool build and `git diff --check` passed.
  The exact frozen parity SHA remains
  `7048D6B5E826FDB8C87160053913C902643F947A0A3A53F728BAB25A434BCB98`.
  No commit, push, migration or deployment is authorized.
  See [S6-5-report.md](S6-5-report.md).

### S6-3 - Azure SQL foundation, durable accounts/Raider state and live cap (2026-12-05)

- **Status:** Designer-approved and deployed to Azure SQL S1. The protected
  migration and Production Container App smoke checks passed on 2026-12-06.
  The live account lifecycle was restart-verified: the designer's Microsoft
  account remained available after a Container App restart.
- **S6-2 dependency:** Microsoft S6-2 is **COMPLETE** for the designer-verified
  live sign-in, sign-out, revoke-all and delete-account flow (2026-12-05).
  Google remains deferred.
- **Designer ruling:** Replace PostgreSQL with Azure SQL Database across
  S6-D0 D2/D4/D10/D11. Use EF Core's SQL Server provider, rowversion plus
  `UPDLOCK, ROWLOCK` (or the equivalent bounded lock) for concurrency,
  passwordless Entra/managed-identity authentication and a SQL Server
  container for integration tests.
- **Bounded scope:** startup resilience first; then durable accounts,
  identities, sessions, Raider state/inventory/stash/equipment/balances and
  request receipts; a configurable live-account/Raider cap; restart voiding
  of active S6-4 raids with exact pre-admission restoration; protected
  migrations; and explicit operator reset. The domain ledger and private-event
  journal stay in memory for S6-3 and are deferred to S6-4/S6-5.
- **Frozen:** served Arm 3, rules version/fingerprints, ECON-3b values,
  gameplay rules, diary pacing off, balance harness/in-memory path, no
  payments, Google deferred and one replica. Production gameplay remains off.
- **Implemented restart boundary:** S6-3 deliberately voids active S6-4 raids on
  restart, atomically consumes every recovery marker and restores each
  pre-admission home/Raider/inventory/balance state exactly once. It creates no
  offline raid.
- **Verification (2026-12-05):** full in-memory server suite passed **727/727**
  in three final consecutive runs (4m07s, 2m57s, 2m49s), then 727/727 again
  after all PR review fixes. SQL Server-container
  contract/crash/session/reset/concurrency/key-ring suite passed **31/31**.
  Web suite passed **45**, with two expected Windows Bash skips; Vue production build,
  EF pending-model check, migration bundle, reset/load-probe builds and
  `git diff --check` passed. The explicit eight-seed/24h/four-policy parity
  matrix still hashes to
  `7048D6B5E826FDB8C87160053913C902643F947A0A3A53F728BAB25A434BCB98`.
- **Live deployment verification (2026-12-06):** GitHub Actions migration and
  deploy jobs passed for the combined-release artifact, the active Container
  App revision was healthy at 100% traffic, and the HTTPS smoke reported
  Production, SQL Server persistence, Microsoft enabled, development sign-in
  disabled and gameplay disabled. The manual one-IP runner rule was removed.
  The deployment and reset workflows now create and clean one exact-IP rule
  per run; focused workflow tests pass locally.
- **PR #13 review verification (2026-12-06):** firewall cleanup now runs after
  failed or cancelled creation attempts in both workflows, reconstructing the
  deterministic rule name when step output is unavailable. The focused
  deployment/reset suite passed **14/14** in a Debian Node 24 container,
  including 40615-then-success retries, non-firewall failures, exhaustion,
  creation-then-failure cleanup, and deletion-call assertions. No product or
  gameplay decision is open.
- **Review caveat:** the warm app is quiesced by the reset workflow; the
  persistence path still reloads whole aggregate tables for each S6-3 commit.
  The 200-Raider local probe fits the 30-second pulse, but the 5,000-Raider
  linear estimate does not. Production gameplay remains OFF.
- **Exact next action:** S6-3 is accepted. Continue with S6-4 durable domain
  ledger, deterministic active-world checkpoints/recovery, keyed persistence,
  crash injection and load verification without enabling Production gameplay.

### S6-2e - Ingress HTTPS and Production identity (2026-12-05)

- **Status:** Local implementation verified; stopped uncommitted for designer review. Live remediation/acceptance is pending approved deployment, not complete.
- **Bounded scope:** Sanitized ingress diagnostics, revision-independent bounded proxy trust, Production deployment environment, truthful runtime label/identity-only UI, post-deploy provider smoke, and ingress recheck instructions.
- **Prerequisites and decisions:** The designer requires Production with fake sign-in impossible. Preserve the existing prohibition on volatile gameplay in Production, all gameplay/rules/parity/economy/pacing/storage/payment/replica boundaries, and Container Apps secret references. Google and Key Vault remain deferred.
- **Read-only evidence:** Revision `afk-raiders-live-test--0000007` reports `ASPNETCORE_ENVIRONMENT=LiveTesting` in Azure configuration, `/health` and startup logs; `DOTNET_ENVIRONMENT` is absent. `/api/auth/providers` over HTTPS returns 400 `HttpsRequired`. The DEVELOPMENT header is hard-coded, not runtime metadata. App-port socket peers include IPv4-mapped loopback; the managed local proxy receives upstream traffic from `100.100.1.23` and `.33`. The current app has no request-level peer/header-presence diagnostic; do not claim socket observations are such logs. Azure Resource Health does not support this resource type, so platform availability is not established by that API.
- **Trust basis:** Microsoft documents `100.100.0.0/17` as a workload-profile platform-reserved range, not an ingress-only subnet. Trust only that bounded range plus the observed local proxy hop, with direct external port bypass unavailable and only platform-overwritten protocol forwarding enabled. Do not widen to the other reserved application networks or unrestricted sources.
- **Changed files:** [Program](../server/AFKRaiders.Server/Program.cs), [Production defaults](../server/AFKRaiders.Server/appsettings.Production.json), [LiveTesting defaults](../server/AFKRaiders.Server/appsettings.LiveTesting.json), [OIDC/ingress tests](../tests/AFKRaiders.Server.Tests/OidcIdentityTests.cs), [App](../web/src/App.vue), [identity UI tests](../web/tests/identity.test.mjs), [deployment tests](../web/tests/deployGate.test.mjs), [CI](../.github/workflows/ci.yml), [deploy workflow](../.github/workflows/deploy-live-test.yml), [portable smoke checker](../tools/verify-live-identity.mjs), [setup guide](S6-2-identity-setup.md), [report](S6-2-report.md), [README](../README.md) and [index](START-HERE.md).
- **Implemented acceptance:** [x] Diagnostics record only original peer and protocol-header presence on provider GET. [x] Alternate `.34`, IPv4-mapped `.23`, loopback and Production peers work; outside peers remain rejected; missing protocol still fails HTTPS. [x] Production supports signed mock Microsoft identity using the real issuer validator while fake sign-in remains impossible even with the flag true and volatile gameplay stays disabled. [x] UI verifies `/health`, renders real environment, and suppresses gameplay requests/navigation in identity-only mode. [x] Deployment merges only the image and three approved nonsecret environment upserts, preserving secrets/other references; packaged HTTPS smoke fails for bad status/JSON/provider/environment. [x] Operator instructions document the trust boundary, stale indexed overrides and safe recheck.
- **Verification (2026-12-05):** Full server suite passed **721/721** (2m34s), including the exact seeds 1-8 / 24h / four-policy parity SHA-256 `7048D6B5E826FDB8C87160053913C902643F947A0A3A53F728BAB25A434BCB98`. Full web suite passed **43** with **two expected Windows Bash skips**; type-check/production build, editor diagnostics, documentation file links and `git diff --check` passed. A dedicated HTTPS Production server returned the real health/provider metadata and passed the smoke CLI with system-CA validation; dummy provider credentials were used solely for discovery, not a real callback. Browser checks used mocked age/authenticated projections with short/62-character Handler names at 1280px and 390px: no overflow, browser errors, gameplay/dev/hub requests, or Production gameplay navigation. The age checkbox gated Continue; real anonymous Production boot displayed only Microsoft. Browser verification caught a mobile navigation leak, which was gated and regression-tested before the final build. The isolated server and parity scratch were cleaned up; the shared live app was not changed.
- **Pending live acceptance:** [ ] Request-level ingress log confirmation on the approved new revision. [ ] Actual Production activation/health/fake-provider check after deployment. [ ] Real personal-account sign-in, draft 16+ gate, own-account isolation, repeat sign-in and revoke-all. A runner outside the ingress allowlist will fail smoke without widening ingress; failure does not undo the already-updated revision. Earlier S6-2 deletion/isolation/age-text limitations remain open.
- **Exact resume point / next action:** Designer reviews this bounded change and [operator/manual checks](S6-2-identity-setup.md). Only after approval, publish/deploy the reviewed artifact, clear stale indexed proxy overrides, and collect sanitized request-level peer evidence plus real Microsoft acceptance. The current image cannot emit the new diagnostic; socket evidence is not a substitute. No deployment, shared restart, commit or push was performed, and no broader S6-2 completion is implied.

### S6-2c - Microsoft-only Azure identity (2026-12-04)

- **Status:** Locally verified; stopped uncommitted for designer review. Real deployed provider verification remains pending.
- **Bounded scope:** Independently optional providers, Microsoft-only startup/callback coverage, common-authority issuer validation, image-only deployment preservation, trusted ingress HTTPS configuration, and operator setup/manual verification instructions.
- **Prerequisites and decisions:** The designer approved the existing Container Apps hostname for S6-2 identity. Google is deferred; Container Apps secrets are approved and Key Vault is deferred. Keep the S6-2/S6-2b frozen gameplay, rules, parity, economy, diary pacing, storage, payments and one-replica boundaries.
- **Implemented scope:** Provider configuration was already independently optional. Disabled sign-in/callback paths now return 404 before HTTPS/antiforgery and SPA fallback; mock callbacks test Microsoft-only and Google-only startup and Microsoft's unchanged production `AadIssuerValidator` for personal/work-school tenant issuers. Provider failure responses are sanitized 400s with provider-only warnings. The deploy command remains image-only and now suppresses resource output. Updated [operator setup](S6-2-identity-setup.md), [README](../README.md), [report](S6-2-report.md), [START-HERE](START-HERE.md), [provider tests](../tests/AFKRaiders.Server.Tests/OidcIdentityTests.cs), [UI tests](../web/tests/identity.test.mjs), [deployment regression](../web/tests/deployGate.test.mjs), [identity endpoints](../server/AFKRaiders.Server/Identity/IdentityEndpoints.cs), [Program](../server/AFKRaiders.Server/Program.cs), [LiveTesting settings](../server/AFKRaiders.Server/appsettings.LiveTesting.json) and [workflow](../.github/workflows/deploy-live-test.yml).
- **Read-only Azure evidence:** Correct `Identity__Microsoft__ClientId` and `Identity__Microsoft__ClientSecret` variables already reference `identity-microsoft-clientid` and `identity-microsoft-clientsecret`; the reported `Authentication__Microsoft__*` aliases are not server keys. HTTPS `/health` returned 200 while `/api/auth/providers` returned 404 on the old image. Two ingress probes and the active app socket table showed the immediate peer `::ffff:100.100.1.33`; only IPv4 `100.100.1.33` is trusted in LiveTesting defaults. Single revision mode and no additional ingress ports were confirmed. No credentials were retrieved or printed, and no Azure resource/revision was changed.
- **Unresolved verification:** Real personal-account sign-in needs the designer and the reviewed deployment. The observed peer is revision-specific and must be rechecked on the next revision; the managed environment has no exposed VNet configuration, so no CIDR is guessed. Earlier S6-2 deletion/isolation/age-text acceptance checks remain open; this slice does not complete broader S6-2.
- **Verification (2026-12-04):** [x] Full server suite passed 711/711, including the published-SPA disabled-callback regression. [x] Full web suite passed 41 tests with two expected Windows Bash skips. [x] Web type-check/production build passed. [x] Eight-seed, 24h, four-policy served-Arm-3 parity SHA-256 matched `7048D6B5E826FDB8C87160053913C902643F947A0A3A53F728BAB25A434BCB98`. [x] Local documentation link targets and `git diff --check` passed. Changed C# files have no editor diagnostics. The new LiveTesting configuration is present in the built output. The first focused LiveTesting run exposed unhandled provider failures; after adding sanitized failure responses, the focused provider/proxy selection passed 18/18 before the final SPA regression/full run.
- **Next action:** Designer reviews the code/configuration and [manual verification script](S6-2-identity-setup.md#designer-manual-verification-script). After approval, deploy the reviewed image, recheck the immediate ingress peer and complete personal Microsoft sign-in/16+ gate/own Raider/sign-out/sign-in/revoke-all checks. Google and Key Vault stay deferred; earlier S6-2 acceptance limitations remain open. No shared live server restart, deployment, commit or push was performed.

### S6-2 - Handler race and identity (2026-12-04)

- **Status:** Part A gate passed; Part B identity in progress. The designer approved S6-1 as reported in [S6-1-report.md](S6-1-report.md).
- **Bounded scope:** First investigate and resolve the attended Handler/tick failure, add a forced-interleaving regression, and make the two named inference tests deterministic. Only after three consecutive passing full server runs, implement Microsoft and Google sign-in, revocable in-memory cookie sessions, account deletion, age confirmation, and authenticated owner-only access.
- **Prerequisites and decisions:** S6-D0 D1 and the designer's S6-2 instruction authorize identity without a database. The designer approved `https://afk-raiders-live-test.graysky-c3b9c7e8.eastus2.azurecontainerapps.io` as the S6-2 provider-registration origin on 2026-12-04; this is hostname approval, not hosted sign-in or deployment approval. Preserve frozen gameplay, rules and fingerprints, ECON-3b, diary pacing off, no payments, and one replica. Stop if the Handler race root cause is unclear.
- **Investigation and fix (2026-12-04):** Forced delayed Handler/tick ordering reproduced a real lost-action/debit followed by `HandlerActionPending`: a command committed after simulation termination but before membership settlement. The scheduler now commits advancement before the command checkpoint using one captured timestamp. This does not prove the earlier sequential G6 failure had the same cause. The isolated G6 cohort passed 1/1 and focused race, rollback, economy and deterministic inference tests passed 17/17. See [S6-2 report](S6-2-report.md).
- **Changed files:** [RaidCoordinator.cs](../server/AFKRaiders.Server/Domain/RaidCoordinator.cs), [GameStateStores.cs](../server/AFKRaiders.Server/Domain/GameStateStores.cs), [OnnxGenAiNarrativeGenerator.cs](../server/AFKRaiders.Server/AI/OnnxGenAiNarrativeGenerator.cs), [identity implementation](../server/AFKRaiders.Server/Identity/), [Program.cs](../server/AFKRaiders.Server/Program.cs), [RaidHub.cs](../server/AFKRaiders.Server/Realtime/RaidHub.cs), project and Development settings, [App.vue](../web/src/App.vue), [Vite configuration](../web/vite.config.ts), [identity tests](../tests/AFKRaiders.Server.Tests/IdentityTests.cs), [OIDC callback tests](../tests/AFKRaiders.Server.Tests/OidcIdentityTests.cs), [hosting tests](../tests/AFKRaiders.Server.Tests/HostingGuardTests.cs), [storage tests](../tests/AFKRaiders.Server.Tests/StorageTransactionIntegrationTests.cs), [inference tests](../tests/AFKRaiders.Server.Tests/CommsAndPacingTests.cs), [web Ready Up tests](../web/tests/readyUp.test.mjs), [README](../README.md), this ledger, [START-HERE](START-HERE.md), [setup checklist](S6-2-identity-setup.md) and [S6-2 report](S6-2-report.md).
- **Evidence:** Part A passed three consecutive full server runs 679/679. After callback, deletion and authorization changes and the active-Raider regression, three consecutive full runs passed 699/699 and the frozen eight-seed hash matched `7048D6B5E826FDB8C87160053913C902643F947A0A3A53F728BAB25A434BCB98`. The expanded identity/storage/hosting selection passed 40/40; web tests passed 38 with two Windows skips and the web build passed. An isolated HTTPS browser exercised Development sign-in, age confirmation and sign-out. The first post-identity full suite failed four outdated HTTP hosting tests; their HTTPS replacements pass.
- **Exact resume point:** Identity is partially implemented, not ready for deployment or designer acceptance. Mock-provider callbacks passed 5/5; fault-injected hard-delete rollback and retry passed; authorization and its Handler operation now share the coordinator lock to prevent stale requests committing after revoke-all or deletion. A focused active-Raider deletion test passed with normal intervening scheduler ticks. Real providers and Azure TLS-proxy behavior remain unverified. Review the two-account limit and retained shared references; verify scheduled and stalled-scheduler cleanup and remaining isolation cases. A no-intervening-ticks cleanup probe was stopped after two minutes without completing a 30-day clock jump. Rerun affected checks after further changes. See [S6-2 report](S6-2-report.md).
- **Frozen:** No database, rules-version change, balance retuning, diary pacing, payments, replica change, commit or push.

### Live-test IP allow-rule gate removal (2026-12-04)

- **Status:** Fixed locally; stopped uncommitted for the next CI run.
- **Bounded scope:** Remove the Container Apps IP allow-rule deployment gate and its post-deployment check, including the matching regression-test expectation. Keep the existing Azure ingress configuration and all unrelated LiveTesting, replica, port and artifact checks.
- **Cause:** CI run 45 used commit `ce0bde5596f02a9183a80c3aefe838048abb1ebe`, which no longer contained the workflow assertion, but [deployGate.test.mjs](../web/tests/deployGate.test.mjs) still expected `MOCK_ALLOW=0` to fail. That test failed at line 84 before the later CI steps ran.
- **Verification:** The full local web suite passed 38 tests with two expected Windows Bash skips; the failing `MOCK_ALLOW` expectation and every active `access-restriction list` deployment query are removed, and `git diff --check` passed.
- **Limitations and next action:** A new push is required to verify the replacement workflow and tests on Ubuntu CI. Ingress allowlisting remains an infrastructure/operator concern and is not a deployment gate.

### S6-1 PR rollback hardening (2026-12-04)

- **Status:** Verified locally; stopped uncommitted for PR review.
- **Bounded scope:** Resolve the seven S6-1 review findings by restoring existing mutable Raider/world/stock/event aggregates in place, keeping ledger duplicate checks indexed, and separating Ready Up scheduler advancement from its command rollback boundary.
- **Behavior:** Support and pocket checkpoints now include Raider/world state. Event checkpoints preserve existing entry values as well as stream length. Existing `RaidSimulation` state, shared trader quantities and mutable Handler presentation/statistics/economy state are restored on rollback.
- **Verification:** Focused storage/coordinator coverage passed 34/34; full server suite passed 678/678; deployment-gate regression passed 1/1 with two expected Windows skips; `npm run build` and `git diff --check` passed.
- **Limitations and next action:** The earlier S6-1 performance sample predates deep rollback hardening and was not remeasured. Reviewer should confirm the resolved threads; no S6-2, persistence, auth or infrastructure work is active.

### CI Release and automatic live-test deployment (2026-12-03)

- **Status:** Verified locally and stopped uncommitted; GitHub automatic-deployment configuration updated.
- **Bounded scope:** Make the existing G6 attended eight-hour measurement test issue field actions only while its Handler is still in the raid, pin trader stock generation so the frozen cohort is reproducible, remove the repository-variable and manual-reviewer blockers from successful same-repository `main` CI deployment, and retain all artifact/configuration/private-ingress checks. Do not change gameplay, balance or rules versions.
- **Prerequisites and decision:** CI runs 27, 30, 36 and 38 failed at the same `Calm` submission after a Raider had returned home while another Raider still kept the shared raid projection alive. The fix is a test-harness correction; `RaidCoordinator` behavior remains unchanged.
- **Deployment diagnosis:** Deployment run 9 was skipped correctly because its triggering `main` CI run 36 concluded `failure`. Deployment run 8 executed after successful `main` CI, proving the `workflow_run` trigger works. Automatic deployment was additionally blocked by `LIVE_TEST_DEPLOYMENT_APPROVED` in the job predicate and a required reviewer on the `live-test` environment.
- **Evidence:** The focused Release cohort passed 3/3 consecutive runs. The exact CI command `dotnet test tests\AFKRaiders.Server.Tests\AFKRaiders.Server.Tests.csproj -c Release` passed 672/672. The deployment trigger regression test passed; two pre-existing bash gate tests were skipped on Windows. The `live-test` environment now has no required reviewer and the obsolete `LIVE_TEST_DEPLOYMENT_APPROVED` Actions variable was removed.
- **Limitations and next action:** `git diff --check` passed. Remote CI/Azure end-to-end confirmation is pending because the workflow changes are uncommitted and unpushed; the next successful same-repository `main` CI run should deploy automatically.

### S6-1 - Storage interfaces and in-memory parity (2026-12-03)

- **Status:** Implemented locally and stopped uncommitted for designer review; not authorization to begin S6-2.
- **Bounded scope:** Introduce the S6-D0 repository/unit-of-work boundaries for accounts/provider identity, Raider/world state, inventory/stash/equipment, balances, domain ledger, request receipts and private-event journal/cursors; implement them in memory; refactor the coordinator to material admission/errand/settlement/Handler-command transactions.
- **Frozen invariants:** No gameplay, served Arm 3, ECON-3b values, rules version or compatibility fingerprint change; diary pacing remains off; no PostgreSQL/EF package, auth, schema, payment or infrastructure change.
- **Evidence:** [S6-1 report](S6-1-report.md). The seeds 1-8, 24h, four-policy served-Arm-3 matrix is byte-identical before/after (SHA-256 `7048D6B5E826FDB8C87160053913C902643F947A0A3A53F728BAB25A434BCB98`). New reusable in-memory store contracts pass, including rollback and idempotent receipt replay; store/fingerprint/idempotency focused tests passed; web tests passed 31/31 and `npm run build` passed. The full suite excluding one known load-sensitive inference test passed in 188.208s, including the complete attended/unattended G6 cohort.
- **Known test limitation:** The exact full command had one failure in `CommsAndPacingTests.DeadlineWhileWaitingForModelDoesNotStartInferenceOrReleaseUnownedGate`; it passed in isolation in 121ms. Earlier in this same task the unchanged baseline and an intermediate run also reproduced the known timing-sensitive G6 `HandlerActionPending` path, but that path passed in isolation and in the final all-but-one-flake run. Neither race was changed or suppressed.
- **Performance:** Broad server run excluding only the baseline failure took 130.501s versus the untouched full-command baseline of 126.904s (+2.8%). Warmed 24h single-cohort median improved from 5.263s to 3.551s.
- **Next action:** Designer reviews the S6-1 contracts, commit points and known pre-existing test race. Stop uncommitted; no S6-2, database, auth, migration, commit or push.
### Deployment gate diagnosis (2026-12-03)

- **Status:** Diagnostic change locally verified; deployment failure remains unresolved pending a protected run using the updated workflow.
- **Bounded scope:** Add non-sensitive, fail-closed diagnostics and focused coverage to the existing Container Apps deployment gate. Do not change hosting policy or deploy cloud resources.
- **Prerequisites and unresolved decision:** Azure login and artifact checks passed, but the job logs contain no gate values. The actual mismatch must be confirmed by an approved subsequent deployment run; do not assume configuration drift or relax an ingress guard.
- **Evidence:** Run 47219015012, job 144696111615, passed artifact download and Azure login but exited silently during the gate. Both attempts lack the failed assertion or returned values. Local Azure CLI 2.93.0 renders a queried boolean `true` in TSV, so a casing mismatch is not established. Focused gate tests and all 39 web tests passed; shell syntax and `git diff --check` passed.
- **Changed files:** [deployment workflow](../.github/workflows/deploy-live-test.yml), [gate tests](../web/tests/deployGate.test.mjs), and this ledger.
- **Limitations and exact resume point:** The real Azure configuration was not queried locally; no deployment or authenticated smoke was performed. After this workflow reaches `main`, approve a new protected deployment and inspect the named gate error, then correct the confirmed mismatch without weakening private ingress. Retrying run 47219015012 uses the old workflow. The existing ECON-3b and DIARY PACING review checkpoints remain unchanged.

### Mobile Handler tabs and component extraction (2026-12-03)

- **Status:** Implemented and verified locally; presentation-only stop for designer review.
- **Bounded scope:** At 640px and below, group the existing Handler console into Hub, Raider, Comms, Signal and Stash tabs. Comms is the larger center control and combines the active thread with the continuous journal. The Raider tab owns loadout, vitals, stats and world presence; Signal owns directives plus current raid backpack; Stash owns Home Stash. Desktop/tablet keeps the existing multi-panel layout.
- **Components:** `MobileTabPanel`, `MobileTabNav` and the extracted `HandlerCommsPanel` share state through the `useMobileTabs` composable. The Comms component owns filters, unread state and scroll recovery; no server request or gameplay behavior moved into the browser.
- **Verification:** All 37 web tests passed; `npm run build` passed. A populated isolated Development session was checked at 390x844 in Hub and active-raid states. Every tab showed only its mapped content, Signal showed directives plus backpack, Raider showed vitals/world presence, Comms showed the active thread and journal, horizontal overflow was 0px, and tab heights were Hub/Raider/Signal/Stash 52px and Comms 62px. A review follow-up makes hidden Comms arrivals unread until the visible journal reaches its newest entry.
- **Frozen invariants:** No rules version, fingerprint, API, balance, diary pacing, economy, ownership, settlement or Signal cost change.
- **Next action:** Designer may reorder the mobile groupings and tab labels after the review. No commit or push.

### Handler Channel newest-first presentation (2026-12-02)

- **Status:** Verified 2026-12-02.
- **Bounded scope:** Reverse only the continuous Handler Channel presentation so newest diary/journal messages render at the top. Preserve authoritative journal order, event content, filters and simulation behavior. Update scroll/unread behavior so newly received entries return to or link back to the top.
- **Prerequisites and decisions:** No gameplay, rules-version, catalog or fingerprint change is authorized. Existing journal sequence remains the source of display chronology.
- **Evidence:** Focused journal tests passed 11/11, covering newest-first all/Diary/Hub/Encounter filters, immutable chronological storage and top-edge unread behavior. `npm run build` passed.
- **Limitations and next action:** Presentation-only; reconnect timing and the authoritative server journal are unchanged. Active implementation is cleared; return to the existing DIARY PACING P3 designer review.

### ECON-3 implementation and measurement (2026-12-01; ECON-3b verified 2026-12-02)

- **Status:** ECON-3 verified 2026-12-01. ECON-3b verified 2026-12-02 on `pacing-activity-thread` and stopped uncommitted for designer review. Served rules remain Arm 3; DIARY PACING P3 remains untouched.
- **Bounded scope:** Spend/Save reserve nudges cost 1 Signal, allow one pending request, deduplicate retries, reject a different request ID before charge while pending, apply only at the next economy decision pass, and expire/refund exactly once only at raid admission if no pass occurred. The nudge shifts the trait reserve by -/+20 percentage points, clamped to 0-80%. No balance retuning.
- **Acceptance:** [x] Request retry, second-pending rejection, application, admission expiry/refund and journaling are covered by deterministic tests. [x] Arm 3 rules version and compatibility fingerprint advanced. [x] None, Always Spend, Always Save and Alternate ran on served Arm 3 and measurement-only combined Arm 4B+5 for seeds 1-64, two Raiders, 24h and 96h, including the combined no-Signal baseline. [x] Report records skipped, applied, expired/refunded and rejected outcomes. [x] Full server suite and web production build pass.
- **Evidence:** [ECON-3 report](balance/ECON-3-report.md) contains all 16 cohorts and harness choices. Arm 3 rules version: `desperanza-bal-4-arm3-v1` -> `desperanza-bal-4-arm3-econ3-v1`; compatibility fingerprint: `5B1952FBA537B825876C72B31472E6BEC949287B171723F0D3114FAB44E523A4` -> `86CF4245F2F158631E711355DEB6EE48F2986A0C5D70EE33A9DF431CDE07DE69`. The combined measurement fingerprint is `E41E5F461B46BE45EDF7827401FF7D49F9826F2BE7B27613FEB4C4B5D962D563`. All scripted request opportunities had sufficient Signal and applied; the runs recorded no skips, expiries or rejections. Report test passed 1/1, full server tests passed 657/657, and `npm run build` passed.
- **ECON-3b implementation:** The authoritative `RaidCoordinator` starts at 3 Signal, earns 1 per 60 minutes, caps at 9, charges 3 for Spend/Save, refunds that 3-Signal charge once on admission expiry (subject to the cap), and returns idempotent `insufficient_signal` before charge without occupying the pending slot. Ready Up 2, Call Extract 3, Calm 1, Pressure 1 and Depart Extraction 0 remain unchanged. No repair-money guard or other non-Signal balance rule was added.
- **ECON-3b evidence:** [ECON-3b report](balance/ECON-3b-report.md) contains the pre-change Signal source/sink audit, all 16 matched cohorts, request outcomes, Signal distributions/cap time, and every ECON-3 delta. The one-hour income interval measured exactly 8.00 applied nudges/Raider/day at 96h for both AlwaysSpend and AlwaysSave on served Arm 3 (4,096 applications across 128 Raiders x 4 days in each); no requests were skipped, and unaffordable opportunities were submitted and rejected. There were no pending or expired outcomes. Served 96h directionality remained: Save median coins 163.50 versus 147.50 None with repairs 64 versus 66; Spend mean assets 3,476.21 versus 3,081.09 with repairs 87 versus 66. At served 24h, Save repairs and Spend assets did not retain direction, which is explicitly reported without compensation.
- **Rules/version evidence:** `desperanza-bal-4-arm3-econ3-v1` -> `desperanza-bal-4-arm3-econ3b-v1`; Arm 3 compatibility fingerprint `86CF4245F2F158631E711355DEB6EE48F2986A0C5D70EE33A9DF431CDE07DE69` -> `43D906B7DC6035420036908C62B9B109ECF21443BA4517269133571C8C10E4EF`. The combined measurement fingerprint advanced from `E41E5F461B46BE45EDF7827401FF7D49F9826F2BE7B27613FEB4C4B5D962D563` to `EC80B57B3FF383C240BABF5DB6A1DB101E3BA8B86C47802DC85F3D185EF64163`.
- **Verification (2026-12-02):** Full 16-cohort report generation passed 1/1 in 2h 4m; all 12 frozen no-Signal trait/seed gameplay fingerprints matched after normalizing only authorized Signal metadata/version; full server tests passed 661/661; web tests passed 29/29; `npm run build` and `git diff --check` passed. The known flaky cancellation test did not fire.
- **Limitations and next action:** These are experimental measurements, not validated balance or approval to serve combined Arm 4B+5. ECON-3b is stopped for designer review. Review the 24h directionality exception and the 96h pass, then authorize or reject the current Signal economy; do not commit, push, retune or expand DIARY PACING scope.

## Known balance issues

### BAL-OPEN-1 — Medium tier too safe at maturity

- **Status: Open — do not fix without designer approval.** Target: a future balance pass (BAL-5). This predates ECON-3 and no ECON-3b rules were changed for it.
- **Evidence:** The mature 48-96h Medium target is 15-25%. ECON-3 whole-run 96h Medium KO was 11.5-13.4% across served Arm 3 policies, already diluted by the earlier, more dangerous hours. ECON-3b split-window remeasurement found mature Medium KO at 7.9-9.7% on served Arm 3 and 7.9-9.5% on combined Arm 4B+5; the corresponding 0-24h/24-48h/48-96h tables are in [ECON-3b-report.md](balance/ECON-3b-report.md#pre-existing-issues-observed).
- **Suspected causes, not approved fixes:** Raider gear and wealth growth outpace Medium threat, and Medium threat does not scale with Raider progression.

### BAL-OPEN-2 — Extreme wealth inequality from High jackpots

- **Status: Open — do not fix without designer approval.** Target: a future balance pass (BAL-5). This predates ECON-3 and no ECON-3b rules were changed for it.
- **Evidence:** ECON-3 served Arm 3/96h None closing coins were p50 147, p90 about 6,600 and p99 about 17,000. ECON-3b reproduced that shape: None closing-coin Gini 0.7761 (assets 0.6531), with 280,800 of 2,592,823 gross secured loot value (10.83%) attributable to secured 900-value High jackpot items. Served policy coin Gini ranges 0.7488-0.7770 and asset Gini 0.6321-0.6531; combined ranges are 0.7370-0.7711 and 0.5886-0.6166.
- **Signal interaction:** Across all nudge-enabled policies, lower-half-asset Raiders received about 1.8-4.0 more `insufficient_signal` outcomes per Raider than upper-half-asset Raiders; scarcity therefore fell slightly harder on poorer Raiders, not richer ones. Full p10/p50/p90/p99 and policy tables are in [ECON-3b-report.md](balance/ECON-3b-report.md#pre-existing-issues-observed).
- **Suspected causes, not approved fixes:** A 900-value jackpot is too large relative to a typical haul, and no wealth sink scales proportionally with accumulated wealth.

### CI fingerprint compatibility fix (2026-12-01)

- **Verified 2026-12-01:** Fixed the failing Release fingerprint tests only. Their existing baselines match `en-US`; the Ubuntu CI host uses a different culture. The affected tests scope and restore `en-US`, retaining every expected hash and leaving gameplay unchanged.
- **Prerequisites and decisions:** The existing compatibility baselines are authoritative; no gameplay or pacing decisions are in scope. The P1/P2 designer-review checkpoint below remains unchanged.
- **Evidence:** All 15 focused tests passed under the default, `fr-FR`, and `en-US` host cultures; Release server tests passed 633/633; web tests passed 29/29 and the web build succeeded. The combined Release artifact published and passed its verifier. Local Node was 22 rather than CI's 24; remote CI and artifact upload remain to be confirmed. An initial full-suite run had one unrelated inference-cancellation test failure during concurrent builds; it passed in isolation and on the subsequent full run, without an identified cause.
- **Next action:** Confirm the updated GitHub Actions run; retain the P1/P2 designer-review next step below.

### CI inference-cancellation test fix (2026-12-01)

- **Verified locally 2026-12-01:** Fixed the cancellation test race reported in CI runs 46574787086 and 46575082101. The cancellation-aware delay could complete and dispose the earlier termination registration before its callback ran. The mock now waits for an explicit exit signal after cancellation, preserving the assertion that active inference receives termination and holds the gate until exit; a second inference must wait. Native cancellation, gameplay, and the P1/P2 designer-review checkpoint remain unchanged.
- **Prerequisites and decisions:** The failing assertion must still verify that cancellation reaches an active inference, which exits before its gate is released. No gameplay or AI-design changes are authorized.
- **Evidence:** All three focused cancellation/gate tests passed, the affected test passed 20 separate runs, and the Release server suite passed 633/633. GitHub Actions run [46581126018](https://github.com/DanJ210/AFK-Raiders-Online/actions/runs/46581126018), attempt 2, passed all steps including artifact upload for test-fix commit `05426c9`.
- **Next action:** The prior P1/P2 designer-review next step remains unchanged.

## Agent handoff checkpoint

This ledger is the source of truth for implementation progress across agents. Update this checkpoint when work starts, pauses, is blocked, or is verified; chat summaries and session-local todos are not substitutes.

| Field | Current value |
|---|---|
| Last verified step | **ACTIVITY-KO-0b implemented and verified locally on `activity-ko-0b`.** The 13-profile true-control matrix, 24h summary report and bounded raw evidence passed 12/12 focused tests, the Full server tier and exact S6-1 parity `520134135BB01B42CA6597C3F106EC36FA7B467232033CD4A13AD671DA62EA74`. |
| Active implementation | **None.** ACTIVITY-KO-0b is implemented and verified on `activity-ko-0b`; the report/evidence passed the Full server tier and exact S6-1 parity, and PR creation is pending. |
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
| Next proposed step | Review ACTIVITY-KO-0b's true-control comparison and let the designer choose among the remaining 30m/1h/2h/4h lockout candidates. The future post-KO Discharge action remains fixed at 3 Signal for this comparison (historical measurement label: Revive); no `ACTIVITY-KO-1` runtime work is implied or active. |
| Prerequisites satisfied | S1-S5 bounded slice, G1 Comms journal, G2 loot catalog & opportunity tables, G3 cumulative home stash & coins, AI-1 async AI spine with Post-Raid AAR debriefs, G4/AI-3 equipment, shop, repair, staging, item appraisal, G5/AI-4 survival lifecycle, secret pocket, Handler support & combat comms, ECON-1 autonomous preparation, HUB-3 residence, HUB-4 Ready Up and HUB-5 paced errands, ECON-3 nudges and measurements |
| Next action | Commit/push `activity-ko-0b` and create the requested PR. Keep `ACTIVITY-KO-1` separately gated. |
| Additional proposal (2026-11-07) | [World activity proposal](WORLD_ACTIVITY_PROPOSAL.md) drafted for designer review; **proposed, awaiting approval**. Documentation only. No implementation is active or authorized, and the current balance-review checkpoint is unchanged. |
| Additional proposal (2026-11-08; decision 2026-11-11) | [Diary variety proposal](DIARY_VARIETY_PROPOSAL.md): slice 1 A/B authorized and technically verified; broader options remain proposals. Part C is gated on review and will be draft-only. No balance scope was expanded. |
| Additional proposal (2026-11-28) | [Diary pacing and activities proposal](DIARY_PACING_AND_ACTIVITIES_PROPOSAL.md): the P1/P2 pacing/router and ACTIVITY-1 display-only Hub implementation are recorded as completed in their reports. Short Thoughts, Part 6 perks/outcome-economy values, XP state and future Medical Wing runtime remain proposal-only and require separate decisions. |
| Decision authority (BAL-4, 2026-11-04) | Designer decisions: (1) accept 25% overflow sell-back as standing experimental value; a no-cash sink is a possible later arm, not this task; (2) keep High robot HP/raw/rounds 45/18/4 and cap four; (3) mature High KO about 24-25% counts as in band even when the interval straddles the 25% floor; do not tune mature High risk and do not chase differences under ~2 percentage points; (4) [0,8) High KO 55-61% is unacceptable; test the Arm 5 early-High block; (5) run the Arm 4 jackpot re-check as one lever, in independent candidates 4A and 4B; (6) Medium stats, shields and Arm 3 kit gate stay unchanged except Arm 5's explicit age rule; Medium hazard work remains BAL-3; (7) each arm is a separate delta from Arm 3, not stacked. Frozen: trader-only Temptrest, once-per-raid weapon wear, deterministic ownership/allocation, once-only settlement, two shared defeat-reward slots/world, 12% single-weapon slot chance and weapon rules, no Handler economy controls, no PvP/theft, no AI outcome authority, and extraction/KO/pocket semantics. |
| Decision authority | **2026-11-03 historical decision:** designer set the BAL-4 follow-up contract: (1) KO targets use two experimental bands — mature play (settlement time 48h+): Low <=10%, Medium 15-25%, High 25-40%; onboarding (first 24h, softer): High <=45%, Medium <=30%, Low <=10%; a 20-30% High participant-fight defeat rate over 96h is the accepted provisional target. (2) Medical ranges stay Low 0-1, Medium 1-2, High 2-4 per raid in the mature window. (3) "Value order" means secured loot value per raid (High > Medium > Low) in the mature window, with a report-only guardrail that High mean net asset change must not stay negative in the mature window (report, do not tune to it yet). (4) Medium robot stats are not staged or retuned in BAL-4; Medium's hazard-driven early/late conflict is deferred to BAL-3; Medium stays 22/12/3. (5) Shields held (price 300, 60% curve, wear x1/x1.5/x2). (6) Keep the four-weapon cap and deterministic ranking. (7) Keep High reward weights 25/25/15/35 and re-measure after Arm 1 before judging them. (8) One lever per experiment arm; no bundling. The later 2026-11-06 AI decision supersedes the dated “AI voices but never decides” wording. The later S6-2/S6-3/S6-4 verified entries supersede the historical “S6 remains design-only” statement. Exact numbers remain unvalidated balance; the previously recorded BAL-1/BAL-1S, ownership, settlement, Temptrest, wear, no-PvP/theft and autonomous-economy contracts remain frozen. |
| Decisions still open | The Production allowlist/private-ingress model, wider gameplay population, S6-5 review and the S6-4b concurrency design remain separate operator/designer gates. Balance/F2 decisions remain unchanged. S6-2/S6-3/S6-4 durable identity/state/ledger recovery is implemented and deployed; Production persistence must still be verified and mechanically required by OPS hardening. |
| Known technical blockers | The server still enforces one active raid world and a two-Raider cap, so S6-4b blocks wider shared-population claims. OPS-SYS-1 implements the Production persistence/diagnostic/player-projection boundary; release configuration and deployed-state verification remain operator work. Durable identity/state/recovery no longer waits on the S6 foundation; S6-5 review and multi-world fairness remain open. |
| Latest evidence | OPS-1 deployed live-test verification (2026-11-30): 620/620 Release server tests and 28/28 web tests passed; combined artifact and workflow/Bicep checks passed. Azure subscription 1 hosts one 0.5 CPU / 1 GiB Container App replica at `https://afk-raiders-live-test.graysky-c3b9c7e8.eastus2.azurecontainerapps.io`, protected by an exact operator IPv4 `/32` ingress allowlist. Two independent browser sessions enrolled different development identities, joined one actual two-Raider raid, reported `Connected live`, advanced through autonomous revisions, and owner-authenticated snapshot polling returned 200 for the same shared raid. App Service B1/F1 were blocked by zero operational quota in tested subscriptions/US regions, so the live fallback is Container Apps rather than the reviewed App Service Bicep. F2 evidence is unchanged. |

### OPS-1 private live-test hosting (2026-11-29)

Status: **Live-test deployed and smoke-verified; Container Apps IP allowlist is
the active private-ingress gate. GitHub OIDC/CD environment setup remains
pending.**

- Bounded scope: one combined same-origin ASP.NET/Vue deployment artifact; explicit
  `LiveTesting` environment and `LiveTesting:Enabled` guard; one-replica live
  Azure Container Apps deployment plus retained App Service definition;
  reproducible GitHub Actions CI; review-gated OIDC deployment of the tested
  artifact; private-ingress gate; operational smoke
  checks; README and handoff updates.
- Explicit exclusions: no gameplay, economy, combat, balance, timing, outcome,
  ownership, settlement, Signal, F1/F2 diary content, AI prompt, narration
  fingerprint, rules version, account, durable-state, SQL, migration, recovery,
  public matching, PvP/theft or saved-opponent work. The local ONNX model remains
  external/unbundled. Development identities and in-memory gameplay endpoints
  remain unavailable in ASP.NET `Production`.
- Prerequisites satisfied: server-authoritative C# rules, existing SignalR and
  Development two-identity flow, relative `/api` and `/hubs` client requests,
  established current rule version, .NET 10 target, and a separately unresolved
  S6 persistence/account milestone.
- Azure live target is now fixed: subscription
  `a88e8a15-c451-4d02-9290-f590345dd878`, resource group
  `rg-afk-raiders-live-test`, one Container App replica and the operator IP
  `107.209.11.183/32`. GitHub environment/OIDC protection remains unresolved.
- Exact next action: create/protect the GitHub `live-test` environment, configure
  scoped OIDC/CD values, then validate the workflow on a protected `main` run.
- Stop/handoff rule: stop before provisioning if the private-ingress gate cannot
  be satisfied. A generated Bicep template is not evidence of a protected live
  endpoint and does not constitute Production readiness.

Implementation and verification:

- [x] Combined ASP.NET/Vue publish: [server project](../server/AFKRaiders.Server/AFKRaiders.Server.csproj),
  [startup/static hosting](../server/AFKRaiders.Server/Program.cs), and
  [artifact verifier](../tools/verify-combined-artifact.mjs).
- [x] Explicit runtime gate: [runtime policy](../server/AFKRaiders.Server/Hosting/InMemoryGameplayRuntimePolicy.cs),
  [focused integration tests](../tests/AFKRaiders.Server.Tests/HostingGuardTests.cs),
  and default-off [configuration](../server/AFKRaiders.Server/appsettings.json).
  Development remains enabled; only `LiveTesting + LiveTesting:Enabled=true`
  adds the bounded endpoints/clock; Production stays closed.
- [x] One-instance protected topology: [Bicep](../infra/live-test/main.bicep)
  and [operator gate/values](../infra/live-test/README.md). It uses Linux
  App Service, .NET 10, Always On, WebSockets, client affinity, AVM modules and
  required Entra Easy Auth authorization. No SQL, identity database grant,
  autoscale or model bundle is included.
- [x] CI and deployment definitions: [CI](../.github/workflows/ci.yml) and
  [live-test CD](../.github/workflows/deploy-live-test.yml), with pinned
  actions, least workflow permissions, exact-artifact reuse and OIDC. CD now
  builds the image from the tested release directory on the GitHub runner,
  pushes it to ACR with `AcrPush`, and updates the one-replica Container App
  after enforcing its private IP rule. The immutable OIDC prefix and exact
  environment subject are documented.
- [x] Runner packaging repair verified 2026-11-30: the deployment workflow
  no longer calls `az acr build`; its packaging step uses `az acr login`,
  `docker build` and `docker push` against the included artifact Dockerfile.
  Targeted `git diff --check` and VS Code workflow diagnostics passed; the
  corrected remote workflow has not executed yet.
- [x] Operational smoke tooling: [live-test smoke](../tools/live-test-smoke.mjs)
  provides separate IP-allowlist and Easy Auth functional modes, plus distinct
  blocked-network and anonymous Easy Auth rejection checks. Functional checks
  cover SPA/health, two identities, WebSocket SignalR, polling and an autonomous
  revision advance.
- [x] Smoke mode repair verified 2026-11-30 against an isolated Release
  combined publish: `ip-allowlist` completed cookie-free SPA/health,
  two-identity, WebSocket, polling and revision-advance checks while an Easy
  Auth cookie variable was present but deliberately unused.
  `ip-allowlist-blocked` accepted a mock HTTP 403 independently, and
  `easy-auth-rejection` accepted a mock login redirect independently.
  `node --check` and `git diff --check` passed.
- [x] Documentation updated in [README](../README.md), including commands,
  private ingress, OIDC, restart loss and the non-Production boundary.
- [x] Verification completed 2026-11-29: `dotnet test ... -c Release`
  (620/620), all seven `web/tests/*.test.mjs` files (28/28), `npm --prefix web
  run build`, combined `dotnet publish`, artifact inspection, focused
  Production/LiveTesting isolated process checks, actionlint 1.7.12 (0 errors)
  and `az bicep build` (0 errors; four BCP081 upstream type warnings).
- [x] Cloud deployment and smoke completed 2026-11-30. Resources:
  subscription `a88e8a15-c451-4d02-9290-f590345dd878`, resource group
  `rg-afk-raiders-live-test`, Container App `afk-raiders-live-test`,
  environment `afk-raiders-live-test-env`, ACR `ca731a1a61abacr`, one warm
  replica, 0.5 CPU / 1 GiB, operator IP allow rule `107.209.11.183/32`.
- [x] GitHub setup: `live-test` exists with DanJ210 required; all seven
  `AZURE_*` / `AZURE_CONTAINER_*` environment variables are set; repository
  approval variable is true; OIDC app
  `3674676f-07cc-42d1-b91a-e13f6b34ca06` uses the exact immutable environment
  subject and holds only Reader/AcrPush/Container Apps Contributor at the three
  required scopes.
- [x] Rotated/deleted both unused Easy Auth investigation registrations and
  removed their temporary secret artifacts. Easy Auth is disabled on the active
  Container App; the IP allowlist is authoritative.

Changed-file handoff:

- Hosting/artifact: [Program.cs](../server/AFKRaiders.Server/Program.cs),
  [AFKRaiders.Server.csproj](../server/AFKRaiders.Server/AFKRaiders.Server.csproj),
  [appsettings.json](../server/AFKRaiders.Server/appsettings.json),
  [runtime policy](../server/AFKRaiders.Server/Hosting/InMemoryGameplayRuntimePolicy.cs),
  [hosting tests](../tests/AFKRaiders.Server.Tests/HostingGuardTests.cs),
  [test project](../tests/AFKRaiders.Server.Tests/AFKRaiders.Server.Tests.csproj).
- Automation/operations: [CI](../.github/workflows/ci.yml),
  [CD](../.github/workflows/deploy-live-test.yml),
  [Bicep](../infra/live-test/main.bicep),
  [infra runbook](../infra/live-test/README.md),
  [artifact verifier](../tools/verify-combined-artifact.mjs),
  [Azure smoke](../tools/live-test-smoke.mjs).
- Handoff/documentation: [README](../README.md) and this ledger.

Limitations and blockers:

- The active Container Apps live test incurs Container App, ACR and Log
  Analytics charges. It is not a free/zero-cost path. App Service quota blocked
  the intended B1 plan across tested regions/subscriptions.
- The protected GitHub `live-test` environment now exists with DanJ210 as a
  required reviewer, OIDC variables and scoped Azure roles. It has not run a
  remote workflow because no commit/push was authorized.
- The repaired smoke harness was verified locally against an isolated
  published LiveTesting server. A fresh operator allowlist run against Azure
  and a genuinely blocked external network remain separate deployment-time
  checks; the local rejection checks prove the two mode contracts with fixed
  HTTP responses.
- Easy Auth remains an App Service-ready option but the active Container Apps
  path uses an exact IP allowlist because the personal-account guest callback
  returned 401. Only traffic from the recorded operator IP can reach the app.
- This environment remains one-process, one-instance and fully volatile.
  Redeploy/restart invalidates access and erases all game state. S6 accounts,
  durable ownership/state and recovery remain required before external release.
- No remote GitHub CI/CD run has executed because no commit/push was authorized.
  The prior combined-release image was tested through `az acr build` and
  deployed to the live app; the corrected runner-local build/push path remains
  workflow-validated but has not executed remotely.

### DIARY VARIETY F3 review handoff (2026-11-30)

- [x] Record the 40 approved-as-written, 14 approved-with-rewrite, 73 rejected
  and 1 undecided F2 rows without changing a non-F1/F2 row or the seven pending
  SI wording changes.
- [x] Load exactly 54 approved F2 rows and leave rejected/undecided history
  unloaded; the 14 rewrites have no slots and Shape `O`.
- [x] Add and test exact committed `Activity` gating for Area diary,
  activity-start and activity-completion lines, including match, mismatch and
  missing cases.
- [x] Measure the same 24-hour / seeds 101/202/303 / four-trait cohort: all 54 F2
  IDs fire, every trait improves versus E2B and all 12 gameplay-identity pairs
  match.
- [x] Focused diary tests: 103/103. Full server rerun: 624/624. Web tests:
  28/28. Vue build, changed-doc local links and `git diff --check`: pass.
  The first full server run had one unrelated cancellation-timing failure that
  passed immediately in isolation; the complete rerun was clean.
- [x] Verify flag-off 24-hour journal text byte-for-byte for 12/12 fixed-seed
  pairs and keep production flag false with K=8.
- [ ] Designer review of [the F3 report](DIARY_VARIETY_F3_REPORT.md).

### DIARY VARIETY F2 high-volume redraft review handoff (2026-11-29)

- [x] Record the five F1 rejection reasons and preserve the 12 protected
  rows word-for-word.
- [x] Replace the other 116 rows in place with 8 draft rows per trait/kind,
  concrete gear/prop anchors, shorter phrasing and no defensive disclaimer
  point.
- [x] Add 3 exact, reached Surveying/Checking/Rummaging gates to each of the 12
  Area kind/trait sets; report the exact E2B cohort counts.
- [x] Preserve the PersonalityChanged no-Reason/no-direction rule and report the
  resulting 0/3 activity-gate failure for each PC2 trait set.
- [x] Rerun F1 lexical screens and F2 caps: unique text/IDs, protected rows,
  shapes, concrete/self-reference rules, banned caps, location endings,
  13-word maximum, gate vocabulary and prefix/voice screens pass as reported.
- [x] Add the 116-row old/new comparison and stop before approval, catalog,
  runtime or commit/push work.
- [ ] Designer F2 line-by-line review and PC2 gate decision.

### DIARY VARIETY F1 high-volume draft review handoff (historical, 2026-11-29)

- [x] Inventory the current payload fields, extractor slots, target legacy lines
  and exact 24-hour use counts without proposing new event data.
- [x] Draft 8 rows per trait for `AreaDiary`, `PersonalityChanged`,
  `AreaActivityStarted` and `AreaActivityCompleted` (128 total) with only
  `{location}` and `{activity}` slots, no gates, and every decision `draft`.
- [x] Confirm no F1 ID collision, no periodless A.R.C. spelling, no cross-trait vocabulary flag,
  no appetite/exit-cap failure and J/M/O coverage of 3/3/2 for every set.
- [x] Run the three-word opening and colon-slot checks; report six repeated
  opening groups and two colon-slot rows (within the 4% cap) without silently
  rewriting.
- [x] Add the draft section, F1 report and K=8 50% new-pool estimate; stop
  before any approval, catalog load or runtime work.
- [ ] Designer line-by-line review and spreadsheet rulings.

### DIARY VARIETY E2 Part B review handoff (2026-11-29)

- [x] Unlock `{location}` in 23 approved rows, rerun readiness and preserve
  the missing-location fallback as ineligible.
- [x] Unlock `{activity}` in 8 approved rows for grounded Hub/raid activity
  names, rerun readiness and preserve shared-event exclusion.
- [x] Unlock `{source}` in 12 approved rows from strict committed receipts and
  rerun readiness; stop three Downed cause rows whose receipt lacks the source.
- [x] Unlock extraction heading/staying for 14 approved rows only on exact
  committed outcome receipts and rerun readiness.
- [x] Unlock nine positive-shield-loss rows only when parsed charge loss is
  greater than zero and rerun readiness.
- [x] Render the 66 newly unlocked lines with three fixed-seed values, apply a
  sentence-form source guard rather than rewording, and report no measured
  grammar failure.
- [x] Verify all 12 24-hour trait/seed pairs, focused/full server tests, web
  tests/build and changed-document checks.
- [ ] Designer review before production enablement or any deferred gate work.

### DIARY VARIETY E2 Part A review handoff (2026-11-29)

- [x] Record the Cautious office/record and Brawler `My` exceptions without
  changing text; update `DL-G-01` exactly and relabel all 12 slot-position
  failures to M. Verify all 100 candidate sets retain J/M/O.
- [x] Update the `EL-B-03` protected baseline and `{activity}` grounded-slot
  dictionary; rerun the C5 lexical screen with no failures.
- [x] Remove exact item gates only from `SI-B-02`, `SI-C-05`, `SI-G-05`,
  `SI-H-05`; audit the other approved gates and find no wording mismatch.
- [x] Add `DiaryVariety:NewPoolLegacyWeight` (K=8) and blend private eligible
  new lines with the full legacy pool through the existing
  `NarrationSelectionMemory` only.
- [x] Verify 24h × seeds 101/202/303 × four traits: no trait gets worse on
  previous-20 or previous-50; all gameplay identity pairs match.
- [x] Run focused/full server tests, web tests/build, local links and diff.
- [ ] Designer go-ahead for Part B slot building.

Part B remains unstarted. Do not enable the production flag, approve opportunity
names, broaden item/robot/condition/personality/empty-search/cargo/departure
gates, or commit/push. See the [E2 Part A report](DIARY_VARIETY_E2_PART_A_REPORT.md)
for exact blend math, all 35 event-kind counts, tests and the historical checker
limitations.

### DIARY VARIETY E1 review handoff (2026-11-29)

- [x] Record 114 as-written and 38 rewritten priority decisions; keep 472
  candidates unapproved. Preserve `EL-B-03`'s protected designation and move
  `SX-C-01` from `{opportunity}` to `{location}` with the empty mapping intact.
- [x] Load exactly 152 approved rows into the separate production aside catalog;
  keep the D3 fixture separate and leave `DiaryVariety:NewPoolEnabled` false.
- [x] Keep D3 private-event, approved-status, recency and fallback behavior;
  add an internal selection-readiness bit so 135 S/G/U or item/robot-gated
  approved lines cannot fire before their missing dependency is ready.
- [x] Verify flag-off fixed-seed text/canonical compatibility, schema content,
  the full server suite, web tests/build, changed links and diff whitespace.
- [x] Measure flag on versus off for 24 simulated hours, seeds 101/202/303 and
  all four traits; report concentration, repeats, per-kind use/fallback/distinct
  counts, never-fired reasons and gameplay identity.
- [x] Designer reviewed E1's five check failures and supplied the E2 Part A
  rulings recorded in this checkpoint and pilot.

Do not silently resolve the failed Cautious office/record cap, Brawler `My`
opener cap, repeated opening, 12 shape/slot-position checks, or the two
historical checker baselines. Exact approved wording is otherwise preserved.
All 12 on/off pairs matched event logs, rewards, KOs and extractions. The 17
selection-ready lines used 16 distinct IDs; `DL-B-03` did not fire because no
deadline expiry occurred. See the [E1 report](DIARY_VARIETY_E1_REPORT.md) for
the complete SI dispositions, 135-ID dependency list, 136-ID never-fired
list, measurements and changed-file inventory.

### DIARY VARIETY D3 review handoff (2026-11-28)

- [x] Add `DiaryVariety:NewPoolEnabled` with a false default and an empty
  production new-pool catalog; do not read pilot lines.
- [x] Select approved, private, trait/event-matched lines only after committed
  slots, outcome/fact/sign gates and the existing governor; fall back without
  placeholders or a second governor.
- [x] Keep shared events on the current shared aside and preserve the original
  journal, snapshot, thread and event contracts.
- [x] Use private `ItemAllocated.ItemName` for the SI fixture row only; leave the
  C5 pilot and all ten wording proposals unchanged.
- [x] Verify fixed output compatibility, the full server/web suites, build,
  fixture-only 24h measurements, gameplay identity, Markdown links and diff.
- [x] Stop for designer review before D4 or production content approval.

Changed-file inventory, exact metrics, fallback-by-kind counts, all 29
no-match reasons/suggestions and open questions are in the
[D3 report](DIARY_VARIETY_D3_REPORT.md). The only new selector lines are
test-fixture lines; the production narration catalog and production aside pool
remain unchanged. No outcome, rules-version or compatibility-fingerprint value
changed, and no commit or push was made.

### DIARY VARIETY D2 review handoff (2026-11-16)

- [x] Inventory current event narration paths and compare SI retarget options.
- [x] Retarget the read-only SI audit to owner-private `ItemAllocated`; document
  the exact proposed wording changes, without editing the pilot.
- [x] Define and validate a separate version-1 aside schema, an empty production
  mapping and a test-only placeholder fixture; expose approved entries only.
- [x] Verify targeted and full server tests, fixed compatibility fingerprints,
  web tests/build, changed Markdown links, diff whitespace and raw acronym scan.
- [x] Stop before D3. No new-pool selection, flag, rendering or runtime line was
  added. The existing production narration catalog has no aside section.

Changed files: [design](DIARY_SELECTION_DESIGN.md), this ledger,
[contracts](../server/AFKRaiders.Server/Content/NarrationContracts.cs),
[aside reader](../server/AFKRaiders.Server/Content/AsidePoolContent.cs),
[schema tests](../tests/AFKRaiders.Server.Tests/AsidePoolContentTests.cs),
[test project](../tests/AFKRaiders.Server.Tests/AFKRaiders.Server.Tests.csproj),
[fixture](../tests/AFKRaiders.Server.Tests/Fixtures/aside-pool.fixture.json),
[candidate audit](../tools/DiaryVarietyReadOnlyAnalysis/CandidateAudit.cs), and
[coverage runner](../tools/DiaryVarietyReadOnlyAnalysis/SlotCoverage.cs).
The pilot, production catalog, gameplay rules and event contracts were not
modified. The new reader's schema version is separate from the unchanged
production narration catalog schema and content version.

Verification: focused 35/35; full server 569/569; web 28/28 and build passed.
The existing fixed-seed narration compatibility fingerprints passed unchanged.
No cancellation-test rerun or backend restart was needed. Solo coverage was
82,977 events; paired coverage was 135,676 events, including 648 shared
events. Of 152 priority IDs, the pair audit matched 104 private-only, 19 on
both paths, zero shared-only, and 29 on neither. Shared matches are hypothetical
and cannot be trait-voiced on the existing shared path. Exact IDs, before/after
path membership and the ten wording proposals are in the
[design](DIARY_SELECTION_DESIGN.md#pre-schema-event-path-and-si-re-audit-2026-11-16).
D3 must enforce private-only selection, gates before recency and the existing
governor; per-recipient shared asides remain a future journal/snapshot/thread
dependency. Opportunity names and all candidate lines remain unapproved.

### DIARY VARIETY D1 review handoff (2026-11-15)

- Scope and authority: D1 only under the decision row above. The
  [design and preliminary slot coverage](DIARY_SELECTION_DESIGN.md) records
  proposed names, exact sources, missing values and solo-cohort limitations.
  Opportunity names are not approved or enabled.
- Changed files: [design](DIARY_SELECTION_DESIGN.md), [index](START-HERE.md),
  [extractor](../server/AFKRaiders.Server/Content/DiarySlotExtractor.cs),
  [focused tests](../tests/AFKRaiders.Server.Tests/DiarySlotExtractorTests.cs),
  [analysis entry](../tools/DiaryVarietyReadOnlyAnalysis/Program.cs),
  [coverage runner](../tools/DiaryVarietyReadOnlyAnalysis/SlotCoverage.cs), and
  [candidate audit](../tools/DiaryVarietyReadOnlyAnalysis/CandidateAudit.cs),
  plus this ledger. The extractor is not connected to production selection.
- Completed checks: focused extractor 5/5, full server 540/540 in Release,
  Node web tests 28/28, web build and solo 24h slot-count harness passed.
  `npm test` is not a configured script; the existing Node test command passed.
  No backend restart, catalog change, gameplay payload change, or version or
  fingerprint change. No cancellation-test rerun was needed.
- Limitations: audit evaluates documented machine-checkable C5 gates, not human
  semantic or grammar approval. Actual shared awards lack `Awards` in the
  narrator input and shared selection is not per recipient; leave affected
  candidates ineligible unless a safe solution needs no payload changes.
  Opportunity mapping is deliberately empty until approved; a separate test-only
  mapping exercises substitution without approving entries. Solo cohorts do not
  exercise shared encounters.
  D2/D3 have not started; await the designer's D1 review.

**Earlier C4 partial handoff (2026-11-15; superseded by the checkpoint and
current [pilot](DIARY_PILOT_LINES.md)):** Compared candidate rows by ID with
`2123251b75b9a2e02e40b97964cfefdbbe6af202`: 624 retained and 623 changed,
156/155/156/156 by Brawler/Cautious/Gadgeteer/Hoarder. This counts any
cell, including explanatory checks, not just candidate wording. The [interim
table](DIARY_PILOT_LINES.md) records before/after pattern and opener counts.
All five specified lexical pattern counts and My/I openers are within their
per-trait ceilings, but the complete hope family remains unaudited. An
all-token prop-word screen now normalizes possessives and common plurals and
finds no individual prop or material above four per trait; ambiguous semantic
classifications still need review. Appetite appears in 8/5/7/5 candidate texts;
its voice and repetition still need substantive review.
The broader hope-family keyword screen is 54/624 -> 14/624 (2.24%); it
includes some non-hope uses and does not prove all implicit forms were found.
Office keyword/flag union is 17/18/18/18 before completion of the manual metaphor audit.
Labeled modes and shapes meet the numeric targets, but actual modes, grounding
and event-specificity have not been adjudicated. These lexical counts are not
C4 acceptance evidence. The historical checker reports 75 retained
ordinary-stem screens (71 per-set and four per-trait), plus 48 retired
per-set office screens. Its C3 per-set three-stem, hedge, shape and opener
checks currently report no failures; its old concrete classification does
not recognize the new opportunity slot and is not valid for C4. All 14
designer-designated keep texts and modes match C3.

Named empty-search variants depend on an exact committed completion-text
prefix and an empty award; `SearchCompleted` appends award text and another
period, so the prefix is not the whole original message. Empty-award selection
is unimplemented, and missing private allocation messages do not prove an
empty shared award. Normal resolution appears to allocate positive draws
whenever a participant is present, so reachability is unverified and likely absent.
Do not count them as reachable lore coverage without evidence. Downed source
variants require that exact event's damage-source Reason; knockout Reason can
instead contain an entire deadline sentence. Both extraction and selection are
unimplemented, as are PersonalityChanged sign gates.

The SX candidates now include event-bound `OpportunityId` and exact-ID
locker/crate variants; their extraction and selectors are unimplemented.
RX lines require the escape-after-rounds original text: the same
`RobotEscaped` kind can describe overrunning all fighters or no remaining
fighters without reporting a departure. The text gate is unimplemented.
Robot-defeat cargo asides now refer to the cargo resolution following defeat,
not cargo owned by the robot. Six RX candidates were further rewritten to
express their assigned gear, confidence or bureaucracy mode without assuming
an inspection or destination. Re-audit all three changes for event truth, grounding, actual
mode and the individual-prop limit. Three Hoarder cargo lines were also revised
to express their labeled modes while still fitting both cargo outcomes.
Arrival, admission, downed, deadline and empty-pocket candidates were further
revised toward event-related anchors. A reproducible lexical probe now finds
478/624 such candidate anchors across all 100 trait/subfamily sets; this is
not yet a semantic grounding or event-specificity acceptance result. A further
voice pass reduced whole-word Gadgeteer theory/theories from 26 to four lines,
matching C3's four; it also strengthened several slotless event references.

Recent editorial passes strengthened selected search-award and robot-defeat
lines so the asides themselves refer to their committed outcomes, clarified
several packing and recovery lines, and revised some mislabeled optimism and
gear-obsession candidates. The [pattern probe](DIARY_PILOT_LINES.md#diary-variety-candidate-asides-for-human-review)
now reproduces the lexical before/after counts, including both `trophy` and
`trophies`; it does not replace semantic adjudication. The Cautious,
Gadgeteer and Hoarder office keyword/flag unions are each exactly at their
18-line limit. Avoid adding another matching line to those groups; initial My
for Gadgeteer is 17 and initial I for Cautious is 16.

The latest survival and arrival pass found additional interchangeable protected
lines and strengthened several unprotected shield, damage and resilience
asides. A broader office-metaphor search prompted further wording changes and
one added office flag; its remaining ambiguous results still need judgment.
The [all-word prop probe](DIARY_PILOT_LINES.md#diary-variety-candidate-asides-for-human-review)
was rerun, including `trophies`, possessives and common plural forms.
An independent partial semantic baseline audit examined C3 AI, PC, HW, HI and
HS: event-specific 75 pass, 100 fail and 449 unknown; event-related concrete
86 pass, 90 fail and 448 unknown. Those are provisional adjudications, not a
baseline pass rate. The other 20 subfamilies and the comparable full C4 audit
remain open; examples and trait totals are recorded in the pilot.
Further recovery, downed, knockout and deadline rewrites explicitly identify
their event; their actual modes and complete semantic grounding still need
review. Resume with the other 20 C3 subfamilies, then independently adjudicate
all C4 rows and reconcile the twelve protected failures before claiming rates.

The 32 ActivityInterrupted rows received a further event/voice and mode pass,
but that is not a full semantic C4 audit. The expanded 152-ID review queue
identifies slot and selector dependencies, including PC sign gates on
slotless lines, and flags unverified empty-search gates. Protected RS-C-06,
EL-G-03, EL-B-03, SH-C-06, EL-C-03, EL-G-06, RS-H-03, RS-G-06, RS-H-05,
SI-G-04, SH-B-03 and SH-B-06 fail the new event-specific screen as standalone
asides, but cannot be rewritten without violating the designer's explicit
keep instruction; the conflict remains open and those twelve are marked
ineligible for selection. The
empty-search named examples remain excluded from the declared lore-gate count
until their reachability is established.

Latest partial documentation checks: 367 relative Markdown links and fragments
resolved, both embedded pattern and anchor probes ran, all 14 protected texts
and modes matched C3, and `git diff --check` passed before this ledger update.
A direct search found the pre-existing raw undotted acronym in this ledger's
historical C3 verification; the validation helper's zero-match claim was
incorrect. A corrected diff scan found no added standalone occurrence. Only the two
authorized documentation files were modified. These checks do not establish
editorial acceptance; repeat them after the unfinished work.

**Earlier C4 partial handoff (2026-11-15; counts superseded above):** Changed
[DIARY_PILOT_LINES.md](DIARY_PILOT_LINES.md) and
[IMPLEMENTATION_PROGRESS.md](IMPLEMENTATION_PROGRESS.md) only. Changed
candidates: 143 Brawler, 137 Cautious, 142 Gadgeteer and 143 Hoarder.
The PC generic outlook/temperament rewrites and the new packing and arrival
imagery remain repetitive and require further editing and semantic review.
Packing starts for every participant, including empty backpacks; its completion
does not prove contents or extraction. An unsafe draft assuming cargo was
discarded and the 64 packing rows were rewritten with that constraint.
SN now explicitly requires SearchCompleted: empty EncounterResolved still
needs separate candidates or existing narration, rather than passing a search
joke as an encounter. The exact medical-supply reason variants in PC
require the same recipient's committed reason and Mood increase; their
selector and sign extraction are not implemented. All 14 designer-designated
keep texts and modes remain unchanged. The prior 91 legacy failures comprised
37 retired per-set office failures and 54 ordinary-stem failures; the latter
require a fresh recount, not an assumed pass.

Preliminary lexical counts on 624 lines, C3 -> current: A/An openers 174 ->
34; whole-word would/hypothetical/imaginary 137 -> 14;
crown/trophy/medal/diamond/jewel/velvet/gold prefixes 77 -> 2;
curtain/drum/trumpet/brass/fanfare/ovation/fireworks/gong/megaphone/whistle
prefixes 45 -> 2; `At {location},` 111 -> 11;
`here's hoping`/`with luck` 37 -> 0. The stricter stem grouping gives 79,
not the designer's 77, for the earlier preliminary first prop-family count;
the current counts above use case-insensitive word-prefix matches consistently
on both revisions. Per trait B/C/G/H the five current counts are
6/10/9/9, 2/6/3/3, 1/0/1/0, 1/0/0/1, and 3/1/2/5;
the 8% cap is 12 per trait. These counts do not establish the broader
hope-family total, single-prop caps or event fit. Current My openers are
31/23/31/25 and contraction-inclusive I openers are 12/21/10/14; each has
a cap of 18 per trait. Annotated office counts are 15/16/15/20, before the
required keyword-plus-manual union audit. Current mode labels also breach the
6%-22% trait targets, so relabeling alone cannot establish compliance. Shape
counts J/M/O are 63/49/44, 62/51/43, 60/52/44 and 59/53/44 respectively;
all 100 sets contain each shape, but grammar and actual mode still require
review.
Completed checks so far: 624 unique IDs retained, all 14 designated keep
texts and modes unchanged, `git diff --check` passed, and no raw undotted
acronym was added. The full ledger contains one historical raw-acronym
reference predating C4; the historical brief link's missing fragment was
corrected to the existing numbered heading. A subsequent local-link check
found 365 links and no broken targets. Pending:
all semantic and per-set C4 counts, gate/recipient verification, full link
check, final whitespace check, commit and push. The historical C3 checker
does not implement the new grounding rule and must not be used to claim C4
success. An informational run against the partial work reported many C3
failures, including repeated stems, several concrete-set counts, trait mode
shares and trait opener shares; its C3 concrete classification is not valid
for C4. The retained ordinary-stem screen then had 71 per-set plus four
per-trait failures, before subsequent edits; those need a fresh count and a
plan rather than being hidden by the replacement checker. Its legacy output
still includes the now-retired per-set office screen and is not the final C4
failure count.

**Story-system proposal:** [STORY_SYSTEM_PROPOSAL.md](STORY_SYSTEM_PROPOSAL.md) — proposed, awaiting approval. No story-system implementation is active.

### DIARY VARIETY slice 1 - Parts A/B/C/C2/C3 (2026-11-14)

- [x] **Part A - Measure/audit:** [utility](../tools/DiaryVarietyReadOnlyAnalysis/Program.cs)
  now reports independent seeds 101/202/303 per trait at 8h/24h, previous-20/50
  repeats by kind and source pool, pool shares/sizes, top ten exact quotes,
  event fallthrough coverage and Hub entry/unique counts for each stay.
  [Audit](DIARY_VARIETY_AUDIT.md) preserves measured denominators and separates
  source evidence/inference. Tool is outside the main solution/default test run;
  no bin/obj files are tracked.
- [x] **Part B - Presentation/selection:** [client helper](../web/src/journal.ts),
  [component](../web/src/components/DiaryEntryText.vue), [App](../web/src/App.vue)
  and [styles](../web/src/style.css) retain full event records behind details.
  [Event-fit subsets](../server/AFKRaiders.Server/Domain/RaiderCommsContent.cs)
  reuse only existing approved lines. [Narration memory](../server/AFKRaiders.Server/Content/NarrationSelectionMemory.cs)
  is carried by the existing voice checkpoint through
  [simulation](../server/AFKRaiders.Server/Domain/RaidSimulation.cs) and
  [coordinator](../server/AFKRaiders.Server/Domain/RaidCoordinator.cs).
  [Narrator](../server/AFKRaiders.Server/Domain/RaidNarrator.cs) formats the committed
  selection, with no gameplay RNG, timing or decision changes.
- [x] **Bounded acceptance/verification:** [focused tests](../tests/AFKRaiders.Server.Tests/DiaryVarietyTests.cs)
  freeze twelve pre-slice 8h gameplay hashes; all 24 8h/24h pairings match untouched
  `e1dfa85`. Final focused narration/replay/admission-order tests **83/83** and
  full server suite **535/535** passed in Release with `DOTNET_PROCESSOR_COUNT=2`;
  web tests **28/28** and production build passed. The known cancellation-sensitive
  test did not fail, so no cancellation rerun was needed. Populated short/long
  diary and shield receipts passed collapsed/expanded checks at
  360/540/900/1280px, plus keyboard detail expansion. Temporary frontend fixture
  and its Vite process were removed/stopped; user-managed backend untouched.
- [x] **Compatibility explained:** [narration catalog](../server/AFKRaiders.Server/Content/narration-catalog.json)
  changes only `desperanza-narration-v6` -> `v7`. Only
  [narration compatibility fingerprints](../tests/AFKRaiders.Server.Tests/NarrationCompatibilityTests.cs)
  change (all four experimental-arm fixtures include formatted narration).
  Exact old/new hashes are in the audit; rules versions, gameplay/catalog
  compatibility fingerprints, templates and authored pool text are unchanged.
- **Measured limits:** 8h previous-20 before -> after: Cautious 5.38% -> 1.07%,
  Hoarder 25.95% -> 9.42%, Brawler 30.56% -> 12.38%, Gadgeteer 29.28% -> 11.06%.
  Previous-50 after: 16.82%, 27.34%, 27.86%, 27.08%, respectively.
  Cautious meets both experimental targets; Hoarder meets previous 20 only
  (all three seeds, seed 202 narrowly 211/2,111); Brawler/Gadgeteer miss both.
  Hub within-stay uniqueness is unchanged; existing ten-line pool remains.
  The audit lists every remaining fallthrough and three-line exit-pool repetition.
  Technical completion is **not** all-trait repetition/comedy approval.
- **Surprises fixed, no relaxed tests:** initial global-event tie-breaking
  changed quotes under reversed admission order; narration quote ordinals fixed
  eight existing regressions. Outcome comparisons canonicalize random starter
  IDs while preserving references and remove appended quotes from thread logs,
  not their committed mechanical receipts. No outcomes were retuned.
- [x] **Part C - Initial draft-only pilot (superseded by C2 below):** Designer authorized continuation with
  “Proceed to Part C” (2026-11-13). [DIARY_PILOT_LINES.md](DIARY_PILOT_LINES.md)
  initially contained 352 unique candidates: eight lines for each of the 11 audit families
  and four traits, with family-specific committed fields/slots, common rarity,
  per-line fact checks, and an individual approve/edit/reject plus reviewer-note
  row for every line. Cautious voice follows
  [TONE_VOICE.md](lore/content-guidelines/TONE_VOICE.md). Draft provenance is
  stated; no candidate was added to narration-catalog.json or any runtime file.
  No new location, robot or phenomenon name was introduced. Structural counts,
  candidate/review table cells, pilot-local Markdown links, diff whitespace and
  raw `ARC` acronym checks passed. A whole-ledger link scan also found a
  pre-existing unrelated `#product-direction` anchor mismatch.
- **Initial Part C handoff:** drafting complete, pending human line review. Documentation
  checks only; no gameplay test rerun was applicable. No backend restart, commit
  or push. Part C is a proposal, not runtime approval; no combined BAL-4
  measurement is authorized.
- [x] **Part C2 - Designer-requested draft revision (2026-11-13):** Draft-only
  revision and verification complete. The [pilot](DIARY_PILOT_LINES.md) has
  592 unique candidates in 24 outcome-specific subfamilies and 96 trait sets:
  PC 16/trait, measured medium pools eight, rare/provisional pools four.
  Part B retains the factual consequence before the aside; numeric personality
  deltas and exit odds/Greed remain accessible in Event details. Revised asides
  therefore add voice rather than repeat the receipt.
  - **Before -> after:** one -> three shapes; explicit old literal grounding
    lower bound 34/352 -> annotated committed grounding 448/592 (75.68%);
    hedge hits 114 -> zero; false optimism 66 -> four; conservative office/record
    union 61/352 -> 42/592 (7.09%). Stem maxima 3 -> 2/set and
    B/C/G/H 12/12/14/12 -> 8/8/8/8. All sets meet the lexical thresholds.
  - **Verification:** embedded Python procedure matched the executed checker;
    strict checks passed and all 96 reported set counters matched independently.
    Mode recount, readable office inventory, blank review cells, unique IDs/text,
    committed slot/shape and author fit/lore checks completed. Four selected
    existing [presentation tests](../web/tests/journal.test.mjs) passed.
    Pilot/local new links, undotted acronym and `git diff --check` passed.
    The pre-existing unrelated ledger anchor mismatch remains unchanged.
  - **Limitations/handoff:** author fit and lexical screens are not designer
    approval. Search/extraction outcome splits and positive-charge eligibility
    are unmeasured; zero observations do not establish rarity. Pool spacing is
    a drafting hypothesis, not an achieved runtime repeat rate. Uncovered area,
    activity and fallback repeat drivers are recorded in the pilot.
    Next action is human approve/edit/reject plus one reviewer note per line.
    No catalog/runtime, application code, gameplay, rules-version or fingerprint
    changes; no backend operation, commit or push. No broader milestone or
    balance approval is implied.

#### Part C3 - Draft-only designer correction (2026-11-14)

- [x] **Draft revision:** corrected the inflated C2 grounding interpretation rather than
  treating the historical 448/592 annotation count as strict evidence. A
  location slot alone is not concrete. Recount the unchanged C2 baseline under
  the same stricter definition used for C3, and preserve the named keep lines.
- **Committed direction feasibility:** [ChangePersonality](../server/AFKRaiders.Server/Domain/RaidSimulation.cs)
  compares the actual clamped old/new values and emits no event if neither
  changes. The [receipt template](../server/AFKRaiders.Server/Content/narration-catalog.json)
  contains `Greed old -> new; Mood old -> new`. Direction-only draft eligibility
  can therefore use the changed dimension's exact receipt; it must not infer
  direction from the reason, requested delta, latest projection or a different
  event. This is not a structured direction field or an implemented slot
  extractor. Numerical details stay visible; the aside need not expose numbers.
- **ActivityInterrupted feasibility:** [InterruptForExit](../server/AFKRaiders.Server/Domain/RaidSimulation.cs)
  commits the interrupted activity and location. Draft candidates must not
  imply its unfinished reward was earned, another Raider was interrupted, or
  shared deadlines stopped. The audit's previous-50 repeat rate of 58.06%-100%
  justifies priority drafting, not a claim of post-load improvement.
- [x] **C3 checks:** 624 unique candidates and 100 sets, all 592 old IDs
  retained; seven full keep rows unchanged; 152 distinct priority IDs with
  472 backlog IDs. Strict concrete 358/592 -> 519/624; every new set reaches
  60%. All sets retain three shapes and at most three lines per content stem.
  Combined change-synonym maximum 15 -> one/set; PC 54/64 -> 1/64. My 146 -> 43; I 95 -> 41
  (including contractions 114 -> 54). Modes per trait range 6.41%-21.79%;
  gear 192 -> 136 and bureaucracy five -> 41 globally. Hedges zero -> four;
  office union 42 -> 48 (7.69%, trait maximum 8.33%).
- **Explicitly unresolved:** earlier ordinary-stem screen fails in 50 sets
  and four traits; maximum three/set, trait maxima 20/10/16/13. The earlier
  per-set office screen fails in 37 sets, including the unchanged keep
  SH-B-03; one/eight is 12.5% despite the passing trait office shares.
  The pilot reports these 91 screens separately; `--legacy-strict` fails.
  Designer review must resolve sizing/screen conflicts and repeated
  constructions before loading. Draft C3 screen completion is not human
  comedy approval, unrestricted load readiness or broader milestone completion.
- **Lore and handoff:** exact Apology Weather/Overtime Red and
  Anxietick/Passive-Aggressor Drone/Roomba Prime gates use existing mapping
  rows. No candidate needs a new mapping row; the unused Megaspoon Works
  mapping gap is flagged. Brands and landmarks unsupported by these committed
  events are not invented. Area diary, activity start/completion pools,
  travel, allocation and robot rounds remain outside this draft; interruption
  is now draft-covered only. Resume at REVIEW THESE FIRST: human decisions,
  eligibility/voice review and unresolved screens, then separately approve
  any implementation. No application build is applicable to this
  documentation-only revision; no backend was operated.
- [x] **Documentation verification:** embedded C3 checker passed; an
  independent comparison verified all 100 published set tuples, modes and
  all global/trait summary counts. Seven keep rows match the baseline exactly.
  Pilot local links and fragments, raw acronym search and `git diff --check`
  passed. Whole-ledger link validation reports only the pre-existing
  `MULTIPLAYER_REBUILD_BRIEF.md#product-direction` mismatch; it is unchanged.
  Only pilot and ledger are changed for the requested main commit/push.

### BAL-4 independent follow-up arms 4A, 4B and 5 (2026-11-04)

- **Status:** Implemented, independently measured against the Arm 3 cumulative state, and technically verified; experimental only, not balance-certified. Each arm has its own rules version and compatibility fingerprint. Designer decisions from 2026-11-04 are recorded above and in [BAL-4 arms](balance/BAL-4-arms.md).
- **Scope:** Arm 4A changes only High reward weights to 30/30/20/20; Arm 4B changes only weights to 25/30/20/25. Arm 5 changes only early-High eligibility: under 8h, no High offer/admission; from 8h to under 24h, the Arm 3 kit gate; at 24h+, no gate. The world-creation clamp routes blocked Raiders to eligible dangers. No Handler Signals or economy controls, and no content/lore was added.
- **Measured results:** 64 matched seeds, two unattended Raiders, pinned IDs/trader seed, five-second scheduling, recurring autonomous economy, independent 8h and 96h runs, with [0,8), [8,24), [24,48), [48,96) windows. 4A High secured p90 is 256 and its 19.6% whole-run defeat estimate misses the 20% point floor; 4B p90 is 334 and defeat rate 21.3%; Arm 5 has zero [0,8) High settlements, first-24h High KO 36.0%, and defeat rate 22.9%. All arms meet mature secured-value order and the accepted mature High KO band, miss the mature Medium KO band, and retain a negative report-only mature High net guardrail. The under-8h Medium KO shift for Arm 5 is -1.8 points, inside the stated ~2-point noise floor.
- **Verification:** Focused balance/readiness/compatibility tests 68/68; full server suite 512/512 with `DOTNET_PROCESSOR_COUNT=2`; web production build passed. A focused report-generation run verified the 120-seed first-raid cohort intervals. Final diff and Markdown path-link checks are recorded with this checkpoint. Tests used isolated artifacts because a user-managed server process held the normal build outputs; that process was not stopped or restarted.
- **Limitations and handoff:** Each cohort is simulation evidence, not a player population; 64 seeds leave broad intervals and seed-path effects. The fixed-world first-raid cohort bypasses Arm 5 admission. Arm 3 admission/jackpot telemetry is incomplete for per-window comparisons. No combined 4B+5 run was made. Designer to select Arm 3/4A/4B reward weights, decide whether to retain Arm 5, and explicitly authorize or decline any combined confirmation. No BAL-3/ECON-3 work, commit, push, or backend restart.

### BAL-4 experiment arms 1-3 (2026-11-03)

- **Status:** Implemented and measured under the 2026-11-03 designer decisions (recorded in the decision-authority row and the [BAL-4 proposal](balance/BAL-4-proposal.md)); experimental, not balance-certified. One lever per arm, each a delta from the measured first arm, each with its own rules version and compatibility fingerprint for easy reverts: Arm 1 `desperanza-bal-4-arm1-v1` restores High robot HP 45 (reversal of the first arm's 45->40 only); Arm 2 `desperanza-bal-4-arm2-v1` lowers cap-overflow sell-back to `floor(0.25 x catalog value)` (Aspperigo 16 / Vernerider 35 / Temptrest 70 / Kettle 0), keeping the cap of four and deterministic retention; Arm 3 `desperanza-bal-4-arm3-v1` adds the first-24h new-Raider High readiness gate (age clock = deterministic server-owned enrollment time; kit = usable equipped weapon, carried Medical supply, unbroken shield; blocked Raiders fall back to the policy's next-best danger and High worlds are never created when only gated Raiders are eligible). Arm 4 (jackpot re-check) was not started.
- **Measured outcomes (full tables and intervals in [BAL-4 arms](balance/BAL-4-arms.md)):** Arm 1 brings the High participant-fight defeat rate to 24.5% (19.7-29.3%; inside the accepted provisional 20-30% band) and restores the mature secured-value order High 225.65 > Medium 115.56 > Low 96.34; mature High KO is 24.2% (21.3-27.4%), straddling the 25% band floor; opening [0,8) High KO stays above the onboarding band (60.9%). Arm 2 halves liquidation receipts 90,430 -> 42,797 coins with no liquidity harm in the failure/reserve diagnostics; risk outcomes track Arm 1. Arm 3 lowers the first-24h aggregate High KO to 38.5% (meets <=45%) via 13 admission blocks plus the world-creation clamp (early High settlements 115 -> 83), nudges [0,8) Medium to 30.4%, and leaves mature High at 25.1% (22.0-28.3%); the report-only mature High net-asset guardrail is negative in all arms and clearly negative in Arm 3 (-46.74, CI -84.03 to -10.87). The rerun fresh first-raid High cohort replaces the stale 57.9% figure: 32.5% starter / 20.0% staged extraction (staged is worse because medical prolongs unwinnable robot fights). Mature medical ranges are met everywhere; mature Medium KO stays below its band (hazard-driven; deferred to BAL-3 per decision 4).
- **New diagnostics (all arms):** closing-coin percentiles per Raider, failed weapon/supply purchases, unaffordable due repairs, below-reserve commits, High secured-value p50/p90/p99 and leave-jackpot-out, High admission funnel (offered/started/settled/gate-blocked), time-to-next-admission, and the starter/staged first-raid High cohort, implemented in [RaiderStatistics.cs](../server/AFKRaiders.Server/Domain/RaiderStatistics.cs), [RaiderEconomyPolicy.cs](../server/AFKRaiders.Server/Domain/RaiderEconomyPolicy.cs), [RaidCoordinator.cs](../server/AFKRaiders.Server/Domain/RaidCoordinator.cs), and [BalanceMeasurementTests.cs](../tests/AFKRaiders.Server.Tests/BalanceMeasurementTests.cs).
- **Verification:** per-arm full server suite with `DOTNET_PROCESSOR_COUNT=2` (476/476, 476/476, 486/486 — ten new [HighReadinessGateTests.cs](../tests/AFKRaiders.Server.Tests/HighReadinessGateTests.cs) covering the eligibility truth table, young-deploy kit invariant, non-starvation fallback, funnel consistency, determinism and absent-vs-polled parity); updated [WeaponInventoryCapTests.cs](../tests/AFKRaiders.Server.Tests/WeaponInventoryCapTests.cs) quarter-value and Kettle-zero receipts; per-arm 8h/96h 64-seed harness runs with conservation/cap assertions; web production build; `git diff --check`; Markdown path-link checks. No backend restart, commit, or push.
- **Limitations:** arm-to-arm deltas in windows a lever cannot touch are seed-path knock-on, bounding the design's noise floor; the [0,8) High cell stays small and hazard-dominated and no measured lever brings it under 45%; the gate cohort enrolls all Raiders at t=0, so mixed-age populations are unsimulated; 25% sell-back is a single point with no dose-response or no-cash comparison; simulation evidence only.
- **Next action:** Designer accept/hold decisions (sell-back rate, mature High band floor, [0,8) High cell / gate-kit extension, jackpot weights / deferred Arm 4). Recommended keep: cumulative Arm 3 state. No BAL-3 or ECON-3.

### BAL-4 experimental implementation and measurement (2026-11-02)

- **Status:** First arm implemented and measured by user direction; BAL-4 remains in progress for designer review and is not balance-certified. Values: High HP 40 with raw damage 18/four rounds; High reward weights 25/25/15/35 at the existing two-slot structure; four owned weapon instances across all sources with deterministic half-catalog-value overflow liquidation.
- **Bounded scope:** Keep Medium profile/risk staging and all shield prices, repair curves, and wear multipliers unchanged. Do not start BAL-3 or ECON-3. Preserve trader-only Temptrest, one weapon wear per successful raid, deterministic unique ownership/allocation, once-only settlement, and autonomous Raider economy/no Handler economy controls.
- **Measured outcomes:** In the 64-seed candidate, High KO was 64.0% at [0,8) and 22.9% at [48,96); Medium was 29.7% and 7.7%. Late secured value order was High 319.10 > Medium 114.10 > Low 95.88 per raid, but net-asset order varied by window. The cap liquidated 2,551 weapons for 97,130 coins, bounded stock to four, and flagged material inflation risk. See the linked report for danger/trait denominators and intervals.
- **Verification:** Server suite 476/476 after updating the High solo Vernerider expectation for the 40 HP profile; web production build passed. Matched candidate harness passed 64 seeds at 8h and 96h. `git diff --check` and link checks completed; two old missing historical ledger links remain documented. No backend restart, commit, or push.
- **Unresolved/deferred:** Whether targets apply per window, whether reward order is secured loot or net assets, the next High/Medium risk candidate, 50% liquidation versus a lower/no-cash sink, and shield retuning. Do not start BAL-3 or ECON-3.
- **Next action:** Present the measured first-arm outcomes for designer review. If continuing, use an isolated follow-up candidate rather than combining more levers without a causal plan.

### Documentation cleanup (2026-11-02)

- In `IMPLEMENTATION_PROGRESS.md`, reconciled the handoff checkpoint, historical BAL plan/table, BAL-1S proposal and BAL-0/BAL-1/BAL-1S/BAL-2 status/next-step notes; corrected High equipment-gate wording and recorded the open robot-damage and in-memory persistence decisions.
- In `GAME_DESIGN.md`, reconciled the historical High-combat interpretation, Shield Layer data model and 2026-10-10 shield-restoration note. In `MULTIPLAYER_REBUILD_BRIEF.md`, relabeled the duplicate 2026-10-23 shield-decision note as historical; checked `AI_SYSTEMS_DESIGN.md` and found no stale balance claims to change.
- Documentation only: no runtime, content, test, rules-version or fingerprint changes; BAL-3, BAL-4 and ECON-3 were not started.

### Web-client Arm 3 rules-version alignment (2026-11-08)

- **Status:** [x] Verified. The web client now requires the server's current `desperanza-bal-4-arm3-v1` rules version; README current-version/startup guidance already matches.
- **Scope:** [App.vue](../web/src/App.vue) compatibility constant and current-version notes in this ledger, [BAL-4-arms.md](balance/BAL-4-arms.md), and [BAL-4-proposal.md](balance/BAL-4-proposal.md). Preserve historical first-arm measurement versions and fingerprints; no server, gameplay, balance-selection, or backend-restart changes.
- **Verification (2026-11-08):** `Set-Location web; npm run build` passed (Vue/TypeScript check and Vite production build); exact client/server/README version agreement confirmed; local Markdown path links in all three updated documents resolve; `git diff --check` passed.
- **Limitations and next action:** Compatibility alignment only, not new balance certification. Active implementation cleared; retain the existing designer balance-review next step. No backend restart.

### Historical web-client rules-version alignment (2026-11-02)

- **Status:** Verified at that checkpoint. The client compatibility check and README current-version/startup guidance then used `desperanza-bal-4-v1`, matching `RaidSimulation.RulesVersion` at the time; superseded by the Arm 3 alignment above. Copilot instructions require keeping those three references aligned when the server version changes.
- **Scope:** Updated [App.vue](../web/src/App.vue), [README.md](../README.md), and [.github/copilot-instructions.md](../.github/copilot-instructions.md). Historical BAL-2 measurement references remain unchanged; no server or gameplay behavior changed.
- **Verification:** Compared the client and README values with the server constant; `Set-Location web; npm run build` passed; `git diff --check` passed.

### BAL-2 - Danger robot tiers and defeat rewards (approved 2026-11-01)

- **Status:** [x] Technically verified 2026-11-01 under the user's approval of the revised [proposal](balance/BAL-2-proposal.md) (historical; see [BAL-4-proposal.md](balance/BAL-4-proposal.md) for current values). This bounded slice is not balance certification or authorization for BAL-3/BAL-4 work.
- **Bounded scope and frozen contracts:** Experimental profiles Low 12/8/3, Medium 22/12/3, High 45/18/4 at 5s; exactly two shared defeat rewards replace selected Depot draws; contribution-ranked round-robin; remove Depot search delay/personality gain; keep existing extraction/pocket/KO behavior; preserve weapon inventory and defer caps/liquidation to BAL-4. Keep BAL-1/BAL-1S values, trader-only Temptrest, once-per-raid wear, deterministic ownership/allocation, and once-only settlement. Solo High is an aspiration, not an equipment gate; no nonlethal floor.
- **Implemented:** [RaidSimulation.cs](../server/AFKRaiders.Server/Domain/RaidSimulation.cs), [RobotDefeatRewards.cs](../server/AFKRaiders.Server/Domain/RobotDefeatRewards.cs), [RaidCoordinator.cs](../server/AFKRaiders.Server/Domain/RaidCoordinator.cs), [loot-catalog.json](../server/AFKRaiders.Server/Content/loot-catalog.json), narration/contracts, and balance telemetry/tests implement the profiles, replacement/allocation, provenance intake, and measurement path. BAL-1/BAL-1S values, trader-only Temptrest, once-per-raid weapon wear, deterministic ownership/allocation, and once-only settlement remain unchanged. No commits, pushes, or user-managed backend restarts.
- **Verification:** Focused BAL-2/combat/narration suite 41/41 before the added backpack-retention regression, which passed 1/1; final full server suite 472/472 with `DOTNET_PROCESSOR_COUNT=2`. Two earlier default-parallel full runs hit the existing timing-sensitive CommsAndPacing cancellation test; that test passed isolated 1/1 and in the final full run. Focused coverage includes exact reward replacement, eligibility, capped contribution, deterministic ties/allocation, existing-backpack retention, stash overflow, robot escape, KO/pocket/extraction ownership, retries, and absent-versus-polled telemetry parity. Web Node tests 24/24 and production build passed. Final `git diff --check` and BAL-2 path-link checks passed.
- **Measurements:** [BAL-2-measurements.md](balance/BAL-2-measurements.md) reports paired BAL-1S/BAL-2 cohorts at 8h and 96h, 64 seeds per run, with danger/time windows. KO, High defeat, weapon flow, value and shield-progression departures remain diagnostics; no BAL-1/BAL-1S retuning or BAL-3/BAL-4 work was started.
- **Limitations:** No browser multiplayer session was run. Cohorts are simulation evidence, not live-population or balance certification; trait-stratified results and seed-cluster uncertainty are not reported. The report distinguishes standalone 8h totals from half-open `[0,8)` window counts.
- **Proposal review history:** The original untracked proposal and related dirty documentation were reviewed in the existing `main` worktree at HEAD `d522970bb53d5e74a9717ad3334cf2974a316cbf`; no implementation branch was required. The cap-four normalization/liquidation alternative remains explicitly unselected. The selected legacy tech definitions are pinned to `afk-raiders` revision `f62d088a41da951a1fbe9ed7215d2957a933ce50`.
- **Next action:** No remaining BAL-2 implementation action. Carry reported balance departures into a future separately approved review; do not silently begin BAL-3/4 tuning.

### BAL-1S - Shield tiers, wear, and paid autonomous repair (2026-11-01)

- **Status:** [x] Verified 2026-11-01 as a technical slice. Balance is experimental until BAL-4; this does not complete any broader milestone.
- **Gates:** BAL-1 is merged in latest `origin/main` at `e6df3904c3117d279d542c3cbbf175eb8cd259f5`; clean branch `bal-1s-shield-tiers`. The isolated shield lab rebased onto BAL-1 (three admission-signature conflicts resolved, no lab code imported) and ran paired 64 seeds x two Raiders x 96h (22,800 production / 22,646 lab settlements). Late Medium/High lab KO is 4.04/14.17% (pre-BAL-1 lab 14.8/27.1%), late Heavy share 35.54% (5.8%), late shield spend 21.46 coins/raid (~16). These are material departures attributed to BAL-1 weapon relevance plus full-hit mitigation, but not contradictions of the accepted defaults: shields still help in the intended direction, tiers progress, unshielded streaks stay bounded. Gate 3 passed with departures recorded; an earlier draft's stop was superseded by the implementation request. Full tables: [gate note](balance/BAL-1S-post-BAL-1-gate.md).
- **Implemented (contract section 9 of the BAL-1S handoff):**
  - [Shields.cs](../server/AFKRaiders.Server/Domain/Shields.cs) is pure integer `ShieldRules`. Light/Medium/Heavy (Green/Blue/Pink) have charge 40/70/100 and mitigation 421/462/496 permille; full-hit mitigation while charge >= 1 and durability > 0, with a per-raid permille remainder carry (no per-hit floor). Charge spent = min(charge, damage). Recharge trigger is floor(max*3/8) = 15/26/37; rechargers give +20/+35/+50 charge only, capped. Wear in centi-points = chargeSpent/max x 20 points x danger 1/1.5/2, clamped at 0. Repair cost for m points = ceil(price x (0.25s + 0.35s^2)), s = m/100, in exact integer arithmetic.
  - [shop-catalog.json](../server/AFKRaiders.Server/Content/shop-catalog.json) (schemaVersion 2) adds three unlimited standing Gear Weirdos shields at 30/90/300 with placeholder parody names Courtesy/Reasonable/Excessive Bubble; [CatalogContent.cs](../server/AFKRaiders.Server/Content/CatalogContent.cs) validates them.
  - [RaidSimulation.cs](../server/AFKRaiders.Server/Domain/RaidSimulation.cs) snapshots the owned shield on admission, refills charge only, reports wear and KO loss. Rules version `desperanza-bal-1s-v1`.
  - [RaiderEconomyPolicy.cs](../server/AFKRaiders.Server/Domain/RaiderEconomyPolicy.cs) `DecideShield`: missing shield -> buy the highest tier affordable above reserve, else an emergency Light that may waive the reserve, else deploy unshielded (never wait). Owned shield -> highest affordable upgrade above reserve first (full durability, old one discarded, no trade-in), else repair at the trait threshold (Cautious 75, Hoarder 50, Gadgeteer 50, Brawler 25) with the largest affordable block >= 10 points (or the full remainder below 10). Reserve is preserved except at zero durability. Priority: weapon, shield, supplies, staging.
  - [RaidCoordinator.cs](../server/AFKRaiders.Server/Domain/RaidCoordinator.cs) persists shield tier/centi-durability on the Raider record. One free initial Light. Settlement applies wear or, on KO, removes the equipped shield once (`hub:shield-lost:{raid}:{slot}` journal). A Gear Weirdos shield desk errand stop re-decides against actual coins at commit via a dedicated affordability-checked purchase path (not `TraderCycleStock.TryBuy`), journals each purchase/repair once, and never overdraws.
  - [RaiderStatistics.cs](../server/AFKRaiders.Server/Domain/RaiderStatistics.cs) adds per-danger deploy tier, weak/broken starts, durability lost, shields lost, shield purchases/upgrades/repairs/spend and unshielded streaks. The BAL-0 report gains a Shields section. [NarrationContracts.cs](../server/AFKRaiders.Server/Content/NarrationContracts.cs)/[narration-catalog.json](../server/AFKRaiders.Server/Content/narration-catalog.json) add six committed-event shield lines.
  - Web: [App.vue](../web/src/App.vue) shows a read-only tier-colored shield card ([style.css](../web/src/style.css)); [RaiderStatsPanel.vue](../web/src/components/RaiderStatsPanel.vue) adds shield rows. No Handler shield controls.
  - Lore: [PARODY_MAPPING.md](lore/PARODY_MAPPING.md) and [traders.md](lore/entities/traders.md) record original names. The reused "mostly theoretical, emotionally proven" phrase comes from legacy `src/content/hub_events.json` at `4deaef9fb3dc678a38bdc9637bf44bbb78f3ea10`.
- **Assumptions/changes from the contract (experimental):** the shield desk re-decides with actual coins at commit; an upgrade picks the highest affordable tier above reserve; the shield reserve equals the preparation plan's `ReserveFloor` (max of trait percentage reserve and equipped-weapon repair cost); the <10-point remainder branch is unreachable under current thresholds (missing >= 25), so a visit makes at most one repair block. Shield names are placeholders.
- **Production evidence (BAL-0, 64 seeds x two Raiders):**
  - 8h: 2,189 settlements, n 720/1253/216; KO 0.1/25.3/38.9% (BAL-1: 0.0/25.9/48.9%).
  - 96h: 22,508 settlements, n 8367/9345/4796; KO 0.2/7.7/16.3% (BAL-1: 0.1/11.4/29.4%). By difference 8-96h is about 5.0% Medium / 15.2% High, matching the lab's 4.04/14.17%.
  - 96h deploy tiers none/L/M/H: 1.4/12.0/57.4/29.1% (High 39.2% Heavy); spend 20.67 coins/settled raid (lab late 21.46); 176 unshielded streaks, mean 1.84, max 10; 1,415 shields lost on KO. [Full report](balance/BAL-1S-measurements.md).
  - High KO measured 16.3% here, below the then-proposed band. **Superseded:** BAL-2 and the measured BAL-4 arms later changed the High profile and rewards; under the BAL-4 arms (2026-11-03) mature-window High KO is 24-25%. See [BAL-4 arms](balance/BAL-4-arms.md).
- **Changed existing expectations:**
  1. `CatalogContentTests.UnsupportedSchemaVersionIsRejected` uses schemaVersion 1 for the shop, since 2 is now valid.
  2. `WeaponCombatTests` coordinator snapshot reference passes the admitted shield.
  3. Compatibility fingerprint `7F1BBE6E...BEBA` -> `540CCFA67C81A1309930306C631271080CF31E956A6ECAEF6E8F1B35239571AB`.
  4. G6 frozen cohort: the High ordinary-median band widened to 900-1230s (staged High median 1230s, n=17) and the >=5pp danger steps compare integer counts (>=12 of 240). Starter Medium/High lands exactly on 151 vs 139, which the floating-point subtraction rejected.

  G6 extraction shifts versus BAL-1, all other thresholds unchanged and passing: staged High unattended 34.6% -> 56.3%; starter High 1.25% -> 57.9%; staged Medium 62.1% -> 76.7%. The old code mitigated only `floor(charged part x 0.4)`; the contract's full-hit mitigation with carry raises survival. BAL-4 owns retuning. **The 57.9% starter High extraction is a BAL-1S-era figure and is superseded:** rerun 2026-11-03 under the BAL-4 arms rules (High 45/18/4, BAL-4 rewards), the fresh 120-seed x 2-Raider first-raid High cohort extracts 32.5% (starter) and 20.0% (staged); see [BAL-4 arms](balance/BAL-4-arms.md).
- **Verification (2026-11-01):** new [ShieldTests.cs](../tests/AFKRaiders.Server.Tests/ShieldTests.cs) 32/32. These cover carry exactness and tier order at 8/10/22/30 damage, with a floor-only implementation proven to fail at 8/10; bounds, triggers, wear and exact repair fixtures; trait thresholds, reserve, zero-durability waiver and minimum block; upgrade-before-repair; buy/emergency/unshielded; no-overdraw and priority across seeds and coins; admission refills charge only; once-only purchase commit with projection; KO removal once and next-visit single decision; absent-versus-polled parity with persisted wear across 32 seeds; rules version. Focused catalog/balance/G6 (18/18)/weapon/narration suites passed. Final full server suite 444/444 (`dotnet test tests\AFKRaiders.Server.Tests\AFKRaiders.Server.Tests.csproj`). Web: Node tests 24/24 (`node --test` over `web\tests\*.test.mjs`) and `npm run build` passed. BAL-0 runs at 8h and 96h with 64 seeds. `git diff --check` passed.
- **Limitations:** balance is experimental; High KO undershoots its target and the Heavy share and spend are high; G6 High bands are near their edges. Shield names need approval. In-memory persistence only. No two-browser manual check was run; shield UI is covered by the build and projection tests.
- **Next step:** BAL-2 was subsequently implemented and verified above. Any BAL-4 tuning requires separate approval; no follow-on balance slice is active.

### UI-R6 - Backpack action-group layout regression (2026-10-22)

- **Status:** [x] Verified 2026-10-22.
- **Scope/prerequisites:** Existing UI-R1 rarity styling and UI-R2 manifest fix. The earlier intrinsic-width fix targets direct appraisal buttons, but backpack buttons live inside an action group. Keep item descriptions readable and actions compact without changing inventory, pocket/appraisal behavior, lore, equipment or server contracts. No unresolved decisions.
- **Implemented:** [style.css](../web/src/style.css) gives backpack copy a 160px flex basis, lets rows wrap, and gives the action group intrinsic sizing with compact buttons. At narrow widths actions move beneath the copy instead of consuming its width. Other item-row surfaces retain their existing layout. [backpackLayout.test.mjs](../web/tests/backpackLayout.test.mjs) pins the scoped layout rules; [README](../README.md) documents the presentation and test command.
- **Acceptance:** [x] Populated short/long names, flavor and long instance IDs remain readable; [x] Pocket/Appraise group and pocket-selected Appraise-only state fit without horizontal overflow; [x] collapse/expand restores populated content; [x] frontend build and focused regressions pass.
- **Verification:** `npm run build` in `web` passed (Vue type-check and production bundle). `node --test web\tests\backpackLayout.test.mjs web\tests\armament.test.mjs web\tests\rarity.test.mjs` passed **8/8**. Isolated Vite/browser fixture rendered the actual backpack template and collapse template with local Vue state at **1440/1060/1000/800/390/320px**, both pocket states and collapse/expand. Item-copy widths ranged **168.1-304px**, action groups stayed **67.4/133.7px**, and all measured rows/actions fit without page overflow. At 1060px, removing only the four new CSS rules reproduced reduced copy width (**121.6px**); restoring them gave **267.3px**.
- **Limitations/next action:** Browser verification used DOM geometry and fixture-local pocket actions, not live inventory mutations or screenshots. The isolated frontend was stopped; no user-managed backend restart or gameplay changes. UI-R6 completes only this presentation fix. The historical handoff listed BAL-1, then ECON-3; BAL-1, BAL-1S and BAL-2 are now verified, and the current checkpoint controls any later work. ECON-3 was not started here.

### COMMS-6 - Grounded possessive names in ambient asides (2026-10-22)

- **Status:** [x] Verified 2026-10-22 (deterministic validation and delivery).
- **Scope/prerequisites:** COMMS-5 already accepts 8-400 characters. The user's 226-character example fails `UnknownProperNoun:Tunnel's`, not length: context approves `Tunnel` but the guard compares the possessive verbatim. Normalize possessive suffixes for validation only, preserving accepted text and using the same guard at generation and delivery.
- **Decisions:** User requests allowing this example. Permit possessives only when their base names are already approved by authoritative context; preserve unknown-name, actor/outcome, length, sentence, timing, admission and fallback checks. No new lore, prompt changes, gameplay changes or unresolved decisions.
- **Implemented:** [OnnxGenAiNarrativeGenerator.cs](../server/AFKRaiders.Server/AI/OnnxGenAiNarrativeGenerator.cs) compares ASCII `'s` possessives using their base term for both proper-name approval and actor/outcome denials, leaving accepted prose intact. Existing context exemptions remain narrow; possessives cannot evade denied-word checks. Both validator entry paths share this normalization.
- **Acceptance:** [x] Exact 226-character example accepted intact; [x] context-approved location/condition/robot possessives accepted; [x] unknown names and non-context robot names rejected; [x] possessive actor/outcome terms still denied; [x] journal/thread delivery preserves facts, owner filtering and duplicate-callback behavior; [x] existing 400-character boundary tests remain passing.
- **Verification:** `dotnet test tests\AFKRaiders.Server.Tests\AFKRaiders.Server.Tests.csproj --no-restore -p:OutputPath=bin\Comms6Verification\ -p:UseAppHost=false '-p:DefaultItemExcludesInProjectFolder=**\artifacts\**' --filter "FullyQualifiedName~CommsAndPacingTests|FullyQualifiedName~StructuredPromptTests|FullyQualifiedName~NarrativeEnrichmentTests|FullyQualifiedName~NarrationCompatibilityTests"` passed **114/114**, zero failed/skipped, with server/test builds passing. Test-tool discovery found no tests, so the repository runner was used. Initial `BaseOutputPath` attempts hit nested historical build artifacts/Windows path limits; attempts overriding the full default exclusion list produced duplicate generated attributes. The successful command retains SDK bin/obj exclusions and excludes historical artifacts without repository configuration changes.
- **Limitations/next action:** `git diff --check` passed. No full suite, native inference sampling, browser checks or gameplay/frontend changes. No user-managed backend restart; loading the fix requires a user-managed restart and clears in-memory sessions/results. Resume ECON-3; this lexical correction does not close broader AI comedy/pacing or balance gates.

### LOSS-1 - Carried equipment lost on defeat (2026-10-22)

- **Status:** [x] Verified 2026-10-22. User confirmed equipped-gun loss along with other carried items, retaining the one-item Secret Hidden Pocket exception. Home weapons, supply stock, stash and coins remain safe.
- **Scope/prerequisites:** Existing serialized, deduplicated terminal settlement and autonomous preparation. Remove the equipped weapon on knockout before planning arrival preparation; successful extraction retains existing weapon wear and unused-supply returns. Preserve existing backpack loss, pocket salvage and free Tea Kettle recovery. No damage, loot, purchase or repair tuning.
- **Implemented:** [RaidCoordinator.cs](../server/AFKRaiders.Server/Domain/RaidCoordinator.cs) removes only the equipped instance within once-only settlement, clears its equipped reference, emits an owner-private `WeaponLost` journal receipt and adds a factual return-report highlight before scheduling recovery. Successful extraction still wears the equipped weapon by one point. Existing carried-supply loss and pocket salvage remain unchanged. Server/client advertise `desperanza-loss-1-v1`.
- **Coupled recovery correction:** The initial broader recurring-raid run encountered `Preparation repair failed coordinator validation`; isolation and a broader rerun passed before the correction. Inspection identified that a free repair could be rejected using the reserve of a different, stronger owned weapon selected later in the plan. [RaiderEconomyPolicy.cs](../server/AFKRaiders.Server/Domain/RaiderEconomyPolicy.cs) now carries the repaired weapon's planning-stage reserve separately, and the coordinator validates repair against that reserve. Future purchases still use the final equipped weapon's reserve. The focused regression models a broken free Tea Kettle, a usable found Aspperigo and only 10 coins; repair planning/prices/trait thresholds are unchanged. This explains a concrete validation mismatch but does not reconstruct the random trader state from the initial failure.
- **Acceptance:** [x] Equipped weapon lost once on knockout; [x] unprotected haul lost and designated pocket item retained; [x] home equipment/stock/coins unaffected by death settlement; [x] successful extraction retains existing wear; [x] repeated concurrent scheduling cannot duplicate losses or settlement; [x] autonomous preparation subsequently equips usable replacement equipment without resurrecting the lost instance.
- **Verification:** Final Release command selected `SurvivalMechanicsTests`, `NarrationCompatibilityTests`, `RaiderEconomyTests`, `FoundWeaponSettlementTests`, `TraderStockTests`, `RaidCoordinatorTests`, `G6RiskRewardTests` and `RaidSimulationTests`: **88/88 passed**. The survival cohort runs 32 deterministic seeds with and without pocket protection, checks both defeat and extraction and advances recovery after defeats. `node --test web\tests\*.test.mjs`: **22/22 passed**. `npm run build` and `git diff --check` passed. Compatibility fingerprint changed intentionally for the advertised rules version only; simulation event rules are otherwise unchanged.
- **Limitations/next action:** No full server suite, browser verification or live-server restart. No UI layout, new flavor, damage, drop-rate or trader-balance changes. Existing owned weapons are not retroactively removed for earlier defeats. Resume ECON-3; the following user ideas are explicitly deferred, not implemented or approved tuning.
- **Explicitly deferred balance work:** User reports rapid gun/medical accumulation and suggests stronger Medium/High threats, additional shared robot encounters, or shared activities causing modest HP damage. Measure extraction/death rates, healing consumption, weapon/medical inflow and outflow by danger before choosing changes; existing severe High-balance limitations make blanket damage increases inappropriate without evidence. No new activities or damage changes authorized in this slice. Phased plan: [BAL](#bal---danger-difficulty-weapon-relevance-and-robot-loot-plan-proposed-2026-10-22).
- **Proposed statistics follow-up (user request):** Server-recorded deaths/extractions, robot encounters/victories/losses, actual other-Raider encounters, healing use, and weapons gained/lost, split by danger where useful. Define encounter/outcome counting and retry deduplication from committed events; do not count projections, repeated combat rounds or saved opponents as new encounters. Distinguish in-memory/session totals from durable lifetime stats, which require persistence. Broader combat wins/losses must not imply direct PvP is implemented. UI scope, precise counters and persistence remain to be agreed; record as future work, not part of LOSS-1 or approval to expand ECON-3.

### BAL - Danger difficulty, weapon relevance and robot loot plan (proposed 2026-10-22)

- Historical design and planning notes; current implementation status is in the linked entries below.
- **Status:** [BAL-0](#bal-0---raider-stats-balance-report-and-supply-staging-fix-verified-2026-10-22) technically verified 2026-10-22; [BAL-1](#bal-1---weapons-matter-2026-11-01), [BAL-1S](#bal-1s---shield-tiers-wear-and-paid-autonomous-repair-2026-11-01) and [BAL-2](#bal-2---danger-robot-tiers-and-defeat-rewards-approved-2026-11-01) technically verified 2026-11-01. BAL-3/BAL-4 remain unapproved proposals. Values remain experimental, not validated balance.
- **User decisions (2026-10-22):**
  - KO and healing targets in BAL-4 accepted.
  - Solo High is a **balance aspiration**: stronger healing and a lasting shield should improve sustainable unattended survival. The 2026-11-01 BAL-2 approval explicitly allows favorable lesser-loadout wins; there is no equipment gate or nonlethal floor. A shield at 0 durability provides no protection.
  - Weapons keep wearing once per raid, not per round, but repairs should be expensive.
  - Temptrest AR stays trader-only; High robots will not drop it.
  - Measurement must be reviewable, not only held in server memory.
  - Shields need tuning (added 2026-10-22, see BAL-1S). Shield durability is not restored automatically when the Raider returns. It must be repaired with coins in Desperanza, and the repair costs more the more durability is restored.
- **Assumptions taken while the user was unavailable (experimental, 2026-10-22):**
  - Historical assumption, superseded by BAL-1S: shield charge and durability were proposed as per-raid rather than owned equipment. The implemented owned shield and its durability persist between raids; harder dangers still wear shields faster.
  - Repair cost will scale with missing durability; amounts set in BAL-4.
  - BAL-0 is reviewed through a regenerated balance report file and an in-game Handler Stats panel (session scope, cleared on server restart until persistence is chosen).
- **User goal:** Medium/High raids should require more healing and stronger guns, may add shared robot encounters or shared chip-damage activities, and harder robots should drop higher-end loot.
- **Historical BAL-0 findings (2026-10-22, before BAL-1/BAL-1S/BAL-2):**
  - **Weapons do not affect combat.** [RaidSimulation.cs](../server/AFKRaiders.Server/Domain/RaidSimulation.cs) deals a fixed `RobotDamagePerRaider = 20` per round; equipped weapon damage range/multiplier is not passed into the simulation. Found/bought guns therefore only accumulate economically, which explains why more guns do not change outcomes.
  - At that time, one shared robot per world appeared at Service Depot, with at most 3 rounds every 5s and Raider HP 40. [RaidConditions.cs](../server/AFKRaiders.Server/Domain/RaidConditions.cs) then used Low 50 HP/8 damage, Medium 70/10, High 90/10. Fixed damage let Low be defeated solo (60 in 3 rounds) but produced no Medium/High solo defeats regardless of weapon; this historical observation is not an equipment gate. The approved reading is that best-healing-loadout solo High is a balance aspiration, and lesser-loadout wins remain legal. Robot hits totaled at most ~30 raw before shields/mood, so robots alone rarely forced healing.
  - Robot "loot" is the Service Depot opportunity, drawn from the same global weighted pool as other locations; robot danger does not change loot tier. Robot escape burns the unclaimed depot items.
  - G6 evidence already shows uneven danger balance (High starter unattended nearly unviable, Medium often ends early), so blanket damage increases alone are unsafe.
- **Recommended order and rationale:** make the weapon matter before raising robot health, add tiered rewards before raising risk, then add modest shared chip damage, and tune only against measured targets. Raising damage first would increase deaths without making gun choice meaningful.

| Step | Scope (historical design) | Key rules / acceptance (historical plan) |
|---|---|---|
| **BAL-0 Measure** | Deterministic per-danger cohort harness plus server-side committed-event counters (session scope; reuses the stats follow-up's counting rules, no UI or persistence required). | Baseline by danger and trait: extract/KO rate, HP lost by source (robot/hazard/new activities), medical and recharger consumed vs staged, robot defeated/escaped and rounds, weapon inflow (found/bought) vs outflow (lost/broken), net coins/stash. Counts committed events once; replay/retry does not double-count. Gameplay unchanged. |
| **BAL-1 Weapons matter — Implemented; see entry** | Snapshot the equipped weapon's catalog damage at admission; replace fixed robot damage with a seeded roll in `damageMin..damageMax × damageMultiplier`, keyed by raid/robot/round/player so order and retries are deterministic. | Historical BAL-1 profile: HP 12/19/25, three rounds; its weapon-outcome thresholds are diagnostics, not equipment gates. BAL-2 supersedes the profile with HP/raw damage/rounds 12/8/3, 22/12/3, 45/18/4. Keep shared state and actual contribution records. Successful extraction wear remains once per raid (settled 2026-10-22); no per-round wear. |
| **BAL-1S Shield wear and paid repair — Implemented; see entry** | Shield durability is owned by the Raider and persists between raids. The free full restore on return to Desperanza is removed. Charge still refills at each admission (experimental); durability decides whether the shield works. Evaluate the proposed Light/Medium/Heavy tiers and rarity-scaled rechargers below. Existing wear (durability lost per charge spent) is scaled by danger, for example Low ×1, Medium ×1.5, High ×2 (experimental, set in BAL-4). At 0 durability the shield mitigates nothing, and rechargers restore charge only. Add shield-repair evaluation to [RaiderEconomyPolicy.cs](../server/AFKRaiders.Server/Domain/RaiderEconomyPolicy.cs): the policy autonomously chooses whether to repair during the Desperanza preparation/errand flow, using trait-weighted thresholds and a protected reserve floor. The Handler gets no repair control; later Signal nudges may only shift spending weight. Cost rises with the amount repaired: each point gets more expensive as the shield gets more worn, so frequent top-ups are cheaper than restoring a broken shield. Example curve: `base × missing + k × missing²` (amounts set in BAL-4). | Durability carries over between raids and no repair is free. Each repair commits once, is journaled, and its cost is deterministic and never overdraws coins. Focused policy tests verify trait/threshold choice, affordability and reserve handling, and deterministic decisions. Absent and polled Handlers produce identical outcomes. The BAL-0 report and Stats panel add: shield durability lost by danger, shield repairs and coins spent, and raids started with a weak or broken shield. Home view shows shield durability read-only. Rules version bump; update the [game design shield rules](GAME_DESIGN.md#shields). BAL-2 approval clarifies the older solo-High best-healing wording as a balance aspiration, not an equipment gate. |
| **BAL-2 Danger robot tiers and defeat rewards — Implemented; see entry** | [Approved proposal and implementation prompt](balance/BAL-2-proposal.md): experimental danger profiles and two replacement shared defeat rewards, with contribution-ranked allocation. Temptrest remains trader-only; High robots never drop it. | The Depot delay/personality gain are removed; current extraction/pocket/KO semantics and all secured weapon inventory are retained. Caps/liquidation are deferred to BAL-4, so stock is not bounded. Selective content provenance is recorded; escape/retry cannot create rewards. Technical verification and paired experimental evidence are recorded above and in the [measurement report](balance/BAL-2-measurements.md); balance remains unvalidated. |
| **BAL-3 Shared chip-damage activities** | Server-owned shared field events at existing locations (e.g. collapsing shelving, live wiring, sparking conveyor) that deal small damage to all actual occupants, scaled by danger (Low 0-3, Medium 3-6, High 5-9 raw before shield/mood). Optional later: a second, smaller roaming robot patrol in Medium/High only. | Seeded deadlines, actual occupants only, owner-private damage receipts plus shared narration of committed events, cooperative outcomes (no theft). Must interact with autonomous healing so supplies are consumed meaningfully. |
| **BAL-4 Tune** | Adjust only BAL-1..3 values (including BAL-1S shield wear multipliers and weapon/shield repair cost curves) against targets, re-running BAL-0. | Experimental starting targets (to confirm): unattended staged KO Low ≤10%, Medium 15-25%, High 25-40%; medical consumed per raid Low 0-1, Medium 1-2, High 2-4; extracted-run weapon net inflow bounded so stock does not grow without limit; High mean net value > Medium > Low. Record sample sizes and limitations; human pacing review still required. |

#### BAL-1S shield tier proposal (2026-10-23)

Superseded by the verified [BAL-1S entry](#bal-1s---shield-tiers-wear-and-paid-autonomous-repair-2026-11-01) (2026-11-01); the proposal below is historical.

Historical BAL-1S proposal and user decisions. Implemented and verified 2026-11-01 with the accepted experimental defaults; see [BAL-1S](#bal-1s---shield-tiers-wear-and-paid-autonomous-repair-2026-11-01). Balance is still not validated.

| Proposed tier | Display color | Damage mitigation while functional | Maximum charge |
|---|---|---|---|
| Light | Green | About 42.1% (user-set 2026-10-23) | 40 |
| Medium | Blue | About 46.2% | 70 |
| Heavy | Pink | 49.6% | 100 |

- **User decisions (2026-10-23):** Knockout loses the equipped shield entirely. Each Raider receives one free Light shield initially; subsequent replacements must be bought with Raider funds from a trader. Medium and Heavy shields can also be bought at higher prices. No recurring free shield or loaner is authorized. Light mitigation is about 42.1%. Rechargers are used autonomously, never through Handler controls.
- **Admission interpretation (2026-10-23, later implemented):** "Shields are automatically at admission" means charge refills to the owned shield's maximum, not free replacement or durability repair. A missing shield is not recreated, and a zero-durability shield still provides no protection.
- **Durability direction (2026-10-23, later implemented):** Durability uses deterministic per-hit wear, tier and danger factors, and fractional accumulation. The accepted experimental parameters are in the verified BAL-1S entry; future skill/level modifiers are not part of BAL-1S.
- Higher-rarity shield rechargers restore more charge, never durability; the implemented experimental recharge amounts are +20 / +35 / +50.
- Reference inspected: original `afk-raiders/src/content/shield_rechargers.json` has Fizz Cell (rarity 1, +20), Duct-Taped Capacitor (rarity 2, +35), and Panic Capacitor (rarity 4, +50). These are reference values, not newly imported content or approved tier balance.
- The superseded pre-BAL-1S build used one 40-charge shield with 40% mitigation. The implemented experimental tiers are Light/Medium/Heavy at 40/70/100 charge and 421/462/496 permille mitigation; see the verified entry for charge, wear, repair and rounding behavior.
- The historical proposal's open questions about initial Light acquisition, paid replacements/upgrades, KO loss, prices, stock, durability, unaffordable replacement and partial repairs are settled in the verified BAL-1S entry. Shield loot is not authorized; display names remain placeholders.
- Documentation verification (2026-10-23): tier names/colors/charges and proposed mitigation values checked against the user request; current mitigation and wear checked in [RaidSimulation.cs](../server/AFKRaiders.Server/Domain/RaidSimulation.cs); original recharger reference inspected. No runtime content imported; no gameplay build required.

- **Settled:** KO/healing targets (experimental, not balance-certified); once-per-raid weapon wear; Temptrest is trader-only and High robots never drop it; KO removes the equipped shield; one free initial Light shield; deploy unshielded rather than wait when no shield is affordable; and the implemented BAL-1S experimental defaults in the verified entry.
- **Still open:** BAL-2 numeric acceptance; weapon accumulation and sinks; shield display names; durable shield/Raider persistence beyond in-memory process state; trait drift.
- **BAL-1S accepted experimental defaults (2026-10-31; implemented 2026-11-01, not validated balance):** The accepted starting values below are recorded historically; the verified entry is authoritative. BAL-4 owns tuning.
  - **Tiers:** Light (Green), 40 charge, 421 permille mitigation; Medium (Blue), 70 charge, 462 permille; Heavy (Pink), 100 charge, 496 permille. These are deliberate parody divergences from the source game's listed values.
  - **Ownership and admission:** one free Light initially; knockout removes the equipped shield; subsequent replacements/upgrades cost Raider coins and the replaced shield is discarded without trade-in. Charge refills to the owned tier's maximum at admission; admission does not create a missing shield or repair durability. No loaner, recurring free shield, or shield loot.
  - **Trader stock and spending:** Light/Medium/Heavy are unlimited standing offers at the Gear Weirdos desk, with prices 30/90/300 Desperanza. Because production cycle stock only supports finite quantities, shields need a dedicated affordability-checked purchase path, not `TraderCycleStock.TryBuy`. Deploy unshielded rather than wait; buy an emergency Light when affordable with the reserve waived. Spend in order: weapon, shield, supplies, staging.
  - **Charge and mitigation:** charge spent per hit is `min(charge, damage)`. Mitigation is full while charge is at least 1 and durability is above 0. Use a per-raid permille remainder carry, never per-hit floor; nearest rounding is only a fallback if carry is impossible. Recharge at `floor(maxCharge × 3/8)` (15/26/37); rechargers restore +20/+35/+50 charge, capped at max, and never repair durability.
  - **Durability and wear:** 100 durability points, represented as integer centi-points in production. Wear per hit is `chargeSpent / maxCharge × 20 × danger`, with Low/Medium/High multipliers ×1/×1.5/×2, clamped at zero.
  - **Repair policy:** partial repairs are allowed in blocks of at least 10 whole points (or the remaining amount if smaller). Cost for restoring `m` points is `ceil(price × (0.25s + 0.35s²))`, where `s = m/100`; equivalently `ceil(price × (2500m + 35m²) / 1,000,000)`. Full repair costs 60% of tier price. Trait thresholds are Cautious 75, Hoarder 50, Gadgeteer 50, Brawler 25; preserve the reserve except at zero durability, where the reserve is waived. Evaluate an affordable upgrade before repair; an upgrade creates a full-durability shield.
  - **Evidence and limits:** A scratch simulation on `origin/main` `f723a9d` reproduced BAL-0's 795-raid sanity result. With 64–192 seeds over 24–96 hours, the recommended set produced Medium/High KO of 26.7/42.3% at 0–8h, 17.5/29.1% at 8–24h, 17.0/26.8% at 24–48h, and 14.8/27.1% at 48–96h (targets 15–25% / 25–40%). The first 8h remains above target; the other windows are in band or within about 2.5 points. These are experimental, pre-BAL-1 results from a lab purchase policy with unlimited shield stock, not production balance validation. Re-run after BAL-1; BAL-4 owns tuning. Full method, caveats, and tables are in the session's BAL-1S review and handoff report.
- **Boundaries:** Deterministic server rules only; no Handler economy controls; AI may narrate committed outcomes only (historical boundary, superseded 2026-11-06 by the decision in the handoff checkpoint); no direct PvP/theft; rules version bump per step with compatibility fingerprint updates; focused tests for determinism, ownership, contribution ties, absent Handlers and repeated settlement.

### BAL-1 - Weapons matter (2026-11-01)

- **Status:** [x] Verified 2026-11-01. BAL-1 only, not completion of BAL or approval of later slices.
- **Scope/prerequisites:** BAL-0 baseline reproduced exactly (24 seeds x 2 unattended Raiders x 8h, 795 settlements); LOSS-1 and autonomous economy remain prerequisites. Snapshot the usable equipped catalog weapon at admission; use independent seeded inclusive integer range rolls multiplied and rounded to nearest integer (away from zero), keyed by seed, raid, robot, round and Raider identity.
- **Experimental assumptions:** BAL-1 used an HP-only retune to Low 12 / Medium 19 / High 25, keeping three rounds and all incoming damage unchanged. Weapon-specific outcomes in that historical profile were diagnostics, not equipment gates. The approved reading is that best-healing-loadout solo High is a balance aspiration, and lesser-loadout wins remain legal. No new weapon/content, rewards, trader policy, per-round wear or shields.
- **Unresolved decisions:** None blocking this bounded implementation; exact balance remains experimental and BAL-4-owned. BAL-1S and BAL-2 are verified in their entries; BAL-3/BAL-4 remain unapproved proposals.
- **Implemented files:** [RaidCoordinator.cs](../server/AFKRaiders.Server/Domain/RaidCoordinator.cs) validates a usable equipped catalog weapon before consuming staged supplies and passes its immutable definition at admission. [RaidSimulation.cs](../server/AFKRaiders.Server/Domain/RaidSimulation.cs) retains that definition per Raider (explicit starter for equipment-less simulation/legacy harness admission) and uses the existing SHA-256 seeded roll helper with invariant, length-delimited raid/robot/player keys plus round. Inclusive base roll is multiplied, rounded to nearest (ties away from zero) and capped to remaining shared HP in stable slot order. [RaidConditions.cs](../server/AFKRaiders.Server/Domain/RaidConditions.cs) changes robot HP only; the non-risk fast harness robot also becomes 25 HP. Rules version is `desperanza-bal-1-v1`; [App.vue](../web/src/App.vue) expects it.
- **Focused tests/changed expectations:** [WeaponCombatTests.cs](../tests/AFKRaiders.Server.Tests/WeaponCombatTests.cs) adds 13 cases covering exact per-round catalog/multiplier math, exact-deadline arrival participation, admission order, polling/absent scheduling, repeated advances, identity-separated rolls, actual capped shared contributions, unique loot and coordinator admission snapshot (including later owned-durability mutation), with no combat wear. Existing [SurvivalMechanicsTests.cs](../tests/AFKRaiders.Server.Tests/SurvivalMechanicsTests.cs) re-verifies LOSS-1, home gear/supply safety, pocket recovery, one wear on extraction and repeated settlement. [RaidSimulationTests.cs](../tests/AFKRaiders.Server.Tests/RaidSimulationTests.cs) updates seed 11's surviving robot HP from 10 to 11 (25 minus 14 rolled damage); unchanged 22 Raider HP, 10 charge and four extracted items remain pinned. [NarrationCompatibilityTests.cs](../tests/AFKRaiders.Server.Tests/NarrationCompatibilityTests.cs) deliberately updates the rules/combat fingerprint to `7F1BBE6E566E3C17C0F3B8AE263F8979D5F4C3AABF660ED627BC59D3B80FBEBA`, with no authored content changes. [HubErrandTests.cs](../tests/AFKRaiders.Server.Tests/HubErrandTests.cs) now pins `nextId`, because seed-only inputs are no longer identical combat inputs when randomly generated raid/player IDs differ.
- **Measurements:** Existing [BalanceMeasurementTests.cs](../tests/AFKRaiders.Server.Tests/BalanceMeasurementTests.cs) cohort, scheduling, seed/ID/trader inputs and aggregation remain unchanged; its generated heading now identifies current measurements instead of labeling every rules version BAL-0. Frozen [BAL-0](balance/BAL-0-baseline.md) reproduced byte-for-byte before implementation. Current generated [BAL-1 report](balance/BAL-1-measurements.md) is separate to preserve comparison. Both use 24 seeds x 2 unattended Raiders x 8 hours (384 Raider-hours), no Handler Signals, recurring autonomous economy.

| Danger | Settled raids BAL-0 -> BAL-1 | KO rate | Robot HP lost/raid | Hazard HP lost/raid | Medical used/carried per raid | Robot defeated/fights | Shared robot fights |
|---|---|---|---|---|---|---|---|
| Low | 325 -> 317 | 0.0% -> 0.0% | 6.94 -> 5.70 | 2.63 -> 2.31 | 0.34/1.37 -> 0.24/1.39 | 271/272 -> 235/258 | 12 -> 12 |
| Medium | 398 -> 378 | 28.1% -> 25.7% | 11.91 -> 8.99 | 30.80 -> 31.70 | 1.39/1.45 -> 1.35/1.53 | 28/308 -> 149/276 | 28 -> 22 |
| High | 72 -> 90 | 41.7% -> 43.3% | 6.31 -> 6.69 | 48.76 -> 49.88 | 1.88/1.96 -> 2.09/2.22 | 2/37 -> 22/55 | 2 -> 2 |
| All | 795 -> 785 | 17.9% -> 17.3% | 9.37 -> 7.40 | 20.91 -> 21.91 | 1.00/1.46 -> 0.98/1.55 | 301/617 -> 406/589 | 42 -> 36 |

- **Controlled equipment outcomes:** 256 seeds per weapon/danger, one actual solo Raider, fast routing with explicit danger and no Handler; all 256 fought in each of 12 cells (3,072 simulations). These isolate robot equipment eligibility, not full recurring-raid balance.

| Danger | Kettle wins | Aspperigo wins | Vernerider wins | Temptrest wins |
|---|---|---|---|---|
| Low | 220/256 (85.9%) | 256/256 (100%) | 256/256 (100%) | 256/256 (100%) |
| Medium | 0/256 | 78/256 (30.5%) | 253/256 (98.8%) | 256/256 (100%) |
| High | 0/256 | 0/256 | 127/256 (49.6%) | 256/256 (100%) |

- **Other measured consequences:** No unresolved robot fights at settlement. Robot contribution per fight drops from 48.86/56.62/54.86 to 11.58/16.14/21.31 because HP and outgoing damage units are lower. Rechargers used/raid change 0.07/0.78/1.21 -> 0.03/0.78/1.10. Items secured/raid 4.89/2.17/1.76 -> 4.62/2.83/2.11; secured value/raid 107.75/51.75/39.21 -> 101.66/69.78/50.48. Weapon inflow/outflow 273/142 -> 286/136, net +131 -> +150; purchases 14 -> 17, repairs 162 -> 166, coins on repairs 2520 -> 2904. Economy and loot algorithms are unchanged; improved depot access and altered timing affect downstream stock, trades and danger mix.
- **Verification (2026-11-01):** Pre-change BAL-0 tests 4/4 and exact baseline diff. Focused combat/measurement/simulation/survival/G6/fingerprint command passed **67/67**; follow-up weapon/Hub tests passed **18/18**. Final full `dotnet test tests\AFKRaiders.Server.Tests\AFKRaiders.Server.Tests.csproj --no-build --no-restore` passed **403/403**; preceding build succeeded. First full run was 402/403 from the unpinned Hub replay input (fixed above); second was 402/403 from the already documented `CancellationTerminatesStartedInferenceAndDoesNotOrphanOrOverlapIt` timing flake (23ms); that test passed separately and in the final full run, with no unrelated AI changes. Web initially lacked TypeScript; `npm ci` restored existing lockfile dependencies, then **24/24** Node tests and `npm run build` passed. `git diff --check` passed. Two actual browser sessions on isolated Development backend/client ports 5137/5237 accepted BAL-1, enrolled/Ready Up'd and showed the same world, actual participants, catalog Kettles and shared Low robot HP 12. Browser scope was admission/version/shared projection, not full combat/settlement; deterministic tests cover those. Both helpers stopped; no shared user-managed backend restart.
- **Limitations/needed later tuning:** Same starting seeds are not paired settled raids: changed outcomes/economy/durations alter subsequent admissions and danger mix. Only 90 High settlements and two shared High participant-fights, two identities, an 8h startup horizon and in-memory state; no confidence intervals, long-horizon balance or human pacing approval. Medium KO remains 0.7pp over its experimental ceiling; High 3.3pp over. HP loss remains hazard-dominated; High secured value still trails Medium/Low and weapon net inflow increased. BAL-1S and BAL-2 measured updated behavior; numeric balance remains experimental. BAL-3 activities and BAL-4 tuning require separate approval. The older solo-High best-healing/lasting-shield wording was clarified by BAL-2 approval as a balance aspiration, not a gate.
- **Acceptance:** [x] admission catalog damage snapshot; [x] seeded weapon-dependent outcomes in intended order; [x] stable replay/order/retry and once-only contributions/settlements; [x] LOSS-1 and once-per-raid extraction wear retained; [x] reviewed per-danger comparison and documented limits; [x] server and client version/build checks. BAL-1S and BAL-2 are separately verified; BAL-3/BAL-4 remain unapproved proposals. No per-round weapon wear, Handler economy controls or new content were added by BAL-1.
- **Historical next action:** This entry's original handoff proposed BAL-1S; BAL-1S and BAL-2 are now verified, and the current checkpoint governs subsequent approvals.

### BAL-0 - Raider stats, balance report and supply staging fix (verified 2026-10-22)

- **Status:** [x] Verified 2026-10-22. Measurement step only; BAL-1, BAL-1S and BAL-2 are subsequently verified in their entries; BAL-3/BAL-4 remain unapproved proposals.
- **Scope:** Committed-event Raider stats counted once at settlement and at autonomous economy commit points; a Handler **Raider stats** panel on the home dashboard; an opt-in deterministic cohort report. Assumptions as recorded in the BAL section (session scope, cleared on restart until persistence is chosen).
- **Implemented:**
  - [RaiderStatistics.cs](../server/AFKRaiders.Server/Domain/RaiderStatistics.cs) derives a per-raid sample from the owner's settled projection: KO, HP lost by source (robot thread vs hazards), medical/revive/recharger use, medical carried, robot fought/defeated/escaped/unresolved and damage dealt, shared robot fights, crossed paths, shared searches, contests won/lost, items/value secured and lost, weapons found/lost. Aggregated in total and by danger, plus economy counters (weapons bought, repairs, loaner Kettles, supplies bought, items sold, with coins).
  - [RaidCoordinator.cs](../server/AFKRaiders.Server/Domain/RaidCoordinator.cs) records a raid inside the once-only `SettledRaidIds` guard and economy counters inside each errand commit; `HandlerProjection.Stats` exposes the owner's view. An optional `nextId` constructor source makes player/raid IDs reproducible in tests (player IDs are the documented tie-break for shared trader stock).
  - [RaiderStatsPanel.vue](../web/src/components/RaiderStatsPanel.vue) shows All/Low/Medium/High columns and economy cards, with an explicit session-scope note and an empty state.
  - [BalanceMeasurementTests.cs](../tests/AFKRaiders.Server.Tests/BalanceMeasurementTests.cs) writes [BAL-0-baseline.md](balance/BAL-0-baseline.md) when `AFK_BALANCE_REPORT_PATH` is set (`AFK_BALANCE_SEEDS`, `AFK_BALANCE_HOURS` optional).
- **Gameplay bug found by measurement and fixed (rules `desperanza-bal-0-v1`):** the first report showed 722 supplies bought but **0 medical used or carried**. The "Packing supplies" errand re-decides with an empty trader-stock map so it buys nothing, but [RaiderEconomyPolicy.cs](../server/AFKRaiders.Server/Domain/RaiderEconomyPolicy.cs) also filtered owned supplies by trader stock, so nothing was ever staged. Raiders hoarded supplies at home and raided without healing (the user's "lots of Med items" observation). Trader stock now limits purchases only. The narration fingerprint changed only through the advertised rules version (verified by recomputing the old hash with the old version string).
- **Baseline after fix (24 seeds x 2 Raiders x 8h, 795 raids):** KO Low 0%, Medium 28%, High 42%; medical used/raid 0.34 / 1.39 / 1.88; Medium robots escape 280/308, High 35/37; weapons in 273 vs out 142. Medium/High HP loss is mostly hazards, not robots. High has only 72 raids; small sample.
- **Acceptance:** [x] each settlement counted once; repeated `AdvanceRaids` and reads leave stats unchanged; [x] absent and polled Handlers accumulate identical stats with pinned seeds/IDs; [x] robot vs hazard damage and carried medical classified; [x] report regenerates deterministically; [x] owned supplies staged when the trader has none (4 trait seeds); [x] panel verified populated (long values) and empty in an isolated browser session against an isolated server (port 5129) with no user-managed backend restart.
- **Verification:** `dotnet test tests\AFKRaiders.Server.Tests\AFKRaiders.Server.Tests.csproj -c Release -p:UseAppHost=false --no-restore`: 389/390; the failure `CommsAndPacingTests.CancellationTerminatesStartedInferenceAndDoesNotOrphanOrOverlapIt` passed on the prior full run and 3/3 isolated reruns (timing-sensitive, unrelated). `npm run build` passed; `node --test web\tests\*.test.mjs` 22/22.
- **Limitations:** Stats live in server memory and reset on restart; the report file is the durable review artifact. Trait breakdown and Handler Signal use are not in the report yet. At this BAL-0 baseline, weapons did not affect combat; BAL-1 subsequently implemented seeded weapon damage. Loading the fix required a user-managed backend restart at the time.

### Scheduled identity onboarding - S6 (2026-10-22)

- **Status:** User-approved roadmap placement, not active implementation. Complete ECON-3, then revisit S6 design. Place identity onboarding within S6 after durable accounts and Raider state, before bounded external testing; do not wait for all G7 progression or the full PvP feature set. Users can enter their own Raider name or edit/accept an optional local-AI suggestion in the existing first-name/nickname/surname style, then receive a random trait on creation.
- **Current evidence:** Enrollment in [RaidCoordinator.cs](../server/AFKRaiders.Server/Domain/RaidCoordinator.cs) accepts only two Development slots, resolves display names from those slots, and already assigns a server-generated trait seed once per enrollment with retry deduplication. [RaiderEconomyPolicy.cs](../server/AFKRaiders.Server/Domain/RaiderEconomyPolicy.cs) maps that seed to Cautious, Hoarder, Brawler or Gadgeteer. [Program.cs](../server/AFKRaiders.Server/Program.cs) exposes enrollment/gameplay only in Development; state is in memory. The existing narrative generator has no name-suggestion contract.
- **Proposed bounded flow:** Offer an editable Raider display name with optional local-model suggestions and an immediate authored fallback; generation must not block creation or decide traits. Validate submitted names server-side, create a stable identity independent of display name, assign the trait once, and preserve it across retries and any future rename. Reuse the existing starter-state and autonomous duty path rather than adding Handler economy controls. Inspect relevant original naming content and lore guardrails before authoring fallback names or prompts.
- **Unresolved decisions/prerequisites:** Authentication, durable storage and restart/outage recovery design for real accounts; naming limits/moderation and duplicate-name policy; whether renaming after creation is supported; and admission/fairness policy beyond the two-identity experiment. Editing before creation is in scope. Public signup is not authorized by roadmap placement, and must not expose the Development identity/token harness as account authentication.
- **Verification/next action:** Documentation-only roadmap update; no gameplay changes, builds or browser checks. Resume ECON-3, then review the staged S6 plan below and resolve material decisions before code work. This schedules a future onboarding slice, not completion of accounts, persistence, AI roadmap steps, M4 or public matching.

### ECON-2 follow-up - Damaged found weapons (2026-10-22)

- **Status:** [x] Verified 2026-10-22. User explicitly supersedes the original ECON-2 full-durability drop rule with 5%-60% durability so finds generally need repair. This supersedes full-durability references in the historical ECON-2 evidence below.
- **Scope/prerequisites:** Existing shared loot instance IDs, found-weapon settlement and autonomous repair policy. Change only initial condition of found equipment; keep trader purchases, ownership, drop rates, prices, repair scoring and supply limits unchanged. No unresolved product decisions.
- **Experimental implementation assumption:** Uniformly choose a representable integer durability in `ceil(max * 5%)` through `floor(max * 60%)`, inclusive, using the existing deterministic roll keyed by the world item instance ID. With current maxima this means Aspperigo 1-6/10 and Vernerider 1-7/12. Condition does not depend on owner, settlement timing or retry count.
- **Implemented:** [FoundWeaponSettlement.cs](../server/AFKRaiders.Server/Domain/FoundWeaponSettlement.cs) derives damaged condition when shared loot converts to owned equipment. [FoundWeaponSettlementTests.cs](../tests/AFKRaiders.Server.Tests/FoundWeaponSettlementTests.cs) checks 1,000 instance IDs per weapon against every representable condition, stable replay under reversed order, no retry overwrite of repaired equipment, full trader condition, stash exclusion and unchanged autonomous repair eligibility. Server/client rules advance together to `desperanza-econ-2-v2`; the compatibility fingerprint changed intentionally only for that version in the frozen simulation fixture. The brief, game design, README and weapon entity reference now describe damaged finds.
- **Acceptance:** [x] Every found weapon stays usable and within 5%-60% of maximum durability; [x] condition is deterministic per shared instance and unaffected by settlement order/retry; [x] owned weapons and subsequent repairs are not overwritten; [x] trader-created weapons remain full; [x] existing equip/repair policy and ownership/stash rules remain unchanged.
- **Verification:** Full `dotnet test tests\AFKRaiders.Server.Tests\AFKRaiders.Server.Tests.csproj -c Release -p:UseAppHost=false` ran 367/368 successfully; only the previously known `CommsAndPacingTests.CancellationTerminatesStartedInferenceAndDoesNotOrphanOrOverlapIt` flaked. Focused settlement/economy/compatibility plus cancellation passed 17/17; cancellation then passed 1/1 strictly in isolation. `node --test web\tests\*.test.mjs` passed 22/22; `npm run build` and `git diff --check` passed.
- **Limitations/next action:** No browser check was needed for a rules-version-only client change; no layout or authored flavor changed. Existing owned equipment is not retroactively damaged. Repair still follows trait thresholds and affordability, not a forced repair on pickup. Values remain unvalidated balance; no live backend was restarted. Resume ECON-3.

### COMMS-5 - Double ambient character headroom (2026-10-19)

- **Status:** [x] Verified 2026-10-19 (deterministic acceptance and delivery).
- **Scope/prerequisites:** User reports `LengthOutside8To200Characters` after 7613ms for raw length 223, with a truncated warning preview. COMMS-4's shared cap already drives both prompts, generation/delivery validation and log previews. Raise that cap from 200 to 400; preserve complete text rather than truncating it to pass.
- **Decisions:** User explicitly requested doubling. No unresolved scope decisions. Keep 96 output tokens, the 25-second deadline, first-sentence stopping, factual guards, admission, authored fallback and gameplay unchanged. No authored content changes or native performance claims.
- **Implemented:** [OnnxGenAiNarrativeGenerator.cs](../server/AFKRaiders.Server/AI/OnnxGenAiNarrativeGenerator.cs) now shares a 400-character cap across both prompt paths, generation/delivery validation and warning previews. [CommsAndPacingTests.cs](../tests/AFKRaiders.Server.Tests/CommsAndPacingTests.cs) covers intact 201/223/399/400-character acceptance/previews, exact 401-character rejection, long-text denied words and 223/400-character journal/thread delivery with unchanged facts, owner filtering and duplicate callback handling. [StructuredPromptTests.cs](../tests/AFKRaiders.Server.Tests/StructuredPromptTests.cs) pins the structured prompt's new limit. [README](../README.md) and [AI systems design](AI_SYSTEMS_DESIGN.md) describe current limits.
- **Verification:** `dotnet test tests\AFKRaiders.Server.Tests\AFKRaiders.Server.Tests.csproj --no-restore -p:BaseOutputPath=bin\Comms5Verification\ --filter "FullyQualifiedName~CommsAndPacingTests|FullyQualifiedName~StructuredPromptTests|FullyQualifiedName~NarrativeEnrichmentTests|FullyQualifiedName~NarrationCompatibilityTests"` passed **103/103**, 0 failed/skipped. Server/test builds passed; `git diff --check` passed.
- **Limitations/next action:** No native acceptance/latency sampling or browser checks; no gameplay/frontend changes. The reported length 223 no longer exceeds the cap, but unseen text may still fail other guards. The user-managed backend was not restarted; a user-managed restart is required to load the new limit and clears in-memory sessions/results. Resume ECON-3; this follow-up does not close broader AI comedy/pacing or balance gates.

### DIRECTION-ECON - Autonomous Raider economy confirmed (2026-10-17)

- **Status:** Product direction recorded 2026-10-17 (documentation only; no runtime change).
- **Decision (historical; AI restriction superseded 2026-11-06):** The user confirmed a Godville-style economy as game direction, not an experiment. The Raider sells, buys, equips, repairs, stashes, and departs autonomously in Desperanza through a deterministic, trait-weighted, server-owned utility policy. Weapons come mainly from raid loot and sometimes from seeded, finite, shared Desperanza trader stock. The Handler acts only through Signal actions, which may temporarily nudge weights but never pick items. AI models voice committed decisions and never make them. A model choosing among pre-ranked options is deferred and unapproved. The deterministic utility policy remains current implementation; the AI authority restriction and ban on model choices are superseded by the [2026-11-06 decision](#agent-handoff-checkpoint).
- **Supersedes:** G4/OUTFITTER Handler purchase/equip/repair/staging controls are transitional; do not extend them. G4 custody rules (unique ownership, move-once at admission, return unused/consume used, no duplicate spend) still apply to the Raider's own actions.
- **Changed documents:** [Brief](MULTIPLAYER_REBUILD_BRIEF.md#autonomous-raider-economy-confirmed-2026-10-17), [GAME_DESIGN.md](GAME_DESIGN.md), [AI_SYSTEMS_DESIGN.md](AI_SYSTEMS_DESIGN.md), [README](../README.md), [project instructions](../.github/copilot-instructions.md).
- **Validation:** Documentation content/link review only; no server tests or client build required or run.

### ECON-1 - Autonomous Desperanza preparation (verified 2026-10-18)

- **Status:** Verified 2026-10-18. The settled values and bounded scope were implemented and passed the acceptance checks below. The values remain unvalidated balance.
- **Settled values:** [Brief: Initial economy values](MULTIPLAYER_REBUILD_BRIEF.md#initial-economy-values-settled-2026-10-17). Values were settled 2026-10-17; no rebalancing was done in ECON-1.
- **Prerequisites:** HUB-3 Hub residence, G3 stash/coins, G4 custody contracts, G5 consumption, existing shop catalog.
- **Scope:** Seeded primary trait (Cautious/Hoarder/Brawler/Gadgeteer), replacing the two-value disposition while keeping Cautious/Hoarder narration. A single ordered decision pass on Desperanza arrival: sell → repair → weapon → supplies → ready. It uses trait weights, a cash reserve, and the benefit ÷ price scoring with deterministic tie-breaks, and buys from the full catalog as unlimited stock. Each step is a coordinator-validated, deduplicated journal event with owner-private Comms. The same step removes the Handler Outfitter mutation endpoints and buttons and keeps a read-only Loadout/Inventory view; Handler-bought stock stays as Raider stock.
- **Implementation boundaries:** Policy is pure deterministic C# with no I/O; the coordinator serializes commits against admission, validates each resulting change, and deduplicates per Hub visit. G4 unique ownership, move-once at admission, return unused, consume used, existing G3 sale/stash behavior, and owner-private event narration remain in force. No Handler presence is required.
- **Implemented:** [RaiderEconomyPolicy.cs](../server/AFKRaiders.Server/Domain/RaiderEconomyPolicy.cs) computes deterministic decisions; [RaidCoordinator.cs](../server/AFKRaiders.Server/Domain/RaidCoordinator.cs) serializes preparation with admission and commits deduplicated journal events, private Comms, projection, and custody transitions. Four seeded traits and Brawler/Gadgeteer authored narration are wired in. Handler shop/equip/repair/staging mutation APIs and UI controls are retired; the client exposes committed Loadout/Inventory state. Existing Handler-bought stock remains Raider-owned.
- **Experimental assumptions:** Trait seed maps by unsigned seed modulo the declared trait order (Cautious, Hoarder, Brawler, Gadgeteer); new traits retain the existing non-Hoarder starting greed of 15. Reserve percentages round up to whole coins and are computed from post-sale coins for the visit; spending must leave that floor, with the equipped weapon repair cost as its maximum. Weapon benefit uses the mean of catalog damage min/max multiplied by its catalog multiplier. When supply funds are constrained, eligible med/recharger units compete by the settled weighted benefit-per-price score, with owned stock allocated first. These interpretations do not alter the settled table and remain experimental; no unapproved prices, stock limits, Handler controls, trait drift, or model decisions are added.
- **Out of scope:** Finite rotating trader stock (ECON-2), weapons as loot (ECON-2), Spend/Save Signal nudges (ECON-3), trait drift, and any AI-made decision.
- **Verification:** Focused economy tests passed 51/51; full `dotnet test tests\\AFKRaiders.Server.Tests\\AFKRaiders.Server.Tests.csproj` passed 344/344; `node --test web\\tests\\*.test.mjs` passed 22/22; `npm run build` passed; final `git diff --check` passed. An isolated Development API reported `desperanza-econ-1-v1`; all five retired mutation POST routes (purchase, equip, repair, staging, stash sale) returned 404. One populated Loadout/Inventory state was verified against that compatibility version; a second identity was verified against the immediately preceding build, but its final-version enrollment attempt timed out, so it is not claimed as final-version browser evidence. The isolated API/Vite processes were stopped.
- **Acceptance:**
  - [x] Same seed/state/time gives identical decisions.
  - [x] An absent Handler still gets a fully prepared Raider.
  - [x] Coins and stock are never negative, and there is always exactly one usable weapon (Tea Kettle fallback).
  - [x] The reserve and the 4-medical/2-recharger limits are respected.
  - [x] Retries or admission races cannot duplicate a sale or purchase.
  - [x] The Hoarder keeps its 3 most valuable items.
  - [x] Comms describes only committed trades.
  - [x] Handler preparation endpoints are removed (isolated API returned 404).
  - [x] Focused deterministic tests, the full server tests, client tests, and frontend build pass.

### HUB-5 - Paced Desperanza errands (verified 2026-10-18)

- **Status:** Verified 2026-10-18 (automated). User request: after a raid the Raider should take a minute to collect themselves, then walk trader to trader (sell, medical, etc.), then rest at a pub or outpost, so preparation feels organic.
- **Prerequisites:** ECON-1 deterministic preparation plan and serialized commits; HUB-3 ten-minute Hub residence; HUB-4 Ready Up.
- **Scope:** Keep the ECON-1 decision (computed once at return from return-time state) unchanged; schedule each resulting commit as a timed errand stop at an AFK-original Desperanza desk, processed by the coordinator at its explicit due time in deterministic order. Add a recovery beat before the first stop and a rest beat (canteen or outpost) after ready. Show the latest committed errand as the Hub status. No new economy values, Handler controls, or AI decisions.
- **Experimental assumptions:** 60-second recovery; up to 45 seconds per stop, compressed so the last stop finishes at least two minutes before the ten-minute home deadline; stash sales split into at most three trader stops; supplies bought at a medical window and a battery kiosk; rest location chosen by a deterministic hash of Raider and visit. Initial enrollment and fast pacing stay instant. Ready Up during errands hurries the remaining stops, committing them at the Ready Up time. Hub flavor lines resume after the rest beat.
- **Acceptance:** [x] Commits occur at scheduled times regardless of polling; [x] identical inputs give identical schedules/results; [x] admission never precedes completion and Ready Up hurries without duplicates; [x] absent Handler completes errands; [x] Comms only describes committed stops; [x] focused/full server tests, client tests and build pass (one unrelated flake noted below).
- **Implemented:** [RaidCoordinator.cs](../server/AFKRaiders.Server/Domain/RaidCoordinator.cs) computes the unchanged `RaiderEconomyPolicy` plan at return. It converts the plan into ordered `PreparationErrand` stops (recover, up to three sale desks, Gear Weirdos repair/weapon, Hatch Authority loaner fallback, locker equip, Stitch-It Aid Window or Bravado Battery Kiosk supplies, Field Depot staging, ready, then optional rest). `ProcessDueErrands` commits the stops from `AdvanceRaids` at their explicit due times, in deterministic order. Ready Up checks Signal first, then hurries the remaining required stops and drops the rest. Admission clears errands. The projection exposes `HubErrand`, and the Hub roster uses it as the resident status. [narration-catalog.json](../server/AFKRaiders.Server/Content/narration-catalog.json) adds `hub.errand-recover`, `hub.errand-rest-canteen`, and `hub.errand-rest-outpost`. [App.vue](../web/src/App.vue) shows "Now: ..." in Loadout & Inventory. The rules version is now `desperanza-hub-5-v1`. New places are recorded in [traders.md](lore/entities/traders.md) and [desperanza.md](lore/entities/desperanza.md). Tests are in [HubErrandTests.cs](../tests/AFKRaiders.Server.Tests/HubErrandTests.cs). The narration compatibility fingerprint was updated only for the rules-version string.
- **Verification (2026-10-18):** Focused HubErrand/HubResidence/RaiderEconomy/HomeStash/Narration/compatibility tests passed (85/85 after the fingerprint update). Full `dotnet test tests\AFKRaiders.Server.Tests\AFKRaiders.Server.Tests.csproj -c Release -p:UseAppHost=false` ran 348/349. The one failure was the pre-existing, untouched `CommsAndPacingTests.CancellationTerminatesStartedInferenceAndDoesNotOrphanOrOverlapIt`, a load-sensitive race on its `exited` flag; it passed 3/3 in isolation. `node --test web\tests\*.test.mjs` passed 22/22, and `npm run build` passed.
- **Limitations:** Timings are experimental and not playtested. No browser check was run for the small `HubErrand` label, because observing it requires a full raid cycle on an isolated server. Decisions are fixed at arrival, so state changes during errands do not re-plan. Enrollment and fast pacing remain instant. The inference-cancellation flake should be hardened separately.

### ECON-2 - Trader rotation and weapon loot (verified 2026-10-19; ECON-3 verified 2026-12-01)

- **Status:** Verified 2026-10-19. Settled values are implemented; balance remains unvalidated.
- **Prerequisites:** ECON-1 deterministic policy and serialized preparation; HUB-3 10-minute residence; HUB-4 Ready Up; HUB-5 timed trader stops; G2 shared loot opportunity and catalog path; G3 coins/stash; G4 equipment ownership; narration catalog and existing read-only client projections.
- **Scope:** Seeded finite shared 10-minute trader inventory; exactly-once coordinator purchases at existing HUB-5 stops; Aspperigo and Vernerider as owned field weapons; read-only stock/decision projection; owner-private truthful Comms. ECON-1 phases, weights, reserve, scoring, tie-breaks, Tea Kettle fallback and supply limits remain unchanged. No Handler controls, ECON-3, trait drift, AI choices, persistence or balance tuning.
- **Implemented:** [TraderStockGenerator.cs](../server/AFKRaiders.Server/Domain/TraderStockGenerator.cs) creates cycle-indexed, catalog-priced stock from an injected seed and time provider. [RaidCoordinator.cs](../server/AFKRaiders.Server/Domain/RaidCoordinator.cs) arbitrates and decrements shared stock, revalidates paced purchases and projects current stock/latest decisions. [RaiderEconomyPolicy.cs](../server/AFKRaiders.Server/Domain/RaiderEconomyPolicy.cs) filters policy candidates by available stock without changing the established policy. [LootCatalog.cs](../server/AFKRaiders.Server/Domain/LootCatalog.cs) and [loot-catalog.json](../server/AFKRaiders.Server/Content/loot-catalog.json) add both weapons to shared opportunities; [FoundWeaponSettlement.cs](../server/AFKRaiders.Server/Domain/FoundWeaponSettlement.cs) settles found weapons as full-durability owned equipment, outside stash sale, Hoarder top-three and stash capacity. [narration-catalog.json](../server/AFKRaiders.Server/Content/narration-catalog.json), [traders.md](lore/entities/traders.md), [weapons.md](lore/entities/weapons.md), and [README.md](../README.md) record narration, entities, provenance and current behavior. The rules version is `desperanza-econ-2-v1`; the projection adds read-only trader stock and latest committed decisions.
- **Experimental timing/arbitration decisions:** The cycle index is `floor((server UTC time - Unix epoch) / 10 minutes)`. Plans remain fixed at arrival; at each trader stop, availability is checked against the cycle active at that stop. If the planned item is unavailable or no longer legal, the next legal policy-ranked stocked option is tried. There is no plan-time reservation; a stop after a cycle boundary uses the new cycle's stock. To enforce earliest-arrival priority when a later Raider reaches a contested stop first, the coordinator may commit the earlier Raider's pending trader errand first at that time, advancing its required preceding errands; this is an experimental pacing side effect. Narration follows only committed purchases, sold-out outcomes, or found weapons.
- **Acceptance:** [x] Same seed/cycle deterministically generates the settled stock shape and catalog prices; different cycles rotate stock. [x] Shared stock is decremented exactly once and never negative; arrival then Raider ID arbitration holds across projection/request ordering and Ready Up. [x] Paced-stop fallback and cycle-boundary behavior are tested. [x] Absent-Handler preparation remains autonomous. [x] Comms reflect committed outcomes. [x] Temptrest AR never drops; Aspperigo/Vernerider measure 5.57% combined over 180,000 seeded draws. [x] Found weapons retain unique ownership and full durability, are not sold or counted in stash retention/capacity, and are equipped when best. [x] Client displays read-only current stock/latest decisions; no Handler buy/sell/equip controls. [x] Existing ECON-1/HUB-5 behavior passes the full suite.
- **Verification (2026-10-19):** Focused post-fix stock/catalog/risk-reward selection passed 9/9. Full `dotnet test tests\AFKRaiders.Server.Tests\AFKRaiders.Server.Tests.csproj -c Release -p:UseAppHost=false` passed 358/358. `node --test web\tests\*.test.mjs` passed 22/22; `npm run build` passed. Isolated Development API and two browser origins confirmed the `desperanza-econ-2-v1` stock and per-Raider projections. Final `git diff --check` passed.
- **Limitations:** This seeded frequency sample and passing tests do not validate prices, trait-weighted economy balance, drop-rate balance, authored comedy/pacing, or live multiplayer fairness. Accounts, persistence and restart recovery remain absent. ECON-3 is complete but does not validate balance; LOOT-1 human review and broader balance evaluation remain open.

- **ECON-3 (verified 2026-12-01):** Spend and Save nudges and matched balance measurements are recorded in the current ECON-3 entry above; measured configurations do not change the served Arm 3 rules.

### OUTFITTER-2 - Purchased supplies and field staging (historical; superseded by ECON-1)

- **Status:** Verified 2026-10-17 as a bounded transitional Handler workflow; its mutation controls and tests were retired by ECON-1. Historical evidence follows.
- **Prerequisites:** Existing authenticated purchase/staging routes, server-owned `SupplyStock` projection, and OUTFITTER-1 request tests.
- **Bounded scope:** Correct the client projection field mismatch (`ownedSupplies` versus server `supplyStock`) and prevent unchanged three-second projection refreshes from resetting unsaved staging quantities. Preserve authoritative stock, category limits, purchase costs, and next-deployment semantics.
- **Decisions:** No new gameplay decision or experimental balance change. Existing dirty workspace changes are retained; do not restart or mutate the user-managed backend for verification.
- **Implemented:** [App.vue](../web/src/App.vue) reads `supplyStock` for both supply shop stock and staging availability. The draft watcher compares Handler identity and serialized saved staging contents, rather than resetting edits whenever polling replaces the projection array. Regression tests in [outfitter.test.mjs](../web/tests/outfitter.test.mjs) exercise the actual Vue computed state, watcher, stock/category limits, refreshes, authoritative changes, and identity resets. The then-existing `EquipmentAndShopTests.cs` checked purchased stock, its web-serialized field name, and unchanged stock after staging. [README.md](../README.md) explains owned stock versus saved loadout count.
- **Acceptance:** [x] Purchased medical and shield supplies appear as owned stock and can be staged; [x] unchanged polling refreshes retain unsaved edits; [x] authoritative loadout/identity changes resynchronize drafts; [x] stock and four-medical/two-recharger limits remain enforced; [x] existing authenticated request, error, and retry coverage passes.
- **Verification:** `node --test web\tests\outfitter.test.mjs` passed 18/18; `node --test web\tests\*.test.mjs` passed 38/38. `dotnet test tests\AFKRaiders.Server.Tests\AFKRaiders.Server.Tests.csproj -c Release --no-restore -p:UseAppHost=false --filter "FullyQualifiedName~EquipmentAndShopTests"` passed 7/7. `npm run build` from `web` passed; edited-file diagnostics and focused whitespace checks passed. Read-only checks confirmed the existing backend reports `desperanza-g6-v3` and the current Vite server serves the corrected binding.
- **Browser evidence/limits:** Two separate browser pages with identity-specific, controlled API fixtures against an isolated Vite server exercised medical and shield purchases, visible prep stock, `+` staging, two automatic refreshes without draft loss, and saved loadout counts. The second identity also restored its saved fixture loadout after reload and reselecting that identity. Browser-context isolation was unavailable in the integrated browser; fixtures intercepted all game API calls and used a separate origin. This was not a live multiplayer/backend end-to-end run; the real coordinator contract was covered by deterministic server tests. No user-managed backend restart or live Raider mutation occurred. Temporary fixture storage was cleared and the verification server stopped.
- **Superseded:** Handler purchasing and staging no longer exist. Existing purchased supplies remain Raider-owned and are managed by ECON-1 autonomous preparation; the old Handler workflow is historical, not current behavior.

### LOOT-1 - Expanded field activities and loot variety (2026-10-17)

- **Status:** Verified 2026-10-17; automated acceptance passed. Balance and human review remain open.
- **Prerequisites:** G2 validated server-owned catalog/opportunity generation; G6 deterministic timeline, event journal, and shared ownership; tests for catalog generation and search settlement.
- **Scope:** Add six curated AFK-original loot items and three seed-selected opportunity variants at each of Market, Salvage Yard, and Service Depot. Variants use distinct activity labels and authored event beats, reusing the existing finite server-owned award and settlement path. Update tests and runtime documentation/provenance. Inspect original source content only as reference; adapt selectively, do not import legacy schemas or balance wholesale.
- **Implemented:** [LootCatalog.cs](../server/AFKRaiders.Server/Domain/LootCatalog.cs), [RaidSimulation.cs](../server/AFKRaiders.Server/Domain/RaidSimulation.cs), [loot-catalog.json](../server/AFKRaiders.Server/Content/loot-catalog.json), [CatalogContent.cs](../server/AFKRaiders.Server/Content/CatalogContent.cs), [NarrationContracts.cs](../server/AFKRaiders.Server/Content/NarrationContracts.cs), [narration-catalog.json](../server/AFKRaiders.Server/Content/narration-catalog.json), and [App.vue](../web/src/App.vue). Focused coverage was added or adjusted in [LootCatalogTests.cs](../tests/AFKRaiders.Server.Tests/LootCatalogTests.cs), [CatalogContentTests.cs](../tests/AFKRaiders.Server.Tests/CatalogContentTests.cs), [ReviewedLootIntakeTests.cs](../tests/AFKRaiders.Server.Tests/ReviewedLootIntakeTests.cs), [RaidSimulationTests.cs](../tests/AFKRaiders.Server.Tests/RaidSimulationTests.cs), [G6RiskRewardTests.cs](../tests/AFKRaiders.Server.Tests/G6RiskRewardTests.cs), and [NarrationCompatibilityTests.cs](../tests/AFKRaiders.Server.Tests/NarrationCompatibilityTests.cs). Runtime behavior and source provenance are documented in [README.md](../README.md).
- **Invariants:** Identical inputs remain deterministic; shared opportunities are generated once; each item has one owner; retries/admission/search cannot reroll or duplicate rewards; no client-side simulation, new AI event dispatch, direct PvP, theft, or movement/revisit changes.
- **Experimental assumption:** Because clarification was unavailable, keep new activity/event effects limited to the existing search/opportunity reward pathway. Any changes to drop weights, value distribution, activity cadence, or loot risk are experiments, not approved balance.
- **Acceptance:** [x] All three activity variants occur at every location across 128 world seeds; [x] added loot is allocated through autonomous worlds; [x] deterministic selection and unique item ownership hold; [x] contested/cooperative allocation and repeated settlement regressions pass; [x] focused and full server suites pass; [x] frontend build passes; [x] README documents current behavior, source revision/paths, and experimental limits.
- **Verification:** Focused command `dotnet test tests\AFKRaiders.Server.Tests\AFKRaiders.Server.Tests.csproj -c Release --no-restore -p:UseAppHost=false --filter "FullyQualifiedName~LootCatalogTests|FullyQualifiedName~CatalogContentTests|FullyQualifiedName~ReviewedLootIntakeTests|FullyQualifiedName~RaidSimulationTests|FullyQualifiedName~G6RiskRewardTests"` passed 146/146. Full server command `dotnet test tests\AFKRaiders.Server.Tests\AFKRaiders.Server.Tests.csproj -c Release --no-restore -p:UseAppHost=false` passed 345/345. `npm run build` from `web` passed (Vue/TypeScript and Vite, 44 modules); diagnostics reported no errors in changed C# and test files. One cancellation test failed transiently in an earlier full run, passed in isolation, and passed in the final full run. The current narration/simulation fingerprint was intentionally reviewed and advanced for the new activity narration/projection; the frozen pre-migration fingerprint remains unchanged.
- **Limitations/next action:** No statistically comprehensive distribution/balance sample, human comedy/pacing review, or new browser/multiplayer playtest. Catalog selection preserves three shared opportunities and six draws per world; weights, item values, cadence, and outcomes remain experimental. Restart the Development backend when ready to load the new embedded catalog; restart clears in-memory sessions. Proceed with human review and measured sampling before proposing tuning.

### HUB-4 - Ready Up Signal cost (2026-10-17)

- **Status:** Verified 2026-10-17; HUB-4 was verified before LOOT-1 (the HUB-3 verification and historical free-cost approval remain recorded below).
- **Scope/prerequisites:** HUB-3 verified. User selected 2 Signal for Ready Up, superseding its free cost. Preserve automatic admission, residence timing and retry safety.
- **Implemented:** [RaidCoordinator.cs](../server/AFKRaiders.Server/Domain/RaidCoordinator.cs) regenerates Signal, validates funds and debits 2 exactly once on success; retries return without a second debit and fresh intents for an already queued Raider are rejected. Insufficient Signal does not enable paused duty or shorten the stay. The projection exposes the authoritative cost. [App.vue](../web/src/App.vue) displays `Ready Up (2 Signal)`, disables unaffordable intent and explains automatic admission remains free. [README](../README.md) and [brief](MULTIPLAYER_REBUILD_BRIEF.md) reflect the new cost.
- **Acceptance:** [x] Server-enforced 2-Signal debit; [x] retry/concurrency safety; [x] rejected insufficient-funds intent preserves duty/deadline; [x] regeneration permits a later retry; [x] button cost and affordability state; [x] automatic admission remains free.
- **Verification:** `dotnet test tests\AFKRaiders.Server.Tests\AFKRaiders.Server.Tests.csproj -c Release --no-restore -p:UseAppHost=false --filter "FullyQualifiedName~HubResidenceTests|FullyQualifiedName~G6RiskRewardTests.SignalRegenAtCapacityDoesNotDependOnReads|FullyQualifiedName~CommsAndPacingTests|FullyQualifiedName~RaidCoordinatorTests"`: 87/87 passed. The existing capacity-regeneration fixture now explicitly starts at capacity after the paid Ready Up so its original assertion is preserved. `node --test web\tests\readyUp.test.mjs web\tests\journal.test.mjs`: 10/10 passed. `npm run build` passed (Vue/TypeScript + Vite, 44 modules), edited-file diagnostics and `git diff --check` clean.
- **Limitations/next action:** No fresh browser/multiplayer smoke for this private-resource cost change; prior HUB-3 two-Handler evidence is unchanged. No full server-suite rerun for HUB-4. Restart the backend and reload the client before playtesting. Human cost/balance approval beyond the selected experimental value remains pending.

### HUB-3 - Hub residence, parody Comms and Ready Up (2026-10-16)

- **Status:** Verified 2026-10-16.
- **Scope/prerequisites:** HUB-2 residency and C6 authored narration are present. Preserve existing user changes. User confirmed ten minutes on enrollment and every return, with a free optional Ready Up that immediately queues early; actual admission still follows capacity, world availability and the 30-second pulse.
- **Decisions:** Ready Up resumes paused duty, never interrupts an active Raider, and uses authenticated deduplicated intent. Hub activities are server-committed, owner-private, non-reward narration every minute, including while duty is paused; no new AI enrichment or balance effects. Existing test-only fast pacing retains immediate first entry and a shortened return interval.
- **Implemented:** [RaidCoordinator.cs](../server/AFKRaiders.Server/Domain/RaidCoordinator.cs) owns enrollment/return residence deadlines, deterministic minute activity rotation and retry-safe Ready Up. [Program.cs](../server/AFKRaiders.Server/Program.cs) exposes its authenticated Development-only endpoint. [narration-catalog.json](../server/AFKRaiders.Server/Content/narration-catalog.json) and [NarrationContracts.cs](../server/AFKRaiders.Server/Content/NarrationContracts.cs) add the validated ten-line `hub.activities` pool. [App.vue](../web/src/App.vue) adds the pending/queued button, retry ID reuse, clear queue explanation and Hub countdown (including while an old raid projection remains). [README](../README.md) records commands, timing and source provenance; [brief](MULTIPLAYER_REBUILD_BRIEF.md) records the confirmed lifecycle.
- **Acceptance:** [x] Ten-minute initial and return stays; [x] autonomous queueing without a Handler; [x] committed, owner-private parody Comms during Hub stays and paused duty; [x] no rewards or new AI claims; [x] free authenticated Ready Up with retries and active-raid rejection; [x] existing admission/capacity rules preserved; [x] focused tests, build and two-Handler browser verification.
- **Verification:** `dotnet test tests\AFKRaiders.Server.Tests\AFKRaiders.Server.Tests.csproj -c Release --no-restore -p:UseAppHost=false`: 329/329 passed. Final focused rerun of [HubResidenceTests.cs](../tests/AFKRaiders.Server.Tests/HubResidenceTests.cs), [RaidCoordinatorTests.cs](../tests/AFKRaiders.Server.Tests/RaidCoordinatorTests.cs), [NarrationContentTests.cs](../tests/AFKRaiders.Server.Tests/NarrationContentTests.cs) and [NarrationCompatibilityTests.cs](../tests/AFKRaiders.Server.Tests/NarrationCompatibilityTests.cs): 70/70 passed after making authored Hub lines use no generated-aside field. Normal-pacing Comms/signal fixtures now explicitly Ready Up before their unchanged raid assertions. `node --test web\tests\readyUp.test.mjs web\tests\journal.test.mjs`: 9/9 passed. `npm run build` from `web`: passed; edited-file diagnostics and `git diff --check`: clean. Browser smoke used isolated server/client ports 5129/5174: both identities stayed home, saw each other in the roster and minute-spaced private activities; Ready Up queued early, resumed paused duty, and admitted both actual Raiders to the same world on eligible pulses. The integrated browser disallowed a separate browser context; the two pages used distinct per-identity credentials/sessions in its shared browser context. Test-only processes were stopped afterward.
- **Limitations/next action:** Browser smoke covered the early queue path and real minute Comms, not a wall-clock ten-minute wait or full normal raid return; exact 600-second enrollment/return, paused/offline progression, privacy, nonreward narration and cross-cycle retry safety are deterministic tests. Hub activities are authored-only and remain Development/in-memory. Human comedy/pacing and balance approval remain open. Restart the existing user backend and reload the client before playtesting; no broader milestone is completed by HUB-3.

### UI-R5 - Continuous Comms bottom spacing (2026-10-16)

- **Status:** Verified 2026-10-16.
- **Scope/prerequisites:** UI-R4 Comms placement and collapse spacing are verified. Add visible bottom separation to the Continuous Comms panel only.
- **Decisions:** Presentation-only; no change to other panels or the Comms feed behavior.
- **Implemented:** [style.css](../web/src/style.css) adds a 16px bottom margin to `.comms`, matching the existing 16px top margin on Comms and receipt panels.
- **Acceptance:** [x] Comms has visible extra space below the panel; [x] other panels remain unchanged; [x] frontend build passes.
- **Verification:** `npm run build` from `web` passed (`vue-tsc -b` and Vite; 44 modules transformed); App.vue diagnostics report no errors. The scoped CSS rule was checked to ensure only Comms gets bottom separation.
- **Limitations/next action:** No gameplay or state behavior changes. Resume the proposed human review of narration and loot distribution.

### UI-R4 - Panel spacing and Comms placement (2026-10-16)

- **Status:** Verified 2026-10-16.
- **Scope/prerequisites:** UI-R3 collapsible panels are verified. Ensure the collapse control does not obscure any panel's top-row content, and place the Continuous Comms panel immediately above the shared Raiders/map/backpack row.
- **Decisions:** Presentation-only. Preserve all existing panel content, action behavior, and collapse semantics.
- **Implemented:** [style.css](../web/src/style.css) reserves clear space above panel content for the collapse control. [App.vue](../web/src/App.vue) places the Continuous Comms panel immediately before the shared Raider/map/backpack panels. [README](../README.md) records the presentation and placement.
- **Acceptance:** [x] Expanded panel content clears the collapse control; [x] Comms is immediately above the shared Raider panel row; [x] frontend build and focused browser layout verification pass.
- **Verification:** `npm run build` from `web` passed (`vue-tsc -b` and Vite; 44 modules transformed); edited-file diagnostics reported no errors. An isolated browser fixture measured an 18px gap between the toggle and top-row content at 320, 390, and 1280px viewport widths, and confirmed collapse/expand visibility and `aria-expanded` state. Source inspection confirmed Comms precedes the `.raid-grid`.
- **Limitations/next action:** The API was unavailable on port 5029, so no live Handler-page run was performed. No gameplay behavior or collapse-state persistence changes are in scope. Resume the proposed human review of narration and loot distribution.

### UI-R3 - Collapsible Handler panels (2026-10-16)

- **Status:** Verified 2026-10-16.
- **Scope/prerequisites:** UI-R2 is verified. Add accessible triangle toggles to large Hub, raid, receipt, and Comms panels so users can hide information they are not currently viewing.
- **Decisions:** Presentation-only. Each panel starts open; collapse state is local to the mounted panel and is not persisted. Keep all data/actions and gameplay behavior unchanged. No unresolved decisions.
- **Implemented:** [CollapsiblePanel.vue](../web/src/components/CollapsiblePanel.vue) provides keyboard-operable triangle buttons with accessible labels, expanded state, and controlled content. [App.vue](../web/src/App.vue) applies it to the large Hub, raid, encounter receipt, and Comms panels. [style.css](../web/src/style.css) keeps minimized panels to a compact labeled row. [README](../README.md) documents the behavior.
- **Acceptance:** [x] Main panels expose keyboard-accessible minimize/expand controls with an announced state; [x] collapsed panels reduce to a compact labeled row; [x] existing panel content and actions remain available when expanded; [x] frontend build passes; [x] README and verification evidence are updated.
- **Verification:** `npm run build` from `web` passed (`vue-tsc -b` and Vite; 44 modules transformed); VS Code diagnostics for [App.vue](../web/src/App.vue) and [CollapsiblePanel.vue](../web/src/components/CollapsiblePanel.vue) reported no errors. An isolated browser smoke test verified collapse/expand behavior, ARIA label and expanded-state updates, and content hide/restore.
- **Limitations/next action:** Collapse state is intentionally not persisted. The API was unavailable on port 5029, so the full Handler view was not live-tested. No gameplay/backend behavior changed. Resume the proposed human review of narration and loot distribution.

### UI-R2 - Manifest and armament presentation (2026-10-16)

- **Status:** Verified 2026-10-16.
- **Scope/prerequisites:** Existing UI-R1 item styling and Outfitter server catalog are available. Fix squeezed secured-manifest copy, keep equipped weapon details and durability meters full-width across equipment changes, and display authoritative catalog damage for equipped/owned weapons.
- **Decisions:** Presentation only; no new content, balance, inventory mutations or server contract changes. Missing weapon definitions must display an explicit unavailable label. No unresolved gameplay choices.
- **Implemented:** [App.vue](../web/src/App.vue) now matches the server-owned weapon instance contract and joins equipped/owned damage ranges and multipliers to the existing shop catalog by ID. [style.css](../web/src/style.css) gives direct item-row appraisal buttons intrinsic width, stretches equipped-card details/meters, and keeps action widths stable regardless of description length or repair-button presence. [armament.test.mjs](../web/tests/armament.test.mjs) covers every catalog weapon, catalog updates, missing definitions and both owned/equipped bindings. [README](../README.md) documents the display source and regression command.
- **Acceptance:** [x] Manifest copy keeps usable space beside appraisal; [x] equipment changes preserve full-width details/meters; [x] damage range and multiplier populated for all four catalog weapons; [x] focused tests, frontend type-check/build and browser checks pass.
- **Verification:** `node --test web\tests\armament.test.mjs web\tests\outfitter.test.mjs web\tests\rarity.test.mjs` passed **21/21**; `npm run build` in `web` passed; edited-file diagnostics clean. VS Code test discovery found no Node tests, so validation used the existing Node runner. Initial live-page measurements reproduced zero-width manifest copy and a content-sized equipped column. An isolated browser fixture subsequently exercised Tea Kettle (damaged, repair available), Aspperigo, Vernerider and Temptrest AR (full durability) through actual Equip handlers at 1440/800/390/320px. Content/meters measured respectively 478/290.5/272/247px for every weapon; manifest copy measured 415.6/228.1/209.6/184.6px beside a 67.4px button, with 58px row height. All displayed catalog damage ranges/multipliers were correct.
- **Limitations/next action:** Browser checks used intercepted fixture fetches, not live inventory mutations; no combat, multiplayer, backend or balance changes. Hidden-browser screenshot capture was unavailable; verification used DOM geometry and rendered text. UI-R2 is complete, not a broader milestone. Resume the existing proposed human narration/loot review.

### C6 - Lore-guided Hub narration and prompt style (2026-10-16)

- **Status:** Verified 2026-10-16.
- **Scope/prerequisites:** HUB-1/2 verified. Add original lines grounded in existing AFK canon to existing narration pools, introduce `style.hub` and route Desperanza-context AI prompts to it. No mechanics, event dispatch or live candidate scheduling change.
- **Decision authority:** User requested substantially more lore-based lines and a Hub style cue. Keep the live enrichment candidate set unchanged: `HubReady` and other Hub transitions are coordinator-owned events outside the current raid-simulation enrichment path. Adding those candidates would require separately designed event dispatch, freshness/privacy handling, and tests.
- **Unresolved decisions:** Human comedy/pacing approval remains open. No gameplay decision or event scheduling change.
- **Implemented:** [narration-catalog.json](../server/AFKRaiders.Server/Content/narration-catalog.json) advances to `desperanza-narration-v2`, adds original Hub/hub-infrastructure jokes to existing voice pools and adds 15 short `style.hub` cues. [NarrationContracts.cs](../server/AFKRaiders.Server/Content/NarrationContracts.cs) requires the new cue pool. [RaiderCommsContent.cs](../server/AFKRaiders.Server/Domain/RaiderCommsContent.cs) routes Hub hints; [OnnxGenAiNarrativeGenerator.cs](../server/AFKRaiders.Server/AI/OnnxGenAiNarrativeGenerator.cs) selects those hints for Desperanza-context prompts, including AAR/appraisal asides. The five live event candidates remain unchanged. [NarrationContentTests.cs](../tests/AFKRaiders.Server.Tests/NarrationContentTests.cs) covers Hub cue prompts and version; [NarrationCompatibilityTests.cs](../tests/AFKRaiders.Server.Tests/NarrationCompatibilityTests.cs) pins the updated fingerprint. [README](../README.md) records current catalog counts, lore provenance and the enrichment boundary.
- **Verification:** Focused command `dotnet test tests\AFKRaiders.Server.Tests\AFKRaiders.Server.Tests.csproj --no-restore -p:OutDir=bin\C6Verification\ --filter "FullyQualifiedName~NarrationContentTests|FullyQualifiedName~NarrationCompatibilityTests|FullyQualifiedName~NarrativeEnrichmentTests|FullyQualifiedName~CommsAndPacingTests|FullyQualifiedName~StructuredPromptTests"` passed **147/147**, 0 failed/skipped. PowerShell JSON parse confirmed 33 pools, 237 lines, 116 templates, 15 Hub cues and exactly the original five enrichment kinds. Edited-file diagnostics reported no errors. The first validation caught and corrected an invalid hyphenated style cue; source-content review removed a Nearly Fresh phrase that overlapped sibling lore prose. The new compatibility fingerprint is `CEC16337544307E18035E4DB04E2FF9ED59A50818213E8427E6D37E066DDBBE8`.
- **Limitations/next action:** No native AI sampling or live server restart was performed; the server embeds the catalog at build time and needs a user-managed restart to load it. Human comedy/pacing review remains open. HUB-1/2 are verified; no prior gameplay step needs completion before this content work.

### COMMS-4 - Longer AI asides and rejection previews (2026-10-16)

- **Status:** Verified 2026-10-16 (deterministic acceptance); native latency/acceptance not sampled.
- **Scope/prerequisites:** COMMS-3 structured context exists; user reports short limits and `ForbiddenOutcomeOrActorWord` warnings. Raise accepted text and warning preview from 140/120 to 200 characters, remove the separate 20-word ceiling, and increase completion-token headroom while retaining the native deadline. Explain the existing code-owned denial list and server-context exemptions; do not disable factual validation.
- **Assumption:** Requested "200" is a character limit for the displayed sentence/preview, not a 200-word paragraph. Retain one complete first-person sentence, at least four words, no invented actors/outcomes and no rewritten/truncated accepted prose. No gameplay, candidate admission, content or frontend changes.
- **Implemented:** [OnnxGenAiNarrativeGenerator.cs](../server/AFKRaiders.Server/AI/OnnxGenAiNarrativeGenerator.cs) centralizes the 200-character limit for acceptance, both prompts and warning preview, raises output headroom from 32 to 96 tokens and removes only the separate 20-word ceiling. Complete sentences are never shortened to pass validation. The 25-second total deadline, first-sentence stop, native cancellation, context exemptions, single-pending admission and all actor/outcome/proper-noun checks remain unchanged. [README](../README.md) and [AI systems design](AI_SYSTEMS_DESIGN.md) document `DeniedWords` / `AllowedTermsFor` / `ValidateAmbientCore` and distinguish log truncation from rejection.
- **Verification:** 97/97 focused Comms/pacing, structured-context, narrative-worker and narration-compatibility cases passed with isolated outputs (`-p:BaseOutputPath=artifacts\comms4\bin\`). Added exact 120/140/141/199/200 acceptance/preview checks, 201-character rejection with an explicit reason, over-20-word acceptance without rewriting, and longer-text actor/outcome token rejection. Both prompt paths are covered. Editor diagnostics and `git diff --check` passed; no frontend files changed. An initial run hit the existing cancellation test's callback-order race (`terminated` false); the unchanged focused suite rerun passed 88/88, and final expanded suite passed 97/97. That test fixture was not changed as part of this request.
- **Limitations/next action:** No current native Phi acceptance/latency sample or claim that all warnings are solved. More token headroom can spend more of the same 25-second budget. Lexical false positives remain possible; specific examples should drive separately reviewed policy changes. The running user server was not stopped/restarted; restart manually to load changes (in-memory sessions/results clear). [x] COMMS-4 requested limits/configuration explanation and deterministic acceptance complete; this does not close the human comedy/balance gate.

### OUTFITTER-1 - Outfitter action API repair (2026-10-16)

- **Status:** Verified 2026-10-16.
- **Scope:** Correct purchase, repair, equip and loadout staging URLs in the client to match the existing `/api/dev/handler/...` endpoints. Preserve command IDs, payloads, authorization, error feedback and projection refresh.
- **Prerequisites/evidence:** Read checkpoint, brief, README, client action handlers and server endpoint/request contracts. All four client paths omit `/handler`; weapon and supply purchases share one handler. Existing worktree changes are retained.
- **Decisions:** No unresolved gameplay choices; no backend, balance, content or dependency changes required.
- **Implemented:** [App.vue](../web/src/App.vue) uses the existing handler-scoped endpoints for all four actions; unused responses are `unknown`, and the repair cost response is typed. Added [outfitter.test.mjs](../web/tests/outfitter.test.mjs), exercising the actual TypeScript action/request functions against server route declarations and mocked HTTP responses. [README](../README.md) records the endpoint contract and regression command.
- **Verification:** 26/26 frontend tests passed, including 15 action cases covering weapon/supply payloads, authorization headers, POST routes, command IDs, success/projection refresh, visible domain errors, retry availability and absent-session/pending guards. `npm run build`, editor diagnostics and `git diff --check` passed. The then-existing `EquipmentAndShopTests.cs` focused suite passed 7/7, including paid weapon/supply purchases and repair debit/durability/idempotency.
- **Browser/HTTP evidence:** Used isolated Development backend on 5037 and Vite on 5175 (authored fallback, no timing changes), with separate localhost/127.0.0.1 browser origins for the two identities. First Raider remained autonomous; second paused future admission at home. Actual UI free purchase, equip and empty staging returned 200 and displayed success. Authenticated supply purchase with no coins returned `400 InsufficientCoins`; repair of a pristine weapon returned `400 WeaponAlreadyAtMaxDurability`, confirming the routes resolve. Paid purchase and damaged-repair browser success were not exercised; focused server tests and client mocked-success tests cover those cases.
- **Limitations/cleanup:** Existing user Vite on 5173 returned 502 with no backend listening on default 5029. Initial browser-only request interception did not complete, so verification switched to a real isolated Vite proxy; a separate browser-context attempt was unavailable, so independent origins were used instead. Verification processes were stopped after checks; no user process was restarted or stopped. No backend/model/gameplay/dependency changes were made.
- **Next action:** Reload the updated client and start the user's backend if unavailable; resume the pre-existing human loot/comedy/balance review. [x] OUTFITTER-1 route corrections and bounded acceptance checks complete; this does not complete a gameplay milestone.

### COMMS-3 - Structured activity-specific Raider aside prompts (2026-10-15)

- **Status:** Verified 2026-10-15 (deterministic tests); native Phi sampling pending.
- **Scope:** Replace the generic one-word style hint with a structured, server-built prompt for already-enrichable raid events: location and its reviewed lore cue, shared condition and danger, the committed activity category (area task, searching, travelling, robot round, shared activity with nearby Raiders, waiting at the exit, area diary, downed), robot name only for robot rounds, and an anonymous nearby-Raider count. Generation and delivery revalidation use the same context-derived allowed terms.
- **Assumptions/decisions:** User was unavailable for a scope question; chose the raid-only bounded scope. Prompts never include player names/IDs. Outcome, reward and combat-result words remain denied; robot words are allowed only for robot-round context. No new model, fine-tuning, scheduling or inference demand.
- **Deferred:** Desperanza resting/Hub-crowd prompts. They need a new AI-eligible Hub event cadence and a privacy decision on crowd counts; not implemented here.
- **Implemented:** `AmbientCommsContext` in [RaidNarrator.cs](../server/AFKRaiders.Server/Domain/RaidNarrator.cs); robot name and anonymous same-location Raider count accessors in [RaidSimulation.cs](../server/AFKRaiders.Server/Domain/RaidSimulation.cs); context construction in `QueueLiveNarration` in [RaidCoordinator.cs](../server/AFKRaiders.Server/Domain/RaidCoordinator.cs); category profiles, location lore cues, prompt builder, context-derived allowed terms and the validator in [OnnxGenAiNarrativeGenerator.cs](../server/AFKRaiders.Server/AI/OnnxGenAiNarrativeGenerator.cs). Lore cues are adapted from reviewed original zone content (revision `f62d088a41da951a1fbe9ed7215d2957a933ce50`). Authored pools and the v3 narration fingerprint are unchanged.
- **Verification:** [StructuredPromptTests.cs](../tests/AFKRaiders.Server.Tests/StructuredPromptTests.cs) adds 21 cases covering category mapping, prompt contents (no player identity, robot only in robot contexts, company flag), grounded robot mockery accepted, robot words rejected outside robot contexts, and outcome/discovery words rejected. Full isolated-output server suite: **316/316** passed. Frontend unchanged.
- **Limitations:** Native Phi acceptance rate, latency and comedy quality per category have not been sampled; authored fallback remains essential. The user-managed server must be restarted to load the change.
- **Next action:** Optional isolated native sampling per category; human review of aside relevance.

### HUB-2 - Shared extraction and visible Hub residency (2026-10-15)

- **Status:** Verified 2026-10-15.
- **Scope:** Make a called train/service elevator a shared raid event another independently-extracting Raider can board; show enrolled Raiders actually resident in Desperanza when home; make committed Hub arrival/readiness/launch/return transitions easy to find in the Handler comms journal.
- **Prerequisites:** HUB-1's 60-second pod, 60-second vehicle arrival, 30-second boarding window and autonomous fallback are verified. Preserve separate Raider ownership and settlement, no-Handler progress, actual-identity privacy, and current full-speed Development timings.
- **Shared vehicle assumption:** If another Raider independently rolls/commands extraction, they can board the existing vehicle only when physically at the extraction platform during its boarding window. They do not teleport or join a settled Raider's extraction. The first Raider's departure does not settle the other Raider; each boards/departs and settles independently. This conservative assumption was selected after the user was unavailable to clarify.
- **Hub/comms assumption:** The Development roster may show only the two known development identities' public Hub/raid presence; keep health, inventory, and private decisions owner-filtered. Add event-driven Hub journal entries only for actual state transitions; do not generate fictional idle activities or chatter.
- **Implemented:** [RaidSimulation.cs](../server/AFKRaiders.Server/Domain/RaidSimulation.cs) models one called extraction vehicle, an arrival and boarding window, independent boarding and departure, and per-Raider settlement. A second naturally or Handler-committed extractor can join only when they reach the platform before the vehicle leaves; no shared loot or teleport is introduced. [RaidCoordinator.cs](../server/AFKRaiders.Server/Domain/RaidCoordinator.cs) projects bounded Development Hub resident presence and journals actual readiness transitions. [App.vue](../web/src/App.vue), [style.css](../web/src/style.css), and [journal.ts](../web/src/journal.ts) show the Hub roster and recent comms with event categories. [NarrationContracts.cs](../server/AFKRaiders.Server/Content/NarrationContracts.cs) and [narration-catalog.json](../server/AFKRaiders.Server/Content/narration-catalog.json) provide the shared extraction event contracts and authored descriptions. Server/client compatibility is advanced to `desperanza-g6-v3`; [README](../README.md) and [MULTIPLAYER_REBUILD_BRIEF.md](MULTIPLAYER_REBUILD_BRIEF.md) describe shared boarding, Hub visibility, and full-speed Development timing.
- **Verification:** The complete server suite passed **295/295** with isolated build outputs; focused shared extraction, Hub readiness/resident, and narration compatibility checks passed. The Vue production build and editor diagnostics passed. The frozen C3 loot compatibility input is retained, with the v3 projection/event fingerprint pinned to `A1C64A40C0365681E531E532544ACB57A186D18FCBB80B12215CB8AE7A955999`. Regression coverage verifies independent vehicle boarding and settlement, resident presence/readiness comms, and unchanged no-Handler progression. The normal Development coordinator remains full-speed; only test fixtures opt into fast pacing.
- **Limitations/next checkpoint:** The current user server was deliberately not restarted; restart manually to load v3 (in-memory duty, inventory and results are cleared by restart). Shared-vehicle eligibility remains an experimental rule, not balance approval. No new browser-session or human pacing/balance acceptance was performed. High-risk balance and human comedy approval remain open.

The rebuild's product target is a persistent Desperanza home hub, autonomous repeated participation in ongoing server-run raids, organic encounters among actual Raiders, and a Handler who monitors comms and can influence selected aspects without mandatory live control. The verified S5 implementation is only a Development-only, in-memory, two-identity experiment. It does not complete M2/M3 or establish public matchmaking, production readiness, balance, or social PvP acceptance.

### COMMS-2 - Offline AI diagnostics and journal category badges (2026-10-15)

- **Status:** Verified.
- **Scope/prerequisites:** Narration admission and journal diagnostics already implemented. Running Development status reports ONNX unavailable, not live rejection. Expose unavailable-model reason on eligible entries, warn on missing model configuration, document explicit launch setup, and share category classification between badges and filters.
- **Assumptions/decisions:** Diary is the journal's base category; Hub, Encounter, Combat and Support may coexist as contextual badges. Classify existing committed event kinds, never infer actors/outcomes from prose. Keep server channels and gameplay unchanged. Do not increase inference demand, weaken validation, download a model or restart the user's processes.
- **Implemented:** [RaidCoordinator.cs](../server/AFKRaiders.Server/Domain/RaidCoordinator.cs) marks eligible unavailable-model events explicitly; [RaidSimulation.cs](../server/AFKRaiders.Server/Domain/RaidSimulation.cs) preserves that reason idempotently and clears it when a request is admitted. [Program.cs](../server/AFKRaiders.Server/Program.cs) allows a blank configured path to fall through to the environment. [OnnxGenAiNarrativeGenerator.cs](../server/AFKRaiders.Server/AI/OnnxGenAiNarrativeGenerator.cs) warns for missing/unconfigured directories. [journal.ts](../web/src/journal.ts), [App.vue](../web/src/App.vue) and [style.css](../web/src/style.css) use shared category logic for independent badge colors and matching filters. Server channel values and narration catalog remain unchanged.
- **Verification:** 66/66 focused Comms/pacing and narrative-enrichment tests passed using isolated build outputs. 11/11 frontend tests passed (journal/lifecycle plus existing rarity tests); production Vue/TypeScript/Vite build and editor diagnostics passed. New tests verify unavailable reasons, no queued work or repeated-read revision changes, Diary+Hub/Encounter/Combat categories and consistent filtering. Initial new test assumed an activity at 60s; corrected to 90s to respect HUB-1's actual pod travel. The initial editor test runner failed; isolated CLI tests above are the successful evidence.
- **Browser/native evidence:** Isolated backend on 5129 launched with existing installed Phi model and a blank `AI:ModelPath`, reported `available: true`, and generated accepted asides in 9.89s, 8.07s and 6.12s. Isolated browser on 5176 rendered real AI-enhanced delivery and Diary+Hub badges. A synthetic encounter-response browser fixture stalled and is not acceptance evidence; encounter rendering/filter logic is covered by the shared-helper unit tests. No claim of a new multiplayer encounter playtest. Isolated processes were stopped; the user's 5029 backend was not touched.
- **Acceptance:** [x] Offline diagnosis distinguished from rejection; [x] explicit unavailable-model reason; [x] missing path warnings/blank config fallback; [x] independent contextual badges; [x] filters match categories; [x] targeted tests/build/native/browser evidence.
- **Limitations/next action:** The existing server must be manually restarted with the model environment set to enable AI and load backend changes. Restart loses in-memory sessions/results. The original process's missing path versus initialization failure was not established; new startup logs distinguish them. These small native samples do not guarantee acceptance, latency or comedy. Human quality and balance gates remain open; no new gameplay/content features were enabled.

### HUB-1 - Desperanza deployment and staged extraction (2026-10-15)

- **Status:** Verified 2026-10-15.
- **Scope:** Make the recurring loop visibly originate at Desperanza; model the initial single-person pod trip to the surface as 60 seconds; model a called train/service elevator with a 60-second arrival and a 30-second boarding/departure window; expose an explicit Handler leave action after arrival while retaining unattended autonomous return; update current behavior documentation and deterministic server tests.
- **Prerequisites:** S5 Development-only autonomous admission/home loop and G6 risk/reward simulation are implemented. This change must preserve actual-player-only participation, independent extraction, finite loot ownership, no-Handler progress, and exactly-once settlement.
- **Operational assumptions:** The 60 seconds applies to the initial Hub-to-surface deployment leg, not every in-zone path. Vehicle arrival is 60 seconds after the Raider reaches/calls extraction; a Handler may confirm departure then, otherwise the Raider autonomously departs at the end of the 30-second window. Thus the vehicle phase is 60-90 seconds and never waits indefinitely for a Handler. The existing connected route to the extraction platform remains in place, so travel to that platform is additional. These are experimental timing rules, not validated balance.
- **Unresolved decisions:** None for this bounded implementation. Population, public matching, durable accounts, recovery, and broader Handler controls remain out of scope.
- **Implemented files:** [RaidSimulation.cs](../server/AFKRaiders.Server/Domain/RaidSimulation.cs) owns the 60-second initial pod trip, 60-second vehicle arrival, 30-second Handler boarding window with autonomous departure, and extraction reserve including the decision interval. Shared-search close times remain scheduled even after all participants interrupt, preventing a late Raider from joining an expired opportunity. [RaidCoordinator.cs](../server/AFKRaiders.Server/Domain/RaidCoordinator.cs) validates the explicit departure action. [App.vue](../web/src/App.vue), [NarrationContracts.cs](../server/AFKRaiders.Server/Content/NarrationContracts.cs), and [narration-catalog.json](../server/AFKRaiders.Server/Content/narration-catalog.json) expose the updated controls and truthful travel/extraction narration. [README](../README.md#current-implementation-desperanza-duty-and-shared-autonomous-raids) and the [G6 brief](MULTIPLAYER_REBUILD_BRIEF.md#1-product-direction) record the experimental behavior.
- **Verification (2026-10-15):** `dotnet test tests\AFKRaiders.Server.Tests\AFKRaiders.Server.Tests.csproj --no-restore -p:BaseOutputPath="$env:TEMP\afk-raiders-online\hub1\bin\"` passed **293/293**. The isolated temporary output path avoids the still-running server's locked build outputs; the original 2026-10-15 run wrote to `artifacts\hub1`, which REPO-HYGIENE-1 removes from tracking. `npm run build` from `web` passed (vue-tsc + Vite). The frozen first-raid cohort, urgency/fallibility, and eight-hour recurring cohort tests all passed with the existing acceptance bounds; the narration fingerprint pins the new deterministic behavior.
- **Acceptance:** [x] 60-second pod trip; [x] four-sided train/service-elevator arrival and up-to-90-second vehicle phase; [x] Handler departure action plus autonomous fallback; [x] no-Handler progress and independent settlement; [x] expired shared searches resolve after early interruption; [x] existing G6 timing thresholds and missed-deadline fallibility retained; [x] server suite and frontend build.
- **Limitations/next action:** Timings remain experimental and the extraction-platform route is additional. High-risk outcomes remain severe/unvalidated; human comedy/pacing review is still required. The running Development server must be restarted manually to load this version. HUB-1 is complete, not a broader milestone.

### UI-R1 - Consistent item rarity bars (2026-10-15)

- **Status:** Verified 2026-10-15.
- **Scope/prerequisites:** C5 verified; reuse the existing Development loot catalog endpoint and Handler projection's shop catalog for presentation metadata, without changing server projections, content, values, ownership or gameplay. Add left-edge rarity bars to item cards/rows, protected-pocket item, stash, supplies/staging and item summaries/dialogs.
- **Confirmed mapping:** Tier 1 Uncommon gray, tier 2 Common green, tier 3 Rare blue, tier 4 Epic purple, tier 5 Legendary yellow, tier 6 Augmented orange. Preserve the user's explicit Uncommon/Common order. Augmented is presentation support only; do not add loot.
- **Unresolved decisions:** None for this bounded UI request. Missing catalog metadata must be visibly unavailable, not inferred from item price or silently assigned a tier.
- **Implemented files:** [rarity.ts](../web/src/rarity.ts) centralizes names/colors, tooltip attributes and explicit unavailable metadata. [App.vue](../web/src/App.vue) applies those attributes to backpack/extracted loot, pocket container/contents, equipped/owned/shop weapons, supply shop/staging/deployed chips, stash, secured manifests, pocket-salvage/appraisal summaries and sell/appraisal dialogs. Equipment badges use rarity names. Shop metadata now comes from the existing Handler projection, replacing the pre-existing nonexistent shop-catalog fetch; unrelated purchase/repair/stock API mismatches remain out of scope. [style.css](../web/src/style.css) supplies consistent 4px left bars that survive equipped/pocket status styling and dashed bars for unavailable metadata. [rarity.test.mjs](../web/tests/rarity.test.mjs) pins all six tiers, unsupported/missing metadata and palette isolation. [README](../README.md#current-implementation-desperanza-duty-and-shared-autonomous-raids) documents current display behavior.
- **Verification (2026-10-15):** `npm run build` passed (TypeScript + Vite). `node --experimental-strip-types --test tests\rarity.test.mjs tests\journal.test.mjs tests\liveConnection.test.mjs` from `web` passed **10/10**, 0 failures/skips. Editor test runner did not discover Node tests, so the existing Node runner was used. Diagnostics clean.
- **Browser evidence:** Development Vue rendering fixtures only; no real enrollment or game mutation. Computed styles verified exact six RGB colors and 4px solid bars on 14 active-raid displays and 27 home/armory/summary displays, including equipped/pocket override cases. All six supply cards and staging rows, both item dialogs, and six fallback extracted rows passed bar checks. Simulated catalog HTTP 503 displayed a warning and dashed unavailable loot bars; retry restored rarity and cleared the warning. At 390px viewport, all 18 visible staging/stash/fallback bars remained present. Fixture state/network overrides were discarded by reloading. Browser context creation/interception attempts were unsupported; verification used page-local Vue fixtures instead, not an end-to-end server gameplay test.
- **Acceptance:** [x] Exact requested mapping; [x] item card/row coverage; [x] pocket status separate from rarity; [x] unavailable/retry behavior; [x] no new Augmented loot or economic/gameplay changes; [x] frontend build/tests/browser checks.
- **Limitations/next action:** Augmented and Legendary colors verified with display fixtures, not newly generated loot. No server tests rerun because server/content files are unchanged. Existing unrelated Outfitter command/stock mismatches remain. UI-R1 is complete, not a broader milestone; return to human C5 review and the prior proposed work.

Step IDs identify execution order; milestone IDs describe product scope. S4 is environmental PvE groundwork and S5 is a bounded two-identity Desperanza experiment; neither completes M2/M3 or the social PvP loop.

### C5 - Bounded reviewed legacy loot intake (2026-10-14)

- **Status:** Verified 2026-10-14; user authorized migration using the prior small-batch recommendation and autonomous ordinary decisions.
- **Scope/prerequisites:** C3/C4 verified. Append eight source-grounded sellable items: `lost_diary_page`, `crumpled_memo`, `left_boot`, `fingerless_gloves`, `rusted_spork`, `vintage_comic_book`, `energy_core_spent`, `prototype_chip_faulty`. No new consumables, equipment effects, crafting, stacking, cursed items, legendary tier policy, opportunities or rewards.
- **Reviewed source:** Sibling revision `f62d088a41da951a1fbe9ed7215d2957a933ce50`; all loot-table source paths clean. Use specialized `personal_junk.json`, `apparel_accessories.json`, `valuables.json`, `arc_tech.json` under `src/content/loot-tables/`, not overlapping `loot.json`. Preserve selected names/flavor/value/rarity and use source weights as experimental shared weights; do not import `stackSize`.
- **Experimental assumptions:** Keep schema 3; advance content to `desperanza-shared-loot-v4`. Six household/junk/apparel/collectible items allow Residential; spent core/faulty chip allow Robot/Technology. Existing items, weights, order and opportunity definitions remain unchanged; append new entries. Expected Market/Crate/Depot candidate counts are 16/12/9 (19 catalog entries total), still two unique draws per opportunity. New values 10-20 stay within the existing 5-35 range; relative probabilities and value-sensitive autonomous outcomes deliberately change, not approved balance.
- **Compatibility/acceptance:** Preserve fixed S5 fixture and C1 legacy hash. Pin C4's existing text/simulation hash to explicit C3 loot inputs rather than replacing the hash for deliberate loot changes. Add exact intake/category/order/weight assertions, seeded reachability and reproducibility, current-catalog authoritative absent-Handler Market/shared robot allocation and repeat-settlement checks. Run focused tests, full server regressions and isolated embedded-resource publish smoke. No client shape change; no user-server restart. Record actual evidence and next human distribution/content review checkpoint.
- **Implemented/changed files:** [loot-catalog.json](../server/AFKRaiders.Server/Content/loot-catalog.json) appends the eight definitions/shared weights; [LootCatalog.cs](../server/AFKRaiders.Server/Domain/LootCatalog.cs) advances only the default content version (no selection or resolution changes). [ReviewedLootIntakeTests.cs](../tests/AFKRaiders.Server.Tests/ReviewedLootIntakeTests.cs) adds exact source-field/weight/category and append-order/count assertions plus autonomous shared Market/depot intake and repeat-settlement coverage. [LootCatalogTests.cs](../tests/AFKRaiders.Server.Tests/LootCatalogTests.cs) expects the new version. [CatalogCompatibilityTests.cs](../tests/AFKRaiders.Server.Tests/CatalogCompatibilityTests.cs) declares original ordered C3 IDs for baseline simulation inputs; [NarrationCompatibilityTests.cs](../tests/AFKRaiders.Server.Tests/NarrationCompatibilityTests.cs) supplies those inputs, preserving the existing C4 hash unchanged. [README](../README.md#content-provenance) records exact source paths/IDs, current candidate counts and gameplay exclusions.
- **Verification:** Before runtime edits, both compatibility tests passed with explicit C3 inputs. After intake, **133/133** focused intake/catalog/simulation/stash/late-loot/narration-compatibility tests passed and **290/290** full server tests passed, 0 failures/skips, using `--no-restore -p:OutDir=bin\C5Verification\`. All new IDs were actually awarded through autonomous simulation (six household items via Market; core/chip via real two-participant robot defeat and depot search), with finite two-item awards, unique owner-private instance allocation and unchanged repeated projections/settlement. Existing 512-seed eligibility/reachability tests passed for both generators. Fixed S5 fixture, frozen C1 constant and C4 hash remain unchanged; diagnostics clean.
- **Published-resource check:** Isolated publish succeeded. Started only the verification server at loopback port 55101 from the system temporary directory. Development catalog endpoint returned content v4, 19 items/19 shared entries/3 opportunities, eligible counts 16/12/9 and two draws each; narration remained `desperanza-narration-v1`. All eight published definitions matched selected sibling source names/value/rarity/flavor/category and weight exactly. No loose `*-catalog.json` files; verification process stopped and isolated outputs cleaned. User server untouched. No frontend code or projection shape changes, so no new browser/build check was necessary.
- **Current-catalog cohort evidence:** Existing frozen 1-120 seed, two-slot, three-danger, attended/unattended cohorts (240 runs per cell, each for starter and staged loadouts) passed all original thresholds without changing tests or mechanics. Starter unattended extraction Low/Medium/High = 100%/88.33%/1.67%; attended = 100%/97.08%/53.33%. Staged unattended = 100%/79.17%/50.83%; attended = 100%/93.33%/75.83%. Staged High mean net remains negative (-16.06 unattended, -0.83 attended); no general balance approval. These C5 observations supersede older content-dependent net figures, not the historical evidence recorded for earlier slices.
- **Limitations/next checkpoint:** No active implementation. Rebuild/restart is user-managed, then human review of variety, pricing/probabilities and comedy. Additional rare/legendary imports, rarity-tier selection, stacking, equipment/crafting/consumable effects, cursed mechanics, movement/revisits, Ready Up, persistence/accounts, direct PvP/theft and broader economy remain outside C5.

### C4 - Bundled narration content and AI-editable flavor (2026-10-14)

- **Status:** Verified 2026-10-14; user requested editable JSON for survival/ambient messages and a review of Comms, narrator and simulation text, with future AI improvements supported.
- **Bounded scope/prerequisites:** C3 verified. Move existing authored pools, residence task descriptions, style cues and narrative templates into strict server-embedded JSON; preserve wording/order/selection and committed event formatting. Review simulation messages and extract authored presentation, not deadlines, actor IDs, state transitions or damage/reward rules. Existing optional ONNX aside generation remains nonblocking and cannot rewrite event facts.
- **Experimental decisions:** Versioned narration schema 1; explicit required pool/template keys and placeholder contracts, validated at startup. Preserve current five live-enrichment event kinds and budgets; allow reviewed diary/survival candidates through an explicit supported configuration rather than silently enabling more inference. No model/prompt threshold tuning, new infrastructure, new lore, hot reload or model-authored gameplay. AI suggestions can improve reviewed source JSON offline; runtime AI remains validated optional asides.
- **Acceptance:** Record exact pre-migration authored baseline; deterministic pool/template parity and malformed-content tests, AI scheduling/fallback/privacy/retry regressions, full server suite and published-resource startup check. Update README/provenance and handoff; user server untouched. Human comedy, balance and native latency approval remain open.
- **Implemented/changed files:** [narration-catalog.json](../server/AFKRaiders.Server/Content/narration-catalog.json) holds 32 ordered pools and 108 templates at schema 1/content `desperanza-narration-v1`. [NarrationContracts.cs](../server/AFKRaiders.Server/Content/NarrationContracts.cs) declares required keys/argument counts; [NarrationContent.cs](../server/AFKRaiders.Server/Content/NarrationContent.cs) validates and freezes content using the existing strict reader in [CatalogContent.cs](../server/AFKRaiders.Server/Content/CatalogContent.cs). [SurvivalCanonContent.cs](../server/AFKRaiders.Server/Domain/SurvivalCanonContent.cs), [RaiderCommsContent.cs](../server/AFKRaiders.Server/Domain/RaiderCommsContent.cs), [RaidNarrator.cs](../server/AFKRaiders.Server/Domain/RaidNarrator.cs) and [RaidSimulation.cs](../server/AFKRaiders.Server/Domain/RaidSimulation.cs) now resolve authored wording from JSON; event selection, committed facts, compact labels, receipt assembly and delivery wrappers remain C#. [RaidCoordinator.cs](../server/AFKRaiders.Server/Domain/RaidCoordinator.cs) consults the configured supported AI candidates; [Program.cs](../server/AFKRaiders.Server/Program.cs) validates before startup and exposes Development-only narration version metadata. [README](../README.md#editing-authored-narration-and-ai-cues) documents editing, AI boundaries and provenance.
- **Compatibility evidence:** [NarrationCompatibilityTests.cs](../tests/AFKRaiders.Server.Tests/NarrationCompatibilityTests.cs) retains pre-migration SHA-256 `20E1569D4BB57C2A4038EC9C38B47074921DA48677763CE5127ED9CDECC5CC69`, covering survival/task/style/voice ordering, direct narrator outputs and both players' complete simulation projections across seeds 0-15 with both risk modes. No fingerprint was replaced to bless migrated output. The S5 fixture and C1 legacy loot baseline remain intact.
- **Validation evidence:** [NarrationContentTests.cs](../tests/AFKRaiders.Server.Tests/NarrationContentTests.cs) covers malformed/required/duplicate/unknown content, missing pools/templates, invalid placeholders/formats, null/blank/duplicate/control-character lines, style-cue shape, editable candidate selection and the guarded AI prompt. Focused narration/Comms/enrichment tests passed **116/116**; full server suite passed **279/279**, 0 failures/skips, using `--no-restore -p:OutDir=bin\C4Verification\` on 2026-10-14. Existing deterministic gameplay, ownership, absent-Handler, repeated settlement, AI privacy/fallback/freshness and frozen G6 regressions passed. Edited-file diagnostics reported no errors.
- **Published-resource evidence:** Isolated `dotnet publish` succeeded. Started only the verification server on loopback port 64971 from the system temporary directory; `/api/dev/status` returned `narrationVersion = desperanza-narration-v1`, unchanged rules version and explicit unavailable-model template fallback. Publish contained no loose `*-catalog.json`. The verification process was stopped; the user's server was not restarted or terminated. No client projection shape or frontend code changed, so no frontend/browser revalidation was required for this format-only slice.
- **Provenance/limitations:** C4 imports no new authored lines. Reviewed clean original paths at `f62d088a41da951a1fbe9ed7215d2957a933ce50`: `src/content/downed_events.json`, `src/content/knocked_out_events.json`, `src/content/raiding-events/robot_encounter_activities.json`, `src/content/raiding-events/ambient_events.json`, `src/content/raiding-events/search_activities.json`, and `src/content/flavor.json`. This is review correspondence, not proof of verbatim provenance for every older adaptation. Legacy robot-progress tokens remain unused by current authoritative combat. Optional diary/downed/knockout AI candidates remain disabled; five defaults, queue/freshness/budget and factual guards are unchanged. AI-assisted source drafting requires human review; no automatic catalog writing or new AI/model infrastructure. Native acceptance/latency, human comedy/pacing and balance were not newly evaluated.
- **Next checkpoint:** No active implementation. User-managed rebuild/restart, then human content/playtest review and optional reviewed AI-assisted wording drafts. No random movement/revisits, Ready Up, persistence/accounts, direct PvP/theft, rarity-tier weighting or broader economy expansion.

### C3 - Shared category-resolved loot pool (2026-10-14)

- **Status:** Verified 2026-10-14; user requested removal of duplicated per-opportunity pools.
- **Scope/prerequisites:** C2 verified. Replace the three opportunity `pool` lists with one catalog-level weighted pool; opportunities retain placement, duration, draw count, fixed compatibility references and allowed categories. Both generation paths use the same category resolver. No new authored items, location system, rewards, client projections or simulation rules.
- **Experimental assumptions:** Schema 3/content `desperanza-shared-loot-v3`. Central weights reuse C2 weights where present; previously unused twisted scrap receives weight 25, checked against the clean original scrap source at `f62d088a41da951a1fbe9ed7215d2957a933ce50`. No additional text/item definitions imported. Items in the shared pool become eligible for every opportunity with intersecting categories, deliberately widening Market and Crate distributions (10 candidates each; depot 7). Shared pool order is explicit and stable; overlapping categories never multiply a candidate. Location remains placement only. Existing opportunity categories are the reusable configuration for lockers/events/activities; no additional location-default inheritance is needed in this bounded slice.
- **Acceptance:** No per-opportunity weighted lists; reject old schema/list fields, missing/duplicate/unknown shared entries, invalid weights and empty category results. Test new-item eligibility without opportunity edits, location independence, exact seeded ordering in both generators, overlap deduplication, fixed S5 fixture, finite shared ownership and repeat settlement. Preserve C1 baseline. Run focused/full server tests and isolated published-resource smoke without touching the user's server.
- **Implemented/changed files:** [loot-catalog.json](../server/AFKRaiders.Server/Content/loot-catalog.json) defines one shared weighted pool and no per-opportunity lists. [LootCatalog.cs](../server/AFKRaiders.Server/Domain/LootCatalog.cs) validates shared entries once and resolves both generators by category intersection. [CatalogContent.cs](../server/AFKRaiders.Server/Content/CatalogContent.cs) strictly requires schema 3. [Program.cs](../server/AFKRaiders.Server/Program.cs) includes the shared pool in the Development-only catalog inspection endpoint. [LootCatalogTests.cs](../tests/AFKRaiders.Server.Tests/LootCatalogTests.cs), [CatalogContentTests.cs](../tests/AFKRaiders.Server.Tests/CatalogContentTests.cs) and [CatalogCompatibilityTests.cs](../tests/AFKRaiders.Server.Tests/CatalogCompatibilityTests.cs) cover the schema and changed generation; [README](../README.md#editing-bundled-catalogs) records behavior/provenance.
- **Acceptance/evidence:** Verified 104/104 focused catalog/compatibility/simulation tests and 228/228 full server tests, with 0 failures/skips, using isolated `C3Verification` output. Exact roll-derived assertions cover shared-pool ordering and overlap deduplication in both generators; adding one shared entry exposes it to all matching opportunities without edits; renamed locations preserve output; every default eligible candidate is reached across 512 seeds. Startup rejection covers old schema/fields, invalid shared entries and empty eligible pools. Existing absent-Handler Market/shared-robot allocation, unique ownership, repeated advancement/settlement, S5 fixture and frozen G6 regression tests passed unchanged. Edited C# diagnostics reported no errors.
- **Published check:** Isolated publish succeeded; its Development HTTP catalog returned `desperanza-shared-loot-v3`, 11 items, 11 shared pool entries and 3 opportunities with no nested pool fields, and computed eligible counts 10/10/7. No loose loot JSON in published output. Stopped only the isolated verification process; user's running server untouched. Verification output folders were removed after checks.
- **Limitations/next checkpoint:** No client raid projection or frontend changes; no frontend/browser checks required (catalog inspection is not consumed by the client). Rebuild/redeploy semantics unchanged; user-managed server needs rebuild/restart. Human review of new distributions, comedy/pacing and balance remains pending; do not interpret unchanged technical thresholds as approval. Movement/revisits, Ready Up, persistence/accounts, direct PvP/theft and broader economy remain deferred.

### C2 - Reviewed content and category-based loot tables (2026-10-14)

- **Status:** Verified 2026-10-14 as a bounded technical slice. The user authorized autonomous execution as an intentionally behavior-changing follow-up to G6/C1; this does not approve balance or human comedy/pacing.
- **Scope:** Move loot-catalog schema to v2; add a small loot-eligibility vocabulary (`Residential`, `Salvage`, `Robot`, `Technology`) distinct from supply behavior categories; allow multiple eligibility categories per item; filter weighted opportunity pools using explicit per-table categories without location-name conditionals. Add only a few reviewed original loot items and update the Market and existing robot-gated depot opportunity. Keep embedded-resource loading/rebuild semantics and all unrelated simulation rules unchanged.
- **Experimental assumptions:** Market accepts `Residential` and `Salvage` items; the Humming Crate accepts `Salvage` and `Technology`; the existing Service Depot locker accepts `Robot` and `Technology`. A matching item appears once in an opportunity even if it matches multiple allowed categories. Category determines eligibility only; the configured per-opportunity `dropWeight`, item rarity, and item value remain independent. Weighted items and instance IDs remain deterministically ordered/seeded, finite, and generated once with the world. Imported legacy weights may be adapted in small table configurations and are experimental, not approved balance.
- **Reviewed source intake:** Sibling `afk-raiders` HEAD is `f62d088a41da951a1fbe9ed7215d2957a933ce50`. Reviewed `src/content/loot-tables/scrap_components.json` (including `battery_half_full`), `src/content/loot-tables/personal_junk.json` (including `single_sock`), and `src/content/loot-tables/arc_tech.json` (including `arc_data_shard_corrupted`); these source paths were clean in the worktree. The only sibling-repository working-tree difference reported was the unrelated untracked `docs/MULTIPLAYER_REBUILD_BRIEF.md`; it is not C2 source and will not be changed. Relevant AFK parody mapping, zone/robot canon, legal guardrails, tone guide, and lore backlog were checked before reuse. No legacy engine, save, event-condition logic, or unreviewed content is imported.
- **Robot reward boundary:** In `RaidSimulation`, robot defeat emits that the existing Service Depot locker is accessible and starts the participants' existing search; the locker contents already belong to the world opportunity. Robot escape marks those still-unowned items lost. C2 changes only that existing opportunity's eligible loot pool: it does not add a robot reward grant, invent parts on defeat, or change robot combat.
- **Acceptance:** Startup rejects unsupported schema/category values, null/duplicate item IDs, duplicate opportunity IDs or weighted entries, missing references, empty category-filtered pools, nonpositive/overflowing weights, and invalid draw counts; there is no fallback. Tests prove category intersection and overlap deduplication, configured ordering, same-seed reproducibility, distinct instance ownership, finite inventory, single settlement on repeated advancement, Market and robot-gated reward behavior with solo/absent Handlers and shared participants, and malformed catalog rejection. Preserve the frozen S5 fixed-loot fixture exactly and retain C1's fingerprint as a named legacy baseline rather than changing its expected value to bless new content. Validate new distribution behavior independently, then run server regressions and published embedded-resource checks.
- **Excluded:** No change to combat, travel, residence, conditions, admission, survival, shop, inference, G6 rules version, client projections, movement/revisits, Ready Up, persistence/accounts, PvP/theft, or economy beyond the documented weighted loot distribution. No claims of human comedy/pacing or balance approval.
- **Implemented:** Schema-v2 embedded JSON with four explicit loot-eligibility categories, separate from supply behavior categories; three reviewed AFK-original items; explicit category-filtered Market, Humming Crate and robot-gated Service Depot tables; independent `dropWeight`, rarity and value; strict startup validation; deterministic seeded generation and unique item allocation. The existing robot path still unlocks and searches the world-owned depot opportunity without adding a robot drop. README content behavior and provenance were updated. Fixed S5 fixture unchanged; C1 fingerprint retained as a legacy baseline.
- **Verification:** Focused catalog, compatibility and raid-simulation tests passed 94/94; full server suite passed 218/218; final server publish succeeded; isolated HTTP smoke against that final published output returned schema/content version `desperanza-category-loot-v2`, 11 items and 3 opportunities, and confirmed no loose `loot-catalog.json`; edited-file diagnostics reported no errors. The user's running server was not restarted or terminated.
- **Limitations/next checkpoint:** Automated tests verify deterministic mechanics, eligibility, finite allocations, ownership and repeated settlement, not player-perceived comedy, pacing or balance. Weights and mappings remain experimental. Restart the user-managed server to load the bundled changes; review loot variety/distribution with human playtesting before proposing further expansion. Movement/revisits, Ready Up, persistence/accounts, PvP/theft and broader economy remain deferred.

### C1 - Bundled JSON catalogs (2026-10-14)

- **Status:** Verified 2026-10-14. User approved a format-only migration of existing loot, weapons, supplies and opportunity definitions. Prerequisites: existing validated loot constructor and current shop/generation regression coverage.
- **Scope:** Server-bundled JSON loaded and validated before startup completes. Preserve every value, array order, ID, lookup comparison, starter weapon, fixed fixture and seeded generation outcome. No hot reload, community packages, new content or category-based selection.
- **Implemented:** [loot-catalog.json](../server/AFKRaiders.Server/Content/loot-catalog.json) holds 8 items and 3 opportunities; [shop-catalog.json](../server/AFKRaiders.Server/Content/shop-catalog.json) holds 4 weapons and 8 supplies. Both are embedded resources in the server assembly, loaded by [CatalogContent](../server/AFKRaiders.Server/Content/CatalogContent.cs). [LootCatalog](../server/AFKRaiders.Server/Domain/LootCatalog.cs) and [ShopCatalog](../server/AFKRaiders.Server/Domain/Equipment.cs) retain their existing APIs/comparisons and C# resolution logic; [startup](../server/AFKRaiders.Server/Program.cs) eagerly validates both catalogs in every environment. No working-directory dependency, file watching or silent fallback.
- **Validation:** Strict camelCase schema v1 rejects missing/unknown/duplicate fields, null entries, invalid stats/effects/categories, duplicate shop IDs (case-insensitive), missing starter weapon, broken loot references, invalid/overflowing weights and unsupported schema versions, with file context. Ordered source arrays and current loot content version are preserved.
- **Evidence:** Captured SHA-256 `52392C0BB009F79A680F03AAC5C9C46BF2387CB4AD98B7F7D9A39EDD3A4540C0` from the original C# definitions before replacement. [Compatibility test](../tests/AFKRaiders.Server.Tests/CatalogCompatibilityTests.cs) matches all catalog fields/order, starter definition, fixed fixture and 100 seeds of base generation plus all three danger levels and three exposure values at appetite 0.75. [Loader tests](../tests/AFKRaiders.Server.Tests/CatalogContentTests.cs) cover strict parsing, validation and lookup semantics. Focused tests **81/81** and full server regressions **203/203** passed, including the unchanged frozen G6 cohorts. Used `dotnet test tests\AFKRaiders.Server.Tests\AFKRaiders.Server.Tests.csproj --no-restore -p:OutDir=bin\CatalogVerification\ --verbosity minimal` to avoid interfering with existing server outputs.
- **Deployment check:** `dotnet publish` succeeded using isolated output. Launched the published server on a temporary loopback port from its publish directory with no loose catalog JSON; `/api/dev/catalog` returned the original content version, 8 items and 3 opportunities. First smoke attempt exhausted a 2s HTTP request timeout; bounded startup retries passed. Only the isolated process was stopped; the user's server was not restarted. Edited C#/JSON diagnostics were clean. No frontend files changed, so no new client build/browser playtest was required.
- **Limitations/next action:** Fingerprint samples are regression evidence, not all possible seeds or balance approval. Source JSON edits require rebuild/redeploy; the fingerprint intentionally needs reviewed baseline updates for later content changes. No new legacy import was made; older weapon/supply exact-revision provenance remains unestablished. C2 must review sources and specify category/table behavior separately.
- **Deferred:** Expand reviewed legacy content and introduce category-based loot tables in a separate explicitly behavior-changing slice. Market Residential/Salvage and robot Robot/Technology are proposed examples, not current eligibility rules. Existing playtest, movement/revisit and Ready Up decisions remain open.

### G6 journal clarity and inference admission follow-up (2026-10-14)

- User questioned the predominance of `CanonFallback / NotRequested` and the historical 41 fallback entries. These were separate observations: unrequested authored entries are not rejections. The journal now shows expandable **Authored / AI-enhanced** badges, with exact source/status and reason in details. Pending/failure/expiry still remain explicitly diagnosable.
- Root-cause evidence is bounded: no server log file preserving the user's historical breakdown was available. Current unchanged prompt reproduced **12/12 accepted**, 8 distinct, across activity/search/travel/extraction topics. Cannot claim the historical 41 were all rejection, timeout or saturation, nor reconstruct missing reasons.
- Confirmed pipeline exposure: bursts previously enqueued multiple expensive requests into an eight-slot serial queue, allowing backlog to approach/exceed the 90s freshness window. [Live admission](../server/AFKRaiders.Server/Domain/RaidSimulation.cs) now permits only **one pending live request per world**. Other candidates explicitly retain authored narration with `NotRequested / LiveBudgetBusy`, without retries when the slot releases. This reduces work demand at burst boundaries, not model safety. It intentionally reduces AI coverage; skipped requests are never relabeled generated or counted as successful inference. AAR/appraisal contention and native output failures remain possible.
- [Generator](../server/AFKRaiders.Server/AI/OnnxGenAiNarrativeGenerator.cs), [worker](../server/AFKRaiders.Server/AI/NarrativeEnrichmentWorker.cs), queue and callbacks now distinguish `Rejected:<reason>`, model-gate/native deadlines, caller cancellation, model/worker failure, full/unavailable queue and stale/world-completed callbacks. `EnrichmentReason` is carried through private projections and journal upserts without changing facts/loot. No factual guard, 32-token cap, 25s total/native cancellation, gameplay timing or model dependency changed.
- Verification: **157/157 server regressions passed**, excluding only the previously verified unchanged eight-hour mechanics audit; **7/7 frontend journal/lifecycle tests**, production Vue/TypeScript/Vite build and editor diagnostics passed. New tests check one pending request, honest busy skips, no retroactive retries, slot release, exact failure reason propagation and source-ID reason updates. Shared-recipient tests simulate completed worker callbacks rather than leaving all requests permanently pending. Regression exposed an old support-test assumption that five seconds always finishes travel; it now waits for the actual Calm receipt within the existing bounded travel duration, without changing runtime support rules.
- Native updated result-path smoke: **6/6 distinct accepted**, 5.99-9.29s each, initialization 20.22s; 100ms caller cancellation returned explicit `CallerCancelled` in 0.19s and awaited native termination. These are small samples, not a production failure-rate guarantee. Generated prose remains restrained and finite-topic deterministic repetition remains possible.
- Browser verification used only isolated processes; the original user backend was not restarted or terminated. The existing live page lacked enrollment access; an enrollment attempt returned an honest 409 (already enrolled), not a new Raider or a server reset. The cause of lost browser access was not established. Authored badge/details were verified on the isolated current template backend. A separate isolated backend with the installed Phi model then verified real `AI-enhanced / Generated / Ready` delivery and expandable details; additional accepted asides arrived without blocking residence diaries. The naturally paced single-Raider browser sample did not create a busy skip; deterministic server integration tests verify that path. User-managed backend restart is needed to enable admission/reason changes; historical counts are not erased or reclassified in place.

### G4/AI-3 appraisal client repair (2026-10-13)

- Fixed Appraise actions to POST to the existing `/api/dev/handler/item/appraise` endpoint with only `catalogId` and `itemName`.
- Aligned the client appraisal type, modal, and post-raid top-item card with the server's `appraisal`, `strategicClassification`, `source`, and `generatedAt` fields. Item values remain presentation metadata from the selected item or secured manifest; unsupported strategic-utility and confidence fields are no longer displayed.
- Verification: `npm run build` passed (Vue TypeScript check and Vite production build); editor diagnostics reported no errors. Live browser checks confirmed HTTP 200, exact response-to-modal name/classification/appraisal matching, archival source badge, correct secured-manifest item/value, and a populated post-raid top-item card. A one-request mocked HTTP 404 confirmed visible failure feedback, re-enabled retry, successful subsequent appraisal, and cleared error text.
- Scope/limitations: no backend, model, gameplay, or dependency changes; existing unrelated Outfitter API mismatches remain outside this repair. Generated-source inference was not exercised by the running template-fallback server.
- Next step remains the proposed G6 planning above.

### Pre-G6 live lifecycle and parody follow-up (historical, 2026-10-13)

- Ambient rejection tuning follow-up: user-reported fragment now diagnoses `MissingSentenceTerminator`. Requested a complete 6–12-word dry first-person opinion joke (physical wasteland; no actions/discoveries), increased output headroom from 24 to 32 tokens, retained early sentence stop, 25s deadline/native cancellation, and all existing validation limits. Warnings report rejection reason, raw length, and preview truncation. No punctuation patching or factual-guard weakening.
- Final changed-code Phi smoke: initialization 34.36s; Checking accepted in 21.36s and Surveying accepted in 11.06s; Rummaging safely rejected in 18.59s as unfinished (128 characters, preview explicitly truncated). First candidate prompt had two timeouts and a forbidden-word rejection; shortened complaint-focused instructions were used for the final pass. These samples are not an acceptance-rate guarantee.
- Rejection-tuning validation: **54 focused Comms/pacing tests passed**, including exact reason for the user's unfinished fragment, accepted-output/no-reason behavior, unchanged world-claim/artifact rejection, prompt instructions, and 32-token budget. Build and editor diagnostics passed; temporary native verification project removed. No user server restart or model/dependency change performed.
- Fixed the false live-close warning on intentional raid completion/switching/session cleanup by releasing connection ownership before stopping. Recovery clears only that warning, preserving unrelated command errors. Stale callbacks and stale-session snapshots cannot replace the current transport state. Unexpected closure remains visible; polling continues.
- Expanded the immediate authored Raider voice: six Surveying/Checking/Rummaging openings each and four distinct completions each, plus larger travel, search, allocation, combat, extraction, and disposition pools. Deterministic mixed-sequence selection avoids repeated short-pool cadence. No residence rewards, encounters, pacing, or factual receipts changed.
- Reviewed/adapted original `src/content/flavor.json`, `raiding-events/ambient_events.json`, and `raiding-events/search_activities.json` at `f62d088a41da951a1fbe9ed7215d2957a933ce50`, under the copied tone/legal rules. Themes include zipper litigation, clipboard bias, hoarding rationalization, machine bureaucracy, and extraction dignity. Kept these in the existing curated server C# content surface rather than introducing a legacy JSON runtime ahead of G6.
- SLM receives a compact activity-specific metaphor cue with sequence-varied themes. First-person prefill, 24-token cap, native cancellation, subjective guard, provenance, and separate facts remain intact.
- Verification: initial focused pass **43 Comms/pacing server tests**, final full regression suite **133 server tests**, **5 frontend journal/lifecycle tests**, production Vue/TypeScript/Vite build, and editor diagnostics passed. A later rerun exposed the cancellation test's assumption that inference starts before its 50ms timer on this shared machine; it now explicitly synchronizes started-inference cancellation and separately verifies deadline expiry while queued (44 focused cases). No production cancellation behavior was changed. Browser check used isolated authoritative active/home fixtures and mocked SignalR: Connected live -> At home - polling, zero false close alerts, and expanded zipper commentary rendered in the journal. No enrollment or duty changes were made on the user's server.
- Real local Phi smoke: initialization 71.64s; accepted Checking joke in 24.68s: "I'm zipping through the legal landscape, unzipping loopholes with a grin." Surveying fell back after cancellation (33.74s observed native return); Extracting output failed validation (19.44s). This verifies the cue can generate parody, not reliable latency/comedy for every event. Authored fallback remains the baseline.
- No new model/download/dependency required. User restarts the backend to load narration changes; G6 remains held for the user's entertainment/pacing playtest.

### Pre-G6 repair implementation and verification (2026-10-13)

- **Verified bounded repair.** Implemented server-authored three-beat surveying/checking/rummaging residence per arrival (60–65s each), immediate activity-aware first-person Comms, faithful `FactsText`, optional subjective Generated aside, source/status metadata, serialized inference with real native termination registration, bounded queue/backpressure, and stale callback guards. G6 remains untouched.
- Final independent native smoke: model initialization 115.00s, actual accepted Generated lines in 18.61s cold / 7.38s warm, and requested 100ms cancellation returned archival fallback in 0.75s. Exit code 0. Measurements include shared-machine contention; startup and throughput are not guaranteed.
- Live isolated changed-code model server: authenticated journal received `Generated / Ready` flavor while retaining original `FactsText`. Browser verification subsequently observed ten Generated entries, including active-thread asides, without reload. Two fallback browser identities independently received first-person narration with live connections.
- Complete live fallback raid observed: admission 16:20:32 to extraction/settlement 16:37:33 (1,021s, 17m 1s), all 15 area activity starts and completions rendered, secured manifest and stash settlement appeared, and no visible alerts. New activity beats are nonreward reconnaissance; repeated loot opportunities, extra enemies, and G6 conditions remain out of scope.
- Final verification: implementation agent full suite **128 passed**; independent repair suite **39 passed**; independent frontend build, journal merge test, and editor diagnostics passed. An additional independent full-suite rerun could not start because the shared machine's SDK installation no longer contained `dotnet.dll`; no SDK installation or user process modification was attempted.
- Narration now flows through [RaidSimulation](../server/AFKRaiders.Server/Domain/RaidSimulation.cs), [RaidNarrator](../server/AFKRaiders.Server/Domain/RaidNarrator.cs), [RaiderCommsContent](../server/AFKRaiders.Server/Domain/RaiderCommsContent.cs), [RaidCoordinator](../server/AFKRaiders.Server/Domain/RaidCoordinator.cs), [ONNX generator](../server/AFKRaiders.Server/AI/OnnxGenAiNarrativeGenerator.cs), and the worker. Journal source-ID upserts and [frontend merge](../web/src/journal.ts) retain callback updates; diary and active/recent threads display accepted asides without rewriting receipts. Fallback AAR source remains ArchivalLog.
- Assumption: user-authorized autonomous tuning targets a normal 15–20 minute raid; emergency extraction/knockout can finish earlier. Search windows, combat, rewards, actual participants and ownership remain unchanged. Existing fast-timing regression tests explicitly opt into the fast fixture; the server runtime does not.
- Source review: original `src/content/flavor.json` at `f62d088a41da951a1fbe9ed7215d2957a933ce50`, copied lore index, tone/legal guardrails, mapping, and zone entities. No G6 condition or new enemy imported.
- Initial independent Phi-3.5 CPU benchmark: model startup 70.04s, cold 31-token response 13.42s, warm 8.29s. Package weight hashes match published LFS hashes. Output had quote/voice artifacts. The initial 48-token/closed-grammar implementation was subsequently replaced by the shorter prompt below; the 25s serial background deadline remains.
- First changed-code native smoke: init 59.19s; Market Surveying ambient took 25.18s and fell back to ArchivalLog (prompt too long, closed ~28-option grammar); 100ms cancellation returned fallback in 0.20s. Narrow fix: ~40-word Phi chat-template prompt prefilled with first-person "I", 24 output-token cap, early stop at first sentence end, and an open but strict subjective guard (single first-person sentence, 4-20 words, letters/basic punctuation only, denylist of loot/outcome/combat/actor/third-person words, no unknown proper nouns). Subsequent native and live Generated success is recorded above; fallback remains the baseline. Server suite: 128 passed.
- Verification on 2026-10-13: targeted narration/pacing/simulation **50 passed**, final repair-specific **21 passed**, final full server **110 passed**, frontend journal merge **1 passed**, `npm run build` passed, editor server/frontend/test diagnostics clean. Lock-safe server build/test used `--no-restore -p:OutputPath=bin\Verification\ -p:UseAppHost=false`; dependencies were unchanged and no user process restarted/killed.
- [Deterministic coverage](../tests/AFKRaiders.Server.Tests/CommsAndPacingTests.cs): six seeded normal solo/shared fixtures meet 900–1200s, 15 activity starts/completions each, multiple beats per area, absent Handler progression, unique finite shared rewards, repeated ticks, narrator wiring and faithful facts, private isolation, identical shared callback flavor, duplicate/invalid/stale callbacks, worker fallback provenance, queue-full fallback and running-backend timeout/serialization seam.
- **Historical resume point:** this repair required a user-managed restart and comedy/pacing playtest. G6 was subsequently authorized and technically implemented as recorded below; human entertainment/pacing approval is still not inferred from that authorization. Reload alone cannot update server assemblies.

### Pre-G6 Raider Comms and pacing review (historical observations, superseded above)

- Authorized-autopilot assumption (2026-10-13): normal raids target 15–20 minutes experimentally, with several concrete nonreward activities per area. Emergency extraction/knockout can end earlier. No G6 conditions, new enemies, reward repetition, or mandatory Handler input. Local Phi initialization prerequisite is cleared; live model latency/quality remains a separate verification requirement.
- Model prerequisite cleared after user setup: live `/api/dev/status` independently verified `ai.available: true`, generator `OnnxGenAiNarrator`, and mode `Live SLM (ONNX GenAI)` on 2026-10-13. This confirms initialization only, not generation quality, timing, or live Comms integration. Earlier unavailable-status observations below are historical.
- Follow-up authorization: user requested work on these gaps before G6, but explicitly requested pausing if model/setup prerequisites are missing. Prerequisite check confirmed the server references `Microsoft.ML.OnnxRuntimeGenAI` 0.17.1 and targets .NET 10; live SLM remains unavailable. No dependencies or model files were downloaded, and no runtime/gameplay implementation was changed during this prerequisite check.
- Resume prerequisite: obtain a complete model export compatible with the installed ONNX Runtime GenAI runtime, including `genai_config.json`, model weights/external data, and required tokenizer files. A standalone arbitrary `.onnx` file is insufficient. Supply the model directory path, set `AFK_AI_MODEL_PATH` (or `AI:ModelPath`) for the server, restart it, and verify `/api/dev/status` reports `ai.available: true`. Initialization failures must be diagnosed from startup logs, not masked by the fallback badge.
- User requested review before G6: parody Raider commentary is core entertainment, and Raiders should undertake multiple activities/encounters within an area before moving on. Review only; no gameplay timing or new encounter rules authorized by this entry.
- Confirmed wiring gap: `RaidSimulation.Emit` stores inline text directly; server runtime code never calls `IRaidNarrator.FormatEvent`. The only enrichment enqueue sites are extraction/knockout AAR callbacks, not live raid Comms events.
- Confirmed live runtime status: `/api/dev/status` reports `available: false` and `Offline (Template Fallback)`. An SLM runtime exists, but this server is not running an available model. Loading a model alone would not fix the missing live-event wiring.
- Confirmed fallback gap: generic event enrichment produces an administrative acknowledgment rather than activity-aware Raider personality. Existing inline narration has some jokes, but no scheduled ambient diary beats during activities.
- Confirmed pacing limitation: connected-edge travel takes 8-12 seconds, current documented searches take 10-12 seconds, combat rounds are 5 seconds, and extraction is 10 seconds. `BeginSearch` selects one finite opportunity per location and tracks it as visited; this is the bounded demonstration route, not the intended multi-activity area loop.
- Delivery prerequisite: handler journal synchronization and frontend journal merging currently append/deduplicate by source event identity. In-place enriched-text updates need an explicit propagation/merge contract rather than being discarded as already-seen events.
- Recommended bounded follow-up: wire immediate canon-based narration plus optional asynchronous fact-grounded enrichment; provide readable activity-scoped diary beats even without a model; support approved multi-activity area residence while preserving finite shared loot, real participants, authoritative deadlines, and non-blocking simulation.
- Open decisions: target normal raid duration and per-area/activity cadence; bounded types/counts of repeated activities and encounters; approved local model/setup. The AI design's 15-20 minute cycle is a proposed reference, not verified balance or an automatic implementation instruction.
- Acceptance evidence required before resuming G6: complete raid observation with readable Raider personality in fallback mode, live enriched-event delivery with an available model, multiple approved activities in an area, measured pacing, and deterministic ownership/timing/privacy regressions.

## Marked implementation steps

Checked boxes mean the bounded step was implemented and verified, not merely planned. Keep stable step IDs when adding or splitting work.

- [x] **S1 - Shared raid infrastructure:** verified; the original manual claim was a superseded technical placeholder.
- [x] **S2 - Autonomous salvage loop:** verified earlier slice; synchronized routing is superseded by S3.
- [x] **S3 - Independent autonomous journeys:** verified local foundation extended by S4.
- [x] **S4 - One shared environmental robot threat:** verified as a bounded experimental development slice; not a balance or milestone-completion claim.
- [x] **S5 - Desperanza and recurring autonomous social raids:** bounded Development-only loop verified on 2026-10-12; not M2/M3 completion or the full social PvP loop.
- [x] **G1 - Complete Comms for the existing loop:** verified on 2026-10-12; full cross-raid Comms journal, deterministic parody template narrator, active thread spotlight, and return debrief.
- [x] **G2 - Loot catalog and table-backed generation:** verified on 2026-10-12; validated server-owned catalog (desperanza-scrap-catalog-v1), fixed S5 regression fixture, table-backed weighted generation, and 49 passed tests.
- [x] **C1 - Format-only bundled JSON catalogs:** verified on 2026-10-14; unchanged loot/opportunity and weapon/supply definitions, strict startup validation, pre-migration fingerprint parity, 203 server tests and published-server smoke. No category-based loot expansion.
- [x] **C2 - Reviewed content and category-based loot tables:** verified on 2026-10-14; schema-v2 embedded catalog, three reviewed source items, explicit category-filtered Market/Crate/robot-gated depot tables, strict validation, 94 focused and 218 full server tests, and final published HTTP smoke. Loot balance, comedy and pacing remain experimental and require human review.
- [x] **C3 - Shared category-resolved loot pool:** verified on 2026-10-14; schema-v3 shared weights replace per-opportunity lists, category-only selection and location independence, 104 focused/228 full server tests, and isolated published-resource smoke. S5 compatibility and ownership preserved; human distribution/balance review remains open.
- [x] **C4 - Bundled narration content and AI-editable flavor:** verified on 2026-10-14; 32 pools/108 templates, strict embedded schema, frozen pre-migration text/simulation parity, 116 focused/279 full server tests and isolated published-resource smoke. Default AI candidates/guards unchanged; no new authored lines or human comedy approval.
- [x] **C5 - Bounded reviewed legacy loot intake:** verified on 2026-10-14; eight low-value sellable items, 19 total shared entries, unchanged category/schema/ownership mechanisms and S5 fixture, preserved C4 hash with original C3 inputs, 133 focused/290 full server tests and isolated published source-parity check. Human distribution/comedy/balance review remains open.
- [x] **G3 - Cumulative home stash, coins, and secured-haul receipts:** verified on 2026-10-12; 120-unit stash cap, lowest-value auto-sell overflow, unit/value conservation, historical idempotent manual selling API (removed by ECON-1), secured-haul payoff view and receipt, independent early return settlement, and 65 passed tests.
- [x] **AI-1 - Async AI spine, background worker, and Post-Raid AAR debriefs:** verified on 2026-10-12; background worker, template AAR, UI card/badge and 75 passed tests. Its earlier claimed 1.5s native inference cancellation was ineffective and is superseded by the bounded pre-G6 repair above.
- [x] **G4 & AI-3 - Preparation, equipment/supply custody & generative item lore appraisal:** verified on 2026-10-12; canon weapons (`tea_kettle`, `aspperigo`, `vernerider`, `temptrest_ar`) and supplies (bandages, capacitors), starter weapon auto-grant on enrollment, repair bench, historical idempotent shop transactions, field staging with category limits (4 medical, 2 rechargers), deadpan overvaluation appraisal API and post-raid debrief integration, Desperanza Outfitter UI (retired by ECON-1), and 82 passed tests. Equipment and supply custody constraints remain active.
- [x] **G5 & AI-4 - Survival lifecycle, consequential danger, and Handler support:** verified on 2026-10-12; Makeshift Confidence Shield mitigation (40% absorption, charge & durability wear, breakthrough HP damage), autonomous field consumable consumption (bandages, capacitors, panic paddles), Secret Hidden Pocket single-item salvage preservation on KNOCKED_OUT, zero duplicate minting on standard extraction, equipped weapon wear upon raid conclusion and broken weapon equip block, spendable regenerating Signal budget (3 base, 5 max, +1/30s) with idempotent emergency directives (`CallExtract`, `Calm`, `Pressure`), canon content migration (`downed_events.json`, `knocked_out_events.json`, `robot_encounter_activities.json`), live vitals HUD, safe pocket designation UI, Handler support panel, and KNOCKED OUT debrief cards, with 89 passed tests.
- [x] **G6 - Zone conditions, autonomous greed/extraction, and broader content:** bounded technical slice verified on 2026-10-14; later BAL/ECON work serves the current rules version. Human comedy/pacing approval and general balance validation remain open.
- [ ] **G7 - Outcome-driven progression and goals:** mapped/proposed; no premature large economy or social expansion.
- [x] **S6 - Durable account lifecycle and recovery:** S6-2 identity, S6-3 storage foundation and S6-4 ledger/checkpoint slices are approved and deployed. S6-5 is locally verified and awaiting designer review. S6-4b multi-world concurrency remains required before wider access.
- [ ] **S7 - Social playtests and expansion:** proposed; acceptance targets and fairness rules unresolved.

### S3 completion checklist

- [x] Per-Raider activities/deadlines and reproducible connected routing.
- [x] Shared finite opportunities, co-present participation, fixed cutoffs, and exhausted visits.
- [x] Deterministic same-time ordering and independent exactly-once extraction.
- [x] Console shows individual journeys, private results, and compatible shared receipts.
- [x] Automated tests, seed sweep, client build, HTTP boundaries, and two-client verification recorded.
- [x] README, brief, and progress ledger updated with experimental assumptions and limitations.

### S4 completion checklist

- [x] Inspect the current implementation, original robot content, and existing tests.
- [x] Record the bounded rules and decision authority: confirmation unavailable; requested S4 scope proceeding with experimental assumptions.
- [x] Implement one authoritative robot state and autonomous participant interactions.
- [x] Wire filtered projections, committed-event feedback, and compatible participant outcomes.
- [x] Verify solo/cooperative behavior, unique rewards, damage ordering, late arrivals, and unaffected unrelated deadlines.
- [x] Run relevant tests/build and two-client checks; record exact evidence and remaining limitations.
- [x] Update runtime documentation, milestone status, and this checkpoint; do not imply M2/M3 completion.

#### Completed S4 checkpoint (2026-10-12)

- **Scope:** One server-owned Roomba Prime at Service Depot; autonomous shared-health combat; Raider damage; integration with the existing finite Depot locker and independent journey deadlines. Development-only and in-memory. S4 is initial M3 groundwork, not completion of M2 or M3.
- **Decision authority:** Confirmation was requested before code changes, but the user was unavailable. Proceeding under the user's explicit “Begin S4” task with these assumptions labeled experimental; no balance or product-direction confirmation is implied.
- **Experimental rules:** Robot health 70; every five-second round, each actual engaged Raider deals 20 damage, then a surviving robot deals 10 to each engaged Raider. Raiders begin this slice with 40 health. First actual arrival starts combat; actual Raiders arriving while active join its next round. Traveling, elsewhere, and extracting Raiders are ineligible. Victory immediately permits the existing Depot search and its finite uniquely owned loot. If still alive after three rounds, the robot escapes and the Depot opportunity is lost for this raid; Raiders continue with existing loot. No robot-generated duplicate reward is added.
- **Same-time order:** Admit all travel arrivals first; resolve the robot round and victory/escape; resolve due searches; settle due recovery/extraction; then schedule ready Raiders. Stable development identity and opportunity-ID ordering remain in force. Unrelated Raider deadlines continue during combat.
- **Content provenance:** Reuse only the Roomba Prime name and one original flavor line from the read-only sibling `afk-raiders/src/content/robots.json`, inspected at HEAD `f62d088a41da951a1fbe9ed7215d2957a933ce50`; the inspected file had no working-tree changes. No original robot balance or loot table is being imported.
- **Changed files:** [RaidSimulation.cs](../server/AFKRaiders.Server/Domain/RaidSimulation.cs), [RaidSimulationTests.cs](../tests/AFKRaiders.Server.Tests/RaidSimulationTests.cs), [RaidCoordinatorTests.cs](../tests/AFKRaiders.Server.Tests/RaidCoordinatorTests.cs), [App.vue](../web/src/App.vue), [README.md](../README.md), and this ledger. The rebuild brief was not changed because S4 did not alter product scope or direction.
- **Automated verification:** `dotnet test tests\AFKRaiders.Server.Tests\AFKRaiders.Server.Tests.csproj --no-restore --verbosity minimal`: **23 passed, 0 failed**, using an isolated session output directory because another server held the normal output. `npm run build` in `web`: Vue/TypeScript check and Vite production build passed.
- **Live two-client verification:** Two browser tabs with separate host/guest session credentials observed the same live raid. Both reached `Completed / journeys-robot-v1 / REVISION 22` and `Defeated / 0 of 70 HP`; both showed the same actual combat participants and receipt (Mira: 40 damage dealt / 10 received; Dev: 30 / 10). Both extracted with distinct private results (3 items / 58 value and 3 items / 41 value). Development HTTP endpoints created/admitted both Raiders in one fast sequence to meet the 20-second invite cutoff; the UI tabs then resumed their separate session credentials and received live projections. No gameplay input was used. This is manual browser evidence, not a committed end-to-end test.
- **Completed/pending checks:** Automated coverage includes solo escape, cooperative defeat and finite Depot loot, late actual arrivals, damage/reward ordering, shared robot state, scheduling repetition/frequency, reversed admission ordering, and unrelated deadlines. Client UI presents shared state and participant-only receipts while keeping health and extracted inventory private. Required S4 tests, build, and browser checks are complete; no S4 acceptance item remains pending.
- **Limitations:** Rules remain experimental and development-only. Robot balance, fairness, and failure pacing are unvalidated; Raider health has no incapacitation or downstream effect. The browser check is manual. S4 is initial M3 groundwork, not completion of M2 or M3.
- **Blockers:** None.
- **Next concrete action:** Use the clarified product direction to scope S5: Desperanza as the persistent pre-raid home, autonomous admission/re-entry into ongoing raid worlds, organic real-Raider encounters, and Handler monitoring/influence. Resolve raid lifecycle, capacity, cadence, offline exposure, and repeat-encounter safeguards before implementation. The product direction is explicit; these mechanics are not yet specified.

#### S4 Handler-console usability follow-up (2026-10-12)

- **User-reported problems:** The entry page made the invitation flow appear mandatory, did not explain that the host receives a code after starting a raid, and a deployment could appear to do nothing.
- **Cause verified:** The configured API at `127.0.0.1:5029` returned HTTP 404 for the new `/api/dev/status` version probe. Its UI projection predates `journeys-robot-v1`, matching the stale-server shape that previously caused Vue to read missing projection data. Vite may also select a non-default port, so a development-only server CORS allowlist fixed to port 5173 rejects the alternate local origin.
- **Changes:** [Program.cs](../server/AFKRaiders.Server/Program.cs) now reports service/rules version and exposes a Development-only API status endpoint; Development CORS allows loopback origins only. [vite.config.ts](../web/vite.config.ts) accepts `VITE_API_PROXY_TARGET`. [App.vue](../web/src/App.vue) validates the API version and snapshot before rendering, disables deployment while unavailable/outdated, explains failure, makes solo autonomous deployment primary, documents optional invites, and offers host code copy plus clearer late/duplicate-slot feedback. [style.css](../web/src/style.css) gives the entry console a three-panel operations-desk layout in the supplied dark/navy visual direction. README startup instructions now describe solo-first play and where the optional code comes from.
- **Validation:** `dotnet test tests\AFKRaiders.Server.Tests\AFKRaiders.Server.Tests.csproj --no-restore --verbosity minimal` with isolated output: **23 passed, 0 failed**. `npm run build` in `web`: Vue/TypeScript checks and Vite production build passed. `/api/dev/status` returned `journeys-robot-v1` from the updated server and 404 from the old server on 5029. Two local browser checks verified (1) the new client against the updated server can deploy solo and autonomously travels to and searches Market without a joiner, while the optional host code is displayed during preparation, and (2) against the old API, the client remains on the landing console, shows an actionable unavailable/outdated-server alert, disables deployment, and does not crash rendering. The successful browser raid was manually started; no user input was needed after deployment.
- **Limits:** The live stale-server failure check exercised the version endpoint, not every old projection schema. Development identities remain a two-Raider local test mechanism; this does not add public matchmaking, accounts, or scale the product to arbitrary concurrent players.
- **Next action:** Return to the S5 proposal checkpoint with the clarified Desperanza and recurring autonomous social-raid target. UI/server compatibility work does not implement that product loop.

### S5 approved scope and implementation checkpoint (2026-10-12)

- **Approved bounded scope:** Development-only, in-memory Desperanza home state and Handler console; one-time opt-in autonomous duty; automatic admission/re-entry into an ongoing server-owned raid; actual eligible Raiders only; retain current journey, shared searches/robot, private projections, and exactly-once extraction semantics. Limit this development slice to the two existing actual test identities and one shared active raid world.
- **Approved experimental rules:** 30-second admission pulse; capacity two actual Raiders; start a solo world immediately when no other actual Raider is available; a second eligible Raider may join the active world on an admission pulse; 60-second home interval before re-entry; pause affects future admissions only and never withdraws an active Raider. Keep a world while any admitted Raider remains active; each Raider returns home independently and the world closes when the last returns. Handler UI is monitoring plus duty enrollment/pause only; no new mid-raid influence, direct PvP combat, or theft. Offline browser presence does not affect active progression or eligibility while duty remains enabled. Repeat-pair cooldown/avoidance is deferred; no repeated direct targeting is introduced by this slice.
- **Decision authority:** User approved this scope and the above experimental choices on 2026-10-12. Numeric cadence/capacity and home interval are slice rules, not validated balance. No account/persistence, production recovery, public matching, progression, or S5/M2/M3 completion is implied.
- **Implementation status:** Verified bounded S5 Development slice; S5 does not complete M2, M3, or the full social PvP loop.
- **Implementation:** [RaidCoordinator.cs](../server/AFKRaiders.Server/Domain/RaidCoordinator.cs) owns in-memory Handler duty, pulse admission, world retention/closure, independent home returns, and request retry identity. [RaidSimulation.cs](../server/AFKRaiders.Server/Domain/RaidSimulation.cs) admits late actual participants into the authoritative simulation with unique shared ownership. [Program.cs](../server/AFKRaiders.Server/Program.cs) adds Development-only enrollment, projection, and duty endpoints. [App.vue](../web/src/App.vue) and [style.css](../web/src/style.css) provide the Handler's Desperanza status, comms, private results, pause/resume, and per-identity reconnect access. [RaidCoordinatorTests.cs](../tests/AFKRaiders.Server.Tests/RaidCoordinatorTests.cs) and [RaidSimulationTests.cs](../tests/AFKRaiders.Server.Tests/RaidSimulationTests.cs) cover the new lifecycle and dynamic-admission rules.
- **Automated verification:** `dotnet test tests\AFKRaiders.Server.Tests\AFKRaiders.Server.Tests.csproj --no-restore --verbosity minimal`: **30 passed, 0 failed**, using an isolated output path because the normal output was held by an existing server. `npm run build` from `web`: Vue/TypeScript checks and Vite production build passed. Focused coverage includes enrollment idempotency, admission pulse ordering and repeated scheduling, 60-second home eligibility and re-entry at an admission pulse, pause/resume, offline progression and private settlement, authorization, late actual arrivals, shared outcomes, and unique loot ownership. Existing tests continue to cover solo and cooperative rules.
- **Manual browser verification:** Two independent browser clients enrolled the two development identities and observed the same live world (`f0fab4ee466447ff8b596bd9e6d238b9`, revision 19), actual participant set, shared Salvage Yard contest receipt, and shared Service Depot robot receipt. Each showed its own private inventory consistent with the shared allocation. A separate observed cycle showed Raiders returning at different times and the world closing after the last return. This was a manual check, not a committed end-to-end test; it did not verify production authentication, server restart recovery, public matching, or repeat-pair fairness.
- **Limitations:** Development-only and in-memory; restart loses identities, duty, worlds, and results. Capacity is limited to two hard-coded identities. Handler influence is monitoring and pausing future admissions only. There is no direct PvP combat, theft, target selection, repeat-pair protection, public matching, progression, or durable account inventory. The cadence, capacity, home interval, robot values, salvage formula, and route rules are not validated balance. No new content was reused from sibling `afk-raiders`.
- **Changed documentation:** [README.md](../README.md) records current runtime behavior and verification. [MULTIPLAYER_REBUILD_BRIEF.md](MULTIPLAYER_REBUILD_BRIEF.md) records this bounded scope without marking M2/M3 complete.
- **Next action:** Design and confirm S6's bounded durable identity, inventory settlement, reconnection, and outage/restart-recovery requirements before implementing production account behavior. Do not expand population, add theft/Handler encounter commands, or claim M2/M3 completion without separate decisions and verified acceptance.

### S6 design checkpoint (2026-10-12; proposal only)

> Historical proposal checkpoint. Later verified S6-1 through S6-5 entries
> supersede the implementation status and pending-plan list below. Keep this
> section for decision history; use the Agent handoff checkpoint and current S6
> reports for status.

- **Bounded scope:** Propose staged work for durable identity ownership, authoritative unique-item inventory and idempotent settlement, authenticated reconnection and private missed-event recovery, plus deterministic restart and server-outage handling. Include a Development-only persistence experiment as a separate proof step; do not treat it as production accounts or readiness.
- **Decision authority:** Confirmed product direction remains server-authoritative autonomous play, finite unique ownership, and no cancellation of committed unfavorable outcomes when a Handler disconnects. Authentication provider, persistence technology, item staging/exposure/loss behavior, event retention, and outage/deadline policy remain open. The S6 design recommendations are not approval to implement any of them.
- **Implementation status:** Design only. No gameplay code, dependencies, account system, persistence, or production authentication changes are authorized or started by this checkpoint.
- **Approved sequencing update (2026-10-22):** User approved placing identity onboarding here after durable accounts/Raider state, not as a Development-slot customization detour. Finish ECON-3 first, then revisit S6 without waiting for all G7 progression or full PvP. The sequence is approved; unresolved architecture/product decisions and implementation authorization remain separate.
- **Staged plan (all implementation pending):**
  - [ ] Review and approve authentication, storage, stable account/Raider ownership, settlement and restart/outage contracts; keep any Development persistence proof separate from production readiness.
  - [ ] Implement durable accounts and authoritative Raider state, with authenticated reconnection, unique-item custody, idempotent settlement and restart recovery.
  - [ ] Add onboarding on that foundation: validated editable display name separate from stable identity, one-time server-assigned random trait, retry-safe creation and existing starter/autonomous-duty initialization. Creation must work with manual entry and authored suggestions before adding optional local-AI name suggestions as the final enhancement; model availability must not block creation or influence traits.
  - [ ] Verify account isolation, duplicate/concurrent creation retries, unchanged traits on retries or any future rename, browser reconnection and server restart/outage recovery without lost committed state or duplicate rewards. Verify AI unavailable/busy behavior and representative name lengths in the UI.
  - [ ] Gate bounded external testing on the verified account/recovery foundation and a separately approved admission/fairness scope. Do not expose Development credentials, imply unrestricted public signup, or mark broader M4 complete from onboarding alone.
- **Next action:** Present the bounded proposal for review, obtain confirmation or revisions to material decisions, and only then define the implementation slice. Do not mark S6 implementation started until code work is explicitly authorized.

### Main-game continuity and sequencing clarification (2026-10-12)

> Historical sequence checkpoint. Later G1-G6 and S6 entries supersede the
> “missing,” “no persistence,” and “next action” language below.

- **Confirmed direction:** The full [GAME_DESIGN.md](GAME_DESIGN.md) remains the main-game baseline, not merely legacy reference material for PvP. The server engine was built to support the autonomous game and real social encounters that the client-only architecture could not support. The Handler sits in Desperanza; the Raider reports every gameplay action and encounter, including parody actions and commentary, through the Comms Log. Limited Handler interactions remain part of the game; zero-player autonomy does not mean spectator-only play.
- **Missing main-game scope:** Complete diary/active-thread Comms observability and parody content, reusable loot tables and item value, cumulative home stash/economy, preparation, survival, progression, and Handler interactions need explicit implementation coverage. Existing event receipts, hard-coded valued loot, and the last extracted result are foundations, not completion of those systems.
- **Boundaries:** Preserve S1-S5 verified behavior while scoping extensions. Retain gameplay intent rather than importing the old browser engine, saves, or offline replay. Legacy tuning is not validated balance; explicitly planned features remain planned. Resolve shared-world conflicts explicitly. No gameplay code, dependencies, accounts, or persistence implementation starts with this clarification.
- **Next action:** Map original design features to implemented/partial/missing online surfaces, identify shared-world adaptations, and propose a bounded main-game sequence beginning with Comms observability and the loot/value/home loop. Revisit S6 implementation after those gameplay contracts are defined; durable accounts/recovery remain required before external release.

## Purpose and document roles

This is the durable implementation ledger, not a replacement for the product design or a grant of approval for future mechanics.

| Document | Responsibility |
|---|---|
| [Rebuild brief](MULTIPLAYER_REBUILD_BRIEF.md) | Product invariants, architecture direction, proposed rules, milestone acceptance criteria |
| [AI & ONNX Systems Plan](AI_SYSTEMS_DESIGN.md) | Architectural invariants, model selection, non-blocking asynchronous pipeline, and phased integration with G-series |
| [README](../README.md) | Current runtime behavior, startup commands, experimental rule details, content provenance |
| [Copilot instructions](../.github/copilot-instructions.md) | Always-on project guidance and the obligation to maintain this ledger |
| This ledger | Status, evidence, gaps, and a proposed implementation sequence |

Status meanings: **Proposed** = not started and not blanket-approved; **In progress** = active implementation with recorded scope; **Blocked** = cannot proceed, with a named blocker and next action; **Pending validation** = implementation exists but required checks remain; **Verified** = bounded implementation and recorded checks complete. A verified technical slice does not establish game balance, production readiness, or player enjoyment.

## Milestone ledger

| Milestone | Status | Implemented scope / remaining work |
|---|---|---|
| M1 infrastructure | Verified; original claim mechanic superseded | Private development entry, two real clients, authoritative shared state, authorization, private projections. Manual claim and first-request-wins endpoint were removed. |
| M1 autonomous gameplay | Verified earlier slice; itinerary superseded | Established autonomous searches, real co-location, seeded cooperation/contest, unique loot, in-memory extraction, solo fallback, and absent-Handler progression. |
| Independent journeys (M1 extension) | Verified local slice | Replaces the synchronized itinerary with per-Raider deadlines, seeded branch order, three finite opportunities, co-present encounters, and independent extraction. |
| S5 bounded Desperanza loop | Verified Development-only slice | Two-identity in-memory home/duty loop, recurring admission, real shared-world encounters, independent returns, filtered projections, and experimental duty controls; see S5 checkpoint. |
| M2 consequential encounters | Proposed; partial groundwork only | S5 verifies a narrow autonomous admission/encounter slice. Broader organic population, fair repeat encounters, richer choices, retreat, optional commands, and bounded theft are not implemented. |
| M3 actual PvPvE | Proposed; S4 robot groundwork verified | One shared robot and autonomous combat are implemented as experimental groundwork. Noise escalation and the rest of M3 are not implemented. |
| M4 durable accounts and recovery | Proposed | M1 extraction is an in-memory result only. Authentication, secured inventory, durable settlement, restart recovery, and outage policy remain. |
| M5 social validation and expansion | Proposed | Formal playtesting, four-player sessions, public matching, and fairness rules remain. No engagement or balance acceptance has been claimed. |

## Earlier verified slice: independent autonomous journeys

Implemented and verified: 2026-10-11.

### Scope and experimental decisions

- A five-location connected graph, per-Raider seed-derived branch order and edge durations, and individual activity deadlines replace the synchronized itinerary.
- Three opportunities contain six unique loot instances. Only a first search and its actual co-present participants allocate each opportunity.
- Shared searches have fixed first-arrival deadlines. Arrivals through the closing timestamp join; after resolution, an explicit exhausted event replaces any reward. Participants stay until resolution; no independent overlapping search timer can award again.
- All same-time arrivals are processed before search/encounter resolution, then recovery/packing and extraction completion, then next activity selection. Stable identities/IDs define ordering within phases.
- Each Raider extracts independently, its client can display the extracted result while others remain active, and the raid completes after every admitted Raider settles.
- The console displays individual locations, destinations, countdowns, opportunity search status and participants, and filtered encounter receipts.
- Exact timing, map, routing, cutoff, and salvage formula remain experimental. The first-branch choice is seed-driven, not adaptive to danger or loot; each Raider attempts both branches.
- At the S5 checkpoint, Depot searches reused two reviewed generic catalog entries. BAL-2 later replaced those draws with the approved two-slot robot-defeat bundle; see the current BAL-2 checkpoint and proposal. No source content outside the README provenance was imported.

### Verification evidence

- `dotnet test tests\AFKRaiders.Server.Tests\AFKRaiders.Server.Tests.csproj --no-restore --verbosity minimal`: **21 passed, 0 failed** on 2026-10-11. The initial attempt hit a running-server executable lock; stopping that owned server and rerunning resolved it.
- `npm run build` from `web`: Vue/TypeScript checks and Vite production build passed.
- Seeded fixtures cover crossing cooperation, contests, non-crossing solo salvage, exhausted visits, stable score ties, individual departure/arrival deadlines, and independent settlement.
- The shared opportunity admission unit test accepts an arrival at the exact closing deadline and rejects one tick afterward without resetting the deadline. Natural journey fixtures also test simultaneous arrivals; the cutoff unit test is not presented as a browser timing test.
- A 256-seed sweep checks actual participant presence at resolution, finite six-item ownership, ordered events, exactly-once settlement, and bounded completion before three minutes in all tested seeds.
- Polling-versus-delayed scheduling and reversed admission order produce equivalent receipts, loot and event times. Coordinator tests cover absent clients, concurrent scheduling, unauthorized reads/subscriptions, and late/duplicate admission.
- Live HTTP checks confirmed shared admission, five graph locations, three opportunities, private inventory projection shape, unauthorized/cross-raid rejection, duplicate admission rejection, and the absent manual-claim endpoint.
- Two independent browser pages joined one live raid and displayed distinct activities, locations, and deadlines. They received matching actual-participant contest receipts and compatible awards; the combined extracted results contained all six unique items with no duplicate ownership. All opportunities were resolved/empty, no manual claim button existed, and refresh restored the host's completed session.
- The sampled browser raid happened to finish both Raiders at the same timestamp. Independent early settlement while another Raider remains active is demonstrated by the seeded automated test, not claimed for that browser sample.

Browser/HTTP checks above are recorded manual checks, not a committed end-to-end suite. No balance, engagement, or production-readiness acceptance is claimed.

### Remaining limitations

- Branch choice and travel are reproducible but not a full decision AI or adaptive exploration system. All Raiders still attempt both branches; overlapping branch encounters are not guaranteed.
- Market is a common entry search, so a shared Market search is normally expected for the current population. Non-crossing fixtures refer to branch salvage encounters, not absence of all shared-world contact.
- Search participants remain committed until resolution. There are no retreat, interruption, damage, failure, or extraction-danger mechanics.
- Finite opportunities do not respawn. Stable development-identity ties and the salvage formula are not validated fairness/balance.
- The server remains development-only and in-memory. No robot combat, theft, Handler commands, accounts, restart recovery, public matching, progression, or automatic redeployment was added.

## Earlier verified slice: M1 autonomous salvage (synchronized itinerary superseded)

Completed and verified: 2026-10-11.

### Implementation map

- [RaidSimulation.cs](../server/AFKRaiders.Server/Domain/RaidSimulation.cs): deterministic deadline-driven journey, salvage rules, ownership, extraction, events, and projections.
- [RaidCoordinator.cs](../server/AFKRaiders.Server/Domain/RaidCoordinator.cs): serialized session access and mutations, identities, admission, and authorization.
- [RaidClock.cs](../server/AFKRaiders.Server/Realtime/RaidClock.cs): server background scheduling independent of browser requests.
- [Program.cs](../server/AFKRaiders.Server/Program.cs) and [RaidHub.cs](../server/AFKRaiders.Server/Realtime/RaidHub.cs): development HTTP surfaces and authorized live delivery.
- [App.vue](../web/src/App.vue): Handler console, private loot, shared receipts, snapshot refresh, and tab-scoped reconnect access.
- [RaidSimulationTests.cs](../tests/AFKRaiders.Server.Tests/RaidSimulationTests.cs) and [RaidCoordinatorTests.cs](../tests/AFKRaiders.Server.Tests/RaidCoordinatorTests.cs): deterministic rules and coordinator invariants.

### Recorded verification evidence

These are results from the M1 implementation session, not checks automatically rerun when this document is edited:

- `dotnet test tests\AFKRaiders.Server.Tests\AFKRaiders.Server.Tests.csproj --no-restore --verbosity minimal`: **15 passed, 0 failed**.
- `npm run build` from `web`: TypeScript/Vue checks and Vite build passed.
- Two independent browser pages joined one raid and received identical contest factors, awards, and encounter receipts; no manual claim button remained.
- The guest left the view before extraction; both server-owned Raiders still extracted. Reload restored the host's session.
- Live HTTP checks covered valid shared entry, unauthorized and cross-raid reads, invalid identities/invites, duplicate identity rejection, and the removed claim endpoint returning 404.
- An isolated Production launch confirmed development creation/join, projections, and SignalR endpoints were unavailable.

Automated tests are persistent. Browser and HTTP checks above were manual session checks, not a committed end-to-end test suite.

### Known limits and experimental assumptions

- All participants follow one scripted itinerary together. Co-location is real, but independently selected paths and incidental encounters are not implemented.
- `salvage-v1` dispositions, formula, timing, and stable-identity tiebreaks are demonstration rules, not validated fairness or balance.
- All surviving Raiders extract successfully in this slice; no damage, failure, or dangerous extraction exists yet.
- Extra contest recovery time has no environmental danger penalty.
- Names and the curated loot/search content are embedded selections, not a reusable content-loading pipeline. Source provenance is recorded in the README.
- No robot combat, backpack theft, optional Handler commands, equipment preparation, progression, public matching, or automatic redeployment.
- Raid state, credentials, and extracted results are in memory. Restart loses them; there is no production account inventory or recovery.

## Main-game design coverage map (2026-10-12)

> **Historical snapshot:** the rows below capture the pre-implementation
> coverage map requested on 2026-10-12. Later verified entries above supersede
> their status. Use [SYSTEMS_CONTRACT.md](SYSTEMS_CONTRACT.md) and the Agent
> handoff checkpoint for the current state. In particular, G1-G6 and the
> verified S6-2/S6-3/S6-4 durable slices are no longer missing/design-only.

**Scope and authority:** Documentation-only mapping requested by the user. The full [original design](GAME_DESIGN.md) is the product baseline. "Implemented" below means a bounded Development implementation exists, not production readiness or completion of the legacy game. "Partial" identifies actual groundwork; "Missing" means there is no corresponding online system. Features labeled planned in the original remain planned, not newly approved. Preserve S1-S5 behavior until a named slice intentionally changes it.

**Inspected evidence:** [RaidSimulation.cs](../server/AFKRaiders.Server/Domain/RaidSimulation.cs) owns current journeys, finite world items, searches, robot rounds, extraction, and participant-filtered raid events. [RaidCoordinator.cs](../server/AFKRaiders.Server/Domain/RaidCoordinator.cs) owns duty, home intervals, world closure, last-result replacement, and Handler events. [Program.cs](../server/AFKRaiders.Server/Program.cs), [RaidClock.cs](../server/AFKRaiders.Server/Realtime/RaidClock.cs), and [RaidHub.cs](../server/AFKRaiders.Server/Realtime/RaidHub.cs) provide Development APIs, autonomous scheduling, and authorized notifications. [App.vue](../web/src/App.vue) merges Handler/current-raid events and displays countdowns, health, valued items, and shared receipts. [RaidSimulationTests.cs](../tests/AFKRaiders.Server.Tests/RaidSimulationTests.cs) and [RaidCoordinatorTests.cs](../tests/AFKRaiders.Server.Tests/RaidCoordinatorTests.cs) cover existing deterministic presence/ownership/lifecycle rules, not the missing systems. No sibling code/content was imported or newly audited during this mapping.

| Original system / source | Online status and exact boundary | Delivery home |
|---|---|---|
| Autonomous Raider, Handler at Desperanza (§1-3) | **Implemented bounded foundation:** autonomous duty, private Handler view, pause for future admissions. No full preparation/support experience. | Preserve S5; extend G1, G4-G6 |
| Diary / parody Comms (§4) | **Partial:** hard-coded jokes narrate travel, searches, combat and extraction. Two event sources are merged by timestamp; current-raid history disappears when the coordinator removes the world. No broad contextual content library or stable cross-raid journal. | G1 |
| Complete action/resource observability (§3-4) | **Partial:** activity snapshots and receipts exist. Packing/recovery completion has no explicit event; robot rounds do not record every participant's per-round dealt damage and before/after HP as structured effects. Snapshots cannot reconstruct every past action. | G1; require event coverage in every later slice |
| Active threads, progress, outcome summary (§4, later §9 follow-up) | **Partial:** activity/robot countdowns, HP, final receipts. No separate activity-thread history or start/end progress model; only the latest extracted result survives closure. | G1, G3 |
| Parody identities/items/robots/world (§5) | **Partial:** two names/callsigns, four distinct scrap catalog entries across six instances, one robot name, selected flavor. No expanded reviewed content pipeline, maps, or personalities. | G1-G2, G6 |
| Loot tables, rarity, contextual rewards (§2, §6, later §9 tuning) | **Partial:** six fixed world instances; catalog IDs and fixed item values exist. No weighted loot tables, rarity selection, medical drops, mood/greed/danger/exposure weighting. | G2; modifiers in G5-G6 |
| Backpack units/value, unique ownership (§2, §7) | **Implemented bounded foundation:** private carried items, integer catalog values, unique IDs and finite allocation. No consumables/loadout provenance, spending, or durable ownership. | Preserve; G2-G5, S6 |
| Home stash, stacking, 120-unit cap, lowest-value overflow (§2, §7) | **Missing:** `LastExtractedLoot` is replaced on each return; it is not a cumulative stash. No quantity grouping, overflow sale, or protected home stock. | G3; durability in S6 |
| Coins, manual sales, purchase goal / receipt (§2, later §9 follow-up) | **Missing:** displayed item value is not spendable currency. No coin balance, sale command, net stash-value/overflow receipt, or next-purchase goal. | G3 sales/receipt; G4 spending/goal |
| Weapon purchase/equip/repair, durability and fallback (§2) | **Missing:** robot damage is a fixed development constant, not weapon-driven. No owned gear or starter fallback. | G4 ownership; combat integration G5 |
| Supply stock, staging, admission consumption, return/loss (§2) | **Missing:** no prep stock, reservation, selected loadout, or provenance distinction between purchased and found supplies. | G4; use/failure G5; S6 transaction proof |
| Shield mitigation/charge/durability and home restoration (§2) | **Missing:** only private health exists; no shield layer. | G5 |
| Field meds, manual rechargers, medical search / bonus drops (§2-3) | **Missing:** no supply finds, manual-use commands, healing, recharge threads, or revive items. | G5, using G2/G4 |
| DOWNED / EXTRACTING race, KNOCKED_OUT, timeout (§2) | **Partial extraction only:** ten-second successful extraction; health has no incapacitation/failure consequence; no competing conditions, timeout, recovery, or failure settlement. | G5 lifecycle; G6 deadline/extraction hazards |
| Secret Hidden Pocket (§2) | **Missing:** no manual unit selection or protected failure transfer. | G5, using G3/G4 ownership |
| Signal, Calm, Pressure, CALL EXTRACT, REVIVE, Ready Up (§3) | **Missing:** only duty pause/resume exists. No support budget, costs, regeneration, pending commands, or effects. | G5 support; Calm/Pressure G6; Ready Up decision required |
| Greed Check, mood/resilience, risk/reward (§2-3) | **Partial name only:** static seed-derived greed/disposition affects the salvage score, not evolving greed, mood, extraction decisions, or resilience. | G6, with G5 combat integration |
| Zones, seeded conditions, named danger, elapsed exposure (§2, later §9) | **Partial map foundation:** one connected graph and seed-derived branch/travel timings. No zone/condition selection, danger profiles or growing risk/reward. | G6 |
| Shared encounters and robot combat (§8) | **Implemented bounded groundwork:** actual co-presence, finite shared awards and one shared robot health pool. No social commands, direct PvP/theft, noise escalation, retreat, relationships, or repeat-opponent fairness. | Separate social decisions/M2-M3; not auto-added by G slices |
| Raider identity/history and lifetime stats (§6-8) | **Partial identity only:** fixed development names; no durable history, progression, extract/failure counters or lifetime totals. | G1 journal; G3 receipts; G7 stats; S6 durability |
| Skills, Raider Level/title bands/stipend, Rat Rating (§6-7) | **Missing:** aptitude is a fixture, not a skill system. No XP/practice, level bands or rating. | G7 |
| Story continuity / narrative arcs (§6-7, §9) | **Missing:** one-line event narration is not a recurring narrative system. Exact legacy arc assets/behavior require focused source inspection before porting. | G7 or later bounded content slice |
| Achievements, quests, The Wipe, squads/rankings (§6, §9) | **Missing; originally planned/deferred:** remain candidate expansion, not prerequisites for Comms or stash and not approval to build them. | After core-loop/social validation |
| Session persistence, accounts, reconnect/outage recovery | **Partial reconnect only:** development browser access restores a living in-memory Handler; polling/SignalR refresh projections. Restart loses state; no durable missed events or production auth. | S6; required before external release |
| Mobile/native/offline-first platform (§intro, §9) | **Partial responsive web:** no native packages/push or approved mobile gameplay parity. Offline Handler continuity moves to the server; offline browser simulation cannot commit gameplay. | Verify mobile surfaces in G1 onward; native remains later |

## Multiplayer adaptations and decisions

The design intent is retained. The following are specific conflicts to resolve, not reasons to delete original features.

| Conflict | Recommended adaptation / retained intent | Decision gate |
|---|---|---|
| One local tick vs independently timed shared entities | Keep server deadlines and deterministic ordering. Log gameplay changes, not 250ms polls. Do not port the client ticker or run a second browser engine. | Existing architecture; G1 adds observation only |
| Two Comms sources and world deletion | Give each Handler a private ordered journal with source event IDs and raid/activity context. Record visible raid events before world removal; deduplicate polling/retries. Recommended G1 keeps complete history for the lifetime of that in-memory Handler, with incremental/paged reads rather than repeating an ever-growing feed. Restart persistence/production retention belongs to S6. | Confirm G1 retention; no silent truncation |
| Ambient parody vs truthful shared outcomes | Use authored contextual templates keyed to real activities/events. Seed narration independently of gameplay factors so extra jokes cannot change routing/loot. Recommended G1 adds event-bound flavor, not a new timed hazard/action cadence; standalone ambient schedules come with G6. | Confirm G1 baseline; record provenance before reusing content |
| Stack quantities vs unique contested item units | Group catalog-equivalent units for UI only; keep distinct authoritative IDs/provenance underneath. Extract exact units, never mint a second copy from a receipt. | G2-G3 |
| Weighted loot vs one finite shared opportunity | Generate a world's finite opportunity inventory once on the server; co-present participants share that inventory. Private bonus consumables must be explicitly separate drops, not each client rerolling shared loot. | G2 weighted pool/count/bonus rules require scoped confirmation |
| Cumulative stash vs last result | Preserve both: cumulative secured assets and a separate per-return receipt. Keep the original 120-unit cap/lowest-value auto-sale as the proposed baseline, not a new unexplained cap or balance claim. Recommend stable instance-ID tie-breaking for equal sale values and conservation of units/value. | G3 scope; prices/cap changes require a separate decision |
| Safe home assets vs future PvP | Unstaged home units stay protected; staging/admission changes custody once. Existing theft is absent and remains outside G slices. A failed current raid cannot clear the previous stash. | G3-G5; any theft requires separate approval |
| Persistent prep selection vs actual supply copies | Legacy §2 describes both clearing selections and retaining them after success; resolve this explicitly. Recommend a retained desired-loadout template, with actual units reserved/moved once at admission and no automatic purchase. Failed return clears it as in the legacy prep loop. Insufficient stock must not duplicate units or silently spend coins. | Before G4: decide partial loadout vs block admission when stock is insufficient |
| HUB-only controls vs automatic admission | Eligibility is server-owned home status, not whether the browser shows an old world. Serialize purchase/equip/stage against admission; a late prep command is explicitly rejected without spend. Existing pause gives time to prepare but is not automatically enabled by opening prep. | G4; keep S5 30s pulse/60s interval unless separately changed |
| Ready Up vs automatic recurring entry | Retain Ready Up's support/expedite intent in the backlog. Do not reintroduce mandatory redeploy. Recommend a paid home-readiness expedite, still subject to admission/capacity, rather than instant client deployment. | Cost and whether it shortens home time/pulse wait require approval |
| Personal zone choice/condition vs one shared world | Worlds own their zone/weather/robots/loot. Personal greed can affect preferences/eligibility or personal risk factors, but must not make co-present Raiders see contradictory shared weather. Recommend world-scoped condition and Raider-scoped greed/mood. | Before G6: decide how personal zone preference selects among worlds within the bounded population |
| CALL EXTRACT/retreat vs shared searches/combat | Interrupt only that Raider's eligible activity; retain shared entity health/inventory and other Raiders' deadlines. Remove their future participation explicitly; never cancel an already resolved award/damage. | G5-G6: same-time command/arrival/round/extraction priority and participant cutoff |
| Death/timeout vs independent world retention | Use mutually exclusive per-Raider terminal outcomes; world closes after all admitted Raiders return through success or failure, not only when all extract. Returning Raiders do not close someone else's world. | G5 intentionally extends S5's success-only lifecycle |
| Optional support vs unattended survival | Deliver readable threats, legal support, costs and rejection reasons with danger; do not enable lethal pressure first and defer all responses. A missing Handler still has autonomous outcomes; no free automatic use of manual pocket/support. | G5; matched-seed attended/unattended verification before danger expansion |
| Legacy timer/balance/audits vs short S5 timing | Preserve greed, urgency, valuable-late-loot and bounded support intent; adapt elapsed exposure to server time and stable catalog prices. Legacy audits are historical evidence, not online acceptance. | G6: approve online timing/cohorts/thresholds before tuning; no blind 30s-tick import |
| Progression vs reward/settlement retries | Practice/XP/stipends come from uniquely identified resolved outcomes, not projection reads, duplicated receipts, or repeated scheduling. Small legacy bonuses must not erase survival choices. | G7, rechecked through S6 recovery |

## Proposed main-game implementation sequence

G IDs add gameplay coverage without renumbering or marking S1-S5 complete again. Each slice is proposed and needs bounded implementation authorization; dependencies below are actual prerequisites, not a claim that every feature must precede persistence. All early experiments remain Development-only/in-memory, and no new library, account provider, public population, direct PvP, or theft is implied.

### G1. Complete Comms for the existing S5 loop (recommended first)

- **Dependencies:** Verified S5 only.
- **Scope:** Private cross-raid journal, typed action/effect records, event-bound parody diary, separate active threads, elapsed/remaining activity presentation, and readable return summary using existing outcomes. Keep current routes, deadlines, loot, robot rules, duty/admission, and settlement unchanged. Establishes the foundational event schema and deterministic template narrator contract defined in [AI_SYSTEMS_DESIGN.md](AI_SYSTEMS_DESIGN.md) that future asynchronous ONNX/AI generation enriches.
- **Coverage contract:** Admission, departure/travel/arrival, search start/join/closure/exhaustion, actual allocation, packing/recovery start/completion, robot join/each round/defeat/escape, extraction start/completion, return, world closure, duty changes. Identify activity start/end and interruption; capture actual per-Raider item/value/health deltas and robot damage. Future slices must extend this checklist for every new command/resource/outcome.
- **Privacy/truth:** Shared receipt facts agree across actual participants; only the owner receives private effects/inventory. No fabricated opponents, drops, damage, victories, or new actions hidden inside flavor. Authoritative journal order handles same-time events; an empty filtered sequence gap is not an authorization failure.
- **UI:** One continuous Handler channel at home and in raid, diary plus activity threads (including completed threads), status/progress and return recap; follow new entries when already at the bottom without pulling a reader away from older entries. Mobile parity and missed-update refresh are required; UI clocks only animate server data.
- **Acceptance:** Every listed transition/effect is represented once, survives world closure and subsequent raids within the server session, and restores after browser reload. Slow/repeated/concurrent polls and disconnected Handlers produce the same gameplay and journal as frequent polls. No expiry/truncation without an explicit decision. Deterministic flavor cannot consume gameplay randomness. Two clients have compatible shared facts and different private streams.
- **Verification:** Extend existing simulation/coordinator tests with event-coverage fixtures, per-round effects, ordering/deduplication, two full cycles, closed-world replay, unauthorized journal reads, and polling/absence parity. Build/type-check the client; verify two independent browsers and mobile-width diary/thread behavior. No claim of crash durability or production log retention.
- **Decision gate:** Recommend full in-memory Handler-session history with bounded page payloads, and event-bound contextual parody without new ambient deadlines. Confirm these choices and authorize G1 before code.

#### Completed G1 checkpoint (2026-10-12)

- **Scope:** Completed Comms for the existing S5 loop. Authoritative private cross-raid Comms journal and typed event schema on the server; deterministic parody template narrator contract (`IRaidNarrator` / `TemplateRaidNarrator`); active thread tracking with progress bar and countdown; continuous Comms feed in web client (`App.vue`) across Desperanza Hub and Raid views; post-raid Return debrief summary; paged/incremental comms reads via `/api/dev/handler/comms`. All S5 gameplay rules, graph edges, timings, robot combat, and settlement invariants strictly preserved (`RulesVersion = "desperanza-duty-v1"`).
- **Decision authority & confirmation:** Full in-memory journal history for the lifetime of the active Handler session; event-bound parody diary entries without new ambient deadlines.
- **Implementation:**
  - `server/AFKRaiders.Server/Domain/RaidNarrator.cs`: Defined `IRaidNarrator`, `NarrativeEnrichmentRequest`, `RaidEvent`, `RaiderProjection`, and tone-grounded legal-compliant `TemplateRaidNarrator`.
  - `server/AFKRaiders.Server/Domain/RaidSimulation.cs`: Added `ActiveThreadView`, typed `RaidEventView` with structured properties, transition event emissions for every activity phase, and thread lifecycles.
  - `server/AFKRaiders.Server/Domain/RaidCoordinator.cs`: Added cross-raid deduplicated `HandlerState.Journal` (indexed by `SourceEventId`), paged comms reads (`GetHandlerComms`), and `ReturnSummaryView`.
  - `server/AFKRaiders.Server/Program.cs`: Registered `IRaidNarrator` and added `GET /api/dev/handler/comms` endpoint.
  - `web/src/App.vue`: Implemented continuous Comms feed with channel filters (All, Diary, Hub, Encounters), active thread spotlight with progress and countdown, return debrief card in Hub, and auto-scroll with manual hold.
  - `web/src/style.css`: Added responsive styles for comms entries, channel badges, active thread card, and debrief card.
  - `tests/AFKRaiders.Server.Tests/RaidSimulationTests.cs`: Unit tests for event coverage, monotonic sequence/timestamp, privacy filtering, and active thread transitions.
  - `tests/AFKRaiders.Server.Tests/RaidCoordinatorTests.cs`: Unit tests for multi-raid journal retention, duplicate suppression, paged comms reads, and return debrief summaries.
- **Verification evidence:**
  - `dotnet test`: 36 passed, 0 failed across test suite on 2026-10-12.
  - `npm run build`: Vue compiler and Vite production build completed with 0 errors.
- **Next concrete action:** G2: Reviewed loot catalog and finite table-backed generation.

### G2. Reviewed loot catalog and finite table-backed generation

- **Dependencies:** G1's narration/observability contract.
- **First bounded sub-slice:** Extract the current reviewed items/flavor into a validated server-owned catalog and fixed opportunity tables. Keep the six-instance S5 fixture, values, allocation and seeded outcomes identical. Record catalog/content version and reused-content provenance; fail explicitly on unknown IDs or malformed tables.
- **Next sub-slice:** Add small weighted/rarity pools and seed-derived unique units only after approving the pool, draw count and value range. Retain fixed fixtures for regression. Do not import the entire legacy balance or per-client loot rolls. Danger/mood/elapsed modifiers wait for their actual state in G5-G6.
- **Acceptance:** Identical seed/table produces identical finite units; repeated search/admission cannot reroll/mint awards. Distinct instances remain distinct despite equal catalog IDs. Allocation and Comms match actual inventory. Validate duplicate IDs, invalid weights/values/references and exhausted opportunities; use deterministic samples for approved distribution targets.

#### Completed G2 checkpoint (2026-10-12)

- **Scope:** Bounded server-owned loot catalog and opportunity tables. Extracted the 6-instance scrap fixture and expanded reviewed scrap components into `LootCatalog` (`ContentVersion = "desperanza-scrap-catalog-v1"`). Defined `ILootCatalog`, `LootCatalogItem`, `OpportunityDefinition`, `WeightedLootEntry`, and `WorldItemInstance`. Validated catalog schema with strict failure on duplicate IDs, negative values, non-positive rarity, empty fields, or unknown referenced items. Implemented both exact fixed S5 regression fixture (`CreateFixedWorldItems`) and deterministic weighted table-backed generation (`CreateTableBackedWorldItems`).
- **Provenance:** Reused reviewed items from sibling repo `afk-raiders/src/content/loot-tables/scrap_components.json` at git commit `f62d088a41da951a1fbe9ed7215d2957a933ce50` without working-tree changes (`scrap_metal_basic`, `scrap_metal_bent`, `scrap_metal_twisted`, `robot_toe`, `robot_finger`, `robot_knuckle_joint`, `circuit_bundle_messy`, `circuit_board_cracked`).
- **Integration:**
  - `server/AFKRaiders.Server/Domain/LootCatalog.cs`: Created catalog domain model, validation logic, and item generators.
  - `server/AFKRaiders.Server/Domain/RaidSimulation.cs`: Integrated `ILootCatalog` into simulation, populating opportunities and world items via catalog methods while preserving exact S5 baseline and seeded outcomes.
  - `server/AFKRaiders.Server/Domain/RaidCoordinator.cs`: Injected `ILootCatalog` and passed to created worlds.
  - `server/AFKRaiders.Server/Program.cs`: Registered `ILootCatalog` singleton and mapped `GET /api/dev/catalog`.
  - `tests/AFKRaiders.Server.Tests/LootCatalogTests.cs`: Added 13 new unit tests covering catalog validation, duplicate/negative/missing error detection, fixed S5 fixture reproduction, seed determinism, and table-backed simulation runs.
- **Verification evidence:**
  - `dotnet test`: 49 passed, 0 failed across all test files.
  - `npm run build`: Vue compiler and Vite production build passed cleanly.
- **Next concrete action:** G3: Cumulative home stash, coins and secured-haul payoff.

### G3. Cumulative home stash, coins and secured-haul payoff

- **Dependencies:** G1 journal and G2 catalog/unique-unit contract; weighted expansion is not a prerequisite.
- **Scope:** Add exact extracted units to a private home stash once per Raider/raid; keep last-return receipt separate. Group display quantities/value without collapsing identity. Proposed baseline retains 120-unit capacity and lowest-value overflow credited to coins. Manual Handler liquidation was a historical G3 behavior and was removed by ECON-1; overflow auto-sale and the 120-unit cap remain. No unrelated recurring admission policy.
- **Receipt:** Secured earned units/value, actual retained incoming units, overflow sold (including older stash units), coin delta, net stash-value change and outcome ID. Stash value is not spendable coins; future returned prep supplies are not earned loot.
- **Acceptance:** Two or more raid returns accumulate; each item is in exactly one custody state. Independent early return settles before the last world member returns; closure/retry does not settle again. At 119/120/121 units and equal-value ties, unit/value/coin conservation holds. Concurrent sales/return settlement cannot double-credit or delete another identity's property. Manual Handler sales are historical G3 behavior, retired by ECON-1; failure fixtures preserve existing stash even before dangerous gameplay is enabled.
- **Limits:** Server-session lifetime only until S6. Label restart loss plainly; a cumulative in-memory stash is not durable inventory.

#### Completed G3 checkpoint (2026-10-12)

- **Scope:** Authoritative server-owned `HomeStash` container, spendable `Coins` balance, 120-unit maximum capacity, lowest-value auto-sell overflow mechanism with deterministic instance-ID tiebreaking, historical idempotent manual stash liquidation API (removed by ECON-1), haul payoff receipts attached to `ReturnSummaryView`, and client UI integration (capacity meter, coins display, liquidation dialog, and mission debrief breakdown).
- **Exact Unit and Value Conservation:**
  - `retainedUnits + soldUnits == initialStashUnits + haulUnits`
  - `newStashValue + coinsGained == initialStashValue + haulTotalValue`
  - Mathematical conservation holds strictly across all capacity thresholds (119, 120, 121+ items).
- **Idempotency & Settlement:**
  - `POST /api/dev/handler/stash/sell` accepts a unique `commandId`; repeated submissions return cached `SellStashResponse` without deducting extra units or minting duplicate coins.
  - Multi-raid accumulation settles haul exactly once via `SettledRaidIds`; poll or simulation advance retries never double-credit items.
  - Independent early returners settle immediately upon extraction without waiting for other world participants or world closure.
- **Changed files:**
  - [HomeStash.cs](../server/AFKRaiders.Server/Domain/HomeStash.cs): Implemented `HomeStash` domain model, auto-sell overflow logic, discrete item tracking, grouped presentation (`StashGroupView`), historical manual sale execution (removed by ECON-1), and `HaulPayoffView`.
  - [RaidCoordinator.cs](../server/AFKRaiders.Server/Domain/RaidCoordinator.cs): Added `Coins`, `Stash`, `SettledRaidIds`, and `ProcessedSellCommands` to `HandlerState`; wired extraction to `TransferHaul`; exposed projection fields.
  - [Program.cs](../server/AFKRaiders.Server/Program.cs): Historically exposed `POST /api/dev/handler/stash/sell`; ECON-1 removed this mutation endpoint.
  - [HomeStashTests.cs](../tests/AFKRaiders.Server.Tests/HomeStashTests.cs): 16 comprehensive unit tests covering 119/120/121 limits, lowest-value sales, stable tiebreaks, mathematical conservation, multi-raid accumulation, manual sell idempotency, independent early extractors, and concurrent access.
  - [App.vue](../web/src/App.vue): Integrated Home Stash & Vault panel, capacity progress meter, coins balance, manual liquidation dialog with quantity controls, and detailed payoff receipt in the debrief card.
  - [style.css](../web/src/style.css): Styled capacity meter, coin display, liquidation modal dialog, and payoff grid.
- **Verification evidence:**
  - `dotnet test`: 65 passed, 0 failed across all test files.
  - `npm run build`: Vue compiler and Vite production build passed cleanly with zero type errors.
- **Next concrete action:** G4: Preparation, useful spending and equipment/supply custody. ECON-1 now owns the autonomous preparation path; this historical checkpoint does not authorize restoring Handler mutation controls.

### G4. Preparation, useful spending and equipment/supply custody

> **Superseded direction (2026-10-17):** Handler-operated shop, equip, repair, and staging are replaced by the autonomous Raider economy (see DIRECTION-ECON and ECON-1 above). The custody and acceptance rules below still bind the Raider's autonomous actions.

- **Dependencies:** G1-G3; loadout/admission decision gate above.
- **Scope:** First deliver a small approved shop, explicit costs/benefits and next-purchase goal; owned weapon purchase/equip/repair, one usable weapon, starter fallback, supply stock and loadout staging. Commands authorize owner/home state, validate costs and versions, deduplicate and narrate actual effects. Stage/reserve units and move them once at admission; preserve provenance for found vs purchased supplies. Integrate desktop/mobile preparation without auto-pausing duty.
- **Boundary:** Gear/supplies must not be sold as functioning combat support until G5 consumes them. If ownership UI ships first, explicitly show unimplemented effects; prefer a small complete purchase/use path over a broad nonfunctional shop.
- **Acceptance:** Nonnegative coins/stock, exactly one usable equipped weapon, no broken-weapon use, no offline equipment softlock. Race sale/equip/stage/repair against admission; one valid order wins without duplicate spend/staging. Return unused purchased units to stock, consume used ones permanently, and test failure-loss bookkeeping through G5 fixtures. Decide actual prices/stock and insufficient-loadout behavior before implementing.

### G5. Consequential survival with Handler support & AI Step 4: Combat banter & terminal debriefings

- **Status:** Verified on 2026-10-12.
- **Dependencies:** G1-G4 ownership/observation, explicit command/deadline ordering, and AI Step 1-3 generators.
- **Implemented features:**
  - **Makeshift Confidence Shield:** 40 base/max charge, 100 durability, 40% mitigation. Absorbs incoming raw damage while charge > 0, inflicting durability wear based on charge consumed and allowing `Math.Ceiling(rawDamage * (1 - 0.4))` breakthrough kinetic damage to Raider HP. Breakthrough text: `"Shield lost {charge} charge, {hpDamage} HP got through. Raider called that 'a learning invoice.'"`. Unmitigated damage text when shield depleted.
  - **Autonomous Field Consumables:** Staged medical supplies (bandages, panic paddles) and shield rechargers (capacitors) deploy into the active raid inventory. Autonomous consumption triggers when HP <= 30 (medical), ShieldCharge <= 15 (recharger), or on 0 HP defibrillation revive via panic paddles. Unused staged supplies safely extract back to Hub stock on successful return; destroyed on terminal failure.
  - **Secret Hidden Pocket (Parody Safe Pocket):** Server-authoritative slot holding exactly one designated item instance from current backpack. On `KNOCKED_OUT`, all unpocketed backpack loot and field supplies are destroyed, but the exact pocketed item instance safely transfers to `Extracted` and extracts to the Handler's Home Stash. On standard `Extracted`, the pocketed item is preserved as part of the normal haul without duplicate minting.
  - **Weapon Durability & Broken Weapon Equip Prevention:** Equipped weapon suffers 1 durability wear upon raid conclusion (`Extracted` or `KnockedOut`). A weapon at 0 durability becomes broken (`IsBroken = true`) and cannot be equipped until repaired at the Desperanza Hub workbench (`BrokenWeaponCannotBeEquipped`).
  - **Spendable Signal & Emergency Directives (ECON-3b supersession):** The original G5 implementation started at 3, capped at 5 and regenerated +1 every 30 seconds; current rules start at 3, cap at 9 and regenerate +1 every 60 minutes. The original authority and idempotency contract remains:
    - `CallExtract` (3 Signal): Overrides greed, bypasses remaining searches, and sets shortest path directly to Extraction Platform.
    - `Calm` (1 Signal): Radio motivational clichés to lower immediate Greed (-12).
    - `Pressure` (1 Signal): Revoke snack privileges to raise Greed (+10).
    - Maximum one action pending per simulation tick with deduplicated command tracking.
  - **Content Migration & AI Step 4 Comms:** Migrated canonical strings from `afk-raiders` (`downed_events.json`, `knocked_out_events.json`, `robot_encounter_activities.json`) into `SurvivalCanonContent.cs`. Extended `INarrativeGenerator`, `TemplateNarrativeGenerator`, and `OnnxGenAiNarrativeGenerator` to produce combat banter and terminal AAR debriefings highlighting cause of defeat and Secret Hidden Pocket salvage.
  - **UI & Presentation (`App.vue` & `style.css`):**
    - Live Raider vitals HUD with core Health (HP) meter, Makeshift Confidence Shield charge meter, durability percentage, and deployed field supplies chips.
    - Secret Hidden Pocket UI allowing the Handler to designate one backpack item instance during an active raid.
    - Handler Support Panel showing Signal budget with clickable, responsive `CALL EXTRACT`, `Calm`, and `Pressure` buttons.
    - Terminal "KNOCKED OUT / RETURNED MOSTLY" debrief card breaking down cause of defeat, lost haul value, and safe pocket recovery receipt.
- **Verification evidence:**
  - `dotnet test`: **89 passed, 0 failed** across all test suites, including comprehensive `SurvivalMechanicsTests.cs`.
  - `npm --prefix web run build`: Clean TypeScript check and Vite production build with zero errors.
- **Next concrete action:** G6: Autonomous risk/reward, conditions and broader parody content.

### G6. Autonomous risk/reward, conditions and broader parody content

**Status: bounded technical slice verified (2026-10-14); human comedy/pacing and general balance approval remain open.**

#### Experimental implementation contract (2026-10-14, recorded before tuning)

User approved the proposed bounded slice and specifically requested meaningful long stays (including Market) with diary activities/encounters. Under autonomous execution, the following are experimental assumptions, not certified balance. Retain the connected seeded itinerary for this slice; random revisits/movement remain an explicit next design gate. Ready Up remains deferred: a paid readiness expedite must respect recurring admission/capacity, with cost and timing undecided.

- Mechanics: three reviewed shared conditions (Light Fog / Apology Weather / Overtime Red), Low/Medium/High profiles, one seeded original zone wrapper over the existing graph and one shared robot. No inference decides conditions, actors, loot, damage or rewards. Evolving raid greed/mood and bounded positive-mood resilience; successful greed cools into the next admission, knockout clears it. Calm lowers greed and improves mood; Pressure raises greed and reduces mood, trading safer exits for stronger valuable-item appetite.
- Pacing: retain three 60-65-second nonreward activities per arrival, with server-deadlined diary beats during residence. Ordinary extraction is eligible after 900/960/1020 seconds on Low/Medium/High; early low-health/Handler exits remain possible. World deadline 1320 seconds, warning-led 60-second environmental checks, 30-second autonomous decisions, urgency reserves travel/countdown time and remains fallible. No new admission after 300 seconds; a late entrant must not start a nominal full raid against an expired world.
- Frozen first-raid audit: seeds **1-120**, both development slots separately, fixed danger, solo, normal timing, starter equipment, no progression, no pocket selection, max **1500 seconds**. Compare fully unattended with attended **Calm at greed >=35, at most once per 60 seconds; CallExtract with a nonempty haul at HP <=18 or elapsed >=1080 seconds**. Commands are accepted through legal timing, no RNG override; unattended consumable use remains active. Run a separate staged cohort with two White Bandages, one Green Bandage, one Fizz Cell, charging actual consumed/lost units at catalog purchase prices and starter wear at zero cost. No claims about paid weapon usefulness (existing combat still uses a fixed baseline).
- Frozen recurring audit: seeds **1-24**, **eight hours** of coordinator time at five-second scheduler steps, deterministic successive world seeds, the same unattended/attended field policies, no capital grants or purchases. Shared integrity cohort seeds **1-24**, two actual Raiders, compare frequent versus catch-up scheduling and extra reads; never generate opponents.
- Thresholds: Low unattended extraction **>=80%** and positive mean net secured value; failure rises **>=5 percentage points** at each danger step. Attended Medium and High must improve extraction by **>=5 percentage points OR mean net secured value by >=10%** over matched unattended cohorts. At least **95%** of successful ordinary exits beat the world deadline, median successful ordinary duration **900-1200 seconds**. Report early distress/support exits separately rather than hiding them in pacing claims.
- Mechanism checks: matched early/late catalog draws must increase mean selected value **>=5%** without changing prices/counts; elapsed hazard odds strictly increase; Calm/Pressure change displayed exit odds, appetite and resilience in the intended direction and produce at least one different realized matched-seed outcome. No duplicate loot, journal or settlement; reads/AI callbacks cannot change mechanics.
- Comedy/rejection: authored diary must work without SLM acceptance. Consecutive identical authored lines are prohibited per Raider; activity-scoped pools rotate without replacement. Preserve the 32-token/25-second/native-cancellation guard; diagnostics remain explicit. Native smoke results are samples, not a guaranteed acceptance rate. Human comedy assessment remains open.

**First tuning measurement:** Initial profiles produced 100%/81.25%/46.25% starter unattended extraction and 100%/97.08%/80% staged unattended extraction. The staged Low-to-Medium separation failed the frozen 5pp target; High's fixed robot damage forced every starter success into early distress, undermining ordinary pacing evidence. Adjusting experimental Medium/High environmental profiles toward less frequent, stronger impacts and keeping robot incoming damage at 10 gives non-distress paths a chance to retain residence. Targets/cohorts/policies remain unchanged; this is tuning evidence, not acceptance.

**Second tuning measurement:** Less frequent impacts restored ordinary High exits (median 1060/1090s starter/staged unattended), but staged Medium failure remained <5% and starter Medium-to-High failure separation was <5pp. Next experimental adjustment increases Medium/High warning-led environmental exposure/damage, not extraction eligibility, supplies, rewards or acceptance targets.

**Third tuning measurement:** Staged cohorts passed, but starter Medium support improved extraction only 3.33pp/net 1.1%, below the unchanged usefulness target. High starter unattended was excessively brittle (1.25% extraction). Reduce High raw damage/frequency and reduce the natural low-health exit bonus from 25pp to 10pp: distress still increases willingness, but does not nearly substitute for paid CallExtract. This retains the declared early-exit exception and fallible decision policy; tuning must be remeasured.

**Fourth tuning measurement:** Starter targets passed (100%/88.33%/45.42% unattended; Medium support +8.75pp), but staged High extracted 81.67% versus Medium 79.17%, so danger ordering failed. Increase High's environmental profile from 20%/27 raw to 25%/28 raw; keep the now-useful support policy and every frozen target unchanged. Full regression at this point: 152/153 passed; the sole failure was that staged danger-ordering threshold.

**Fifth tuning measurement:** The 25%/28 profile still separated staged Medium/High failure by only 1.67pp and removed ordinary starter High exits. Restore 20% warning probability, raise raw impact to 30: quiet worlds can preserve ordinary residence while severe impacts test staged survivability. Thresholds unchanged. New stress checks observed 163 urgency decisions/6 genuine deadline failures among 120 max-greed fixtures and 66 actual-occupant condition impacts (13 co-present) in 24 staggered worlds.

#### Actual implementation

- [Condition rules](../server/AFKRaiders.Server/Domain/RaidConditions.cs), [simulation](../server/AFKRaiders.Server/Domain/RaidSimulation.cs) and [coordinator](../server/AFKRaiders.Server/Domain/RaidCoordinator.cs) own every mechanic. Default normal timing enables G6; explicitly fast legacy fixtures retain their old rules unless opted in. Current version is `desperanza-g6-v1`.
- Final profiles: Low 2.5% / 10 raw environmental damage, 50-HP Anxietick / 8 incoming; Medium 16% / 22 raw, 70-HP Passive-Aggressor Drone / 10 incoming; High 20% / 30 raw, 90-HP Roomba Prime / 10 incoming. Warning odds multiply by `1 + 0.5 * world exposure`; exposure is elapsed world seconds / 1320, clamped 0-1. Checks at 50,110,... seconds; selected forecasts impact 10 seconds later. One shared hazard/robot uses real occupancy and participant history, including actual fighters later downed.
- Worlds choose one original zone wrapper and condition. Eligible carried greed below 30 permits Low/Medium; higher momentum permits High too. No weather regeneration per Handler or read. Events/decisions use stable hash draws and deadline order. Replays require the same seed, start/time inputs and accepted commands; start-time-independent seed replay is not promised.
- Staying adds 1 greed/minute; successful finite search adds 2 greed/1 mood, damage reduces mood by 1, medicine/paddles improve mood by 2. Resilience is positive mood clamped 0-10 divided by 2 (integer), applied before shields. Appetite is greed/100 + mood/50 with bounded inputs. Ordinary exit chance starts at 45%, subtracts 0.3pp per greed, adds 10pp for health <=18; urgency starts at 25% + 65% urgency, then uses the same adjustments and 5-95% clamp. Early guard override requires distress with carried loot or deadline urgency.
- Travel/path/countdown reserve informs urgency. CallExtract abandons only the owner's unfinished residence/search, preserves remaining participants and routes to the real platform without teleporting. Deadline settlement is idempotent; an extraction finishing exactly at deadline resolves before deadline failure. Waiting at the platform has an active thread and diary, not reward rerolls.
- Successful carryover floors greed * 0.65 and retains nonnegative mood; knockout clears both. Authored voice counters/last line survive both outcomes. Shared events advance recipient counters together and avoid their immediately previous lines. Finite pools eventually cycle; this is anti-consecutive-repeat rotation, not unlimited unique prose.
- Loot weights favor value with danger, elapsed exposure and appetite; counts/prices remain unchanged and allocation happens once at shared resolution. No diary activity creates items or actors. Diary beats every 20 seconds name another Raider only when actually co-present and alive.
- Closely coupled repairs: shield mitigation uses only available charge, broken shields cannot absorb; interrupted searches remove only the departing participant; support deduplication includes owner identity; full-budget projection reads cannot reset Signal regeneration phase; journal upserts use source-ID indexing and skip unchanged replacements. Native cancellation, queue backpressure, private recipients and stale callbacks remain intact.

#### Frozen final evidence

Final full regression: **157 passed, 0 failed** in approximately 4m38s, isolated artifacts, template provider. Includes [G6 risk/reward tests](../tests/AFKRaiders.Server.Tests/G6RiskRewardTests.cs), existing survival/ownership/narration regressions and native cancellation seam tests. Frontend: **5 passed**, production TypeScript/Vite build passed; editor reported no frontend errors. No dependencies/model were installed or downloaded.

Each table cell represents 240 solo first raids (120 seeds x 2 slots). Net = secured catalog value less actual consumed/lost supplies; starter equipment cost is zero. Staged loadout and support policy are exactly the frozen contract above.

| Loadout | Danger | Unattended extraction | Attended extraction | Unattended mean net | Attended mean net | Ordinary successes U/A | Ordinary median seconds U/A |
|---|---|---:|---:|---:|---:|---:|---:|
| Starter | Low | 100% | 100% | 99.47 | 99.91 | 234 / 223 | 940 / 940 |
| Starter | Medium | 88.33% | 97.08% | 47.14 | 49.79 | 15 / 7 | 1000 / 970 |
| Starter | High | 1.67% | 53.33% | 1.52 | 27.35 | 3 / 2 | 1060 / 1060 |
| Staged | Low | 100% | 100% | 87.21 | 90.64 | 240 / 226 | 940 / 940 |
| Staged | Medium | 79.17% | 93.33% | 5.89 | 17.93 | 71 / 63 | 1000 / 1000 |
| Staged | High | 50.83% | 75.83% | -13.49 | 2.12 | 10 / 4 | 1090 / 1060 |

Early distress/support successes U/A: starter Low 6/17, Medium 197/226, High 1/126; staged Low 0/14, Medium 119/161, High 112/178. All successful first-raid exits beat the world deadline. Every frozen viability, separation, usefulness and ordinary-median threshold passed, but **ordinary High samples are tiny**, Medium successes often end early, and **High starter unattended is nearly unviable**. Staged High unattended net is negative. These results are not broadly acceptable final balance and do not inherit legacy audit claims.

Eight-hour recurring cohort, 24 seeds, both actual identities, five-second scheduler steps:

| Policy | Returns | Extracted | Knocked out | Cumulative net secured | Mean net/return | Observed danger |
|---|---:|---:|---:|---:|---:|---|
| Unattended | 1512 | 1248 | 264 | 59257 | 39.19 | Low, Medium, High |
| Attended | 1508 | 1341 | 167 | 64331 | 42.66 | Low, Medium |

No purchases/grants/staged supplies; starter costs zero. Stash value plus auto-sale coins exactly reconciled with secured receipts; unique stash/journal/settlement IDs held. Attended Calm suppressed High condition momentum: these are policy outcomes, **not matched danger-distribution comparisons**. Fixed-danger first raids supply the matched support comparison.

- Late matched loot mean rose Low 15.46 -> 18.35, Medium 16.59 -> 18.57, High 17.44 -> 18.73 (all >5%, same prices/counts).
- Support changed actual health/loot/terminal outcomes in 17/24 matched fixtures; forced Calm versus Pressure changed 20/24. Higher hazard exposure, extraction guard/urgency, 6 actual deadline failures and 66 real-occupant condition impacts were tested, not merely HUD labels.
- 24 two-Raider worlds retained identical mechanical outcomes with frequent versus catch-up scheduling and extra projection reads. Tests cover interrupted shared searches, future commands, privacy, continuous personality/voice and existing journal/native callback protections.
- Isolated browser acceptance on backend 5129 / Vite 5176, template mode: separate `127.0.0.1` and `localhost` origins isolated stored identities. The browser host disallowed creating a separate Playwright context; no claim of separate browser contexts is made. Dev correctly waited after the first world's admission cutoff, then Mira joined Dev's next world. Both showed the same world/Apology Weather/zone and live connection. Actual Market/Salvage residence diaries reported real co-presence. Pressure changed Dev greed 25 -> 35 and mood 4 -> 2; Calm changed Mira greed 23 -> 11, mood 2 -> 5 and resilience 1 -> 2. Private support receipts did not leak into the other Handler journal. Mira's first return and reconnection showed no false live-close warning. Existing unrelated Outfitter catalog 404 remained visible in developer console; it was not masked or repaired.
- Browser CallExtract then interrupted Mira's unfinished residence and returned her to Desperanza with stash settlement while Dev remained in the same world and autonomously began extracting. Mira's private call did not appear in Dev's journal; both remained free of false live-close warnings. Future admissions were paused only on these isolated verification identities.

#### Reviewed content and optional model

Read-only original revision **`f62d088a41da951a1fbe9ed7215d2957a933ce50`**, inspected content clean: `src/content/zones/zone_conditions.json`, `src/content/zones/zones.json`, `src/content/robots.json`, `src/content/healing_items.json`, `src/content/raiding-events/ambient_events.json`, `src/content/raiding-events/robot_encounter_activities.json`. Reviewed tone/legal rules and adapted curated names/themes into [server content](../server/AFKRaiders.Server/Domain/RaiderCommsContent.cs); no legacy simulation, save format or balance imported.

Native existing Phi-3.5-mini runner: candidate prompts accepted **0/6**, then **1/6**; final compact cues and `I consider` prefill accepted **6/6 distinct** complete subjective sentences (12.60-23.48s each; initialization 32.58s). Requested 6-10-word jokes, retained 32 output tokens, 25s total deadline, first-sentence stop and unchanged fact guard. No fragment patching or factual relaxation. Outputs were restrained observations, not proof of comedy quality. Live inference remains limited to selected activity/search/robot/travel/extraction events; new conditions/diaries do not add inference pressure. The final native smoke and template browser test are separate evidence, not a live-model two-client soak.

**Remaining gates:** human comedy/pacing approval, severe High balancing, broader pacing sample adequacy, random movement/revisits and Ready Up recurring-admission economics. G7, persistence/authentication, public matchmaking and direct PvP/theft are not implemented by G6. Existing user's processes were untouched; restart from this checkout with the existing model path and reload/re-enroll to load current rules. Restart erases in-memory state.

Verification cleanup: stopped only the isolated backend/Vite processes on 5129/5176 and removed the temporary native Phi runner/artifacts. Final regression receipts remain session-local. New G6 documentation links resolve; pre-existing historical prototype links are unchanged.

- **Dependencies:** G2 generation, G3 payoff and G5 survival/support.
- **Scope:** Evolving greed/mood/resilience; autonomous extraction decisions and urgency; world-scoped zone/conditions/danger; elapsed-time pressure and valuable-item selection without price inflation; Calm/Pressure with observable actual effects. Extend medical/robot/ambient parody content in bounded reviewed sets. Ready Up remains tracked until its recurring-admission adaptation is confirmed.
- **Acceptance:** Real location/time controls social participation, no duplicated world weather/robots/loot. Same seeds and accepted commands yield polling-independent outcomes. Risk/reward audits measure secured value net of supply/equipment costs, not lost backpack value. Agree seed cohorts, attended policies, run lengths, pacing and danger-level thresholds before balance changes; compare Low unattended viability and useful support. No claim that legacy audit percentages validate online balance.

### G7. Outcome-driven identity, progression and continuity

- **Dependencies:** G3 earned-haul receipt; G5 survival/support outcomes. Danger-specific practice needs G6.
- **Scope:** Lifetime extract/failure/robot/healing totals; Rat Rating, four slow outcome-practice skills, Raider Level/title bands and small approved benefits/stipends; narrated milestones and next useful goals. Map legacy narrative-arc content in a separate bounded inspection before implementing it.
- **Acceptance:** Each practice/XP/stipend outcome counts once; reload/polling cannot farm it. Small bonuses retain support costs and danger distinction. Report progression pace over an agreed autonomous run length; do not invent targets afterward. Achievements/quests/Wipe remain separately scoped planned expansion, not silently removed.

### S6 and social milestones remain separate gates

- Revisit S6 after G1-G3 and the G4/G5 custody/terminal-outcome contracts are sufficiently defined; do not require all progression/content to be finished before recovery work. A Development persistence proof can precede later breadth, but does not approve production authentication or an external economy.
- S6 must verify journal recovery, stash/coins/stock/equipment and terminal settlement across crashes and retries, plus authenticated reconnect, migration and outage policy. The earlier proposal stays design-only.
- M2/M3 social commands, theft, noise, retreat and repeat-opponent safeguards require separate design/approval. S7 playtests/public expansion remain gated by actual acceptance; none is completed by this mapping.
- Native packaging/push, achievements, quests, seasons/Wipe, squads and rankings remain later. Restore the main-game experience without delaying every small real-player test until a large progression/content expansion is built.

### Mapping verification and resume point

- **Completed:** Direct comparison of original design and later receipt/economy follow-ups against current domain/coordinator/API/UI and test coverage; concrete status matrix, adaptation gates, G1-G7 scopes/dependencies and acceptance conditions recorded. Corrected the handoff summary to the detailed S5 record's 30 tests; this is historical evidence, not a new test run.
- **Changed documents:** This ledger and the [rebuild brief](MULTIPLAYER_REBUILD_BRIEF.md), with a handoff link in the [README](../README.md). No gameplay source, dependencies, content assets or sibling repository changes.
- **Validation:** Documentation content/local-link checks only. No server tests, client build, live HTTP or browser gameplay checks rerun; mapping completion does not verify a new gameplay slice.
- **Next concrete action:** Confirm/authorize the G1 scope and its two recommended choices; then mark G1 implementation in progress, inspect focused content/provenance, and implement/test Comms without changing S5 gameplay. G2/G3 remain subsequent explicit slices.

### Content reuse handoff (2026-10-12)

- User identified the original [runtime content folder](https://github.com/DanJ210/afk-raiders/tree/main/src/content) and the copied [local lore index](lore/README.md) as reusable sources for the main game. Inspect relevant existing zones, loot tables, Comms flavor, and entity concepts before authoring replacements; follow the [legal guardrails](lore/content-guidelines/LEGAL_GUARDRAILS.md) and [tone guide](lore/content-guidelines/TONE_VOICE.md).
- The read-only local sibling content directory was verified available at `C:\Users\DanJ2\source\repos\afk-raiders\src\content`; its current HEAD was `f62d088a41da951a1fbe9ed7215d2957a933ce50`. This is reference-discovery evidence, not a new import or a claim that every file matches HEAD. Record actual source revision/paths and inspect local differences when importing selected content.
- Added durable reuse requirements to [project instructions](../.github/copilot-instructions.md) and online-context clarification to the lore index. Legacy runtime paths and TypeScript writing instructions are historical layout guidance, not a requirement to move gameplay back to the browser.
- Reuse remains selective and server-authoritative: truthful committed-event narration, one finite shared loot inventory, private owner effects, no imported ticker/saves or unapproved balance/mechanics. No content assets, gameplay code, dependencies, or sibling files changed; G1 remains proposed and S6 design-only.

## Proposed recovery and social sequence (after main-game contract mapping)

Each step is a bounded proposal. Confirm unresolved product rules before dependent implementation, or explicitly document experimental assumptions if autonomous execution is authorized.

### S6. Durable identity, settlement, and recovery

Design the production identity and persistence boundary before implementation. Specify inventory ownership/transaction semantics, reconnection, server-outage deadlines, and recovery of committed events and results. The in-memory S5 duty loop is not a production recovery policy.

Acceptance: restart recovery preserves committed outcomes without duplicate settlement; concurrent requests cannot stage, transfer, or extract the same item twice; disconnect cannot cancel unfavorable outcomes; and outage behavior follows an explicit policy.

### Consequential social options (design required before implementation)

Evolve the salvage encounter toward broader cooperation, competition, or retreat only after confirming autonomous rules, optional Handler influence, costs, limits, eligibility, protection, and repeat-encounter fairness. Bounded theft remains unapproved.

Acceptance: no-response encounters resolve; simultaneous decisions do not favor packet arrival; commands cannot duplicate spending; any approved theft transfers the exact item between real participants; both parties receive compatible receipts.

### S7. Social playtests and expansion

Agree participant counts and numerical pacing/decision targets before formal evaluation. Test whether participants understand stakes, remember the other Raider, and want another raid. Expand population and public matching only with evidence; keep extensive economy, seasons, squads, and rankings deferred.

## Agent start and handoff protocol

1. Read this checkpoint, the current-slice evidence/limits, the README, and the brief. Inspect the relevant implementation and tests; do not assume previous process state or historical validation proves new changes.
2. Before code changes, record the active step, scope, status, unresolved decisions, and next action. Mark the step **In progress** only when implementation begins; planning does not count as implemented work.
3. Maintain the active step's checklist during work. Mark only completed verified items; record partial changes, failing/pending checks, and blockers rather than checking the whole step.
4. Before any pause or handoff, update the checkpoint with the exact resume point, changed file links, last attempted verification/results, remaining work, and any known task-owned processes needed to resume. Do not rely on transient session state.
5. On completion, record dated evidence, move the step to **Verified**, check its top-level box, clear active implementation, and identify the next proposed step. Preserve earlier evidence as history and label superseded behavior.

For unfinished work, add a short subsection under the active step containing: scope and decision authority; changed files; completed/pending checks; blockers; and the next concrete action. Do not create another competing progress document.

## Maintenance checklist for each slice

- Record the date, scope, decisions, and whether rules are confirmed or experimental.
- Link the implementation and persistent tests; record exact validation results and any manual-only checks.
- Mark partial work and failed/pending validation explicitly.
- Update limitations and the recommended next step.
- Keep runtime details in the README and product decisions in the brief; avoid conflicting copies of formulas or timing.
