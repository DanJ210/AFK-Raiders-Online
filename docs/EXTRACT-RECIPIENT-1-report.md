# EXTRACT-RECIPIENT-1 - exact extraction-platform recipients

Status: implemented, review-remediated and verified locally on 2026-12-17;
PR #59 is open for final merge review.
Branch: `extract-recipient-1`.
Rules version: `desperanza-bal-4-arm3-econ3b-v1` (unchanged).

## Scope and frozen behavior

The slice corrects extraction narration and projections so a shared
extraction recipient must be in the same live world, at the exact
`Extraction Platform` location, and committed to the active call/boarding
interval. A Raider merely present in the world, at another location, or at the
platform outside the interval is excluded.

No extraction constants, arrival/boarding deadlines, route/travel timing,
handler actions, settlement, KO/hidden-pocket/stash behavior, item ownership or
stock changed. ACTIVITY-1c content, client simulation/timing, diary routing,
persistence/runtime policy and the rules version remain unchanged.

## Implementation

- `server/AFKRaiders.Server/Domain/RaidSimulation.cs`
  - `ActiveExtractionParticipants` now requires the committed platform state,
    exact location, emergency-extract commitment, matching state deadline and
    active call/boarding interval.
  - `SharedExtractionCalled`, `ExtractionVehicleArrived` and
    `ExtractionJoined` use stable slot ordering and the exact recipient set.
  - A late same-timestamp join updates later committed events but does not
    backfill an earlier vehicle-arrival event.
  - Deadline-doorway and platform-area narration, plus AI nearby-company
    counts, use the committed extraction-event participant IDs at that event
    time.
  - Current projections expose `ActiveExtractionParticipantIds`, derived from
    the active committed state and current projection time. Historical durable
    events are not reconstructed.
- `server/AFKRaiders.Server/Domain/PresentationViews.cs` and
  `RaidCoordinator.cs`
  - Platform `Now` co-presence uses the server-projected participant set.
  - Optional AI narration counts, including `ExtractionStarted`, use committed
    recipients rather than a current-location query.
  - Production transport pseudonymizes the participant IDs without changing
    membership or ordering.
- `web/src/App.vue` and `web/src/ux3.ts`
  - Nearby Raiders and Around me consume the server field. The full world
    roster remains available, while `With me` and nearby-presence rows cannot
    infer extraction participation from clocks or broad world visibility.
  - No simulation, countdown or timing authority was added to the client.

## Required deterministic cases

1. **Co-present Raider named:** the active platform pair `one/two` is included
   in the projected participant set and in `With me`/server co-presence.
2. **Same world, different location excluded:** `four` remains in the broad
   roster at Market but is absent from extraction events and co-presence.
3. **Same location, outside window excluded:** `three` is at Extraction
   Platform while surveying and remains outside the committed participant set.
4. **Restart replay stable:** snapshot/restore preserves event sequence,
   participant IDs, timestamps, text, projected event visibility, current
   participant IDs and final outcomes. The test captures a durable checkpoint
   after vehicle arrival and restores it into a world with different
   participation before continuing. Repeating arrival/boarding/deadline
   advancement emits no duplicate event.

The same-timestamp arrival case also verifies that a Raider joining during the
post-arrival processing order appears in its `ExtractionJoined` and later
current projection, but is not retroactively added to the earlier
`ExtractionVehicleArrived` row.

PR review added a second same-timestamp case at a deadline beat: a Raider who
joins after that beat is present in the final `Now` projection but does not
backfill the beat's solo narration or earlier committed participant set.

## Fingerprints

### Focused extraction projection

| Snapshot | SHA-256 |
|---|---|
| Before recipient correction | `64C7C686AC7E7250543B841DBAB8FCB5D7B51DD0A39D600DD60A53E397A21CB9` |
| After recipient correction | `54D3E30215E4943827604C236DB5272854A83A0B2DD38DFA7D3A8BFB3E2504EB` |

The snapshot covers the world roster plus owner-visible extraction event
sequence, text, timestamps and participant IDs for the three required
participant cases. The change is recipient/projection-only.

### Narration compatibility

| Balance arm | Before | After |
|---|---|---|
| Arm3Baseline | `5035D95189C7B00B655C83FBB17997310BC2D6FFAD61E7B89B2DBB4B4E8287B7` | `ADA7CC4C3F119DFF70039FD9B3162D587E15E6044A51BB7A6893B830B7C43391` |
| Arm4A | `0B00ABA51434999BF478CC3F4A7CD38C2AF918BE728DAECE722DA2B090FC01DF` | `04F381320F1E696A6DFA49EA402E602BB7430658A978729436EC23016F1AEE8D` |
| Arm4B | `40BD6A6686874B00FE5201351396B07DC58991DE1A83C84EA46F71D5540D317D` | `F77361C1493DDCE511978FA401E28525513C4A5B445C9E408C693FF9EF140202` |
| Arm5 | `BC491C46633792A995997CA384EC7A5568DAF02EEB7AEDCDBD1511A0ED1A35AD` | `89AED5147680B7AEAB98AEBA3672B0EE02540C1FBDFF0C224114521FD1D7754C` |
| Arm4B+Arm5 measurement | `DCA55BD3A949FC50D967CA8256BE6F8B9F43167A5B4FD500CBAFC3151D33E25D` | `E04538AD014C1969AE13129B7F3FBF4A5CB31FF71B6A27BDD25E14A25FC13771` |

These hashes intentionally include exact extraction-event recipients and the
new presentation projection field. Authored narration catalog content and
gameplay outcomes did not change.

## S6-1 parity

Expected and actual:
`520134135BB01B42CA6597C3F106EC36FA7B467232033CD4A13AD671DA62EA74`.

S6-1 byte-identical gameplay parity remained unchanged. All twelve frozen
eight-hour gameplay outcome hashes also remained unchanged.

## Validation

- Focused server extraction, timing and fingerprint selection: **5/5 passed**.
- Affected Comms, deadline and G6 risk/reward server classes:
  **125/125 passed**, including the new `ExtractionStarted`, event-sequence and
  material-restore regressions.
- Frozen eight-hour gameplay outcome hashes: **12/12 passed**.
- Around me/presence Node tests: **21/21 passed**.
- Original slice: `node tools\copilot\verify-change-set.mjs` selected **Full**;
  repository hygiene, unstaged/staged whitespace, the 932-test Full server
  tier, S6-1 parity, UI surface guard and production web build passed.
- Review remediation: the same verifier selected **Full** and passed
  repository hygiene, whitespace, the **934-test Full server tier**, S6-1
  parity and UI surface guard. This server/test/docs-only remediation added no
  web change.

The focused extraction and narration fingerprints remain unchanged by the
review fixes.

## Limitations and handoff

The world roster and per-location occupancy list intentionally remain broad.
They report admitted world visibility and public current location; the
`With me`, nearby-presence and shared extraction event surfaces use the exact
active participant set. Already-durable event rows retain their stored
participant IDs and text because reconstructing them from a later current
state would be false.

The implemented branch is committed and delivered through PR #59. No deployment
or service restart was performed. ACTIVITY-1c remains separately gated and
inactive; its `EXTRACT-RECIPIENT-1` prerequisite is implemented and locally
verified but is not treated as landed until PR #59 merges.
