# UI-FIX-1 - Home truth, mobile Diary bullets and UI parity guard

Date: 2026-12-11  
Rules version: `desperanza-bal-4-arm3-econ3b-v1`  
Base: `origin/main` at `bbbd0e7dfc15491039164083355a75f9b1b3896e`  
Status: implementation locally verified; uncommitted. Authenticated Production
checks were blocked by the operator session being signed out.

## Scope and authority

UI-FIX-1 is a presentation-only implementation of the designer's authorized
option 2 for D-1, the D-2 Hub-presence ruling, B-1's mobile Diary fix, and the
UI-FIX-6 guard pulled forward. FIX-1 and FIX-1b were already merged to
`origin/main`; the working branch was rebased before D-1/D-2 were rechecked.
No gameplay rule, RNG, timing, ownership, settlement formula, economy decision,
Signal behavior, Handler economy control or LOST L-1...L-11 surface changed.

The preflight `afk-invariant-reviewer` verdict was **CONDITIONAL**. Its D-1
reconnect condition was adopted: terminal Condition and max Condition are
persisted in the existing durable `ReturnSummaryView` during the existing
settlement transaction. No SQL migration, follow-up settlement update,
recovery inference or client default is added. The final review verdict is
recorded below.

## Implemented behavior

### D-1 - Condition at Home

- During a raid, the pinned Condition number and meter are unchanged.
- At Home, Condition uses only `lastReturnSummary`:
  - KO: `Last raid: Knocked out`;
  - non-full terminal value: exact `Last raid: <condition>/<max>`;
  - actual full-condition return: `Last raid: Extracted`, so the forbidden
    synthetic/current `40/40` is never shown.
- Historical Condition is muted, has no live meter, and explains in its help
  that it is settlement-time history rather than current Home/recovery state.
- Missing legacy terminal values fail closed by omitting the Condition tile.
- Legacy KO summaries without the new terminal fields also omit the tile.
- Completed Home projections no longer open or retain a live SignalR raid
  subscription; Home remains presentation polling, including active-live to
  Home transitions through either snapshot refresh or session revalidation.

Both KO and extraction summary construction paths populate the terminal values.
Backward-compatible JSON deserialization covers pre-change summaries with both
values absent.

### D-2 - Hub presence

The Raider tab now uses:

- Home: `handlerProjection.hubResidents`, excluding the current Raider, with
  callsign plus the resident's current plain-words status/errand;
- in raid: only the current raid's co-present, non-transit players, callsigns
  only;
- empty Home roster: `The hub is quiet. Suspiciously quiet.`

Home never falls back to completed `raid.players`. The client self-exclusion
and co-presence rules match FIX-1's `AppendHubResidents` and
`PlayerPresentation.IsCoPresent` behavior. The Playwright fixture deliberately
contains a stale completed-raid player to prove it is not rendered.

### B-1 - Diary settlement bullets

The broad `.unified-diary li` and `.comms-scroll li` selectors now target only
direct Diary rows. Nested `RaidResultCard` bullets keep list-item layout at
390 px instead of inheriting the 54 px timestamp/grid layout. Development
technical-log list styling remains independently scoped.

## Before / after screenshots

The "before" captures were generated from detached `origin/main`
`bbbd0e7` with the same committed seed-101 fixture, before UI-FIX-1 source was
applied.

### Home after a knockout

| Before: completed raid displayed as current, with live meter | After: historical KO label, muted, no meter |
|---|---|
| ![Before Home after knockout](screenshots/ui-fix-1/before-home-after-ko-390.png) | ![After Home after knockout](screenshots/ui-fix-1/home-after-ko-390.png) |

### Home after extraction

| Before: completed raid value displayed as current | After: explicit last-raid value |
|---|---|
| ![Before Home after extraction](screenshots/ui-fix-1/before-home-after-extraction-390.png) | ![After Home after extraction](screenshots/ui-fix-1/home-after-extraction-390.png) |

### Hub roster populated

| Before: stale completed-raid Raider | After: `hubResidents` callsign plus status |
|---|---|
| ![Before populated Hub roster](screenshots/ui-fix-1/before-hub-roster-populated-390.png) | ![After populated Hub roster](screenshots/ui-fix-1/home-hub-roster-populated-390.png) |

### Hub roster empty

| Before: stale completed-raid Raider remains | After: approved quiet empty state |
|---|---|
| ![Before empty Hub roster](screenshots/ui-fix-1/before-hub-roster-empty-390.png) | ![After empty Hub roster](screenshots/ui-fix-1/home-hub-roster-empty-390.png) |

### Diary settlement card at 390 px

| Before: nested bullets inherit Diary-row grid | After: ordinary bullet list layout |
|---|---|
| ![Before Diary settlement](screenshots/ui-fix-1/before-diary-settlement-390.png) | ![After Diary settlement](screenshots/ui-fix-1/diary-settlement-390.png) |

## UI surface manifest and guard

[ui-surface-manifest.json](../web/tests/ui-surface-manifest.json) is version 1
and contains **64 entries**:

- A3-01...A3-62: every `Kept` or `MOVED` surface in UI-AUDIT-1 section 3;
- D-1 and D-2;
- no L-1...L-11 LOST entry.

Each entry records tab, Home/raid/conditional state, section test ID, required
source field, mobile/desktop applicability, and the UX-2 omission rule where
one applies. The test fails if declared Vue `data-ui-surface` markers and the
manifest differ, so adding a marker without a reviewed manifest row fails.

The committed seed-101 fixture contains populated Home and in-raid states plus
deterministic KO, quiet-Hub, no-result, Diary-error and identity variants.
Playwright uses the real Vue components and mocked read-only transport at
390 px and 1280 px.

Guard checks:

- every tab and applicable manifest section is mounted, non-empty and has
  positive height;
- there is no horizontal overflow or hidden active panel;
- mobile Records shows `raidResult` and non-empty career totals;
- Home Condition is explicitly `Last raid`, historical and meter-free;
- Home presence comes from `hubResidents`, while in-raid presence is
  co-present callsigns only;
- nested Diary settlement bullets are list items rather than grid rows;
- UX-2-forbidden LOST/internal detail is not restored.

### Guard output

```text
390px:  5 passed
1280px: 5 passed
10 passed (41.2s)
```

## Verification

| Check | Result |
|---|---|
| Focused presentation server tests | 12/12 passed |
| Frozen gameplay fingerprints | 12/12 passed after the presentation-only fields were added to the authorized DTO exclusion list |
| Web unit tests | 91 passed, 9 expected skips, 0 failed |
| Playwright UI guard | 10/10 passed; 5 per width at 390 px and 1280 px |
| Production web build | Passed |
| Verifier unit tests | 9/9 passed |
| Full server suite | **806/806 passed**, 0 failed, 0 skipped, **18m32s** |
| `git diff --check` | Passed through both verifier whitespace checks |

The full changed-set verifier output was:

```text
Changed files: 41
PASS unstaged diff whitespace
PASS staged diff whitespace
PASS Copilot verifier tests
PASS server tests
PASS UI surface guard
PASS web production build
```

The verifier now runs the Playwright guard when `App.vue`, any Vue component
tab/surface, `ux3.ts`, `style.css`, the manifest/fixture/guard, or the
`RaidCoordinator`/actual presentation DTO-bearing Domain files change. CI
installs Chromium and runs the same guard after the normal web unit tests.

## Gameplay parity

Same machine, eight seeds, 24 simulated hours, all four nudge policies:

| | Bytes | SHA-256 |
|---|---:|---|
| Before | 53,575 | `7048D6B5E826FDB8C87160053913C902643F947A0A3A53F728BAB25A434BCB98` |
| After | 53,575 | `7048D6B5E826FDB8C87160053913C902643F947A0A3A53F728BAB25A434BCB98` |

`PARITY_BYTE_IDENTICAL=True`. All five narration compatibility fingerprints
remain covered by the passing full server suite.

## Deployed live checks

A read-only Production check used a fresh browser page at 390 px with cache
disabled and a hard reload.

- `/health` returned `environment: Production`;
- `/health.rulesVersion` was the expected
  `desperanza-bal-4-arm3-econ3b-v1`;
- `/api/auth/session` returned `anonymous`;
- the page exposed Microsoft sign-in only.

Therefore authenticated **Records**, **Home Condition after a real return**,
and the **Hub roster** could not be observed in this run. No login, account,
raid, duty, Signal, deployment or Production row was mutated, and no service
was restarted. Because Records blankness was not observed (the console was not
authenticated), there is no evidence for a stale-client-only failure and no
cache-busting/version-mismatch notice was built.

## Reviewer verdict

Final post-implementation `afk-invariant-reviewer`: **PASS WITH CAVEATS —
Low only**. All four remediation conditions were resolved: strict legacy-KO
fail-closed behavior, Home transport teardown on both projection ingress paths,
complete actual presentation-DTO verifier triggers, and a dedicated B-1
screenshot that visibly contains the corrected bullets. The only caveat is the
blocked authenticated Production inspection because the deployed session was
anonymous.

## Limitations and next action

- No commit, push, migration, deployment or service restart occurred.
- Authenticated deployed live checks remain blocked until the designer/operator
  completes sign-in in an authorized browser session.
- LOST items remain intentionally absent from the manifest and implementation.
- Next implementation slice should follow the audit's UI-FIX-2...UI-FIX-5
  ordering only after separate authorization. The next operational action for
  UI-FIX-1 is authenticated live verification after deployment.
