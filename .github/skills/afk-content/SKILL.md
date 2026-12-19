---
name: afk-content
description: Add a bounded set of effect-free AFK Raiders staged activities from context, theme, and count input. Use for authoring or extending activity JSON while keeping server code, effects, timing, rules, and runtime contracts unchanged.
---

Use this skill only when the user supplies, or the task can safely derive, all
three inputs:

- `context`: currently one supported activity context; content-kit authoring
  is limited to `HUB`;
- `theme`: the physical setting, joke target or requested activity names;
- `count`: the exact number of new activities to add.

Before writing, read:

1. `docs/CONTENT_AUTHORING.md`;
2. the current bundled activity catalog at
   `server/AFKRaiders.Server/Content/Activities/hub/hub-arc-paperwork.json`;
3. the activity schema and linter contract;
4. `docs/lore/content-guidelines/LEGAL_GUARDRAILS.md`,
   `docs/lore/content-guidelines/TONE_VOICE.md`, and relevant Desperanza/canon
   pages.

If the theme reuses the original AFK Raiders sibling for intake, inspect only
the relevant `src/content` paths at the current pinned revision and derive broad
concepts only. Do not copy legacy prose, weights, conditions, effects or
balance.

## Output boundary

Output only activity JSON catalog content. The skill may add or update JSON
files under
`server/AFKRaiders.Server/Content/Activities/`; it must not edit server C#,
schema, test code, frontend, timing or selection implementation, Handler
actions, rules, ledger, ownership or persistence. It may fill the existing
`eligibility` JSON fields only with approved schema values.

For the current runtime, add the requested definitions to the existing bundled
Hub catalog rather than creating an unbundled standalone JSON file. Never
claim a standalone lint-pass file is live when the loader does not load it.

Never add effects. Every stage has `"effects": []`; completion uses
`"transitionPolicy": "presentation-only-complete"`; Hub `raid-admission`
interruption uses `"none"`. Use the existing `"current-activity"` server-owned
deadline only.

## Authoring procedure

1. Parse `context`, `theme` and `count`. Stop if `context` is not `HUB`, count
   is not a positive integer, or a theme requires new canon, a new Hub place,
   an effect, a claim about a committed trade/repair/heal/item, or a runtime
   decision.
2. Choose among only the existing live-selectable Hub place IDs:
   `medbay`, `coupon-barons`, `gear-weirdos`,
   `handler-certification-office`, `rumor-board`, `gate-queue`.
3. Preserve the catalog's `schemaVersion` and shared `contentVersion` until the
   implementing slice explicitly calls for an intentional catalog version
   bump. Do not change gameplay rules version.
4. Add exactly `count` activity objects. Give every activity, stage and line a
   globally unique lowercase ID. Reuse families deliberately but never reuse
   normalized line text.
5. Use 1-3 stages, contiguous 0-1000 spans and at least five distinct lines per
   stage, completion and interruption pool. Existing special eight-line quotas
   still apply to their named starter activities.
6. Write first-person, 8-180 character, 1-2 sentence lines of no more than 25
   words. Keep captions within 52 characters and the 390px estimate. Use
   `A.R.C.` never raw `ARC`.
7. Keep each sentence factual for a display-only visit: no invented treatment,
   repair, purchase, sale, ownership transfer, item gain, Credit change,
   Condition change, Handler action, travel or raid outcome.
8. Keep the existing fallback for an exact context. Mark new alternatives
   `isFallback: false` unless the task explicitly introduces a new approved
   context with no fallback. Never add an always-eligible normal candidate
   beside an existing fallback. For current Hub content, constrain the new
   activity with one or more routed `traits` and keep
   `"gearNeeds": ["any"]`; leave at least one trait that reaches the same Hub
   place eligible for the fallback. Current Hub requests do not supply
   Condition, Credits or deadline-stage values, and a specific gear need can
   make an activity permanently ineligible. Those filters require a separate
   runtime change, not a content-only addition. A rotation change also needs
   separate approval.

   Use only a real coordinator route for the selected Hub place:

   | Hub place | Traits with a current route |
   | --- | --- |
   | `handler-certification-office` | Any trait through `Settling` coverage |
   | `gear-weirdos` | `Gadgeteer` through `Trader` or `GearUpkeep`; `Brawler` through `GearUpkeep` |
   | `coupon-barons` | `Hoarder` through `Trader` |
   | `medbay` | A trait that reaches the conditional `Rest` candidate |
   | `rumor-board` | Any trait through `HatchBoard` |
   | `gate-queue` | Any trait in the duty gate wait |

   The route table identifies possible trait delivery, not a guaranteed visit;
   the enclosing coordinator test must prove the requested new and existing
   fallback selections.
9. Run the content linter:

   ```powershell
   node tools\validate-activity-content.mjs
   ```

   Fix JSON/schema/content errors until the linter passes. Do not weaken the
   linter or schema to accommodate a draft.
10. Hand off the following updates to the enclosing `/afk-slice` or
    implementation agent after any bundled catalog addition:
    - the expected bundled activity count;
    - the pinned Hub narration fingerprint;
    - focused selection tests proving the existing fallback and each new
      non-fallback remain reachable without forcing `StageId`;
    - the final verifier run.
    Those are coordinated server-test expectations, not JSON linter errors,
    and the content skill must not edit them.
11. Report the exact activity IDs, file path, effect boundary, linter result,
    intentional narration fingerprint change and the required enclosing-slice
    handoff. Do not claim runtime behavior beyond the contexts the bundled
    catalog actually serves.

## Stop conditions

Stop instead of guessing if implementation would require:

- a new Hub place, context, stage deadline, stage rule or selection behavior;
- any effect, item, Currency, Condition, stock, repair, heal, Signal or
  ownership change;
- a copy claim unsupported by the authoritative wrapped visit;
- loader/schema/server/test/frontend code;
- a rules-version, S6-1 parity or gameplay change.
