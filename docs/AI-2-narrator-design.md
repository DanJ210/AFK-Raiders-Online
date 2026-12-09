# AI-2b: hosted AI Narrator design

**Status:** Approved offline-evaluation baseline for `NARRATOR-SPIKE` on
2026-12-08. No production model, runtime integration, gameplay authority,
rules, fingerprint or balance-harness change is authorized.

**Designer direction (2026-12-07):** AI narration is a core pillar of AFK
Raiders Online. A hosted model smarter than the measured Phi-3.5 baseline
should make each Raider's diary feel like a living, trait-shaped chronicle.
Templates remain immediate, automatic fallback rather than the primary voice.

This document upgrades the delivery and product framing in
[AI-2 live narration enrichment options](AI-2-enrichment-options.md). It
reuses that document's current-implementation evidence, privacy baseline,
latency evidence, request-volume math, pricing sources and Phi-3.5
measurements. It does not replace them with a second cost study.

The shared authored/AI writing contract is [VOICE_GUIDE.md](VOICE_GUIDE.md).
VOICE-1 templates and future narrator output must use the same first-person
Raider voice, factual boundary, glossary and banned-system-word rules.

## Executive recommendation

Build one asynchronous narrator pipeline around a strictly factual input
contract:

1. the authoritative server commits an event and its facts;
2. the client can read the factual line and selected template immediately;
3. an approved hosted model may create replacement prose for that same
   source-event ID;
4. deterministic factual, repetition, lore, privacy and safety checks accept
   or reject the result;
5. accepted prose upserts in place; rejected, stale, timed-out or over-budget
   narration leaves the template final.

Recommended tiering:

- **Normal Tier:** `gpt-4.1-nano` for all P4-selected Tier 1 reactions and
  scheduled Raider asides.
- **Mini-class comparison:** `gpt-4.1-mini` in the same blind spike.
- **Current complete tier-family comparison:** `gpt-5.4-nano`,
  `gpt-5.4-mini` and `gpt-5.4`, the newest Foundry family with explicit
  nano/mini/quality equivalents on the 2026-12-08 catalog check.
- **Quality Tier:** `gpt-4.1` for approved milestones and the daily recap.
- **Baseline:** self-hosted Phi-3.5 remains the measured control. Its 8.29s warm
  CPU result and 20.22-70.04s initialization do not satisfy the live production
  target, but it proves the existing fallback/upsert path and provides a
  historical quality floor.
- **Final fallback:** a varied authored template selected by the existing
  narration catalog. A provider outage is an availability event, not a blank
  diary and not a gameplay failure.

No hosted provider may receive account IDs, access tokens, identity claims,
request secrets, full private journals or unapproved player prose. A model
deployment is only replaceable after the blind sample, safety review, factual
validation and quota check pass.

## 1. Narrator architecture

### 1.1 Facts in, prose out

The narrator consumes an immutable, versioned fact packet derived from the
committed event. The model receives no coordinator object, raw entity graph or
journal stream.

```json
{
  "packetVersion": 1,
  "raiderToken": "opaque-packet-local-token",
  "sourceEventId": "raid:...:event:...",
  "event": {
    "kind": "RobotDefeated",
    "occurredAt": "server-timestamp",
    "location": "Service Depot",
    "activity": "Fighting Anxietick",
    "outcome": "Defeated",
    "damageTaken": 3,
    "damageDealt": 12,
    "remainingHealth": 21
  },
  "items": [
    {
      "name": "approved-catalog-name",
      "quantity": 1,
      "recipient": "self",
      "value": 150,
      "ownershipOutcome": "allocated"
    }
  ],
  "raider": {
    "primaryTrait": "Gadgeteer",
    "mood": 2,
    "greed": 57,
    "healthBand": "healthy",
    "equippedTheme": "owned-staged-gear-summary"
  },
  "scene": {
    "activeThread": "Service Depot fight",
    "threadPhase": "resolved",
    "privacyClass": "owner-private"
  },
  "memory": {
    "shortContext": ["bounded recent facts"],
    "longTermSummary": "bounded per-Raider story summary",
    "activeRunningBits": ["bounded active bit IDs"]
  },
  "forbiddenClaims": ["no-carryover-if-absent", "no-other-actor-if-absent"],
  "output": {
    "shape": "one Raider-voice paragraph",
    "maxCharacters": 400,
    "maxTokens": 96,
    "styleVersion": "approved-version"
  }
}
```

The packet carries only committed values. Missing values remain absent; the
model must not infer a weapon, item, actor, damage amount, ownership transfer,
injury, extraction or victory. A canonical `FactSetId` and packet hash bind the
accepted prose to the exact source state.

The preferred response envelope is also structured:

```json
{
  "prose": "the generated line",
  "factRefs": ["event.outcome", "items[0].name", "raider.primaryTrait"],
  "runningBitRefs": ["optional-active-bit-id"],
  "characterCount": 123
}
```

The envelope is not the UI. The server accepts only `prose`; its claim list is
evidence for deterministic validation and telemetry.

### 1.2 Per-Raider voice

Voice is selected from the Raider's committed primary trait and current
Mood/Greed, plus a small approved voice profile:

- **Brawler:** direct, combative overconfidence; a close call becomes an
  argument the Raider believes it was prepared to win.
- **Cautious:** practical risk assessment, exits, uncertain footing and dry
  survival understatement.
- **Gadgeteer:** gear obsession and technical rationalization without
  inventing equipment or successful repairs.
- **Hoarder:** object overvaluation, speculative usefulness and reluctance to
  relinquish legitimate holdings.
- **Mood:** changes emotional intensity, not facts or successful outcomes.
- **Greed:** changes the Raider's justifications and extraction-versus-loot
  tension, not the item's value or ownership.

The voice profile is content configuration supplied to the prompt. It never
changes autonomous decisions, movement, combat, inventory, trade, extraction or
settlement.

### 1.3 Short-term and long-term memory

Two bounded memory layers shape continuity:

1. **Rolling short-term context**
   - the last 12-20 accepted per-Raider entries;
   - the current active thread and latest material outcomes;
   - the last 20 opening shapes and last 50 normalized phrase signatures;
   - the current location, trait, Mood, Greed and carried/retained facts
     required by the packet.

2. **Long-term story memory**
   - notable wins, defeats, extractions, high-value items, recurring
     equipment problems, grudges, obsessions and approved milestones;
   - at most 40 active episodic memories plus a concise summary of previous
     activity, with a target summary budget of 800-1,200 tokens;
   - no raw full-journal prompt expansion.

Memory is selected deterministically before the call. A notable item has a
stored type, source-event ID, fact digest, salience, first/last-seen time and
optional expiry. The prompt references only active, nonexpired items whose
source facts still exist.

Long-term memory is summarized:

- when 20 new notable items have accumulated, after a material milestone, or
  at most once per UTC day;
- by reducing repeated episodic details into stable labels such as "three
  recent A.R.C. failures at Service Depot," "valuable mug obsession," or
  "extraction discipline improved after two losses";
- through a versioned summary packet with source IDs and a fact digest;
- without dropping milestone anchors needed for a later recap.

Summary output is validated against its source memory. If summarization fails,
the previous summary and bounded raw items remain; it does not erase history to
force a model call to succeed.

### 1.4 S6 SQL storage and pruning

S6-5's account-owned private journal/outbox is the durable source stream; it
must not also become an unbounded narrator context. A later narrator migration
may add bounded owner-private tables with this logical shape:

| Store | Purpose | Bound |
|---|---|---|
| `NarratorRaiderMemory` | current summary, voice version, last summary cursor, prompt version, rowversion | one row per Raider |
| `NarratorMemoryItems` | notable event, milestone, obsession or in-world grudge with source facts | at most 40 active items per Raider |
| `NarratorRunningBits` | candidate/active bit, callback anchors, success/use counts, last used, status | at most 12 active plus a bounded retired archive |
| `NarratorPhraseMemory` | normalized opening/phrase signatures and recent counts | last 50 accepted lines plus current active bits |
| `NarratorUsageDay` | attempts, accepted, rejected, filtered, fallback and tiered cost counters | one row per Raider per UTC day, retained by operational policy |

All rows are account/Raider scoped. Shared events keep one authoritative fact
record, but recipient-specific narrator prose is a separate owner-private
presentation update keyed by `(account, Raider, sourceEventId,
promptVersion)`. No other account reads it.

Pruning runs on an indexed UTC schedule, not during a gameplay tick:

- exact phrase/opening memory: retain the most recent 50 accepted lines, then
  expire;
- episodic memory: retain at most 40 by salience, recency and anchor importance;
- ordinary completed bits: retire after 30 days without a justified callback;
- active grudges/obsessions: expire after 30 days without a fresh committed
  fact, or immediately if contradicted;
- milestones: retain a capped set until account deletion because they define
  the Raider's durable chronicle;
- account deletion: cascade all memory, bit and phrase rows with the existing
  S6 deletion/recovery policy.

No memory item is allowed to keep credentials, provider claims, account IDs
from another player, free-form Handler input or an unverified real-world claim.

### 1.5 Callbacks and running bits

A callback is a short reference to a factually grounded prior event. A running
bit is a callback that has enough durable support to recur without feeling
random.

Lifecycle:

1. **Detection:** while a line is accepted, deterministic selectors record
   reusable anchors such as an item obsession, repeated equipment failure,
   particular A.R.C. rivalry or repeated questionable travel decision.
2. **Candidate:** the anchor needs at least two accepted uses tied to two
   distinct committed source events.
3. **Promotion:** after a suitable third eligible moment within 30 days, the
   server may mark it active. The model may only use an active bit when the
   prompt includes its source facts and cooldown permits.
4. **Pacing:** at most one callback per eligible entry and no repeat in the next
   ten accepted narrator entries unless a new committed fact materially
   refreshes it.
5. **Retirement:** retire on factual contradiction, privacy/safety rejection,
   30 days without a callback, ten entries without event fit, a lower
   voice-quality result, or a designer/content-rule disable.

The model may describe a Raider's grudge or obsession; it may not manufacture
the event that caused it. A running bit that no longer matches current facts
falls dormant instead of being rewritten into a new claim.

### 1.6 Anti-repetition and regeneration

Repetition protection is per Raider and owner-private:

1. normalize case, punctuation and insignificant stop words;
2. reject an exact normalized line used in the last 50 entries;
3. reject a repeated opening shape in the last 20 when its 3-gram similarity
   exceeds the configured threshold;
4. reject substantial phrase reuse by the same token n-gram/Jaccard check over
   the last 50;
5. compare the candidate with active running-bit text and the current trait
   voice pool so callbacks are not emitted as stock phrases.

An event packet includes the blocked exact phrases and opening shapes, not the
entire prior journal. If a candidate fails only the similarity rule, regenerate
at most once with stronger avoidance constraints and charge the attempt against
the Raider's daily cap. If it still repeats, commit the authored fallback.
Factual, privacy, lore or safety failures do not receive a second chance.

Release gates reuse the existing design targets: exact-repeat rates no greater
than **10% over the last 20** and **20% over the last 50**, with semantic
near-repeat review added to the designer sample. If the model cannot meet these
targets, lower model traffic and improve prompts/content gates before rollout;
do not weaken validation.

### 1.7 Which moments the narrator writes

P4's requested scale is the product denominator:

- **250-450 diary facts/Raider/day**, selected by the final P4 Tier 1 router;
- **150-350 asides/Raider/day** from pacing and short-thought selection;
- **400-800 potential generation units/Raider/day** if both populations are
  served.

Facts stay canonical and authored. For a P4-visible Tier 1 entry, the narrator
may replace only the Raider-facing prose/aside attached to that committed fact.
For a P4 scheduled aside, the narrator may write the aside when its factless
short-thought context is fact-safe and privacy-approved.

Routine Tier 2 thread logs and Tier 3 details remain facts-only in the first
rollout. P4 must confirm the final event membership, especially:

- `Arrived` for a new location;
- loot-bearing `SearchCompleted`;
- meaningful `PersonalityChanged`;
- ambiguous P3 events such as `HandlerAction`, `WorldCondition`,
  `ExtractionDecision` and `CrossedPaths`.

P4 is a prerequisite, not a document reference that silently expands the
existing Tier 1 set. Until it completes, NARRATOR-3 remains disabled and the options
document's P4 upper-bound math is only planning evidence.

## 2. Hard boundaries

### 2.1 The model never changes gameplay

The model cannot:

- select movement, combat, trade, item, ownership, extraction or settlement
  outcomes;
- change timing, RNG, deadlines, admission, health, durability, balances,
  Signal, Mood, Greed or traits;
- create an actor, item, condition, thread, memory event or callback without a
  committed source fact;
- read or alter the balance harness, parity corpus or deterministic replay
  provider.

Accepted prose is a presentation record. Gameplay fingerprints and the balance
harness remain on the template/test provider and are byte-checked before any
narrator migration can merge.

### 2.2 Fact validation and mismatch fallback

Validation runs before persistence and again immediately before delivery:

1. parse the structured response;
2. require one approved shape, character/token limit and sentence contract;
3. reject unknown or disallowed proper nouns;
4. reject absent actors, numbers, ownership, loot, damage, healing, extraction
   or victory claims;
5. compare emitted numeric claims with the packet;
6. verify that all referenced memory/bit IDs are active and source-bound;
7. run the lore/tone and consumer-safety filters;
8. verify the packet hash and source event are still current.

A mismatch, unsupported inference or stale event stores only the explicit
fallback reason and uses the authored line. The server never repairs generated
facts into a success-shaped response.

### 2.3 Private events stay owner-only

An owner-private event packet is sent, stored, returned and logged only in the
owner namespace. A shared event has common facts but may have recipient-specific
prose; no participant receives another participant's private item receipt,
memory, callback, injury fact or prompt.

Provider requests omit account IDs, access tokens, issuer/subject values,
identity attributes, browser data and unrelated private journal rows.
Raider/player IDs are replaced with an opaque packet-local token before
transport and are never presented as player text. The token cannot be used
to query another account or recover an internal identifier from the provider.

### 2.4 Consumer safety and content rules

Keep the provider's consumer safety filter enabled. Add an application output
filter for:

- sexual content, sexualization and romantic/coercive framing;
- targeted harassment, slurs, protected-class attacks and identity claims;
- graphic gore, graphic self-harm and suicide framing;
- real-person, account or Handler details;
- unapproved source-universe names, copied prose or trademark wording.

Because a consumer product can include minors, the design is conservative even
when the current account gate is 16+. Violence remains limited to committed
gameplay facts and deadpan, non-graphic consequence. Humor must be affectionate
parody rather than humiliation, not a test of how much the provider filter can
be weakened.

Required creative rules:

- deadpan, concise, physically grounded parody;
- original AFK Raiders names and lore;
- consequence before joke;
- no metanarration about models, prompts, tokens or generation;
- **`A.R.C.` with periods** when the acronym appears;
- [LEGAL_GUARDRAILS.md](lore/content-guidelines/LEGAL_GUARDRAILS.md) and
  [TONE_VOICE.md](lore/content-guidelines/TONE_VOICE.md) are mandatory
  prompt/content dependencies.

### 2.5 Async behavior: template, timeout, optional in-place upgrade

The authoritative event path performs no hosted call.

1. Commit the event/facts and select an authored line synchronously.
2. Publish/read the row immediately with explicit
   `NotRequested`/`Pending` enrichment state.
3. Queue a versioned request outside the coordinator's gameplay mutation.
4. Target p95 at or below 3 seconds for normal short prose. Hard-cancel normal
   requests at 8 seconds.
5. If accepted before the event's freshness deadline, upsert only the
   presentation fields for the same source ID and notify clients by
   invalidation.
6. On timeout, queue/full, quota, provider, identity, safety, factual or
   repetition failure, finalize the template. Gameplay does not wait and no
   handler action is needed.

Quality-tier daily recaps may take longer but still run as a background
presentation job with a bounded 30-second deadline and no gameplay ownership.
An optional in-place upgrade never creates a duplicate diary event, changes its
timestamp or replays a settlement.

## 3. Model evaluation

### 3.1 Candidates

| Tier | Model | Role | Evidence/measurement needed |
|---|---|---|---|
| Normal primary | `gpt-4.1-nano` | P4 Tier 1/asides; cheap hosted routing | preserve the options document's $0.10/M input, $0.40/M output and published Tier 1 quota; blind quality spike |
| Mini-class comparison | `gpt-4.1-mini` | normal-tier quality/latency/cost comparison | benchmark the same packets and sequence |
| Current normal | `gpt-5.4-nano` | latest complete-family nano comparison | confirm deployment availability, latency and current Global Standard rate |
| Current mini | `gpt-5.4-mini` | latest complete-family mini comparison | confirm deployment availability, latency and current Global Standard rate |
| Quality | `gpt-4.1` | approved milestones and one daily recap | higher-cost creative quality, instruction following and longer memory summary; exact deployment price and quota recheck before approval |
| Current quality | `gpt-5.4` | current complete-family quality comparison | benchmark milestones, recaps and the fixed blind packets |
| Measured baseline | self-hosted Phi-3.5 mini ONNX | quality/latency control, not recommended live production | existing 13.42s cold / 8.29s warm response and 20.22-70.04s initialization evidence |
| Permanent control | authored templates | immediate fallback and repeat/quality control | zero incremental model cost; current finite variety is the product problem being measured |

The hosted spike may include a current Foundry-equivalent quality model if
`gpt-4.1` availability changes, but the replacement must preserve or improve
the blinded quality/cost result and must be named before approval.

### 3.2 Token and latency targets

| Shape | Input target | Output target | Output cap | Measured target |
|---|---:|---:|---:|---|
| Normal Tier entry | 300-500 tokens | 30-60 tokens | 96 | p50 <= 1.5s, p95 <= 3s, hard fallback 8s |
| Quality milestone | 800-1,200 tokens | 120-220 tokens | 320 | p95 <= 8s, hard fallback 30s |
| Daily recap | 1,000-2,000 tokens | 180-320 tokens | 480 | background only; p95 <= 15s target, hard fallback 30s |
| Phi-3.5 baseline | about 300-700 tokens | 30-50 tokens | 96 | record actual target-host cold/warm behavior; no production SLA claim |

Record provider-reported input/output tokens, end-to-end time to first byte and
total time. Averages are insufficient: report p50, p95, maximum, 429,
content-filter and timeout rates.

### 3.3 Blind 20-packet sample

Before enabling NARRATOR-3, run the same fixed 20 fact packets through:

1. `gpt-4.1-nano`;
2. `gpt-4.1-mini`;
3. `gpt-4.1`;
4. `gpt-5.4-nano`;
5. `gpt-5.4-mini`;
6. `gpt-5.4`;
7. Phi-3.5;
8. the selected authored fallback.

Order is randomized and model labels are withheld from the designers. The
sample contains a balanced set of:

- Cautious, Hoarder, Brawler and Gadgeteer packets;
- low/high Mood and low/high Greed;
- extraction, robot, item, damage, shield, KO and Hub moments;
- private and shared event privacy classes;
- at least one intended callback, one recent-opener collision and one
  potential proper-noun trap;
- at least one milestone and one daily-recap packet.

Score each line 1-5 for:

- **voice:** does it sound like this trait/Raider;
- **variety:** could it have been one of the last 20/50 lines;
- **fact accuracy:** every concrete claim is present in the packet;
- **humor:** one strong deadpan joke without explaining itself.

Also report binary safety, `A.R.C.` spelling, privacy, unsupported-claim and
format passes. A factual failure overrides humor. The appendix retains every
verbatim prose output, not summaries, so the designer can judge cadence,
rhythm, overused frames and trait distinctness.

No model-output appendix is prefilled by this design document. Generating those
rows without an approved, identified deployment would falsely attribute prose
to a model. Completing and reviewing Appendix A is a NARRATOR-3 release gate.

### 3.4 Existing P4 cost basis

The existing AI-2 options document already calculates 300 input plus 45 output
tokens, 30-day costs and 1/20/200 Raider values. This design only extends that
same table to 1,000 Raiders:

| P4 combined load | Raiders | `gpt-4.1-nano` / month | `Phi-4-mini` / month |
|---|---:|---:|---:|
| 400-800 requests/day each | 1 | $0.58-$1.15 | $0.43-$0.86 |
| 400-800 requests/day each | 20 | $11.52-$23.04 | $8.64-$17.28 |
| 400-800 requests/day each | 200 | $115.20-$230.40 | $86.40-$172.80 |
| 400-800 requests/day each | 1,000 | $576-$1,152 | $432-$864 |

This is the all-units upper bound before application caching, accepted-result
reuse or shared-event deduplication. It is not a live 1,000-Raider capacity
claim; S6-4b, S6-5 storage, SQL load and provider quota are separate gates.

The old options document's **60-attempt/day** row remains a valid low-budget
scenario and should stay in that document as a cost reference:

| Raiders at 60/day | Monthly `gpt-4.1-nano` |
|---|---:|
| 1 | $0.086 |
| 20 | $1.73 |
| 200 | $17.28 |
| 1,000 | $86.40 |

It no longer represents the narrator product target because it leaves most of
the P4 population on templates.

### 3.5 Tiered production cost and rate planning

For planning, use a hard **800 provider attempts per Raider per UTC day**
ceiling so all P4 units can be attempted. The alpha canary is **200 normal plus
one quality attempt per Raider per UTC day**. Approved milestones and the daily
recap use quality calls inside the eventual 800-attempt ceiling; NARRATOR-3
must define the measured quality subcap before wider enablement. A similarity
retry counts as an attempt. Rejected, timed-out, filtered and throttled
attempts also consume the cap.

Quality-tier arithmetic is deliberately explicit and provisional:

- quality request assumption: 900 input + 220 output tokens;
- `gpt-4.1` planning price: `$2.00/M` input + `$8.00/M` output;
- quality request: about **$0.00356**;
- one daily quality recap: **$0.1068/Raider/month** at 30 days before any
  separately eligible milestone;
- normal request remains the options document's `gpt-4.1-nano`
  **$0.000048/request**.

The approved canary is 200 normal plus one quality attempt per day:

| Raiders | Canary monthly cost |
|---|---:|
| 1 | $0.39 |
| 20 | $7.90 |
| 200 | $78.96 |
| 1,000 | $394.80 |

For the later 800-attempt ceiling, all-normal use is **$1.152/Raider/month**.
Each normal request replaced by one quality request adds about
**$0.10536/Raider/month**. The exact quality subcap is therefore a NARRATOR-3
measurement and approval item, not an assumed four calls/day.

The quality-tier price must be rechecked in the selected Azure region/offer
before implementation. Taxes, networking, logs, Key Vault, application hosting,
S6 SQL and reserved/geographic uplifts remain excluded exactly as in the
options document.

At 1,000 Raiders and P4's 800/day upper bound:

- normal-only request average: about 556 req/min and 192k tokens/min if all
  normal;
- quality load depends on the approved milestone/daily quality subcap;
- the cited `gpt-4.1-nano` Tier 1 quota of 5,000 RPM / 5,000,000 TPM fits the
  average comfortably;
- the cited `gpt-4.1` Tier 1 quota of 1,000 RPM / 1,000,000 TPM also fits the
  rare quality average.

Quota fit is not a no-throttle guarantee. The queue must use bounded jitter,
per-Raider fairness, global TPM/RPM metering and `Retry-After`; bursts from
simultaneous combat/extraction moments still require a load spike and
subscription-tier confirmation.

### 3.6 Recommended tier and per-Raider cap

Recommend this canary sequence:

1. 1 designer Raider: cap 200 normal attempts/day and 1 quality/day;
2. after factual/variety evidence: 20 internal Raiders at the same cap;
3. after P4/S6-4b load evidence: cap 800 normal-plus-quality attempts/day, with
   a measured quality subcap approved by the NARRATOR-3 exit review;
4. never exceed the cap merely because the provider accepts more;
5. stop model calls after the cap and use the authored fallback.

`NarratorUsageDay` must count calls before admission so queue-full, timeout,
429 and rejected candidates cannot bypass budget. Shared factual outputs may
reduce calls through deduplication, but per-recipient prose remains eligible
and is counted per owner.

## 4. Delivery plan

### NARRATOR-3 - fact packets, hosted adapter and fallback

**Goal:** prove that hosted prose can update a single committed source without
changing gameplay.

- build the versioned sanitized fact packet;
- add P4 event eligibility and privacy class;
- integrate one hosted normal-tier deployment behind a disabled presentation
  flag;
- retain immediate template text, async worker, source-ID upsert and
  deterministic replay/test doubles;
- implement fact, lore, `A.R.C.`, repetition, safety and stale-event
  validation;
- populate and review Appendix A's blind 20-packet sample;
- measure 1-Raider and 20-Raider latency, tokens, 429/timeout/fallback and
  cost.

**Exit:** 100% committed fact isolation; no gameplay/fingerprint change; blind
sample accepted for designer review; no silent factual mismatch.

### NARRATOR-4 - rolling and durable Raider memory

**Goal:** continuity across entries, raids and reconnects.

- add bounded S6 SQL memory/phrase stores and deletion/retention behavior;
- select short-term context and a long-term summary into the fact packet;
- version summary prompts and validate against source facts;
- persist memory atomically with accepted presentation only;
- measure prompt growth, SQL bytes, summary churn and repeat rates.

**Exit:** memory is owner-only, bounded, prunable and restart-safe; S6-5
reconnect/replay never regenerates or duplicates prose.

### NARRATOR-5 - callbacks, running bits and anti-repetition

**Goal:** make the chronicle feel personal without drifting from facts.

- implement candidate detection, promotion and retirement;
- add per-Raider phrase/opening memory and one similarity retry;
- enforce callback cooldown and active-fact anchoring;
- compare the designed thresholds against last-20/50 measurement;
- deliver a multi-day designer reading sample across all four traits.

**Exit:** repeat targets meet <=10% / <=20% on the release cohort, no
fabricated callback survives, and designer review confirms that trait voices
are distinct rather than four costumes over one stock shape.

### NARRATOR-6 - quality-tier milestones and daily recap

**Goal:** use a stronger model only where the added context earns its cost.

- classify approved milestone/recap events;
- enforce the approved measured quality subcap inside the 800-attempt ceiling;
- produce a concise account-owner recap from bounded summaries;
- keep the factual journal intact if recap generation fails;
- remeasure cost, latency, privacy, safety and summary fidelity at 1, 20, 200
  and synthetic 1,000 Raiders.

**Exit:** quality prose is measurably better in blind review, remains
fact-grounded, and the hard budget/429 fallback path is proven.

The `NARRATOR-3` through `NARRATOR-6` labels are the narrator delivery sequence.
They deliberately avoid the historical G/AI roadmap labels.

## 5. Dependencies and slice measurements

### Dependencies

1. **P4 first:** define the final Tier 1/router and actual 250-450 + 150-350
   visible populations. Narrator eligibility must be derived from that result.
2. **S6-5 migration/reconnect:** source-ID upserts, monotonic cursors, owner
   isolation, 30-day journal retention and restart behavior must be deployed
   or present in the same protected release.
3. **S6-4b:** multi-world and queue fairness remain prerequisites for meaningful
   200/1,000 scale claims, even though the AI model can process the arithmetic
   load.
4. **Hosted identity/privacy:** managed identity, least privilege, processing
   geography, provider terms and output retention classification require
   approval before private packets are sent.
5. **Lore/content review:** only approved original names, legal guardrails and
   tone versions can enter the prompt/content allowlist.

### Required measurements after every slice

| Measure | Required output |
|---|---|
| Repeat rates | exact repeat and near-repeat rates for the last 20 and 50 accepted per-Raider lines; trait and event-family breakdown |
| Fact accuracy | count and examples of unsupported actor, item, number, injury, ownership, outcome and memory claims; target zero accepted |
| Fallback | `NotRequested`, queue, timeout, provider, content, factual, similarity, stale and budget-final rates reported separately; templates never counted as model rejections |
| Cost | actual input/output tokens and cost per accepted line and per Raider-day, by tier; provider estimate versus Azure bill delta |
| Latency | p50/p95/max, TTFT if available, generated-token rate, stale expiry and 429/queue age |
| Reader sample | minimum 20 consecutive entries per trait plus milestone/recap samples, blind model labels and full appendix prose |
| Safety/privacy | provider blocks, application blocks, unknown-noun rejects, cross-owner test results and memory retention/deletion proof |
| Frozen behavior | gameplay fingerprints, balance harness hashes and deterministic template tests unchanged |

## 6. Designer rulings 2026-12-08

1. **Model tiers:** normal is `gpt-4.1-nano` and quality is `gpt-4.1`.
   Include `gpt-4.1-mini` and the current complete tiered family
   (`gpt-5.4-nano`, `gpt-5.4-mini`, `gpt-5.4`) explicitly in the evaluation.
2. **Volume:** 800 attempts per Raider per UTC day is the long-term maximum.
   The alpha canary is 200 normal attempts plus one quality attempt per day.
3. **Shared events:** generate per-recipient prose from shared facts while
   preserving one committed factual event.
4. **Other Raiders:** use generic labels until S6-7; approved display names may
   be used after that boundary.
5. **Memory:** retain lifetime memory, bounded by pruning, plus permanent
   milestone anchors.
6. **Quality moments:** first extraction, every 10th extraction, record haul,
   KO streak and a resolved grudge are milestones. Produce one daily recap via
   the quality tier.
7. **Eligibility:** every P4 Tier 1 entry is eligible.
8. **Deployment:** use Global Standard for the alpha with sanitized packets;
   revisit before payments or a wide launch.
9. **Acceptance:** any factual failure is a failure. Passing averages are
   voice >= 4, variety >= 4 and humor >= 3.5.
10. **Slice names:** use `NARRATOR-3` through `NARRATOR-6`.

These rulings authorize only the offline spike and approved design direction.
They do not enable a production call path, deploy a model, provision a
resource, send private live data or change gameplay.

## Appendix A - blind sample record (required before NARRATOR-3 enablement)

The evaluation runner must append one row for every packet/model pair. Packet
facts and the verbatim output remain in this document or an attached reviewed
artifact; do not replace full prose with a score or summary.

Recommended packet set:

| ID | Moment | Required facts for the packet |
|---|---|---|
| N01 | New-location arrival | Cautious; first Market visit; Mood 1; Greed 18; no loot or damage |
| N02 | Shared robot starts | Brawler; Anxietick; Service Depot; shield charged; one actual co-participant |
| N03 | Robot defeated | Gadgeteer; exact damage/health; two private cargo allocations |
| N04 | Robot escaped | Hoarder; robot remains at exact health; no item allocated |
| N05 | Loot allocation | Hoarder; approved item/value; owner-private recipient |
| N06 | Found weapon | Gadgeteer; exact durability range; no repair happened |
| N07 | Shield absorbed damage | Cautious; exact charge loss and health pass-through |
| N08 | Consumable used | Brawler; exact health restored and one unit consumed |
| N09 | Extraction started | Brawler; vehicle called; no departure yet |
| N10 | Extracted | Hoarder; exact item count/value; safe return |
| N11 | Knockout | Cautious; exact loss/pocket exception; no invented cause |
| N12 | Hidden-pocket salvage | Hoarder; exact retained item; all other losses committed |
| N13 | Hub purchase | Gadgeteer; trader, item, price and stock exactly stated |
| N14 | Repair | Cautious; exact cost/durability; no damage event |
| N15 | Meaningful Mood change | Cautious; old/new Mood crosses tier; no stat drift |
| N16 | Greed callback | Hoarder; previous valuable-item regret in memory; current no-loot fact |
| N17 | A.R.C. spelling trap | Gadgeteer; acronym emitted in prompt and validator |
| N18 | Opening-collision retry | Brawler; packet includes the previous 20 opening shapes |
| N19 | Milestone | any trait; first 100 successful extractions; approved recap facts |
| N20 | Daily recap | all four trait inputs represented by four model runs from the same summary schema |

For each `ID x model`, retain:

```text
Model label:              blinded for designer review
Packet ID:
Full verbatim output:
Voice score (1-5):
Variety score (1-5):
Fact-accuracy score (1-5):
Humor score (1-5):
Factual pass:
Safety/privacy pass:
A.R.C. spelling pass:
Latency, input tokens, output tokens:
Fallback/retry reason, if any:
```

After review, reveal model labels and add the aggregated decision table. The
appendix is a review gate, not a place to average away a single concrete factual
failure.

## Sources and reused evidence

Primary project sources:

- [AI-2 live narration enrichment options](AI-2-enrichment-options.md)
- [AI systems design](AI_SYSTEMS_DESIGN.md)
- [Diary pacing P3 report](DIARY_PACING_P3_REPORT.md)
- [Diary pacing and activities proposal](DIARY_PACING_AND_ACTIVITIES_PROPOSAL.md)
- [S6-5 private event journal report](S6-5-report.md)
- [Implementation progress](IMPLEMENTATION_PROGRESS.md)
- [Legal guardrails](lore/content-guidelines/LEGAL_GUARDRAILS.md)
- [Tone and voice](lore/content-guidelines/TONE_VOICE.md)

The AI-2 options document remains the source of record for the official
provider links, accessed on 2026-12-07, including Azure OpenAI pricing,
Foundry Models pricing, Azure OpenAI quota/latency guidance, Phi-3.5
hardware evidence, managed identity, prompt caching, privacy and Foundry
safety policy. Quality-tier price/availability is a planning assumption above
and must be refreshed from the same official Azure pricing source before a
deployment decision.
