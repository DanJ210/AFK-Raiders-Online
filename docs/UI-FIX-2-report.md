# UI-FIX-2 - Shared world and the raid deadline

Date: 2026-12-14
Rules version: `desperanza-bal-4-arm3-econ3b-v1` (unchanged in `RaidSimulation.RulesVersion`, `web/src/App.vue` and the README)
Branch: `agents/game-systems-alignment-review` (PR #35 branch)
Status: UI-FIX-2 implementation locally verified and committed on
`UI-FIX-2`; 2b phase 1 (parity drift and branch split) is complete and stopped
for `pr36-review` merge confirmation.

## Scope and authority

UI-FIX-2 is a presentation-only slice. It restores the shared-world surfaces
UX-3 dropped (UI-AUDIT-1 L-2, L-3, L-4) on top of FIX-1's moving Now strip and
COMBAT-ATTACK-1A receipts, and makes the raid deadline visible as a parody nuke.
The UX-2 section 1.8 amendment (new [section 1.8a](UX-2-information-design.md))
was designer-approved in the brief. Stage thresholds, line content and layout
are **experimental presentation**, not rules.

No gameplay rule, RNG draw, timing, ownership, settlement formula, economy
decision, Signal cost or Handler control changed, and no Handler economy control
was added. The original implementation and the 2b split now have local
commits on their own branches. Nothing was pushed, merged, deployed or
restarted by this stop.

The residual PR36-REVIEW corrections were moved to local branch `pr36-review`;
the UI branch's net diff against `main` no longer contains them.

## UI-FIX-2b phase 1 - parity drift and branch split

The read-only bisection ran from FIX-1b merge `bbbd0e7` to the then-current
`main` in two detached worktrees. The first bad commit is
`349a5c0a08b747c955b1a7e249d238b262ee63a3`
(`Implement fixed-equivalent robot attacks`).

The exact 8-seed/24-hour/four-policy report changed from the parent's
53,575-byte `7048D6B5E826FDB8C87160053913C902643F947A0A3A53F728BAB25A434BCB98`
to the child's 55,767-byte
`520134135BB01B42CA6597C3F106EC36FA7B467232033CD4A13AD671DA62EA74`. The
detailed JSON comparison found **86 changed leaves, all and only
`KnockOutCause` strings**: the generic `<robot> kinetic swipe` labels became the
selected fixed-equivalent attack names. No count, damage, health, round, KO,
reward, ownership, extraction, settlement, coin or timing value changed.

COMBAT-ATTACK-1A's report disclosed that owner-private KO causes would use the
selected attack name and that eight-hour gameplay hashes remained unchanged. It
did not disclose that the S6-1 parity-report hash changed or that the generic
KO-cause bucket split into attack-name buckets. The documented hash remains
unchanged pending the designer's approval; this report records the drift
without "fixing" it.

Branches at the stop:

| Branch | Base | Local commit | Diff from base |
|---|---|---|---|
| `pr36-review` | `main` `edc639a` | `4583d18` | 6 files, 34 insertions, 9 deletions; interrupted thread status, visible retained receipts, focused regressions and honest fingerprint/baseline updates |
| `UI-FIX-2` | `main` after split cleanup | `aa66c2e` plus the earlier UI-FIX-2 commit | UI-FIX-2 only; the PR36 status/filter hunks and temporary `Interrupted` -> `Completed` normalizer are absent |

Both branch verifiers passed after the split. The UI-only narration
fingerprints are recorded below. The `pr36-review` branch's full server/UI
verification also passed; Cautious seed 202 moved from its old EightHour hash
to `F534814C5116F99F164E63FBFBC68750F866FA8F0E05447BD18BA133093C2CCD`
because the projected thread is now truthfully `Interrupted`, not `Completed`.
That is a presentation/hash update owned by `pr36-review`, not a gameplay
change.

## Investigation: what happens to a Raider still deployed at `deadlineAt`?

Verdict: **it matches "cleared".** No GAMEPLAY proposal is needed to make the
nuke lore truthful; the caveats below are recorded as a separate proposal.

Constants: `DeadlineAt = StartsAt + 1320 s`
([RaidSimulation.cs](../server/AFKRaiders.Server/Domain/RaidSimulation.cs)
`DeadlineAt`, `RaidConditions.DeadlineSeconds`); admission closes after 300 s;
all of this runs only in the risk/reward world (`riskReward`).

At the deadline instant `ProcessWorldTime` runs:

```csharp
if (!deadlineResolved && at == DeadlineAt)
{
    deadlineResolved = true;
    foreach (var raider in OrderedRaiders().Where(r => r.Activity is not ("Extracted" or "KnockedOut")))
    {
        var wasDowned = raider.Activity == "Downed";   // added by UI-FIX-2 (presentation only)
        LeaveSearch(raider);
        raider.CauseOfDefeat = NarrationContent.Default.Format("simulation.world-deadline-expired-before-extraction");
        SetActivity(raider, "Downed", null, at, at);
        Emit(at, "DeadlineExpired", [raider.PlayerId], raider.CauseOfDefeat, location: raider.Location,
            authoredLine: wasDowned ? null : DeadlineBeatCatalog.Default.LandedLine(RaidId, raider.PlayerId));
    }
}
```

The Downed activity ends at `at`, so the second same-instant `Advance` pass runs
the existing Downed completion:

```csharp
else if (raider.Activity is "Downed")
{
    SetActivity(raider, "KnockedOut", null, null, at);
    ...
    // Only the Hidden Pocket item moves to raider.Extracted; every other Backpack item is marked Lost.
    raider.Backpack.Clear();
    raider.FieldSupplies.Clear();
```

Result: every Raider not Extracted/Knocked out is knocked out at the deadline;
the Backpack is cleared and only the Hidden Pocket item survives. Activity
completions at `at` run before `ProcessWorldTime`, so a boarding that finishes
exactly at the deadline extracts first.

Caveats (all existing behavior, unchanged):

- Raiders mid-boarding (`WaitingToDepart`) or `Extracting` that have not
  completed by `at` are also cleared.
- The panic-paddle/revive path is bypassed.
- A Raider that was **already Downed** when the deadline lands is also given a
  `DeadlineExpired` event and has its original `CauseOfDefeat` overwritten by the
  deadline text. That is a data/narration quirk, not a clearing difference.
  UI-FIX-2 only avoids telling that Raider the authored "you were still deployed"
  landing line; it does not change the overwrite.
- Raider "deadline urgency" (existing extraction margin) begins about 290 s
  before the deadline, so the Inbound stage (starts 180 s before) is later than
  the Raider's own urgency window.

### GAMEPLAY proposal (not implemented, design only)

Preserve an already-Downed Raider's original `CauseOfDefeat`, and skip
`DeadlineExpired` for Raiders that were already Downed. This changes
authoritative facts and the frozen gameplay hashes, so it is outside this slice
and needs a designer decision and a rules-version/fingerprint plan.

## Implemented behavior

### Server (presentation and projection only)

- [RaidConditions.cs](../server/AFKRaiders.Server/Domain/RaidConditions.cs): the
  deadline stage table and `DeadlineStageStartingAt`/bar helpers.

  | Stage | Words | Starts at (of 1,320 s) |
  |---:|---|---|
  | 0 | Sky clear | raid start |
  | 1 | Siren testing | 720 s |
  | 2 | Warheads warming | 990 s |
  | 3 | Inbound | 1,140 s, until the deadline |

  All stage starts are multiples of the existing 30 s decision tick, so no new
  scheduling or snapshot field is needed. The bar is
  `floor(elapsed * 20 / 1320) * 5`, i.e. 5% steps.
- `ProcessDeadlineStage` emits one `DeadlineStage` journal event per deployed
  Raider per stage crossing (stages 1-3), skipping Extracted, Knocked-out and
  Downed Raiders. A same-instant guard prevents a repeat on the second pass.
  Inbound uses the Fast pacing lane; siren and warming use Normal
  ([DiaryEventRouting.cs](../server/AFKRaiders.Server/Domain/DiaryEventRouting.cs),
  [DiaryPacingState.cs](../server/AFKRaiders.Server/Domain/DiaryPacingState.cs)).
- [DeadlineBeatCatalog.cs](../server/AFKRaiders.Server/Domain/DeadlineBeatCatalog.cs)
  and [deadline-beat-catalog.json](../server/AFKRaiders.Server/Content/deadline-beat-catalog.json)
  (content version `desperanza-deadline-beats-ui-fix-2-v1`): 8 first-person
  lines per stage, 4 extra "someone else is at the Extraction Platform" lines per
  stage (used only when another active Raider really is at the platform), and 10
  landing lines for a Raider the deadline clears while still deployed. A.R.C.
  deadpan, VOICE_GUIDE rules (no digits, no banned words, no real-game terms, raw
  `ARC` never used, 1-25 words). Selection is stateless from the raid and Raider
  IDs, so it does not touch narration memory, RNG or snapshots.
- [PresentationViews.cs](../server/AFKRaiders.Server/Domain/PresentationViews.cs)
  and [RaidCoordinator.cs](../server/AFKRaiders.Server/Domain/RaidCoordinator.cs):
  new `deadlineStage` (stage, label, bar percent) and `robot.attackName`
  projection fields. `deadlineAt`, `exposure`, `rawDamage` and the other
  Production-hidden fields remain hidden (`ProductionHiddenJsonFields`).
- The beat lines say "Extraction Platform" or "the exit" rather than "lift",
  because the vehicle varies (train or service elevator). See open decisions.

### Web

- [SharedWorldCard.vue](../web/src/components/SharedWorldCard.vue): the
  responsive **Around me** card on the Raider tab:
  - Raiders in the world: callsign, location, plain-words activity; a
    traveling Raider appears under **On the way**, never at the origin;
  - per-location occupancy as a simple list (no map);
  - opportunities: title, plain status, participants (callsigns);
  - the current robot: name, attack name, a bar labelled **Condition** with a
    plain word, participants; no HP, raw damage, round timing or IDs;
  - hazard warnings as words only (where, "hazardous soon"), never numbers;
  - raid deadline: stage words, bar and one deadpan caption. Bars carry
    `aria-valuenow` and `aria-valuetext` (the stage label).
- [NowStrip.vue](../web/src/components/NowStrip.vue): a compact version during
  raids: "With me" callsigns, a deployed count, a hazard line, and the deadline
  stage word with its bar.
- Gating (`App.vue`): the card renders only for a live raid, never at Home, never
  from a stale or Completed projection. Home keeps the `hubResidents` roster and
  its empty state (L-2 at Home). Other players come from the sanitized
  `nearby:N` ids and are always shown by callsign.
- Hazard and deadline helper copy lives in [ux3.ts](../web/src/ux3.ts);
  captions are word-only: "A.R.C. has scheduled a sky. It is currently clear.",
  "A.R.C. is testing the siren. Nobody has been told what for.", "A.R.C. says the
  warheads are warming and the exit is still open.", "A.R.C. says everything
  still deployed is about to be cleared."
- The existing **Activities** panel still renders raw `opportunity.status` and
  numeric robot text. It is a pre-existing surface and was left unchanged; its
  numbers are not part of Around me.

### Nuke lore (B2)

The raid end timer is an incoming nuke that clears everything still deployed.
The designer-owned name is still `[DESIGNER PICK]`. No placeholder is rendered:
tests assert the string never reaches player text. The words "nuke" and "lift"
are not used in player copy. Candidates (UX-2 section 1.8a): *Final Notice*,
*The Closing Bell*, *Scheduled Sky Audit*, *The Courtesy Flash*, *Termination of
Tenancy*.

## Screenshots

Files are in [docs/screenshots/ui-fix-2](screenshots/ui-fix-2/) at 390 px and
1280 px. `-raider` is the Raider tab (Around me card), `-now` is the Now strip.

| State | 390 px | 1280 px |
|---|---|---|
| Solo raid (Sky clear) | [raider](screenshots/ui-fix-2/raid-solo-raider-390.png), [now](screenshots/ui-fix-2/raid-solo-now-390.png) | [raider](screenshots/ui-fix-2/raid-solo-raider-1280.png), [now](screenshots/ui-fix-2/raid-solo-now-1280.png) |
| Two-Raider shared raid | [raider](screenshots/ui-fix-2/raid-shared-raider-390.png), [now](screenshots/ui-fix-2/raid-shared-now-390.png) | [raider](screenshots/ui-fix-2/raid-shared-raider-1280.png), [now](screenshots/ui-fix-2/raid-shared-now-1280.png) |
| Robot fight mid-Condition | [raider](screenshots/ui-fix-2/raid-robot-raider-390.png), [now](screenshots/ui-fix-2/raid-robot-now-390.png) | [raider](screenshots/ui-fix-2/raid-robot-raider-1280.png), [now](screenshots/ui-fix-2/raid-robot-now-1280.png) |
| Stage 1 - Siren testing | [raider](screenshots/ui-fix-2/raid-stage-1-raider-390.png), [now](screenshots/ui-fix-2/raid-stage-1-now-390.png) | [raider](screenshots/ui-fix-2/raid-stage-1-raider-1280.png), [now](screenshots/ui-fix-2/raid-stage-1-now-1280.png) |
| Stage 2 - Warheads warming | [raider](screenshots/ui-fix-2/raid-stage-2-raider-390.png), [now](screenshots/ui-fix-2/raid-stage-2-now-390.png) | [raider](screenshots/ui-fix-2/raid-stage-2-raider-1280.png), [now](screenshots/ui-fix-2/raid-stage-2-now-1280.png) |
| Stage 3 - Inbound | [raider](screenshots/ui-fix-2/raid-stage-3-raider-390.png), [now](screenshots/ui-fix-2/raid-stage-3-now-390.png) | [raider](screenshots/ui-fix-2/raid-stage-3-raider-1280.png), [now](screenshots/ui-fix-2/raid-stage-3-now-1280.png) |
| Home after a raid | [raider](screenshots/ui-fix-2/home-after-raid-raider-390.png) | [raider](screenshots/ui-fix-2/home-after-raid-raider-1280.png) |

Stage 0 ("Sky clear") is the default state shown by the solo, shared and robot
captures. The shared capture includes a Raider on the way (`Mara "Passing
Through" Bell`) and long quoted callsigns that wrap without overflow. The
"Request failed (502/503)" banner in the images is the fixture's intentionally
unavailable transport, not a defect.

## UI surface manifest and guard

[ui-surface-manifest.json](../web/tests/ui-surface-manifest.json) is now
**version 2 with 72 entries** (UI-FIX-1's version 1 had 64). Eight entries were
added:

| ID | Surface |
|---|---|
| F2-01 | `raider-around-me` card |
| F2-02 | `around-roster` |
| F2-03 | `around-places` occupancy |
| F2-04 | `around-opportunities` |
| F2-05 | `around-robot` |
| F2-06 | `around-hazards` |
| F2-07 | `around-deadline` |
| F2-08 | `now-around-me` (compact Now strip, global, raid state) |

The guard still fails when the rendered `data-ui-surface` markers and the
manifest differ. The seed-101 fixture gained a two-Raider raid with a traveling
Raider, a robot mid-fight and per-stage variants. One fixture value was
corrected: an opportunity status of the non-real `Open` is now `Searching`.
The spec's `assertWordsOnly` forbids `HP`, the placeholder name, `nuke`, raw
IDs (`fixture-`, `nearby:`), the words seconds/minutes, clock formats, `damage`
and `odds` in Around me text; the `ux3` unit tests additionally forbid digits and
`Raider is` in deadline copy. The guard also checks M5 (traveling Raider under
"On the way") and H3 (no stale raid players at Home) at 390 px and 1280 px.

## Verification

| Check | Result |
|---|---|
| `DeadlineStageTests` | 28 test cases passed (14 facts plus two theories with 14 data rows), including the Downed-at-deadline regression (mutation-checked: removing the `wasDowned` guard fails it) and non-vacuous Handler Diary coverage |
| Narration compatibility (5 arm fingerprints) | passed with the new values below |
| `DiaryVarietyTests` frozen EightHour gameplay hashes (12) and replay (3) | passed inside the full verifier run; hashes unchanged |
| Web unit tests (`ux3`) | 16/16 passed |
| Playwright UI guard | **14/14 passed** (7 per width at 390 px and 1280 px) |
| Production web build | passed |
| Gameplay parity (8 seeds, 24 h, all four nudge policies) | byte-identical |
| Full changed-set verifier (`node tools\copilot\verify-change-set.mjs`, 54 changed files, 2026-12-13, about 44 min wall time including the full Debug server suite) | **PASS** for unstaged and staged diff whitespace, full server tests (includes the 12 frozen EightHour hashes, replay and the five compatibility fingerprints), UI surface guard and web production build. The verifier prints pass/fail only, not per-test counts. |

### Gameplay parity

Same machine, `AFK_S61_SEEDS=8`, `AFK_S61_HOURS=24`, `WriteS61ParityReportWhenRequested`:

| | Bytes | SHA-256 |
|---|---:|---|
| Before UI-FIX-2 (then-HEAD plus the PR36 review tree) | 55,767 | `520134135BB01B42CA6597C3F106EC36FA7B467232033CD4A13AD671DA62EA74` |
| After | 55,767 | `520134135BB01B42CA6597C3F106EC36FA7B467232033CD4A13AD671DA62EA74` |

`PARITY_BYTE_IDENTICAL=True`. The `7048D6B5…CB98` / 53,575-byte value recorded by
FIX-1/UI-FIX-1 was already stale at the start of this slice: a HEAD-only run on
this machine produced the 55,767-byte value above, so the baseline here is the
same-machine pair, not the older documented one.

### Narration fingerprints (en-US, inside `FingerprintCulture`)

The five compatibility fingerprints changed, as expected, because `DeadlineStage`
events and the authored landing line add journal events and shift later
`raid:{id}:{sequence}` ids. They are updated in
[NarrationCompatibilityTests.cs](../tests/AFKRaiders.Server.Tests/NarrationCompatibilityTests.cs).

| Arm | Old | New |
|---|---|---|
| Arm3Baseline | `4FE38B3203DFC376FAF16E9D9B1375EF15FFAC8CB2F2C2A183B921F30B9CAA12` | `5035D95189C7B00B655C83FBB17997310BC2D6FFAD61E7B89B2DBB4B4E8287B7` |
| Arm4A | `7BFC42FC431AEA68BFDE100787C0B0B206752BC9921C96D2A96F9A12ECCE984C` | `0B00ABA51434999BF478CC3F4A7CD38C2AF918BE728DAECE722DA2B090FC01DF` |
| Arm4B | `E1B31099DC7D9A86C63EEA35F12A9918699B79D7D4D638E892E96A8F50139BD2` | `40BD6A6686874B00FE5201351396B07DC58991DE1A83C84EA46F71D5540D317D` |
| Arm5 | `3B98F86E86F2EEF172B2DFE3A5DF3065BA0404F6C1C0FA5C8A159E5444B001BF` | `BC491C46633792A995997CA384EC7A5568DAF02EEB7AEDCDBD1511A0ED1A35AD` |
| Arm4BPlusArm5Measurement | `33C2C06842BC7EC3562B1E11624AD077AF024A2BFB26D62CEBB8322E3B793543` | `DCA55BD3A949FC50D967CA8256BE6F8B9F43167A5B4FD500CBAFC3151D33E25D` |

### Frozen EightHour gameplay hashes and the normalization

The 12 `EightHourGameplayOutcomesMatchPreSliceBaseline` hashes are **unchanged
and were not regenerated**. Their input JSON includes the full journal and raid
events, so the new beats would otherwise shift sequence numbers and source ids.
`DiaryVarietyTests.AuthoritativeJson` gained an opt-in
`normalizeLaterPresentation` flag, used only by that test, which:

1. drops `DeadlineStage` journal events and their raid-event twins;
2. closes the resulting sequence/`SourceEventId` gaps;
3. removes the new presentation-only keys (`DeadlineStage`, `AttackName`);

The UI-FIX-2 branch no longer maps `Interrupted` to `Completed`. That temporary
mapping was needed only while the PR36 change was mixed into the same tree.
PR36 owns its honest fingerprint/hash update on `pr36-review`.

`OrderedCommittedStreamReplaysExactlyIncludingSharedEvents` (seeds 101/202) now
asserts `Text == FactsText + "\nRaider: " + line` for the authored stage and
landing events (line from the catalog pool) instead of recomputing a Comms line,
because authored lines are stateless and do not advance narration memory.

## Reviewer verdicts

`afk-invariant-reviewer` (read-only, code-reading review):

- **Preflight: Proceed with changes.** Conditions adopted: Home keeps the
  `hubResidents` roster and gets no Around me card (H3), a traveling Raider is
  shown on the way, never at the origin (M5), the robot bar is labelled
  Condition and never shows HP (L1), deadline copy never carries seconds, and no
  nuke name is rendered (B2).
- **Final: Proceed with changes.** No blockers or highs. Findings and
  disposition:
  - Medium - the 5% bar gives about 66 s elapsed-time resolution, finer than
    "within a stage" (B3): amended in UX-2 section 1.8a; coarsening is a
    designer decision (below).
  - Medium - an already-Downed Raider got the authored "still deployed" landing
    line: fixed (`wasDowned` guard) and regression-tested.
  - Low - authored lines bypass the aside pool, so default-off
    `DeadlineExpired`/`VOICE1-DeadlineExpired` asides are dead content for that
    event: reported below.
  - Low - Normal-tier siren/warming beats may be dropped by pacing: reported;
    Inbound uses Fast.
  - Low - shared-exit wording over-claimed ("too"): removed.
  - Low - `aria-valuenow` alone on deadline bars: `aria-valuetext` with the
    stage label added.
  - Low - existing, out of scope: `hazardWarnings[].resolvesAt` and
    `robotAttackRawDamage` are not in `ProductionHiddenJsonFields`; the client
    ignores both. Follow-up.
  - Low - the Handler Diary test passed vacuously when no beat existed: it now
    requires at least one `DeadlineStage` entry over a two-hour run (an
    eight-hour debug run showed 11 stage beats and no landing, because the
    Cautious Raider extracted first); the landing is covered at simulation
    level.

The post-review fixes were verified by the tests above, not by a second
reviewer pass.

## Branch split

The residual PR36-REVIEW source and test hunks are no longer part of the
UI-FIX-2 net diff. `pr36-review` contains those corrections and the associated
honest baseline updates; `UI-FIX-2` contains the Around me/deadline work only.
Neither branch has been pushed during this stop.

## Open designer decisions and limitations

1. **Nuke name** is still `[DESIGNER PICK]`; nothing renders it.
2. **Bar granularity:** keep 5% steps (about 66 s resolution), or coarsen to
   stage boundaries or 25% steps. Presentation only.
3. **Replaced approved asides:** the authored landing line bypasses the
   default-off `DeadlineExpired`/`VOICE1-DeadlineExpired` pool asides, which are
   dead content for that event. Keep both paths or retire the pool entries.
4. **Already-Downed Raider at the deadline:** the GAMEPLAY proposal above.
5. **"Extraction Platform" vs "lift":** beats avoid "lift" because the vehicle
   varies; a designer may want vehicle-specific wording.
6. **Accessibility:** `aria-valuetext` carries the stage label; review whether
   `aria-valuenow` percent should remain.
7. Authored beats are original content (no legacy import), so no source
   revision is recorded; lines are experimental until reviewed line by line.
8. Not covered by a surface spec: an owner KO / Extracted state of Around me,
   and the existing Activities panel numerics (pre-existing).
9. Pacing may drop Normal-tier siren/warming beats in busy Diaries; Inbound is
   Fast and always delivered.
10. No live-service or authenticated-session check was run; the browser checks
    use the mocked, read-only fixture transport. Multiplayer was verified by the
    deterministic two-Raider simulation tests and the two-Raider fixture, not
    two live browser sessions.

## Next action

Stop for review of local branch `pr36-review`. Open and merge that branch
first. After the merge is confirmed, rebase `UI-FIX-2` onto `main` and resume
the remaining 2b rulings. No push, merge, deployment or restart has been
performed by this task.
