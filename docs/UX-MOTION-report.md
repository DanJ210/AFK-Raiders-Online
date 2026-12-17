# UX-MOTION - Light animation pass

## Status

Implementation is on `ux-motion`, branched from merged `main` commit
`943372b0cbd807eb5bdeb195978328a20081e04b` after UI-FIX-5/PR #44.
The slice is presentation-only and creates an implementation PR only after
the verification evidence below passes.

## Frozen scope

- Rules version:
  `desperanza-bal-4-arm3-econ3b-v1`.
- Frozen S6-1 parity hash:
  `520134135BB01B42CA6597C3F106EC36FA7B467232033CD4A13AD671DA62EA74`.
- No server DTO, domain rule, event, pacing, narration, RNG, ownership,
  settlement, economy or Handler action changed.
- Motion replays accepted presentation state only. It never calculates damage,
  predicts extraction or derives deadline state from a browser clock.

## Implemented replay contract

| Surface | Committed trigger | Motion |
|---|---|---|
| Now raid rail | A newer accepted `NowView` phase | Marker moves between Deploy, Search and Extract; no visual percentage. |
| Extraction | A newer accepted `phase === "Extracting"` and progress | Strip turns amber and the remaining-width bar shrinks only between committed values. |
| Owner Condition | Owner `condition` decreases | Bar shake plus an absolutely positioned red ghost segment that fades for 1 s. |
| Shield | Accepted shield charge or condition decreases | Short crack flash on the visible shield bars. |
| Weapon | Accepted weapon condition decreases | One short notch tick at the new committed endpoint. |
| Shared robot | New robot round/HP or attack name | HP bar transitions to the committed endpoint and the shared attack label flashes. |
| Backpack | New item instance identity | Count pops; the same newly added identity glows only when `value >= 150`. |
| Courtesy Flash | New server `deadlineStage` | Bar tracks the committed stage; `Inbound` is red. |
| Knockout | New matching settled Knockout identity | Grey moment, then previous committed lost Backpack items strike through, then the Diary KO row enters. |
| Diary | New unique `sourceEventId` on an armed revision | One gentle 280 ms entry slide. |
| Fight receipt | Handler opens a committed receipt | Receipt area expands and its retained attack names flash. |

The Condition ghost and Knockout sequence are the approved duration exceptions.
All other animations are 240-360 ms.

## State and visibility guards

`web/src/motion.ts` contains pure comparison and committed-rail helpers. The
App-level motion revision advances only after a normal newer visible projection
has an existing initialized baseline:

- initial session, reconnect, SignalR reconnect, snapshot reset and private
  journal catch-up do not advance it;
- a hidden document accepts state but cannot arm motion;
- return from hidden state reconciles to the latest projection and snaps;
- inactive mobile panels receive `motionEnabled: false`, update their baseline
  and snap when revealed;
- duplicate polling values, older raid revisions and equal inventory mutations
  cannot replay;
- high-value loot glow compares actual item instance identity, not count or
  aggregate value;
- a collapsed in-field loadout and a filtered-out Diary entry cannot arm
  hidden detail motion;
- KO requires a newly settled matching raid identity and excludes the committed
  Pocket-saved instance from the temporary lost-item overlay.

`prefers-reduced-motion: reduce` removes transitions and animations, suppresses
the ghost/KO overlay, uses immediate receipt state and makes Gear/Records
navigation scroll static.

## Verification

Final focused verification:

- all web units: **111 passed, 9 expected skips**, 0 failures;
- production `npm run build`: passed;
- focused UX-MOTION Playwright at 390 px: **2/2 passed**;
- full Playwright UI surface guard: **28 passed, 2 expected 390/1280
  project skips**;
- `node tools\copilot\verify-change-set.mjs`: passed whitespace, UI guard and
  production web build;
- rules version remains aligned in server, Vue and README;
- motion tests used a successful mocked SignalR connection and reported no
  unexpected browser console errors;
- 390 px assertions found no horizontal overflow in the motion, expanded
  receipt, KO and reduced-motion states.

Negative coverage asserts:

- initial hydration does not animate;
- reconnect/snapshot reconciliation does not animate;
- hidden browser state and inactive panels snap;
- lower/equal motion revisions do not arm;
- accepted extraction actions are not treated as extraction;
- `Downed` is not treated as Knockout;
- duplicate source events and unchanged polling values do not replay.

## 390 px evidence

- Combined items 1-6 recording:
  [items-1-6-390.webm](screenshots/ux-motion/items-1-6-390.webm)
- Condition, shield, weapon, robot and Backpack:
  [items-1-4-390.png](screenshots/ux-motion/items-1-4-390.png)
- Courtesy Flash `Inbound`:
  [courtesy-flash-inbound-390.png](screenshots/ux-motion/courtesy-flash-inbound-390.png)
- Extraction:
  [extraction-390.png](screenshots/ux-motion/extraction-390.png)
- New Diary entry:
  [diary-entry-390.png](screenshots/ux-motion/diary-entry-390.png)
- Expanded fight receipt:
  [receipt-expanded-390.png](screenshots/ux-motion/receipt-expanded-390.png)
- Knockout order:
  [knockout-390.png](screenshots/ux-motion/knockout-390.png)
- Reduced motion:
  [reduced-motion-390.png](screenshots/ux-motion/reduced-motion-390.png)

## Performance

The development Vite + Playwright evidence run recorded three `longtask`
entries, with a maximum of **141 ms**, two above 100 ms and none above
200 ms. The measurement includes full-page screenshots and the fixture's
development rendering; no task exceeded 1 s. Motion uses opacity, transforms,
clip/positioned overlays and short width transitions, with no continuous
ambient animation or client simulation timer. Exact measurements are retained
in [performance-390.json](screenshots/ux-motion/performance-390.json).

## Limitations

- The rail is intentionally stepped by committed phase, not a continuous
  client-time countdown.
- KO item labels are replayed only when a preceding committed in-memory
  Backpack projection is available. An initial/reconnected Home Knockout state
  correctly snaps without reconstructing a lost-item animation.
- Historical fight receipts remain immutable; the motion never recomputes
  receipt facts from later raid state.
- Existing pre-recorded screenshots from prior slices were not promoted as
  UX-MOTION evidence; only the `docs/screenshots/ux-motion/` assets are used.

