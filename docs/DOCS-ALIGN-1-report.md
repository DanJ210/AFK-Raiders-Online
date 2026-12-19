# DOCS-ALIGN-1 documentation alignment report

Status: **implemented and reviewed; ready for the requested PR**

## Scope

This documentation-only slice aligns the 2026-12-19 decisions across
`GAME_DESIGN.md`, `SYSTEMS_CONTRACT.md`, `START-HERE.md`, the ACTIVITY-1
plan/KO measurement, overlapping proposals, workflow documentation and the new
read-only `afk-docs-reviewer`. It changes no gameplay, rules, runtime content,
UI, persistence, ownership or settlement behavior.

## Verification

The changed-set verifier passed repository hygiene, unstaged/staged whitespace,
Copilot customization syntax and verifier tests. Final branch verification is
rerun after this report and the completed progress handoff are recorded.

## Documentation reviewer

The checked-in `afk-docs-reviewer` specification was run against the completed
branch. The local `copilot --agent afk-docs-reviewer` entry failed before review
because its model API DNS was unavailable, so the same checked-in read-only
specification and complete changed-file/byte inventory were executed through the
available read-only reviewer agent.

The output below is the review-run snapshot recorded before the report's
pending marker and progress checkpoint were finalized. Its `In progress` line
and byte total therefore describe that snapshot, not the final handoff state.
After the run, only the report and progress-handoff text changed; the final
changed-set verifier below rechecked repository hygiene and customization for
the completed branch. The final output and findings are:

### Authority and scope

- Branch/slice as supplied: `docs-align-1`, `DOCS-ALIGN-1`.
- Active authority: `docs/IMPLEMENTATION_PROGRESS.md## Agent handoff checkpoint`
  through the next same-level heading; the archive was not used.
- Status: **DOCS-ALIGN-1 is In progress**; documentation-only, with no
  gameplay, rules, runtime-content, UI, persistence, ownership, settlement or
  production-boundary changes authorized.
- Proposal/frozen behavior: WORLD, STORY, DIARY VARIETY and DIARY PACING
  material remains explicitly proposal-only where applicable. ACTIVITY-1a/1b
  is implemented; remaining ACTIVITY contexts and ACTIVITY-KO runtime remain
  separately gated.
- Reviewed all 16 supplied files at the stated byte counts, plus required
  authority/runtime surfaces.

### Ranked mismatch table

| Rank | File and section | Mismatch | Required fix |
|---|---|---|---|

No ranked mismatches found.

- Blocker: **0**
- High: **0**
- Lower findings: **0**

The two previously medium mismatches were resolved:

- `WORLD_ACTIVITY_PROPOSAL.md` §2, **What exists today / World admission**,
  distinguishes seven fixed Development identities/accounts from the retained
  two-Raider-per-world cap and states that identity count is not population
  capacity.
- `STORY_SYSTEM_PROPOSAL.md` §§8-9 and §11, **Human pilot and acceptance**,
  gates the proposed 3-5-person human pilot behind operator/allowlist, S6-4b
  capacity and story-storage/privacy approval, and states that seven
  Development identities do not change the two-Raider Development world cap.

### Invariant impact

- **Authoritative timeline:** no new timeline or client-side authority is
  proposed. ACTIVITY-1 remains an adapter over existing server-owned
  deadlines.
- **Deterministic randomness/settlement:** no RNG, timing, ownership,
  duplicate-settlement or repeated-reward change; once-only and replay
  constraints remain documented.
- **Actual participants:** crossings require actual Raiders in the same live
  server-owned world. Seven Development identities, proposed fixtures and
  observers are not represented as increased simultaneous world capacity.
- **Handler limits:** Handler influence remains Signal-based; economy, item
  selection and loadout controls remain forbidden.
- **Narration/ownership:** shared facts and owner-private effects remain
  separate; narration follows committed outcomes.
- **Production identity boundary:** Development/harness identities remain
  distinct from Production accounts, and Production does not inherit in-memory
  Development enrollment behavior.
- **Proposal boundaries:** PvP/theft remain parked; Medical Wing/Discharge
  remains approved direction but unimplemented.

### Rules and narration truth

Rules version surfaces are synchronized:

| Surface | Value |
|---|---|
| `server/AFKRaiders.Server/Domain/RaidSimulation.cs:12` `RulesVersion` | `desperanza-bal-4-arm3-econ3b-v1` |
| `web/src/App.vue:261` `expectedRulesVersion` | `desperanza-bal-4-arm3-econ3b-v1` |
| `README.md:432` current rules version | `desperanza-bal-4-arm3-econ3b-v1` |
| `docs/SYSTEMS_CONTRACT.md` rules/change control | `desperanza-bal-4-arm3-econ3b-v1` |

`Revive` and `Discharge` are consistently reconciled: historical ACTIVITY-KO-0
labels are superseded for post-KO terminology, while `Revive` is reserved for a
possible future in-raid Downed rescue. The 24h and 8h timeout candidates are
rejected; final ACTIVITY-KO timeout/request timing remains pending
ACTIVITY-KO-0b.

### Implementation map

**Must change:** only this report was to be finalized with the reviewer output.

**Must not change:**

- runtime gameplay, rules version, balance, timing, ownership, settlement,
  Production identity or persistence;
- proposal-only ACTIVITY-KO, story-system, world-activity, Short Thoughts,
  perks/leveling and PvP/theft behavior;
- `RaidSimulation.RulesVersion` and the synchronized client/README surfaces.

No gameplay or web test rerun is required for this documentation-only slice.

### Byte and hygiene evidence

- 16/16 supplied files accounted for.
- Combined supplied inventory: **5,706,573 bytes**.
- Largest file: `docs/ACTIVITY-KO-0-report.md`, **4,705,401 bytes**.
- 5 MiB limit: **5,242,880 bytes**; the largest file is **537,479 bytes below**
  the limit.
- No WebM, MP4, `.trx`, image, generated build/test-output path or
  branch-new/staged file above the hard size limit appeared in the supplied
  changed-file inventory.
- The complete inventory listed the 16 changed files and their byte counts in
  the reviewer run.

### Acceptance verdict

**PASS.** The complete supplied set is aligned with the active checkpoint and
reconciled contract. There are **zero blocker/high mismatches**, the rules
versions match, proposal/frozen boundaries remain explicit, and the two
previously medium identity/capacity mismatches are resolved. No unresolved
designer decision blocks this documentation review.

## Final handoff reconciliation

- Current status: the progress checkpoint now marks DOCS-ALIGN-1 implemented and
  reviewed, with the requested PR as the next action.
- Current rules version: unchanged at
  `desperanza-bal-4-arm3-econ3b-v1` across server, client and README surfaces.
- Final changed-set verification: the repository verifier passed hygiene,
  whitespace, Copilot customization syntax and verifier tests after the report
  and checkpoint were finalized.

## PR review remediation (2026-12-19)

Four inline review comments on PR #66 were accepted:

1. The docs reviewer now stops at the first subsequent heading of any level
   after the checkpoint's `Current value` table, so it cannot enter the
   historical `###` archive.
2. GAME_DESIGN now states that The Courtesy Flash downs every still-deployed
   nonterminal Raider, including Raiders calling extraction or waiting to
   depart.
3. SYSTEMS_CONTRACT documents both minimum-age exceptions: deadline urgency and
   low health with a non-empty Backpack.
4. SYSTEMS_CONTRACT scopes start/effect/end-only narration to the implemented
   Hub slice and preserves 6-10 minute ordinary Diary lines for future longer
   staged activities, with 6-9 minutes for Medical Wing planning.
