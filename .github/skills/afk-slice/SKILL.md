---
name: afk-slice
description: Run a bounded AFK Raiders Online design, implementation, review, or handoff slice using the repository's authoritative progress checkpoint, frozen product invariants, focused validation, and reporting requirements. Use for any multi-step UX, gameplay, AI, infrastructure, or repository-tooling slice.
---

Use this skill only after the user provides a bounded objective or enough
information to derive one. Do not turn a proposal into implementation
authorization.

## 1. Establish the active slice

Read these in order:

1. `docs/START-HERE.md`
2. The named Agent handoff checkpoint in
   `docs/IMPLEMENTATION_PROGRESS.md`
3. The active slice's referenced reports, proposals and design documents
4. `.github/copilot-instructions.md`
5. `README.md`

For gameplay or AI work, also read the relevant sections of
`docs/GAME_DESIGN.md`, `docs/MULTIPLAYER_REBUILD_BRIEF.md` and
`docs/AI_SYSTEMS_DESIGN.md`. For authored content, follow the lore and tone
sources required by the repository instructions.

State these facts before editing:

- active step and authoritative status
- bounded scope and decision authority
- prerequisites
- frozen behavior and expected rules version
- unresolved decisions
- next action

Do not infer authorization from a proposed milestone or from an earlier
chat. If a product decision is unresolved, stop and ask unless the user has
explicitly delegated experimental execution authority.

## 2. Plan before broad implementation

For a multi-file or cross-layer slice, use Plan mode or produce an equivalent
short plan before editing. The plan must include:

- changed surfaces and files
- validation commands
- documentation and progress-ledger updates
- commit/push/merge behavior
- explicit stop conditions

As the main agent, delegate a bounded mapping task for a read-only review
rather than mixing review with implementation. Use the `afk-invariant-reviewer` custom agent when
the request involves product invariants, rules/version drift, ownership,
determinism, presentation boundaries or scope authority.

## 3. Implement surgically

Keep scheduling, transport, persistence and presentation separate from domain
rules. Preserve type safety, one authoritative server timeline, deterministic
ordering, unique ownership, once-only settlement and owner-private projections.
Do not add Handler economy or direct loadout controls.

Before modifying content, inspect the relevant AFK-original source and record
the actual imported source revision and paths in the README when runtime
content is reused.

For measurement and implementation reports, put summary tables before method,
assumptions and detailed evidence. Keep bulk per-seed, per-event and
per-checkpoint rows in linked files under `docs/evidence/`; do not make the
human report carry raw matrices. Tracked Markdown must stay at or below
200 KB, `docs/archive/` Markdown at or below 1 MB and evidence CSVs at or
below 1 MB.

## 4. Validate the changed surface

Use the smallest test selection while iterating. Before handoff, commit or PR
creation, run the verifier below, or report it to the main agent when reviewing
with read/search tools only:

```powershell
node tools\copilot\verify-change-set.mjs
```

Escalate to the full validation commands in the repository instructions when the
changed-file heuristic is not sufficient.

The release hook uses the same verifier with the **Fast** server test tier
(everything except tests tagged `Category=Full`). The manual verifier picks
Full automatically for gameplay, rules, narration and Full-tier test changes
(see `docs/COPILOT_WORKFLOW.md`). Do not treat a passing release hook as a
substitute for the Full tier when a slice touches server gameplay or narration.

Before opening any pull request whose branch changes gameplay, rules, authored
content or a design document, invoke `afk-docs-reviewer`. Provide the branch or
slice name and the complete changed-file list. Require the reviewer to compare
the authority docs against the current checkpoint, touched plans/reports and
README rules version, and resolve every blocker/high mismatch before creating
the PR.

For gameplay or timing changes, add deterministic coverage for the relevant
absent-Handler, ownership, ordering/tie, authorization and repeat-settlement
cases. For Vue layout changes, verify representative populated states,
equipment variants and expanded/collapsed states at the affected viewport.

Keep slice screenshots, recordings and other visual evidence as pull request
attachments. Do not add them to repository evidence folders. The only tracked
review images are the curated 390 px WebP files in `docs/ui-reference/`; keep
each below 300 KB and update the set only for meaningful current-main UI
changes.

## 5. Update the durable handoff

After implementation:

1. Update `docs/IMPLEMENTATION_PROGRESS.md` with scope, status, changed files,
   verification evidence, limitations and the next action.
2. Update `README.md` when current behavior or commands change.
3. Update `docs/START-HERE.md` when a documentation file is added, renamed or
   retired.
4. Do not change the rules version unless the product slice changes rules, and
   then update all three required surfaces together.
5. Never mark a step verified on code presence alone.
6. If the slice changes the S6-1 gameplay parity hash, disclose the old and new
   hash, byte size, cause, and before/after outcome in the slice report; this
   applies to report-text-only hash updates as well as gameplay changes.

When the user did not authorize a commit, push, PR, merge or service restart,
stop before those actions.
