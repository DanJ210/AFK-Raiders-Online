# AI-2 live narration enrichment options

**Status:** Design and cost review only. No code, configuration, infrastructure,
rules, balance, pacing or production behavior is changed or authorized.

**Decision status (updated 2026-12-07):** the designer has promoted AI
narration to a core pillar. The model, budget and delivery recommendation now
lives in [AI-2 hosted AI Narrator design](AI-2-narrator-design.md). This
options document remains the source for the existing architecture, measured
Phi-3.5 baseline, P4 volume math, rate/cost comparisons and cited sources.
Templates remain the permanent automatic fallback, and CPU Phi-3.5 in a
separate Container App is not recommended for production scale on the
available evidence.

Prices are USD estimates accessed on **2026-12-07**. They are planning
estimates, not Azure quotes. The hosted model assumptions use a 30-day month,
pay-as-you-go Global Standard pricing, and do not include tax, Azure region
uplifts, networking, diagnostics, Key Vault, data egress or application hosting.
The actual deployment region, quota tier and offer must be checked before
implementation.

## 1. Current enrichment architecture

### What is generated

The authoritative simulation always emits factual, event-bound template text
first. AI does not rewrite or create the committed receipt, change an item or
combat result, or enter the simulation RNG:

- `IRaidNarrator.FormatEvent` formats the authoritative event synchronously.
- The background pipeline may add a short first-person `Flavor` aside to the
  same event.
- AAR debriefs are first produced as three authored bullets. The optional ONNX
  path appends one generated aside to the third bullet.
- The item-appraisal interface has the same authored baseline plus optional
  generated-aside shape, but the current coordinator does not call its async
  item-appraisal path.

Therefore “enrichment” currently means **adding optional tone**, not regenerating
the diary/comms fact line. Rejected or missing AI output leaves the authored
text visible and unchanged. The event's `NarrativeSource`,
`EnrichmentStatus` and `EnrichmentReason` distinguish accepted, fallback,
expired and rejected outcomes.

Relevant implementation:

- [RaidNarrator.cs](../server/AFKRaiders.Server/Domain/RaidNarrator.cs)
- [RaidCoordinator.cs](../server/AFKRaiders.Server/Domain/RaidCoordinator.cs)
- [OnnxGenAiNarrativeGenerator.cs](../server/AFKRaiders.Server/AI/OnnxGenAiNarrativeGenerator.cs)
- [NarrativeEnrichmentWorker.cs](../server/AFKRaiders.Server/AI/NarrativeEnrichmentWorker.cs)

### Triggers and admission

Live-event enrichment is currently offered only for these
`narration-catalog.json` event kinds:

- `AreaActivityStarted`
- `Search`
- `RobotRound`
- `Travel`
- `ExtractionStarted`

The coordinator additionally requires that:

1. the configured generator is not the template-only generator;
2. the model is available;
3. the world is not complete;
4. the event is at most 90 seconds old; and
5. the world has no other pending live narration request.

The bounded channel has eight slots. The worker serially drains it. The
one-pending-per-world rule means later eligible events receive
`NotRequested / LiveBudgetBusy` rather than waiting for a result. Queue
unavailable/full and stale requests also retain fallback.

Terminal AAR requests are separate: return/KO creates the authored three-bullet
debrief immediately and queues an optional enrichment. These requests have no
90-second event callback check, but still use the generator's bounded model
execution and the same channel.

### Prompt shape, tokens and validation

The live prompt receives committed presentation context:

- location and activity;
- event kind;
- shared condition and danger;
- robot name only for robot events; and
- an anonymous count of nearby Raiders when relevant.

It does **not** deliberately send the Handler account ID, access token,
Microsoft identity, or arbitrary journal text. The current output contract is:

- one first-person sentence;
- 8-400 characters;
- 96 output-token maximum;
- no multiline or generation artifact;
- approved characters and punctuation;
- no unapproved proper noun;
- no invented actor, outcome, discovery, reward, injury or combat claim;
- revalidation before delivery using the event-derived allowed terms.

The repository's only native measurement is for a 31-token short response.
Current prompt/output sizing is therefore a planning estimate, not a tokenizer
measurement:

| Use | Input tokens | Expected output | Hard output cap |
|---|---:|---:|---:|
| Live event aside | about 250-350 | about 30-50 | 96 |
| Hosted cost model used below | 300 | 45 | 64 recommended for the spike |
| AAR optional aside | about 500-700 | about 45-80 | 96 in the current path |

### Timeouts, failures and fallback

The local model path uses:

- **25 seconds** total for model-gate wait plus inference;
- a single model semaphore, so all live Comms/AAR/appraisal access is serialized;
- native `terminate_session` cancellation; and
- a **90-second** event freshness/deadline and terminal-world staleness check.

Failure reasons are explicit: model unavailable, gate deadline, inference
deadline, output rejection, queue unavailable/full, worker/model error, caller
cancellation, stale-before-generation and stale-after-generation. Any such
condition preserves the already-visible authored narration.

Production currently has no local ONNX model path, so eligible live requests
retain `ModelUnavailable` and the authored template. This is an availability
state, not a model-content rejection.

### Determinism and fingerprint isolation

Gameplay and settlement remain deterministic and do not consume model output.
Narration enrichment is appended after event commitment and outside domain
mutation. Frozen gameplay fingerprints and deterministic tests use the
template provider; generated presentation fields and timestamps are removed
where pacing comparisons normalize AI-adjacent state. Fingerprint culture tests
run under `en-US`.

For a hosted design, the same isolation must remain:

- no model response may change ownership, timing, RNG, loot, economy or
  settlement;
- accepted asides must be presentation records keyed to the committed event;
- fixed-model/provider test doubles must replace hosted calls in deterministic
  tests; and
- any model, prompt, safety or contract change must be evaluated as a
  presentation/content change, not folded into a gameplay fingerprint update.

### Privacy of private events

The current private-event boundary is enforced before journal projection:

- a shared raid event is stored once and projected to its actual participants;
- owner-private `ItemAllocated` and other private receipts remain owner-only;
- shared event flavor is the same for all participants; and
- private journal updates do not become another player's journal entry.

That boundary does not by itself make arbitrary model payloads safe. The
current `NarrativeEnrichmentRequest` contains `RaidId`, `RaiderId`, event
sequence and payload even though the local live prompt uses only
`AmbientCommsContext`. The AAR context separately contains the Raider name,
outcome, owned item, value, highlights and defeat details; the item-appraisal
context also includes the Raider name.

The hosted implementation must serialize a **sanitized prompt DTO**, never the
request object or whole private journal. Phase 1 should not send AAR names or
owner-private inventory details to a hosted model. Either keep those paths
template-only or replace names with a generic “Raider” and omit item IDs,
account IDs and cross-event history.

Microsoft documents that prompts/completions for Models sold by Azure are not
available to other customers or used to train foundation models, but abuse
monitoring and the processing geography still apply. Global deployments may
process data in other geographies where the model is deployed; Regional or Data
Zone deployment types have different processing guarantees. This privacy
classification must be reviewed before owner-private hosted prompts are
enabled.

## 2. Volume, latency and rate-limit basis

### Volume scenarios

There are two distinct volume inputs:

1. **Current measured pacing-off path:** 7,786-7,937 full-journal
   rows/Raider/day in the fixed-seed 24-hour harness. The same measurements
   observed 6,854-7,031 Raider quote occurrences/day. These are deterministic
   one-Raider samples, not a live population forecast.
2. **Requested P4 target:** 250-450 diary entries plus 150-350 asides per
   Raider/day, or 400-800 potential generation units/day if every visible unit
   is enriched. P4 has not been implemented or run.

The P3 pacing flag produced 1,774-1,844 journal rows and 1,008-1,022
asides/Raider/day and still missed the prior target. Production keeps pacing
off. P4 therefore remains the cost and eligibility decision point.

The full-current-volume cost below is deliberately a **naive upper bound**:
one model request for every journal row. Actual current ONNX eligibility covers
only five event kinds and the one-pending-per-world gate suppresses others.
Similarly, enriching only asides in the P4 target is 150-350 requests/day,
rather than the 400-800 combined-unit maximum.

| Scenario | Requests/day/Raider | Requests/30 days/Raider |
|---|---:|---:|
| Current measured, low | 7,786 | 233,580 |
| Current measured, high | 7,937 | 238,110 |
| P4 combined, low | 400 | 12,000 |
| P4 combined, high | 800 | 24,000 |
| Recommended cap | 60 | 1,800 |

### Latency

| Option | Available evidence | Design budget |
|---|---|---|
| Hosted small model | Azure publishes throughput/latency factors but no universal per-call latency guarantee. A 45-token output can be materially faster than a long answer, but region, load and throttling still vary. | Run the proposed p50/p95 spike. Target p95 <= 3s; hard fallback at 8s. These are acceptance targets, not Azure guarantees. |
| Phi-3.5 local CPU | 31-token response: **13.42s cold / 8.29s warm**; initialization **20.22-70.04s** in repository samples. Current 25s total gate/inference budget. | Keep 25s as a ceiling for an internal spike; do not treat it as interactive latency. |
| Templates only | In-process deterministic text selection; no model, network or queue dependency. | Immediate presentation; effectively 0ms model latency. |

### Hosted request load and rate limits

Using 300 input + 45 output tokens, one request is 345 tokens. Average load is:

| Volume and Raiders | Requests/min | Tokens/min |
|---|---:|---:|
| Current, 1 | 5.4-5.5 | 1.9k |
| Current, 20 | 108-110 | 37-38k |
| Current, 200 | 1,081-1,102 | 373-380k |
| P4 combined, 1 | 0.28-0.56 | 96-192 |
| P4 combined, 20 | 5.6-11.1 | 1.9-3.8k |
| P4 combined, 200 | 55.6-111.1 | 19.2-38.3k |
| Recommended cap, 200 | 8.3 | 2.9k |

The published Tier 1 Global Standard quota for `gpt-4.1-nano` is **5,000 RPM and
5,000,000 TPM**. The average load above fits that tier, including the full
current upper bound at 200 Raiders, but bursts and the actual assigned
subscription tier still require measurement and explicit quota verification.
Requests must be spread by a queue/client-side limiter because RPM is enforced
over time and a one-minute average can still receive `429` responses.

## 3. Options and monthly cost

### Assumptions common to hosted options

Per-request cost:

- `gpt-4.1-nano`: 300 input tokens at `$0.10/M` plus 45 output
  tokens at `$0.40/M` = **$0.000048/request**.
- Foundry `Phi-4-mini` comparison: 300 input at `$0.075/M` plus 45
  output at `$0.30/M` = **$0.000036/request**.

Azure OpenAI prompt caching is not credited in these tables. The service
currently requires a reusable prefix of at least 1,024 tokens; the proposed
prompt is about 300 tokens. Padding it solely to qualify for cache pricing would
increase input cost and context. Use application-level event-result caching
instead, and enable provider prompt caching only if prompt changes later make a
real 1,024-token stable prefix useful.

The Batch API is cheaper but returns within 24 hours, so it is not a live
narration option.

### Option A - hosted small model

| Scenario | Raiders | gpt-4.1-nano / month | Phi-4-mini / month |
|---|---:|---:|---:|
| Current measured | 1 | $11.21-$11.43 | $8.41-$8.57 |
| Current measured | 20 | $224.24-$228.59 | $168.18-$171.44 |
| Current measured | 200 | $2,242.37-$2,285.86 | $1,681.78-$1,714.39 |
| P4 combined target | 1 | $0.58-$1.15 | $0.43-$0.86 |
| P4 combined target | 20 | $11.52-$23.04 | $8.64-$17.28 |
| P4 combined target | 200 | $115.20-$230.40 | $86.40-$172.80 |

At the recommended 60-attempt daily cap, `gpt-4.1-nano` costs:

| Raiders | Monthly calls | Monthly inference cost |
|---:|---:|---:|
| 1 | 1,800 | $0.086 |
| 20 | 36,000 | $1.73 |
| 200 | 360,000 | $17.28 |

Advantages:

- low variable cost and horizontal capacity;
- no model image, CPU replica fleet or 20-70 second cold initialization;
- built-in Foundry guardrails and Entra managed-identity support;
- naturally supports a queue, timeout and fallback.

Risks:

- network/region/quota outage and latency variation;
- 429/backpressure behavior;
- provider content filtering can reject valid parody;
- data-processing terms and processing geography must be accepted; and
- quality/acceptance has not been benchmarked for the AFK tone.

`gpt-4.1-nano` is the primary spike candidate because its hosted quota is
published and it is already a low-cost current Foundry model. `Phi-4-mini` is
about 25% cheaper at the cited rates and should be benchmarked only if its
deployment availability and actual quota are acceptable.

### Option B - separate Container App running Phi-3.5 on CPU

The only local throughput evidence is one serialized model using 8.29 seconds
warm per 31-token result. Microsoft’s Phi-3.5 ONNX card reports a tested CPU
configuration of **Standard D16s v6, 16 vCPU/64 GiB**. A Container Apps
Consumption replica supports at most 4 vCPU/8 GiB, so the 4-vCPU model below is
an **optimistic lower bound**, not a validated Phi-3.5 deployment. A 16-vCPU
dedicated workload profile or another compute shape would cost more.

For the lower bound, one 4-vCPU/8-GiB replica running all month at active rates:

`30 * 86,400 * (4 * $0.000024 + 8 * $0.000003) = $311.04/month`

Capacity planning uses the 8.29-second warm measurement, one concurrent request
per replica, and 70% steady-state utilization:

`replicas = ceil(requests/day * 8.29 / (86,400 * 0.70))`

| Scenario | Raiders | Replicas at 70% | Lower-bound compute/month |
|---|---:|---:|---:|
| Current measured | 1 | 2 | $622 |
| Current measured | 20 | 22 | $6,843 |
| Current measured | 200 | 214-218 | $66,563-$67,807 |
| P4 combined | 1 | 1 | $311 |
| P4 combined | 20 | 2-3 | $622-$933 |
| P4 combined | 200 | 11-22 | $3,421-$6,843 |

Scale-to-zero can make sparse workloads cheaper, but the 20-70 second model
initialization is incompatible with the current 90-second freshness boundary
and can consume most of the response window. A warm minimum replica avoids that
specific cold start and is what the table prices. The free monthly Container
Apps grants are not deducted, making the table slightly conservative.

The internal model has no external provider RPM limit; its rate limit is
throughput: about **7.2 warm requests/minute/validated serialized replica**,
assuming the 8.29-second measurement transfers to the Azure target. A separate
queue and scale rule would be required. Container Apps supports 1,000 maximum
replicas, but all estimates stop being useful before that theoretical limit:
queue age, cold image/model loading, memory pressure and CPU frequency can
dominate.

Advantages:

- model data does not leave the application's Azure boundary;
- no per-token fee;
- no external model quota or prompt/output billing.

Risks:

- 8-13 seconds per short response in the only measured CPU path;
- 20-70 seconds initialization;
- unknown 4-vCPU/8-GiB viability versus the tested 16-vCPU/64-GiB CPU shape;
- replica fleet and queue complexity;
- much higher cost at 20 and 200 Raiders; and
- no evidence that concurrency remains acceptable through container cold
  starts, restarts and noisy neighbors.

The CPU option should be rejected for production unless a target-size Container
App spike proves that memory, warm/cold latency, acceptance and 70%-load queue
age meet the live requirements.

### Option C - templates only

| Volume | 1 Raider | 20 Raiders | 200 Raiders |
|---|---:|---:|---:|
| Current measured | $0 incremental | $0 incremental | $0 incremental |
| P4 target | $0 incremental | $0 incremental | $0 incremental |

There is no model token or rate limit. Application and journal hosting still
exist, but enrichment adds no model infrastructure cost. Output is immediate,
deterministic and maximally reliable.

The limitation is the stated core product problem: the current authored pools
are finite and measured repeat rates are high. Templates-only avoids operational
risk but does not solve the live variety objective.

## 4. Recommendation

### Narrator design is the current recommendation

Do not use the historical 60-attempt Tier 1-only option below as the product
target. The designer direction now makes P4-scale AI narration a core pillar.
Use [AI-2 hosted AI Narrator design](AI-2-narrator-design.md) for:

- the final normal/quality model tier;
- the P4 400-800 unit population and 800-attempt/Raider/day hard cap;
- per-Raider memory, callbacks, running bits and anti-repetition;
- blind 20-packet model evaluation and the full-prose appendix;
- factual/privacy/safety validation and the `NARRATOR-3` through `NARRATOR-6`
  delivery plan.

The evidence and mechanics below remain reusable:

1. benchmark hosted `gpt-4.1-nano` and `Phi-4-mini` through one decoupled
   request pipeline;
2. retain the listed Phi-3.5 measurements as a self-hosted baseline;
3. keep templates as the immediate and permanent automatic fallback; and
4. never couple a model response to simulation mutation.

Do not choose the CPU Container App for production from present evidence.

### Historical first-spike priority group

The original low-risk spike prioritized these material Tier 1 moments. They
remain useful canary coverage and prioritization, but the narrator design's
P4-selected Tier 1 plus asides target supersedes this as the final eligibility
set:

1. `Downed`, `KnockedOut`, `Extracted`, `DeadlineExpired`;
2. `RobotCombatStarted`, `RobotDefeated`, `RobotEscaped`,
   `RobotDefeatCargoResolved`;
3. `ItemAllocated`, `FoundWeapon`, `HiddenPocketSalvaged`;
4. `ConditionImpact`, `ShieldAbsorbed`, `ConsumableUsed`,
   `UnmitigatedDamage`;
5. `EncounterResolved` and a new-location `Arrived` only if Tier 1 membership
   survives P4.

The historical first spike excluded:

- routine `AreaDiary`, `Travel`, `Search`, `AreaActivityStarted`,
  `PersonalityChanged` and Hub ticks from hosted generation in the first
  rollout;
- raw factual receipts, which remain authored;
- private owner details other than a minimized, single-event fact;
- AAR and item appraisal text until the privacy/minimization contract is
  separately approved.

That was a presentation prioritization, not a change to
[DiaryEventRouting.cs](../server/AFKRaiders.Server/Domain/DiaryEventRouting.cs)
or the P4 material/non-material decision.

### Historical 60-attempt budget scenario

The previous conservative option used a hard daily cap of **60 hosted model
attempts per Raider, UTC day**,
including requests that time out, are throttled, are content-filtered or are
rejected. At 200 Raiders this is no more than 12,000 attempts/day before
application-output caching. The cap costs about **$17.28/month at 200 Raiders**
with `gpt-4.1-nano`, before cache reuse.

Within that cap:

- allocate highest priority to terminal, danger and scarce-loot moments;
- one request per event ID, never retry after final fallback;
- at most one 429/timeout retry with bounded jitter for transient transport
  failures, still charging the attempt against the cap;
- maximum four in-flight requests per active Raider and one accepted aside per
  source event; and
- if the daily or global budget is exhausted, return the authored line and
  record the budget reason.

Keep this table as a low-budget comparison. It is intentionally far below the
P4 400-800 combined target and is superseded by the narrator design's
recommended cap. AI is now a product pillar, not a selective enhancement.

### Caching

Use two cache layers:

1. **Committed-event reuse:** when a shared event is accepted once, persist and
   distribute that flavor to all current participants. Never generate once per
   Handler.
2. **Application result cache:** key only on the sanitized, versioned context,
   event/tone category, approved model deployment version and a rotating
   non-sensitive variety slot. Limit reuse so the same text cannot appear in a
   Raider's recent 20 asides.

Rules:

- cache private events in the owner's namespace only;
- never put the account ID, access token, identity claim or full Raider name in
  a cache key;
- do not cache rejected or filtered output;
- do not use a cached output after the event's source facts, source owner,
  privacy class or content/prompt version changes;
- retain accepted event flavor with the event journal so replay/reconnect does
  not call the provider again; and
- measure cache-hit acceptance separately from generated acceptance.

Provider prompt caching is supplementary, not the first line of cost control.
The current 300-token prompt does not meet the 1,024-token prompt-cache prefix
minimum.

### Automatic template fallback

Fallback must occur without UI error, simulation delay or missing factual row
for any of:

- feature flag off or no model deployment;
- missing/invalid Entra identity or role;
- 8-second client deadline or 90-second event expiry;
- 429/quota/network/provider outage;
- queue or daily budget exhaustion;
- content-safety filter block;
- tone/factual validation rejection;
- stale world/event callback; or
- worker error or shutdown.

The authored line remains immediately visible. A retry/re-enrichment must not
create a duplicate journal row, ownership record or settlement. Status telemetry
must preserve the distinction among `NotRequested`, timeout, expired, rejected
and accepted; authored fallbacks are not model rejections.

### Content-safety and lore filter

Use two independent filters:

1. **Provider/consumer safety:** retain Foundry's default content safety
   policy at its published Medium-and-higher blocking thresholds for hate and
   fairness, sexual, violence and self-harm, with user-prompt attack detection.
   Do not disable filtering to improve joke acceptance in a consumer product.
2. **AFK post-generation filter:** retain and extend the current deterministic
   validator before and after delivery:
   - one short first-person line, 8-400 characters;
   - deadpan physical-object humor; no digital/metatext narration;
   - no invented actor, ownership, loot, extraction, injury or combat result;
   - only proper nouns present in the approved event/lore allowlist;
   - reject or suppress personal names, account/Handler details and identity
     claims;
   - require consumer-safe language and no harassment;
   - require **`A.R.C.`**, never bare `ARC`, when that acronym is emitted; and
   - apply [LEGAL_GUARDRAILS.md](lore/content-guidelines/LEGAL_GUARDRAILS.md)
     and [TONE_VOICE.md](lore/content-guidelines/TONE_VOICE.md), not a generic
     “be funny” instruction.

Provider filtering can produce false positives and false negatives, so the
application validator remains mandatory. A rejected candidate falls back; it
is never silently rewritten into a different factual claim.

### Managed identity and secret policy

Production authentication must use a system-assigned or user-assigned managed
identity with the least inference role, typically
`Cognitive Services OpenAI User`, on the Foundry/Azure OpenAI resource.
Application deployment must contain only the resource endpoint and deployment
name, not an API key.

Local development may use developer Entra authentication. CI must use a
federated/workload identity or an approved service identity, not a checked-in
secret. The design must verify role propagation, 401/403 behavior and fallback
without ever returning a token or credential in logs.

## 5. P4 dependency and order of steps

AI-2 must not be implemented before P4 because routing determines the
denominator, privacy class, and event priority:

1. **Finish the existing review queue:** complete the S6-5 and S6-4b designer
   decisions independently. AI-2 does not unblock durable journal or multi-world
   work.
2. **Run P4 diary pacing.** Decide which 250-450 factual entries and 150-350
   asides remain visible, and which events are Tier 1 versus thread/details.
   Record actual 24-hour counts, not only targets.
3. **Approve the narrator policy.** Resolve the open questions in
   [AI-2 hosted AI Narrator design](AI-2-narrator-design.md), including the
   normal/quality model tier, P4 eligibility, per-Raider cap, privacy
   minimization, Regional/Data Zone versus Global processing and
   safety/tone acceptance thresholds.
4. **Run an offline design spike:** compare `gpt-4.1-nano`, `Phi-4-mini`,
   `gpt-4.1`, measured Phi-3.5 and authored fallback on the same blind 20
   fact packets. Report prompt/input/output tokens, p50/p95 latency,
   rejection/fallback rate, recent-repeat rate, factual violations, `A.R.C.`
   spelling, consumer-safety blocks and hardware/region.
5. **Implement a disabled hosted adapter behind a presentation-only feature
   flag.** Add no simulation behavior. Keep deterministic tests on the template
   provider.
6. **Run 1-Raider, 20-Raider and synthetic 200-Raider queue/load checks.** Test
   429, timeout, stale-event, queue-full, identity failure, restart and
   reconnect behavior. The 200-Raider production claim also remains dependent on
   S6-4b multi-world topology.
7. **Enable a designer-only canary** with the approved narrator cap and
   automatic fallback. The proposed P4 ceiling is 800 attempts/Raider/day
   including at most four quality-tier calls. Measure several multi-day
   samples; do not infer quality from one fixed prompt.
8. **Review and decide rollout.** Only then widen by account or population.

If P4 is not approved or misses the target, use the measured P3/production
volumes and retain the cap; do not silently provision for or enrich all 7,000+
rows per Raider.

## 6. Review decisions

The options and arithmetic review is complete, but the implementation decision
now belongs to [AI-2 hosted AI Narrator design](AI-2-narrator-design.md).
Review that document's open questions for model tier, 800-attempt P4 ceiling,
shared-versus-recipient prose, memory retention, processing geography, blind
sample thresholds and `NARRATOR-3` through `NARRATOR-6` ordering.

This options document no longer requests approval of the historical 60/day
selective-enhancement choice. No code, configuration, infrastructure, model
deployment, commit or push is included.

## Sources

Project evidence, inspected 2026-12-07:

- [IMPLEMENTATION_PROGRESS.md](IMPLEMENTATION_PROGRESS.md)
- [AI_SYSTEMS_DESIGN.md](AI_SYSTEMS_DESIGN.md)
- [DIARY_PACING_AND_ACTIVITIES_PROPOSAL.md](DIARY_PACING_AND_ACTIVITIES_PROPOSAL.md)
- [DIARY_PACING_P3_REPORT.md](DIARY_PACING_P3_REPORT.md)
- [DIARY_VARIETY_PROPOSAL.md](DIARY_VARIETY_PROPOSAL.md)
- [OnnxGenAiNarrativeGenerator.cs](../server/AFKRaiders.Server/AI/OnnxGenAiNarrativeGenerator.cs)
- [RaidCoordinator.cs](../server/AFKRaiders.Server/Domain/RaidCoordinator.cs)
- [DiaryEventRouting.cs](../server/AFKRaiders.Server/Domain/DiaryEventRouting.cs)
- [narration-catalog.json](../server/AFKRaiders.Server/Content/narration-catalog.json)

Official and model-owner sources, accessed 2026-12-07:

- [Azure OpenAI pricing](https://azure.microsoft.com/pricing/details/azure-openai/):
  `gpt-4.1-nano` Global Standard `$0.10/M` input, `$0.03/M` cached input and
  `$0.40/M` output.
- [Microsoft Foundry Models pricing](https://azure.microsoft.com/pricing/details/ai-foundry-models/microsoft/):
  hosted Foundry `Phi-4-mini` estimate `$0.075/M` input and `$0.30/M` output.
- [Azure OpenAI quotas and limits](https://learn.microsoft.com/azure/foundry/openai/quotas-limits):
  `gpt-4.1-nano` Tier 1 Global Standard 5,000 RPM / 5,000,000 TPM and
  subscription quota behavior.
- [Azure OpenAI performance and latency](https://learn.microsoft.com/azure/foundry/openai/how-to/latency):
  latency varies with model, prompt/output size and load; use TTFT/TBT/TTLT and
  monitor processed/generated tokens.
- [Azure Container Apps pricing](https://azure.microsoft.com/pricing/details/container-apps/):
  active Consumption estimate `$0.000024/vCPU-second` and
  `$0.000003/GiB-second`, with monthly free grants.
- [Container Apps billing](https://learn.microsoft.com/azure/container-apps/billing)
  and [workload profiles](https://learn.microsoft.com/azure/container-apps/workload-profiles-overview):
  scale-to-zero, minimum-replica idle/active billing, 4-vCPU/8-GiB
  Consumption maximum and dedicated profile sizes.
- [Container Apps scaling](https://learn.microsoft.com/azure/container-apps/scale-app):
  HTTP/TCP/custom scaling and a 1,000-replica configurable maximum.
- [Phi-3.5-mini-instruct ONNX model card](https://huggingface.co/microsoft/Phi-3.5-mini-instruct-onnx):
  INT4 CPU ONNX model and tested D16s v6 16-vCPU/64-GiB CPU configuration.
- [Prompt caching](https://learn.microsoft.com/azure/foundry/openai/how-to/prompt-caching):
  1,024-token minimum reusable prefix, discounted cache reads and cache routing.
- [Managed identity for Azure OpenAI](https://learn.microsoft.com/azure/foundry-classic/openai/how-to/managed-identity):
  keyless Entra authentication and `Cognitive Services OpenAI User`.
- [Foundry data privacy](https://learn.microsoft.com/azure/foundry/responsible-ai/openai/data-privacy):
  customer-data isolation, no model training, stateful/stateless behavior,
  abuse monitoring and Global/Data Zone processing behavior.
- [Foundry default safety policies](https://learn.microsoft.com/azure/foundry/guardrails/default-safety-policies):
  Medium-and-higher core-harm blocking for prompts and completions and user
  prompt attack detection.
