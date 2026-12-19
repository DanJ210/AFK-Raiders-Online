# ACTIVITY-1b report - display-only Hub activities

Status: implementation on `activity-1b`, verification recorded for the final
changed set below.

## Scope and authority

ACTIVITY-1b implements the approved display-only Hub sections of
[ACTIVITY-1-plan.md](ACTIVITY-1-plan.md#5-presentation-plan) and
[the starter Hub content](ACTIVITY-1-plan.md#6-starter-hub-content). It is an
adapter around existing `RaidCoordinator` Hub deadlines, not a second timer.

The six enabled Hub presentations are:

- Patching up at the Hub Medbay;
- Haggling at Coupon Barons;
- Tinkering at Gear Weirdos;
- A.R.C. paperwork queue;
- Reading the rumor board;
- Waiting in the gate queue.

`Activities:GameplayEffectsEnabled` remains `false`. No definition contains an
effect. The selector is enabled in the server configuration but is called only
for Hub presentation; RAID, EXTRACTING and KNOCKED_OUT selection are not wired.

## Frozen parity

- Rules version unchanged: `desperanza-bal-4-arm3-econ3b-v1`.
- S6-1 parity unchanged:
  `520134135BB01B42CA6597C3F106EC36FA7B467232033CD4A13AD671DA62EA74`.
- Home interval, 30-second admission pulse, Ready Up, preparation decisions,
  trader stock, ownership, Canteen charging, ledger commits and rollback all
  retain their existing paths.
- No item, Credit, Condition, durability, repair, purchase, heal, stock,
  extraction or KO mutation was added.

## Runtime implementation

`StartHubActivity` and `StartHubCoverageThread` retain the existing choice,
duration, service charge and deadline. They attach a deterministic staged
definition for the matching Medbay, trader, Gear Weirdos, paperwork, rumor or
gate context. `ActivitySelector` uses presentation-only SHA-256 keys.

The durable Hub thread captures:

- content version and activity definition identity;
- every selected stage line, family and caption;
- completion and raid-admission interruption lines.

That state is included in transactional and durable snapshots. Polling and a
mid-activity restart therefore project the same run and stage without
reselecting. Progress is derived from the existing start/end deadline and
floor-quantized to 5%; the Vue client receives a committed value and never
advances it from its local clock.

## Now and Diary

`Now.activity` is owner-safe and contains only the header, stage caption,
context label, 5%-step progress, stage index/count and accepted start/end
times. The UI order is:

1. `Now`;
2. activity header;
3. changing stage caption;
4. 5%-step bar;
5. plain elapsed/remaining copy.

`ActivityStarted`, `ActivityCompleted` and `ActivityInterrupted` are immediate
Hub Diary rows. Stage-caption changes are not journaled. While a staged run is
active, `MaybeQuietCap` yields; start and final ownership clear stale quiet
deadlines, and the next legacy filler resumes from the final visible line.
Material Hub receipts remain separate. A two-minute observed Hub interruption
fixture is bounded to the start and final rows, with no per-caption or
quiet-cap row.
PR review fixes also seed the 360-600 second post-activity filler gap, finalize
expired staged threads on the next pulse when admission is blocked, and keep
minute Hub commits thread-only during staged runs even when Diary pacing is
disabled. A 30-second gate renewal remains a legacy coverage thread instead of
flooding staged lifecycle rows, and line/family recency is persisted across
runs and restarts.

## Content and provenance

The catalog is original, first-person, deadpan AFK Raiders writing, with
`A.R.C.` punctuation, no effect declaration and the approved per-stage line
minimums. The authoring pass consulted the read-only AFK-original
`hub_events.json`, `prep_events.json` and `knocked_out_events.json` at sibling
revision `f62d088a41da951a1fbe9ed7215d2957a933ce50` for broad concepts only.
No line, weight, condition, effect, timer or balance value was imported.
The copied legal/tone lore and the Desperanza/Coupon Barons/Gear Weirdos canon
were used for distinct online writing.

Hub activity narration fingerprint:

- old catalog: `388DCA501CC3BD3EE77EDFF71362110BC3FB8879D1D69C3123B91DF2165993ED`;
- new catalog: `64AB90291E3A1814116B8413C66A5E0588876AD37F063CB13D4FF8668881DDBE`.

This change is intentional: it expands the feature-off paperwork sample into
the six approved runtime Hub presentations. The frozen raid narration
compatibility baselines and S6-1 gameplay hash are separate and remain
unchanged.

## Verification

Focused checks:

- activity content and selector: 37/37;
- staged Hub projection, Diary cadence and restart: focused checks passed;
- Diary pacing class: 61/61;
- Vue/TypeScript production build passed;
- Playwright UI surface suite: 30 passed, with the two existing 1280-only
  motion skips.

Full/release checks:

- Full `AFKRaiders.Server.Tests`: **947/947 passed** after PR-review fixes.
- The repository's final changed-set release gate is part of PR preparation.

The Playwright fixture verifies short and long headers/captions, 0/50/95%
progress, normal and reduced-motion-compatible rendering, expanded/collapsed
Now help, no IDs in DOM text, unchanged Diary count on a caption revision and
no progress change from local countdown time alone. Screenshots are captured
under ignored `web/test-results/ui-evidence/activity-1b/` for PR attachment.

## Limitations and next action

This slice has no RAID, extraction, tube, Medical Wing or gameplay-effect
runtime. The Medical Wing/Revive decisions remain in the separately gated
ACTIVITY-KO lane. Scheduled 6-10 minute filler lines are not added for 1b;
the approved bounded scope here is start/final Diary ownership plus silence
yield, with material receipts unchanged.

Next action: finish Full/verifier evidence, attach the 390/1280 captures to the
PR, and stop at review.
