# ACTIVITY-1a - feature-off staged activity content infrastructure

Date: 2026-12-17
Branch: `activity-1a`
Status: implemented and verified locally; ready for pull-request review.

## Bounded scope

ACTIVITY-1a implements only the infrastructure approved in
[ACTIVITY-1-plan.md](ACTIVITY-1-plan.md) sections 2.2-2.5 and 3.1-3.3:

- an embedded activity JSON Schema and one Hub sample;
- strict `System.Text.Json` loading and semantic validation;
- startup and MSBuild validation;
- a no-dependency Node content linter plus changed-set verification;
- pure, feature-gated deterministic selection and unit tests.

It does not add Now/Diary UI, presentation DTOs, effect execution, coordinator
or simulation wiring, persistence changes, routes, Handler actions, or other
authored activity files.

## Authority and frozen behavior

- Rules remain `desperanza-bal-4-arm3-econ3b-v1`.
- S6-1 parity target remains
  `520134135BB01B42CA6597C3F106EC36FA7B467232033CD4A13AD671DA62EA74`.
- `Activities:Enabled` and `Activities:GameplayEffectsEnabled` default to
  `false`.
- No selector is consumed by `RaidSimulation`, `RaidCoordinator`, journal,
  transport or web code.
- Gameplay, timing, economy, extraction, knockout, ownership, stock and
  settlement paths are unchanged.

## Implemented

### Embedded schema and sample

The server embeds:

- `Content/Activities/activity-definition.schema.json`;
- `Content/Activities/hub/hub-arc-paperwork.json`.

The sample has three five-line stages plus five-line completion/interruption
pools. It has no effects. Its `isFallback` value is `true`, resolving the plan's
one-fallback-per-context requirement for the only definition in the sample
catalog; this is infrastructure state only and no selection is enabled.

The sample prose is original. The read-only AFK-original sibling was reviewed
at revision `f62d088a41da951a1fbe9ed7215d2957a933ce50` for broad bureaucracy
and Hub tone in `hub_events.json`, `prep_events.json` and
`knocked_out_events.json`; no sentence, weight, condition or effect was copied.

### Strict loader and semantic validation

`ActivityContent` uses:

- camel-case naming;
- `UnmappedMemberHandling.Disallow`;
- `AllowDuplicateProperties = false`;
- C# `required` members and nullable validation;
- source-qualified `InvalidDataException` failures.

Semantic checks cover:

- unique normalized IDs/text;
- required stage/line/outcome structure;
- ordered contiguous 0-1000 stage spans;
- ordered Condition/Credit/deadline ranges and tick durations;
- exactly one fallback per selectable context key;
- stable Hub/map/zone/location references;
- exact 60-second tube duration;
- effect kind/policy compatibility, magnitude order and `atTick` bounds;
- explicit required `oncePerRun`, approved context compatibility and per-effect
  per-tick/per-run ceilings;
- feature-off rejection of effect-bearing definitions and effect transitions;
- at most one possible effect for a two-minute-or-shorter Hub definition;
- the named 8-line stage quotas;
- first-person, 25-word, 180-character, single-line, slot, A.R.C. and
  system-word checks.

The MSBuild `ValidateActivityContent` target runs the Node linter before
compilation. `Program` also loads the embedded schema and catalog before
accepting requests. Invalid loose or embedded catalog data cannot become a
live fallback.

### Node linter and verifier

`tools/validate-activity-content.mjs`:

- strictly parses duplicate JSON properties;
- validates the checked-in schema's pinned shape;
- enforces every semantic/content rule above;
- reports file, activity, stage and field;
- estimates caption fit within the 390px Now-strip budget;
- validates Hub place and World Map Schema references.

`tools/validate-activity-content.test.mjs` currently contains 46
failing-fixture tests, including malformed/duplicate JSON, each content rule,
the 8-line quotas, the feature-off effect gate, exact 60-second tube duration
and the two-minute Hub effect guard.

Home Medbay healing is not treated as a valid target: the authoritative plan
clarifies that the existing medical policy is field-only and that Home healing
needs a separate GAMEPLAY design. ACTIVITY-1a therefore accepts schema
infrastructure only and rejects a Home `heal` effect if one is tested with the
GAMEPLAY validation flag.

`verify-change-set.mjs` recognizes activity schema/sample/loader/linter paths
and runs both the linter and its fixture suite.

### Pure deterministic selection

`ActivitySelector` is a pure, feature-gated presentation helper:

- a stable `activity-v1:...` SHA-256 roll chooses weighted activities/lines;
- no `RaidConditions.Roll`, `Random` or simulation state is consumed;
- exact context eligibility is checked before selection;
- no cross-context fallback is possible;
- cooldown IDs are excluded;
- the last 30 normalized lines and last 5 families are excluded;
- an exhausted pool uses the least-recent eligible line.

The selector is registered with the server but defaults off. There are no
runtime call sites.

## Verification

Focused verification:

- ACTIVITY-1a loader/selector/startup tests: **50/50 passed**.
- Node linter and verifier tests: **68/68 passed**.
- Fast server tier: passed before the final plan-alignment review; final rerun
  is part of the release verifier below.
- The MSBuild target printed `PASS activity content` before compiling the
  server.

Final release verification:

- Changed-set verifier: **passed** after the implementation and focused tests.
- S6-1 parity: **unchanged**, exact SHA-256
  `520134135BB01B42CA6597C3F106EC36FA7B467232033CD4A13AD671DA62EA74`.
- Narration compatibility fingerprints: **all unchanged**; the Full server
  tier and frozen narration compatibility suite passed.

## Limitations and next step

- Only the A.R.C. paperwork catalog is shipped.
- The feature is off; no user can see or select it.
- The C# loader validates the JSON content and the linter validates the JSON
  Schema shape; it does not add a general JSON Schema package.
- Subjective deadpan/line quality still needs human review in addition to the
  machine voice checks.
- ACTIVITY-1b must separately authorize and wire staged Hub presentation.
- `EXTRACT-RECIPIENT-1` remains a prerequisite before ACTIVITY-1c.

Next action: run final Full changed-set verification, record exact parity and
fingerprint evidence, then open the ACTIVITY-1a pull request for review.
