# UI-FIX-3 - Gear detail, trader and Appraise

## Status and authority

Implemented on the `ui-fix-3` branch on 2026-12-14 and originally merged through
PR #41. The user explicitly authorized implementation and PR creation. The
post-review correction on the branch keeps the preparation-thought mapping
grammar-only and publishes as a follow-up PR. The scope restores L-5, L-6, L-7
and D-4 from [UI-AUDIT-1-report.md](UI-AUDIT-1-report.md).

## Frozen behavior

- Rules version: `desperanza-bal-4-arm3-econ3b-v1`.
- No gameplay, RNG, trader stock allocation, autonomous economy, ownership,
  settlement or persistence mutation changed.
- No Handler buy, sell, equip, repair or staging control was added.
- The S6-1 gameplay parity hash remains unchanged.
- Appraise uses the existing authenticated, CSRF-protected endpoint and sends
  only the catalog ID of an item already visible in the owner's Stash/Backpack.
  The server now rejects a catalog ID that is not in that owner's current Stash
  or active Backpack.

## Implemented scope

### Gear detail

- Equipped/owned weapons show rarity, a qualitative and numeric damage range,
  and durability as a bar plus `current / maximum` or live percent.
- Shields show name, tier, qualitative mitigation, condition, and live in-raid
  charge. Home explicitly says charge refills on admission because there is no
  authoritative current Home charge.
- Owned Medical and ShieldRecharger supplies are separate from the committed
  `Taking into the next raid` count.

### Trader and preparation

- The Home Gear tab shows a read-only Temptrest card with cycle, category,
  price and finite/free/out-of-stock state.
- The card explicitly states that the Raider buys autonomously; it has no
  transaction controls.
- The latest two-to-four committed preparation decisions are rendered through
  a bounded first-person presentation mapping. The mapping changes grammar
  only; it never adds an item, amount or decision not present in the committed
  event. Technical liquidation receipts retain their committed item and
  proceeds while omitting Condition, stock, balance and other hidden details.
- Unsupported future decision text is preserved verbatim rather than replaced
  with client-authored assumptions.

### Appraise

- Stash rows and Backpack rows expose Appraise.
- Rapid duplicate requests are blocked while one appraisal is pending.
- Stale responses and session changes are ignored.
- The result shows the item name and appraisal only. Source, generated time,
  catalog ID and technical classification remain hidden.
- Errors clear stale success output and render explicitly.
- A Home/raid or inventory-context change invalidates pending and completed
  appraisals, and late responses cannot repopulate a different view.

## Privacy and omissions

No UX-2 section 1.8 field is rendered. Catalog and instance IDs are used only as
internal keys/request values. Damage multipliers, raw shield formulas,
mitigation permille, reserve scoring, raw event kinds, timestamps and AI/source
provenance are omitted.

## Validation

- `node --test web/tests/ux3.test.mjs web/tests/rarity.test.mjs`: 23 passed.
- `node --test web/tests/*.test.mjs`: 105 passed, 9 expected skips.
- Focused server Appraise ownership and presentation tests: 18 passed.
- `npm --prefix web run build`: passed.
- `npm --prefix web run test:ui-surface`: 20/20 combined UI-FIX-3/UI-FIX-4
  cases passed at 390 and 1280 px.
- `node tools/copilot/verify-change-set.mjs`: Full server tier, S6-1 parity,
  UI guard and production build passed.
- Manifest version 3 with 78 entries, including F3-01 through F3-06.
- Playwright verified Home and raid Gear, trader stock, preparation voice,
  Stash and Backpack Appraise, forbidden-field omission and no horizontal
  overflow. The corrected screenshots include purchase, overflow liquidation,
  unavailable stock and ready-state thoughts; assertions reject raw catalog
  value and owned-stock receipt fields.

Screenshots:

- [Gear at Home, 390 px](screenshots/ui-fix-3/gear-home-390.png)
- [Gear at Home, 1280 px](screenshots/ui-fix-3/gear-home-1280.png)
- [Gear in a raid, 390 px](screenshots/ui-fix-3/gear-raid-390.png)
- [Gear in a raid, 1280 px](screenshots/ui-fix-3/gear-raid-1280.png)
- [Temptrest trader, 390 px](screenshots/ui-fix-3/trader-390.png)
- [Temptrest trader, 1280 px](screenshots/ui-fix-3/trader-1280.png)
- [Appraise result, 390 px](screenshots/ui-fix-3/appraise-result-390.png)
- [Appraise result, 1280 px](screenshots/ui-fix-3/appraise-result-1280.png)

## Limitations

- The existing Appraise endpoint is repeatable and not command-deduplicated;
  this slice prevents rapid client duplicates but does not claim exactly-once
  appraisal journal events.
- Existing preparation fact rows are grammatically mapped in the client rather
  than changing the handler projection. Unsupported source text remains
  unchanged until an explicit mapping is added. No server parity hash changed.
- Home does not show a charge bar because no authoritative persistent Home
  charge exists; live charge remains in-raid-only.

## Files

- Client: `web/src/App.vue`, `web/src/ux3.ts`,
  `web/src/components/GearTab.vue`, `web/src/style.css`.
- Tests/guard: `web/tests/armament.test.mjs`,
  `web/tests/fixtures/ui-surface-fixture.json`,
  `web/tests/ui-surface-manifest.json`, `web/tests/ui-surface.spec.ts`,
  `web/tests/ux3.test.mjs`.
- Handoff: this report, README, START-HERE and implementation progress.
