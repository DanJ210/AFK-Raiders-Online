# UI-FIX-4 - Records and settlement depth

## Status and authority

Implemented on the local `ui-fix-4` branch on 2026-12-14. The user explicitly
authorized the implementation and PR. No gameplay, API, persistence,
settlement, rules-version or balance decision was changed.

UI-FIX-4 restores the presentation gaps recorded as L-8, L-9 and D-3 in
[UI-AUDIT-1-report.md](UI-AUDIT-1-report.md). It does not restore UX-2 section
1.8 fields.

## Frozen behavior

- Rules version: `desperanza-bal-4-arm3-econ3b-v1`.
- Current S6-1 gameplay parity hash: unchanged.
- Ownership, extraction, knockout, Hidden Pocket, payout, Stash, Credits,
  settlement, RNG, scheduling and autonomous economy behavior are unchanged.
- No Handler action or item mutation control was added.

## Implemented scope

- Records now receives the full latest owner-private `lastReturnSummary`.
- The latest committed Diary settlement row receives the same summary only
  when its `raidId` matches the summary. Older journal rows retain their compact
  committed `raidResult`.
- Extraction and knockout settlement detail now shows:
  - committed outcome and Credits delta;
  - named knockout cause, including a robot attack or `The Courtesy Flash`;
  - lost Backpack value and the Hidden Pocket item saved;
  - payout kept in Stash, auto-sold count, overflow Credits, Stash value/count
    afterwards and Credits balance afterwards;
  - the full secured-item manifest;
  - top-item appraisal and AAR bullets without source, generated time or
    catalog provenance.
- Career Records show headline totals and per-danger raid, extraction,
  knockout and robot-defeat counts. Credits earned remains an explicitly
  career-wide total because the committed statistics do not allocate Credits
  earned by danger tier.
- The prior full statistics table and autonomous-economy aggregates sit behind
  a 44 px `More` control.
- The stale server-session/reset claim was removed.

## Validation

- `node --test web/tests/ux3.test.mjs`
- `node --test web/tests/*.test.mjs`: 102 passed, 9 expected skips, 0 failed.
- `npm --prefix web run build`: passed.
- `npm --prefix web run test:ui-surface`: 16/16 passed at 390 and 1280 px.
- `node tools/copilot/verify-change-set.mjs`: passed whitespace, UI surface
  guard and production build.
- Manifest: version 3, 80 entries, including F4-01 through F4-08.
- Playwright verified the extraction and knockout Records cards, their matching
  inline Diary details, expanded `More` stats, forbidden-field omission and no
  horizontal overflow.

Screenshots:

- [Extraction settlement, 390 px](screenshots/ui-fix-4/extraction-settlement-390.png)
- [Extraction settlement, 1280 px](screenshots/ui-fix-4/extraction-settlement-1280.png)
- [Knockout settlement, 390 px](screenshots/ui-fix-4/ko-settlement-390.png)
- [Knockout settlement, 1280 px](screenshots/ui-fix-4/ko-settlement-1280.png)

## Files

- UI: `web/src/App.vue`, `web/src/ux3.ts`,
  `web/src/components/HandlerCommsPanel.vue`,
  `web/src/components/RaidResultCard.vue`,
  `web/src/components/RecordsTab.vue`,
  `web/src/components/RaiderStatsPanel.vue`, `web/src/style.css`.
- Guard: `web/tests/fixtures/ui-surface-fixture.json`,
  `web/tests/ui-surface-manifest.json`, `web/tests/ui-surface.spec.ts`,
  `web/tests/ux3.test.mjs`.
- Handoff: this report, `README.md`, `docs/START-HERE.md` and
  `docs/IMPLEMENTATION_PROGRESS.md`.

## Limitations

- Full inline settlement depth is intentionally latest-settlement-only. The
  retained journal projection does not carry historical payout, appraisal or
  full-manifest data, and reconstructing it was not authorized.
- Credits earned cannot be shown per danger tier because no committed
  per-danger economy projection exists. The UI labels the value as career-wide.
- Trends and personal bests remain outside this slice because there is no
  approved durable history read model.
- No browser check against a live account was performed. The populated fixture
  is the authoritative presentation guard for this slice.
