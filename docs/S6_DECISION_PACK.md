# S6-D0: Durable identity, settlement and recovery

**Status:** Architecture decision pack only. No implementation is authorized by
this document.

**Prepared:** 2026-12-03

**Repository state checked:** `main` at
`dab50da0aaec6028b141dd8d6e9b05c396cce39e`; `git status --short --branch`
reported a clean worktree tracking `origin/main`. The ECON-3b work mentioned in
the task prompt is not uncommitted in this checkout.

## Authority and non-goals

S6 follows ECON-3. It is the release foundation for:

1. durable accounts and authoritative Raider state;
2. persistent unique-item inventory, stash, coins, trader stock and equipment;
3. exactly-once settlement and concurrent-request safety;
4. authenticated reconnect and recovery of missed private events;
5. restart/outage recovery without duplicate rewards or lost committed outcomes;
6. user-created Raider names and one-time traits.

This pack does not select or implement gameplay changes, hosted AI, public
matching, payments, PvP/theft, diary pacing, or balance tuning. It is also not
approval to combine BAL-4 Arm 4B with Arm 5: the served baseline remains Arm 3.

Read together with [IMPLEMENTATION_PROGRESS.md](IMPLEMENTATION_PROGRESS.md),
[START-HERE.md](START-HERE.md), and
[MULTIPLAYER_REBUILD_BRIEF.md](MULTIPLAYER_REBUILD_BRIEF.md).

## Designer rulings (2026-12-03)

The designer approved D1-D11 and added the following concrete alpha decisions:

- **Age:** the alpha line is 16+. Legal review is required before any payment
  capability.
- **Deletion:** a deleted account has a 30-day recovery period, followed by hard
  deletion.
- **Provider identity:** no provider linking in alpha. Each provider identity
  is exactly one account.
- **Outage:** deterministically complete already-started raids from committed
  checkpoints. Do not synthesize new raids for offline time.
- **Private events:** retain for 30 days.
- **Session:** use a 14-day sliding cookie session.
- **Scale:** one replica through alpha.
- **Signal spend order:** free Signal is spent before future banked Signal.
- **Alpha networking:** a public PostgreSQL endpoint is acceptable if
  restricted by firewall rules and protected by Microsoft Entra/managed
  identity authentication. Private networking and private endpoints are
  deferred to pre-launch. This avoids the VNet integration, private DNS and
  private endpoint operational/cost overhead during alpha, while the database
  still requires encrypted transport and no password-based application
  access. Public endpoint access is the larger network-exposure risk and
  requires narrowly maintained firewall rules.

These rulings resolve the corresponding open designer questions for S6.
Unless later explicitly revised, implementation planning uses the values
above.

## Executive decision summary

1. Use direct Microsoft and Google OpenID Connect sign-in for the alpha, with a
   server-side, revocable, `HttpOnly` cookie session. Do not add local
   passwords. Persist only stable provider `issuer` + `subject` identifiers
   (protected at rest), not email or provider tokens.
2. Make PostgreSQL Flexible Server the persistence target, with EF Core/Npgsql
   behind repository and unit-of-work interfaces. Run the same PostgreSQL
   image locally for integration tests; keep the fast suite on the existing
   in-memory implementation.
3. Use an append-only domain ledger plus a materialized Raider snapshot. Coins,
   free/banked Signal, unique item ownership, stash movements and settlements
   become balanced, immutable ledger entries with stable IDs.
4. Serialize each aggregate transactionally in PostgreSQL using a per-Raider
   stream version, idempotency receipt and short row-level lock/optimistic
   retry. Use a lease per active world and retain one warm tick-owning replica
   for alpha.
5. Persist every authoritative transition, not every 250 ms timer pulse and
   not only settlements. Batch due world mutations, but make each world
   revision, request receipt, settlement and outbox publish atomic.
6. On restart, restore committed checkpoints and deterministically advance
   only already-started worlds through their deadlines. Do not replay days of
   new raids while the service was down and never void a committed reward to
   recover uptime.
7. Give each account a monotonic private event cursor. Reconnect refreshes the
   snapshot first, then pages events after the cursor; SignalR is an
   invalidation signal, not the source of record.
8. Keep full private events for 30 days, retain enough snapshots/rules metadata
   for active recovery, and hard-delete deleted accounts after the approved
   30-day recovery period. Logs contain opaque IDs only.
9. Store the schema version, gameplay rules version and compatibility
   fingerprint on Raider, world and settlement records. New worlds use current
   rules; in-flight worlds retain their starting rules.
10. Run expandable, backward-compatible migrations before deployment from a
    least-privileged CI migration job. Use managed identity for PostgreSQL,
    Key Vault for provider secrets, and automated backups/PITR.
11. Hold Container Apps at one replica for alpha. More replicas become possible
    after DB leases, distributed tick ownership and request idempotency pass
    multi-replica tests; they are not enabled by this pack.
12. Keep the balance-measurement harness on a pure in-memory store/time
    provider. Require byte-identical baseline reports before durable
    infrastructure is selected for production.
13. No real-money purchase or payment integration is in scope. The durable
    model reserves a separate immutable banked-Signal bucket so ECON-3c can be
    added later without merging purchased value into free Signal.
14. The first implementation slice is storage interfaces plus in-memory parity.
    Identity and durable Raider state follow; settlement remains behind the
    existing deterministic coordinator contract until separately verified.
15. S6-D0 is complete only as a design decision pack. It changes no frozen
    gameplay, Arm 3 rules version/fingerprint, diary pacing setting, or
    production configuration.

## Current architecture and the persistence boundary

The current authoritative object graph is owned by one
`RaidCoordinator` singleton:

- `RaidCoordinator` owns process-wide dictionaries for raids, credentials,
  Handlers, trader-cycle stock and the active autonomous raid. A single
  in-process lock serializes all mutations.
- `HandlerState` owns trait seed, duty/home state, coins, stash, settled raid
  IDs, supply stock, staged supplies, owned weapons, equipped weapon, shield,
  Signal, pending nudge, processed request IDs, journal, private events and
  statistics.
- `RaidSimulation` owns the mutable shared world: seed, world items, Raiders,
  opportunities, robot, encounters, extraction state, pending Handler actions,
  deadlines and event stream.
- Settlement occurs in `RefreshAutonomousMembership`: it returns supplies,
  applies weapon/shield loss or wear, splits found weapons from stash items,
  liquidates overflow, transfers the haul, grants overflow coins, records
  statistics and emits the return journal.
- `SettledRaidIds` currently prevents repeat settlement inside the same
  process. Stable `PreparationEventIds` and `ProcessedSupportCommands` provide
  similar in-memory deduplication for autonomous economy work and Handler
  requests.
- Signal regeneration currently occurs lazily from time elapsed when a
  projection or command observes a Handler.
- `HandlerProjection` mixes a committed state snapshot, private journal and
  current raid projection. `/handler/comms` already pages by a sequence, but
  the sequence is process-local and is lost on restart.
- SignalR only sends a raid revision hint. The Vue client then polls and
  refreshes projections on a three-second interval. Reconnect also triggers a
  refresh, but the client cannot detect a journal gap after a restart because
  no durable account cursor exists.
- The balance harness constructs a coordinator with injected `TimeProvider`,
  seed and ID functions, advances every five seconds, and asserts repeated
  scheduling does not change committed statistics. A 24-hour 64-seed/two-
  Raider served-Arm-3 cohort recorded **6,176 settlements / 128 Raiders =
  48.25 raids per Raider per day**. S6-D0 therefore uses approximately 50
  settlements/Raider/day for capacity estimates.
- The live target is one warm Azure Container Apps replica. The current
  deployment has no database, migrations or restart recovery; a restart loses
  all active and historical in-memory state.

### Persistence principles

1. The domain model remains authoritative; the database stores its committed
   state, checkpoints and command receipts.
2. No mutation may become visible in the database or journal unless the
   associated asset, request and idempotency rows commit in the same
   transaction.
3. One unique item ID maps to one current owner/location/status at a time.
4. A settlement has a stable ID of at least
   `raidId + raiderId + rulesFingerprint`; an account/retry/revision cannot
   create a second settlement.
5. Signal spend and refund are explicit ledger entries, not inferred balance
   adjustments.
6. Projections and SignalR notifications are derived from committed data and
   cannot advance time, settle a raid, or allocate an item.
7. The in-memory balance harness remains deterministic and independent of a
   database, network identity provider or cloud clock.

## D1 - Identity

### Decision to make

Choose provider integration, browser session type, durable account fields,
deletion behavior and the alpha age gate.

### Options

| Option | Benefits | Trade-offs / Azure cost | Existing-code impact |
|---|---|---|---|
| **A. Direct Microsoft + Google OIDC, ASP.NET cookie session (recommended)** | Smallest dependency set; same-origin SPA does not store bearer tokens in JavaScript; OIDC providers return a stable subject; ASP.NET handles correlation, nonce and secure cookies. | Two external app registrations; two client secrets or federated credentials in Key Vault. Identity provider use is normally not the material Azure cost; Key Vault and log traffic are low at alpha volume. A server-side ticket/session store is required before multiple replicas. | Replace the development access token as the public session. Map `issuer + subject` to an internal `AccountId`. Existing authenticated Handler methods accept an internal principal instead of the development token. |
| B. Direct provider OIDC, short-lived bearer access token to a first-party API | Stateless API requests; convenient for non-browser clients later. | Tokens must be protected in the browser, refreshed, revoked and validated; browser storage/XSS risk moves into the SPA. A token gateway or backend-for-frontend is still needed to avoid CORS/provider quirks. | Larger SPA and API changes; SignalR token authentication and refresh handling must be redesigned. More places to get stale or overbroad credentials. |
| C. Microsoft Entra External ID as an identity broker for Microsoft and Google | Centralized policy, sign-in UI, claims transformation and potential future enterprise identity. | More tenant/configuration complexity and an additional control plane; may be worthwhile if S6 grows into broader account administration. External-ID pricing can change with MAU and is not needed for the alpha. | Application still receives a cookie/token, so fewer domain gains than the operational complexity suggests. Provider-specific claims and account-link rules still require tests. |

### Recommendation

Use **A**.

- Supported providers: Microsoft and Google.
- No local passwords, password reset, email verification workflow or provider
  access-token storage.
- Authentication uses authorization-code flow with PKCE. ASP.NET signs the
  user into a first-party, encrypted, `Secure`, `HttpOnly`, `SameSite=Lax`
  cookie.
- Store the ticket reference/session server-side in PostgreSQL:
  `SessionId`, opaque hashed ticket key, account ID, created/last-seen time,
  expiry and revocation reason. The cookie contains no account state or Signal.
- Rotate the session ID on sign-in and privilege change. The approved alpha
  cookie lifetime is a 14-day sliding window.
- Use antiforgery protection on every state-changing endpoint. Require same
  origin except the explicitly configured auth callback URLs.
- Account linking is disabled in alpha. Each provider identity maps to exactly
  one account and must not silently merge two Raider accounts.
- Add rate limits to sign-in completion and enrollment/creation requests.

### Recommended account fields

Required:

- `AccountId` - immutable internal UUID/ULID, never a provider ID.
- `Provider` and protected `ProviderSubject` hash - key the external identity.
  Store `issuer + subject`; do not store the raw provider token.
- `CreatedAt`, `LastSignInAt`, `DeletedAt`, account status.
- `AgeGateVersion` and `AgeConfirmedAt`; do not collect a birth date in alpha.
- `RaiderId` - one-to-one initially.
- consent/terms versions and timestamps.
- schema/data version and optional `RegionHint` only if required operationally.

Do not store unless a separately approved feature requires it:

- email address;
- provider access/refresh/ID token;
- full legal name;
- IP address in the account row;
- phone number or payment metadata;
- more than one Raider.

### Account deletion

Approved lifecycle:

1. A delete request revokes all sessions, disables sign-in and starts a
   30-day recovery grace period.
2. During grace, the Raider is paused from future autonomous admission and
   already-started settlement is completed according to D6.
3. At the deadline, hard-delete provider linkage, display name, private
   journal and Raider/account state. Retain only anonymized, non-identifying
   aggregate accounting or legally required payment records when such a
   capability exists in the future.
4. Deletion and recovery are separate idempotent commands. A provider signing
   in again during the grace period can recover only with the same provider
   subject; afterward, it creates a new empty account if alpha signup is open.

### Minimum-age line (designer draft)

Approved alpha text:

> **Age requirement:** You must be at least 16 years old, and old enough under
> the law where you live, to create an account or play an online session.

Confirmation:

> By continuing, you confirm that you meet the age requirement.

Alternative if the designer selects 13:

> You must be at least 13 years old, and meet any higher minimum age that
> applies where you live.

This is product copy, not legal advice. Legal review must confirm the minimum
age, consent/parental-consent rules and whether a birth date or jurisdiction
is required before any payment capability or public expansion. The approved
alpha line is 16+ without collecting a birth date.

### Verification impact

- Unit-test issuer/subject mapping, provider collision, deleted-account
  behavior and account/Raider one-to-one enforcement.
- Integration-test cookie issuance, rotation, revocation, expiry, CSRF and
  unauthorized private-event access.
- Keep development identity endpoints behind the existing development
  environment guard; never reuse them as production authentication.

### Trade-offs and code/test impact

- **Azure cost:** direct OIDC adds Key Vault/logging traffic but no mandatory
  identity platform at alpha scale. Entra External ID introduces a separate
  MAU service-control plane; bearer-token infrastructure shifts cost into
  refresh/session and security engineering rather than a large service bill.
- **Complexity:** server-side cookie tickets are lowest complexity for the
  existing same-origin Vue app. Durable session storage is more work than a
  self-contained encrypted cookie but is necessary for immediate revocation.
- **Code:** replace development access-token resolution with an
  authenticated `AccountId` principal at the ASP.NET boundary. Do not make
  `RaidCoordinator` depend on claims or provider SDKs.
- **Tests:** retain development-only fixtures while adding real OIDC claim
  mapping, cookie, CSRF, session and authorization integration tests.

## D2 - Storage engine

### Options

| Option | Alpha estimate and local dev | Strengths | Risks and fit |
|---|---|---|---|
| **A. Azure Database for PostgreSQL Flexible Server (recommended)** | Planning estimate: B1ms compute `~$12.41/month` plus 32 GiB storage at current list rates (`~$4.32/month`); allow `~$20-$35/month` for DB compute/storage and modest backup overage. Local parity: standard PostgreSQL container. | Strong transactions, partial/JSON indexes, row-level locking, advisory locks, JSONB for compact checkpoints, mature EF Core/Npgsql provider and managed-identity support. One engine for CI and Azure. | B-series credit behavior and connection limits need observation. HA is not included in the alpha estimate. Private networking adds network-resource complexity/cost. |
| B. Azure SQL Database | Basic starts around `~$4.90/month`; S0 around `~$14.72/month` at current list rates. Local parity is a SQL Server/Azure SQL Edge container, but SQL Server and Azure SQL are not identical in every mode. | Best Microsoft tooling integration, mature EF Core provider, managed identity, rowversion and strong transactional tooling. Lowest apparent Basic-tier entry price. | 2 GiB Basic is constrained; SQL Server local containers are heavier; some JSON/locking/index patterns differ from cloud execution. Cost rises when moving to production performance tiers. |
| C. Azure Cosmos DB serverless | Serverless is `~$0.25 per million RU`; storage is `~$0.25/GiB-month`, with optional free tier/provisioned alternatives. Alpha can be below `~$20/month` at low volume or exceed `~$100/month` if index/write amplification is high. Local parity requires an emulator and careful SDK behavior. | Natural account partitioning, global replication, hierarchical scale and append-friendly documents. | Cross-partition atomicity and item/world/trader interactions are harder. EF provider has fewer mature relational guarantees; RU cost is less predictable. A wrong partition/index design threatens exactly-once settlement or makes shared stock expensive. |

Prices are planning ranges, not quotes. Exclude Container Apps, Key Vault,
Log Analytics, private DNS/VNet, egress and the existing registry. They use
public US-dollar list prices observed 2026-12-03:

- [Azure Database for PostgreSQL Flexible Server pricing](https://azure.microsoft.com/en-us/pricing/details/postgresql/flexible-server/)
- [Azure SQL Database single-database pricing](https://azure.microsoft.com/en-gb/pricing/details/azure-sql-database/single/)
- [Azure Cosmos DB serverless pricing](https://azure.microsoft.com/en-us/pricing/details/cosmos-db/serverless/)

### EF Core versus Dapper

| Option | Recommendation |
|---|---|
| EF Core only | Best for account, schema migration and aggregate repositories. Risks accidental lazy queries/N+1 and over-persisting domain objects. |
| Dapper only | Precise hot SQL and lean startup, but migration, change tracking and aggregate transaction helpers become custom framework work. |
| **EF Core + targeted Dapper/SQL (recommended)** | EF owns schema/migrations and normal CRUD/transactions. Explicit SQL is limited to concurrency-critical operations: idempotent insert, outbox drain, event-cursor paging, world claims and trader stock decrements. |

### Recommendation

Choose PostgreSQL Flexible Server plus EF Core/Npgsql with narrow SQL for
concurrency-critical operations. Store engine access behind:

- `IAccountRepository`;
- `IRaiderRepository`;
- `IRaidWorldRepository`;
- `IItemRepository`;
- `ISignalLedger`;
- `IEventStore`;
- `IIdempotencyStore`;
- `IUnitOfWork`;
- `IClock`/`TimeProvider` remains injected.

Do not expose EF entities to `RaidSimulation`, `RaiderEconomyPolicy`, or the
balance harness. Repositories hydrate the same domain aggregates currently
held by `HandlerState`.

### Local development parity

- Production and DB integration tests use PostgreSQL.
- Fast tests use the in-memory implementation.
- SQLite is useful only for optional UI smoke tests; it is not proof of
  PostgreSQL concurrency, JSONB, isolation, locking or migration behavior.
- A `docker compose` development database is a future implementation detail,
  not part of S6-D0.

### Trade-offs and code/test impact

- **Azure cost:** PostgreSQL B1ms is predictable and the recommended alpha
  floor; SQL Basic is cheaper but has less headroom; Cosmos serverless can be
  inexpensive at a low RU rate and become less predictable as event/storage
  volume grows.
- **Complexity:** EF Core/Npgsql reduces migration and normal transaction
  work. Targeted SQL handles only the hot concurrency paths; full Dapper
  would multiply custom mapping and migration burden.
- **Code:** repository interfaces isolate all three candidates. They must be
  introduced before choosing EF entities or Cosmos containers.
- **Tests:** database-specific behavior needs PostgreSQL contract and
  concurrency tests. SQLite cannot stand in for the selected engine.

## D3 - State model

### Options

| Option | Exactly-once auditability | Complexity | Fit |
|---|---|---|---|
| A. Mutable snapshot tables only | State can be overwritten; idempotency requires separate guards. Old transitions are hard to reconstruct. | Low initial effort. | Not recommended for coins, banked Signal or ownership. |
| **B. Append-only domain ledger + materialized snapshots (recommended)** | Immutable transactions plus one snapshot/current projection. Any receipt can be explained and replayed. | Medium: outbox, sequence versions, compaction/snapshot jobs. | Best fit for current once-only invariants and future idempotency/payment audit. |
| C. Pure event sourcing without denormalized state | Maximum audit/replay capability. | High: every read rebuilds or depends on projections; schema evolution and operational replay are harder for a small alpha. | Defer; use event-sourced principles only where needed. |

### Recommendation

Use option B. Separate authoritative concepts:

1. `account` and `external_identity`;
2. `raider_stream` with `StreamVersion`;
3. `world_stream` with seed, rule versions, deadlines and `Revision`;
4. `domain_transaction`:
   - immutable transaction/receipt ID;
   - aggregate type and aggregate ID;
   - expected/committed stream version;
   - operation/request type;
   - rules version/fingerprint;
   - author (`system`, `Handler`, migration);
   - server timestamp;
5. transaction entries:
   - **coin entry:** amount delta, balance source (`earned`, `sale`,
     `purchase`, `repair`, `refund`, `overflow liquidation`);
   - **Signal entry:** free amount delta or banked amount delta; source and
     charge/refund reason;
   - **item entry:** unique item ID, previous ownership/location/status,
     new ownership/location/status, quantity for stackables only;
   - **Raider/world state entry:** snapshot pointer or state patch;
   - **journal entry:** durable private event with account sequence.
6. materialized current projections:
   - `raider_snapshot`;
   - `item_instance`;
   - `owned_supply_stack`;
   - `active_world_checkpoint`;
   - `trader_cycle_stock`;
   - private event cursor.

### Exactly-once settlement shape

The settlement transaction for `settlement:{raidId}:{raiderId}` includes all
of the following or none:

- insert settlement receipt with a unique key;
- move field inventory items to stash, loss, pocket or owned equipment;
- apply weapon wear/loss and shield wear/loss;
- return unused field supplies;
- apply stash overflow sale and coin delta;
- update statistics and last-return summary;
- append the private journal entries;
- append world/Raider stream versions;
- enqueue the outbox notifications.

`item_instance` retains:

- globally stable item instance ID;
- catalog ID;
- item class (`equipment`, `stash`, `stackable-supply`);
- owner Raider or shared-world owner;
- location (`world`, `field`, `stash`, `equipped`, `staged`, `consumed`,
  `sold`, `lost`);
- durability/current condition for equipment;
- last transaction and allocation/settlement IDs.

Stackable consumables use a unique transaction/lot ID but not one row per
physical unit unless item-level custody later requires it. A database check or
derived query must never allow their aggregate quantity to become negative.

### Signal model

Maintain two balances:

- `FreeSignal`: passive grants and promotional/admin adjustments;
- `BankedSignal`: future purchased value, kept separate even if it has the
  same gameplay spending effect.

Spend order is resolved for alpha design: free Signal is spent before future
banked Signal. D3 guarantees that the order and origin are durably recorded.
Refunds return value to the same bucket/source required by the original
transaction. No payment processor, purchase endpoint or real-money balance is
in S6.

### Existing-code impact

- Break `HandlerState` into a persisted aggregate/snapshot plus transient
  scheduling view.
- Replace `HashSet<string> SettledRaidIds`, `ProcessedSupportCommands`,
  preparation event sets and `JournalIndexes` with durable unique constraints
  and request receipts.
- Keep `HomeStash`, `OwnedWeapon` and `RaiderEconomyPolicy` as domain/value
  types; make their changes part of one transaction instead of direct
  in-memory collection mutation.
- Add stable transaction IDs to every autonomous errand commit.

### Trade-offs and code/test impact

- **Azure cost:** ledger plus snapshots consumes more storage and writes than
  mutable rows, but retention and table partitioning make growth predictable.
  A pure event-sourced model has still higher read/replay/operational cost;
  snapshot-only storage has lower cost at the expense of auditability.
- **Complexity:** option B adds an outbox, stream version and compaction, but
  avoids the projection/replay framework required by pure event sourcing.
- **Code:** the current direct collection and balance mutations in
  `HandlerState` become a command handler plus one transaction.
- **Tests:** property/conservation tests must prove that applying a durable
  transaction once or replaying its receipt produces the same state and
  exactly the same balances/items.

## D4 - Concurrency and ownership

### Options

| Option | Multi-replica safety | Complexity | Recommendation |
|---|---|---|---|
| A. One in-process actor per Raider and one actor per world | Excellent inside one replica when all traffic routes to the actor; no database proof by itself. | Highest distributed-system complexity: actor placement, timers, passivation, virtual actors or durable mailbox. | Premature for the alpha. |
| **B. Optimistic aggregate version + short DB transaction/row lock (recommended)** | Works across HTTP replicas and tick workers. A conflict reloads/retries the bounded command; idempotent receipts make response retry safe. | Medium. | Recommended. |
| C. Keep one global process lock and one Container Apps replica | Matches today and is simplest. | Database durability can be correct, but it remains a single failure domain; code still silently assumes one process. | Acceptable alpha deployment constraint, but not acceptable as the only correctness mechanism. |

### Recommendation

Use B, while deploying one tick-owning replica initially.

#### Handler request flow

1. Validate authenticated account and Raider.
2. Read `command_request` keyed by
   `(accountId, commandType, requestId)`.
3. If present, return the persisted response/status byte-for-byte.
4. Lock/load the Raider stream and relevant active world/trader state.
5. Validate against the current committed snapshot, apply one domain command
   and append ledger/outbox rows.
6. Commit the response, state version and request receipt atomically.
7. Retries see the receipt even if the first HTTP response was lost.

Request IDs remain stable UUID/ULID values. They are scoped to account and
command type, not globally trusted. Rejections such as `insufficient_signal`
are durable idempotent receipts and do not apply later when balance changes.

#### Autonomous tick interleave

- Each world has a durable owner lease
  `(leaseOwner, leaseExpiresAt, revision)`.
- Only the lease owner may advance a world. A worker renews the short lease
  while processing a batch.
- A due Handler action committed while a world tick is running is consumed in
  the next transaction based on stable command sequence/time.
- A world tick and its Raider settlement(s) use a database transaction and
  unique settlement key. If one participant settles but the transaction for
  the shared world commits, every affected participant's stream version and
  item movement must be included or explicitly queued atomically.
- Shared trader stock uses conditional update/row lock against
  `(cycleIndex, catalogId)`, inside the purchase transaction. No in-memory
  `TraderCycleStock` dictionary remains authoritative.
- Use bounded optimistic retries for transient version conflicts. Poison or
  exhausted commands become visible errors/operations events, never success
  shaped fallbacks.

#### Multiple replicas

The database design permits multiple read/API replicas. During alpha:

- minimum and maximum replicas remain one for world ticking;
- the startup coordinator fails closed unless it acquires the global tick
  lease or is configured as a read/API-only replica;
- enabling a second replica requires the lease and outbox tests in D11.

This is safer than assuming sticky sessions or SignalR connection affinity
will preserve mutation ownership.

### Trade-offs and code/test impact

- **Azure cost:** PostgreSQL optimistic concurrency/leases require no extra
  message broker for the alpha. A durable actor platform would add service,
  state-store and operational cost. One replica minimizes alpha compute cost
  but is not a correctness substitute for leases.
- **Complexity:** optimistic concurrency has bounded retry and unique-key
  semantics that are easier to inspect/test than distributed actors, while
  retaining a path beyond one replica.
- **Code:** request receipts move from dictionaries to unique database rows;
  world and Raider stream versions replace the global assumption that the
  coordinator lock protects all state.
- **Tests:** parallel same-Raider, same-world and same-stock requests are
  mandatory. Multi-process tests must show only one world lease owner at a
  time.

## D5 - Tick persistence and write volume

### Options

| Option | Recovery | Write cost | Assessment |
|---|---|---:|---|
| A. Persist every 250 ms `AdvanceRaids` poll | Exact state but almost all writes are no-ops. | Unnecessarily high; serializes against DB latency. | Reject. |
| **B. Persist every authoritative transition, batch due work (recommended)** | Each committed event/checkpoint survives. No-op timer pulses do not write. | Moderate and proportional to actual raids/events. | Recommended. |
| C. Persist only at settlement | Low write volume. | In-flight raids, stock, commands and item allocations are lost or have to be replayed from stale state. | Reject for S6 guarantees. |

### Recommendation

One transaction per material world/admission/admission-to-settlement transition,
with:

- expected and committed world revision;
- deterministic seed and already-consumed RNG contexts;
- next due deadlines;
- compact JSON checkpoint only for fields not normalized;
- append-only command/event/outbox rows.

Workers can process all transitions due in a five-second or 30-second batch,
but never combine unrelated aggregate failures into a single all-or-nothing
job unless the batch is small and safe. A single database round trip may
persist multiple row changes.

### Volume estimate

Base:

- approximately 50 settled Raider raids/day;
- one to two Raiders per world;
- world duration no more than 22 minutes plus staged/home time;
- normal timer polls do not imply database writes.

| Load | Raider settlements/day | Shared world starts/day | World transition commits/day, rough | Settlement + event rows/day, rough |
|---|---:|---:|---:|---:|
| 500 Raiders | 25,000 | 12,500-25,000 | 250,000-1.25 million | 1.5-4 million |
| 5,000 Raiders | 250,000 | 125,000-250,000 | 2.5-12.5 million | 15-40 million |

Assumptions behind the ranges:

- 20-50 material world checkpoints per raid, including decisions, hazards,
  combat/admission/extraction transitions;
- 10-40 private events per Raider raid;
- 8-25 material ledger/item/snapshot rows per settlement plus one or more
  outbox events.

At 5,000 Raiders this implies only a few hundred material commits/events per
second on average, but the hot path is bursty around five/30-second schedule
boundaries. PostgreSQL B-series is adequate to validate 500-player alpha load,
not certified for 5,000. Load tests must use the actual table/index shape
before selecting production compute.

### Batching and retention controls

- Bulk-insert immutable private events and outbox rows from a committed batch.
- Never batch across an idempotency boundary that makes partial retry hard.
- Keep the current snapshot small; event history stays in separate
  indexed-by-cursor tables.
- Add retention/partition jobs after a stable event volume is measured.
- Measure DB p50/p95 commit latency, transactions/second, WAL, deadlocks,
  checkpoint lag, connection use and table/index growth.

### Trade-offs and code/test impact

- **Azure cost:** no-op timer writes would turn B1ms into a needless hot
  database workload. Material-transition batching targets the storage ranges
  above without requiring the 250 ms loop to be a database loop.
- **Complexity:** settlement-only is simpler but breaks in-flight recovery;
  transition persistence is moderate work because every mutation requires a
  checkpoint boundary.
- **Code:** split `AdvanceRaids` into pure due-work selection/domain execution
  and a repository commit; no projection or timer method may own persistence.
- **Tests:** volume/load tests should count transactions and rows per
  simulated raid, while the deterministic balance report remains independent
  of actual database timing.

## D6 - Restart and outage policy

### Options

| Option | Outcome | Risk |
|---|---|---|
| **A. Resume committed in-flight world deterministically (recommended)** | Restore the checkpoint/seed/rules and process due transitions against server time. Preserve committed items and settle once. | A world may resolve while the service is down; clients learn after reconnect. Startup catch-up must be bounded/observable. |
| B. Void the raid and refund/restore pre-raid assets | Easy operator story; protects a player from outage timing. | It invents or reverses outcomes, must track every tentative ownership/item move, and conflicts with “no lost committed outcomes.” |
| C. Deterministic replay all offline time, including future raids | Produces uninterrupted autonomous progression even during outages. | Potentially huge replay, new trader cycles and many autonomous decisions must be reconstructed; operational recovery can become a second simulation service. |

### Recommendation

Use A, with no full autonomous catch-up.

1. Every accepted Handler request is committed before success is returned.
2. On startup, load:
   - active world checkpoint, seed and starting rules version;
   - each participant's admitted loadout and state;
   - committed commands and last processed sequence;
   - next deadlines and settlement receipt state.
3. Acquire the durable world lease, then process due events in deterministic
   deadline order through no later than the current recovery time.
4. Use terminal settlement IDs and item ownership transaction IDs to make a
   partially recovered/previously committed settlement a read/no-op.
5. Publish the private outbox event after commit; a crash before notification
   only delays delivery because the client later reads by cursor.
6. Once the in-flight raid settles, do not synthesize new raids for the time
   the service was down. Put the Raider at Home with a new
   `HomeAvailableAt` based on the recovery time plus the normal applicable
   Hub/policy interval. This point needs final designer approval.
7. Signal passive income accrues from a persisted `LastSignalAccrualAt` and
   normal cap when the account is next processed. This is account balance
   behavior, not a gameplay catch-up raid.

### Guarantees

- DB commit is the outcome boundary.
- A retry after a commit returns the stored receipt.
- A crash before the transaction commits leaves all related changes uncommitted.
- A committed item allocation cannot be awarded a second time because
  `itemId + ownershipTransactionId` and settlement ID are unique.
- A committed settlement cannot be lost because world/Raider snapshot state
  and the settlement receipt share a transaction.
- A notification crash cannot lose an event because durable journal/outbox
  delivery is independent of SignalR.

### Open outage policy question

The designer must approve whether a restarted in-flight raid reaches its
normal deadline outcome immediately or pauses while the service is down. The
recommendation is immediate deterministic resolution because pausing requires
changing all world deadlines and server-owned time semantics and can grant a
Handler an outage-only rescue. Neither option authorizes offline future raids.

### Trade-offs and code/test impact

- **Azure cost:** deterministic checkpoint recovery uses existing PostgreSQL
  capacity; void/refund needs another compensation workflow; full offline
  replay can create a large burst of compute, writes and database throttling.
- **Complexity:** resumable in-flight worlds require durable deadlines and a
  lease. They are less complex than replaying an arbitrary Home/raid sequence
  for days.
- **Code:** `RaidSimulation` must be reloadable from a checkpoint and rules
  version; startup recovery consumes due events before notifications.
- **Tests:** restart at every material settlement boundary, kill before and
  after commit, replay receipts, and verify a recovery run never starts
  unrelated future raids for outage time.

## D7 - Reconnect and missed events

### Options

| Option | Client recovery | Trade-off |
|---|---|---|
| A. Keep SignalR notifications only | Lowest server work. | Loses private events on disconnect; violates reconnect recovery. |
| **B. Durable event cursor + snapshot resync (recommended)** | Correct recovery after app sleep, restart and multi-device reconnect. | Requires event retention, pagination and snapshot protocol. |
| C. Replay full journal on every projection | Simple prototype behavior. | Payload and read cost grow without bound. |

### Recommendation

Use one `PrivateEventSequence` per account/Raider stream.

1. Sign-in returns an authoritative snapshot:
   - snapshot version/time;
   - account/Raider stream version;
   - active raid world revision;
   - latest private event sequence;
   - retained window floor.
2. Client requests
   `/api/account/events?after={sequence}&limit=200`.
3. Server pages in strict sequence order. `sourceEventId` remains idempotent for
   AI enrichment updates; sequence determines delivery and cursor progress.
4. Client merges by source ID and advances its local cursor only after
   applying a contiguous page.
5. SignalR delivers only `SnapshotChanged` and latest revision/sequence hints.
6. On reconnect, client fetches the snapshot and pages from its saved cursor.
7. If the requested cursor predates the retention floor, server returns an
   explicit `cursor_expired` response with a replacement snapshot and reset
   sequence. This is not a silent fallback.
8. For multiple tabs/devices, each stores its own local cursor. Server account
   state still has one authoritative sequence; do not treat “client ack” as a
   gameplay commit.

The existing paged comms endpoint and `mergeJournal` provide a partial pattern,
but the sequence must move from a process-local journal index to a durable
account stream.

### Target retention

- 30 days of full private journal/diary detail in hot storage.
- Active snapshots, latest return summary and account state are retained while
  the account exists.
- Database PITR/backup retention is a recovery control, not a user event feed.

### Trade-offs and code/test impact

- **Azure cost:** a cursor uses cheap sequence-indexed rows but the 30-day
  journal is a visible storage driver. SignalR-only is cheaper and invalid;
  a full projection replay saves no durable event design but increases
  transfer/database read cost.
- **Complexity:** snapshot plus paged cursor is a modest addition to the
  existing `/handler/comms` and client merge behavior.
- **Code:** introduce `event_sequence`, `snapshot_version`, retention-floor and
  reset responses; SignalR becomes a change notification.
- **Tests:** reconnect from current, stale and expired cursors; page-boundary
  ordering; AI enrichment replacement; two-device independent cursors.

## D8 - Retention and privacy

### Options

| Option | Privacy | Operations |
|---|---|---|
| A. Retain all private data forever | Simplest code path. | Highest breach/storage and deletion risk; not acceptable. |
| **B. Short hot retention + account data deletion + anonymized accounting (recommended)** | Minimizes personal data while preserving recovery and operational evidence. | Requires scheduled cleanup, deletion receipts and retention tests. |
| C. Only current snapshot, no event history | Very low storage. | Cannot meet reconnect, support, settlement-audit or user expectation. |

### Recommended data classes

| Data | Retention recommendation | Deletion behavior |
|---|---|---|
| External identity subject hash, session and account records | While account exists; sessions expire at policy | Revoke immediately; erase identity mapping after recovery grace |
| Raider state, items, coins, Signal and active world | While account exists | Delete at final account deletion unless needed to complete a started raid |
| Full private journal/diary | 30 days hot | Delete with account or retention job; recovery after 30 days uses snapshot, not old detail |
| Request/idempotency receipts | At least long enough to outlive client/network retries; recommended 30 days | Delete with account after grace |
| Rules/fingerprint and anonymized balance telemetry | 13 months proposed for alpha operations; no identity | Keep only opaque cohort/aggregate IDs |
| Application logs/traces | 14-30 days proposed | No provider tokens, email, cookies, access tokens, full IP, display names or journal bodies |
| DB PITR/backups | 7-14 days proposed | Operationally expirable and access-controlled; not selectable as account data by clients |

### Privacy controls

- Encrypt at rest with Azure-managed keys at minimum.
- Treat `issuer + subject`, session secrets and provider client secrets as
  sensitive; prefer HMAC/hash or encryption rather than raw searchable values.
- Structured logs use `AccountId`, `RaiderId`, `raidId`, item transaction ID and
  request receipt ID. IDs are opaque and not provider identities.
- Never log cookies, bearer tokens, OIDC claims, journal text, stash contents
  or player-supplied names in normal logs.
- The database role used by the app cannot manage identity, backup, firewall or
  migrations.
- Account export, if offered, provides current snapshot and retained private
  events, not internal provider tokens or security receipts.

Event retention and deletion recovery are approved at 30 days. The remaining
log, anonymized-accounting and operational backup durations require legal and
designer confirmation before public alpha.

### Trade-offs and code/test impact

- **Azure cost:** 30-day hot events plus 7-14-day PITR control storage without
  making all private data permanent. Forever-retention is the costliest and
  highest-risk option; snapshot-only fails recovery.
- **Complexity:** cleanup, tombstones and privacy-safe logs require background
  jobs and support procedures, but are cheaper and safer than retrofitting
  deletion later.
- **Code:** add data classification, retention dates, redaction/anonymization
  paths and a deletion status to the account/Raider repositories.
- **Tests:** verify account deletion, retention cutoff, cursor behavior after
  purge, and that test/log output contains no provider tokens or personal
  fields.

## D9 - Migration and versioning

### Options

| Option | Gameplay continuity | Operational cost |
|---|---|---|
| **A. Version every active aggregate; migrate compatibility changes explicitly (recommended)** | Existing worlds finish on their starting rules. New raids use new rules. | Requires rule/fingerprint columns and migration test fixtures. |
| B. Upgrade all active and historical state eagerly | One current version simplifies queries. | Can reroll, invalidate or change already committed outcomes. |
| C. Reset data on every rules/schema version | Easy during a lab experiment. | Violates release persistence and destroys committed ownership. Only an alpha-only operator action, never the default. |

### Recommendation

Store:

- global `SchemaVersion`;
- content/rules version and fingerprint on Raider snapshot;
- rules/content version and fingerprint on every active world;
- rules fingerprint on settlement, trade, item transfer and Signal charge;
- migration version and migration result.

Policy:

- schema changes use expand-and-contract migrations;
- new code reads both old/new schema during the transition release;
- new writes populate the new shape;
- destructive column/table removal occurs in a later deployment;
- an in-flight world never changes rules/fingerprint;
- a at-home Raider keeps durable assets unchanged when gameplay rules change.
  A migration maps state only if a proven, deterministic transformer exists;
  otherwise it receives a `NeedsReview` flag and is not silently reset;
- new worlds use the server's current served rules version;
- historical settlements remain queryable under the version/fingerprint that
  produced them.

### Alpha reset switch

Provide a separately reviewed, environment-gated operator command in a later
slice:

- disabled outside an approved disposable alpha environment;
- requires a migration role, typed target environment/confirmation and backup;
- records who/when/reason in an operator audit;
- clears accounts/Raiders only for pre-public or explicit alpha reset windows;
- cannot run automatically as part of app startup or CI.

The existence of a reset switch is not authority to lose a committed public
outcome.

### Trade-offs and code/test impact

- **Azure cost:** expand/contract migrations avoid a parallel database and
  emergency restores; resets themselves are free but operationally unsafe.
  Backups/restores and non-production migration clones are the cost of
  confidence.
- **Complexity:** compatibility migrations are more work than eager upgrades
  but protect deterministic outcomes and the active-world boundary.
- **Code:** rules/schema version fields must be part of snapshots, world
  checkpoints and receipts, not only constants in `RaidSimulation`.
- **Tests:** old-checkpoint/new-code, old-receipt retry, forward/backward
  schema window and reset-refusal tests are required before public state.

## D10 - Deployment, networking, secrets and backups

### Options

| Option | Security and availability | Cost/complexity |
|---|---|---|
| **A. Container Apps + public PostgreSQL endpoint with firewall rules and Entra/managed identity (approved for alpha)** | Reuses the active compute platform and removes DB password rotation while avoiding private DNS/VNet setup. | Wider network exposure; firewall rules must be narrow, reviewed and paired with Entra-only application access and encrypted transport. The public endpoint still appears in cloud inventory. |
| B. Container Apps + private PostgreSQL via VNet/private endpoint | Stronger network isolation and no public database endpoint. | Recommended before public launch; deferred for alpha to avoid VNet integration, private DNS, private endpoint and additional managed-network setup/cost. |
| C. Move to App Service | A familiar durable deploy target with easy slots/integration. | Current quota blocked B1/F1 in tested regions; the live target has already moved to Container Apps. Re-evaluation is not required for S6. |

### Recommended topology

- One Container Apps environment and one warm app replica for alpha.
- A PostgreSQL public endpoint is accepted for alpha, restricted to explicit
  Container Apps/GitHub/operator firewall rules. Public access is disabled for
  all identities not in those rules; the database accepts encrypted Entra
  connections, not a password-based application login.
- Container Apps system-assigned or user-assigned managed identity.
- PostgreSQL Microsoft Entra authentication for runtime.
- Key Vault references for Microsoft and Google OIDC client secrets; no
  provider or DB secrets in appsettings, image layers, workflow variables or
  documentation.
- CI OIDC remains the deployment identity. It is separate from the app's
  managed identity.
- Application identity has data-plane read/write only.
- Migration identity has schema migration rights only; it is not usable by the
  running app or sign-in flow.
- Automated backups and PITR enabled; proposed initial retention is 7 days,
  subject to provider/region validation.
- Log Analytics receives structured operational events without personal data.

Private networking and private endpoints remain the pre-launch target. The
alpha choice saves VNet-integration/private-DNS/private-endpoint setup and its
incremental Azure resource cost, not the PostgreSQL compute/storage estimate
in D2. The trade-off is operational firewall maintenance and a smaller
network-isolation margin; a public endpoint does not permit broad `0.0.0.0/0`
access.

### CI/CD migration step

Proposed order:

1. Build once and run unit/web/content tests.
2. Publish combined artifact.
3. Run PostgreSQL migration in a dedicated GitHub environment with approval.
4. Verify migration/version health and backward compatibility.
5. Deploy exact tested image.
6. Run smoke checks for auth callback, snapshot read, cursor read, idempotent
   no-op request and DB health.
7. Never run a destructive migration automatically.

Database credentials are acquired through workload identity or a short-lived
secret; no long-lived SQL password is added to GitHub.

### Trade-offs and code/test impact

- **Azure cost:** public endpoint plus firewall rules avoids private endpoint,
  private DNS and VNet-integration resources during alpha but does not change
  the D2 database estimate. PostgreSQL HA/read replicas are not recommended
  unless measured availability requires them.
- **Complexity:** the approved alpha path has less network setup but requires
  disciplined firewall ownership. Pre-launch private networking removes that
  endpoint exposure at additional setup and resource cost. Moving to App
  Service does not resolve the current quota blocker.
- **Code:** connection factories, token refresh and migration startup are
  infrastructure adapters; domain services remain unaware of Key Vault.
- **Tests:** pipeline verification must fail on migration errors, missing
  managed identity, broad firewall rules and destructive migration drift.

## D11 - Test strategy

### Options

| Option | Benefits | Cost/complexity/risk |
|---|---|---|
| A. In-memory suite only | Fastest and cheapest. | Lowest Azure cost, but it cannot prove migrations, locks, crash commit boundaries or deployed identity configuration. Reject as the S6 acceptance suite. |
| **B. In-memory suite plus mandatory PostgreSQL contract/integration suite (recommended)** | Preserves fast deterministic checks and verifies real DB behavior. | CI PostgreSQL container adds runtime but little cloud cost. Split jobs prevent the two suites from slowing or contaminating one another. |
| C. Run all tests through PostgreSQL | Closest to production for every test. | Higher local/CI cost, slower, less deterministic diagnostics, and repeated timing exposure in the balance harness. Reject for the full suite. |

Use protected production smoke only after B passes. It verifies identity,
Key Vault, private DB, migration, reconnect configuration and read-only health;
it must never create a real Raider or mutate one for a routine check.

### Invariants and crash tests

Add focused tests for:

- two concurrent identical `requestId` actions: one debit/change, identical
  stored response;
- two different actions at insufficient Signal: deterministic winner/no
  duplicate debit;
- tick and Handler request on the same Raider: no lost update;
- two Raider purchases from the last trader stock unit: one succeeds;
- settlement request, response loss and retry: one item movement and one
  reward;
- crash/termination at:
  - before request receipt commit;
  - after balance debit but before pending nudge;
  - after item allocation before outbox;
  - after settlement before notification;
  - after restart load but before lease renewal;
- world and settlement loaded on a different process/replica;
- cursor pages, concurrent events, AI enrichment update by source ID and
  `cursor_expired`;
- deletion during active raid, recovery-grace sign-in and final hard delete;
- versioned in-flight world finishing after a served-rules upgrade;
- PostgreSQL uniqueness, foreign keys and negative-balance/quantity checks.

### Balance harness requirement

The balance harness remains wired to:

- `TimeProvider`;
- seeded `RaidSimulation`;
- pinned trader seed;
- pinned next ID;
- injected pre-decision hooks;
- the in-memory coordinator/store.

Before implementation moves past S6-1, require:

1. the no-Signal served-Arm-3 report to remain byte-identical;
2. deterministic full and targeted fingerprints to remain unchanged;
3. the same seeds, IDs, settlement windows and scheduling cadence;
4. DB implementation tests to be separate and non-report-producing.

The existing report generator is not the place to measure PostgreSQL or
Container Apps network behavior.

### Code and test impact

- Add a reusable repository contract suite implemented by in-memory and
  PostgreSQL stores.
- Keep fast gameplay/content tests free of Docker and Azure dependencies.
- Add an integration-test category and CI service container for PostgreSQL.
- Keep crash tests deterministic by injecting failpoints after explicit
  transaction phases, not by killing arbitrary code without a named boundary.
- Add a no-personal-data log assertion and an exact output/fixture comparison
  around the balance harness.

## Proposed S6 slice plan

Each slice is independently verifiable and must stop for review before the
next one unless the designer explicitly approves continuation.

### S6-1 - Storage interfaces and in-memory parity

- Extract repository/unit-of-work/clock interfaces without changing behavior.
- Keep the same domain types and deterministic coordinator policy.
- Add a durable-model contract suite and an in-memory implementation.
- Acceptance: existing server suite, web build and no-Signal balance report are
  byte-identical; no DB, auth, schema or runtime version changes.

### S6-2 - External identity and durable sessions

- Add Microsoft/Google OIDC, account/external identity/session tables and one
  Raider/account constraint.
- Retain development identity only in Development/LiveTesting.
- Acceptance: cookie rotation/expiry/revocation, CSRF, provider-collision and
  private-route authorization integration tests.

### S6-3 - Durable Raider snapshot

- Persist home/Raider state, coins, Signal, items, owned equipment, supply
  stock, staging, shield and rule/fingerprint version.
- Add crash-safe snapshot load/save; still one replica.
- Acceptance: server restart restores a Raider without a reward or request
  loss; parity and deletion semantics pass.

### S6-4 - Durable active world and atomic settlement ledger

- Persist active world checkpoint, seed, deadlines, world revision and
  leases.
- Convert settlement, economy errands, stock and Signal changes into one
  transactional ledger receipt.
- Acceptance: D11 crash/duplicate/concurrent tests; exact once-only items and
  balances; existing balance fingerprints stay frozen in the in-memory path.

### S6-5 - Durable private event cursor and reconnect

- Persist private event stream, sequence, snapshot reset response and outbox.
- Add client reconnect cursor/resync.
- Acceptance: missed events recover in order after reconnect/restart, AI
  enrichment updates remain source-ID idempotent, 30-day expiry is explicit.

### S6-6 - Outage/restart policy and operational controls

- Implement active-world deterministic recovery, no full offline catch-up and
  lease takeover.
- Add backup/PITR, migration job, health/readiness, operator reset gate and
  retention jobs.
- Acceptance: controlled crash/restart and two-process lease tests; no
  duplicate reward, lost committed item or indefinite lease.

### S6-7 - Player-created Raider names and one-time traits

- Add server-validated name input and one-time seeded trait.
- No rename until a separate decision; identity-independent display text.
- Acceptance: retry-safe creation, forbidden/length rules, no trait reroll,
  lore/legal validation and mobile populated state.

### S6-8 - Public alpha gate

- Minimum age/copy/legal/privacy approval, external support/deletion process,
  backups, migration rollback drill, load testing, retention jobs, production
  ingress/auth and operational runbook.
- No payments. No public launch until this review is passed.

## Risk list

1. **Global mutable world state:** the current `RaidCoordinator` scope is
   one process and must be split into account, Raider, world and shared-stock
   aggregates.
2. **Settlement atomicity:** many current collection mutations happen in one
   method without an explicit transaction boundary.
3. **Shared stock/order:** finite trader stock must become a database
   resource; deterministic arrival priority must not be replaced by request
   arrival under concurrency.
4. **Double tick ownership:** two replicas without leases can advance the same
   world and duplicate rewards.
5. **Lazy Signal regeneration:** it must become persisted accrual state or be
   calculated from a durable timestamp with a transactional receipt.
6. **Notification loss:** asynchronous AI and SignalR callbacks cannot be the
   source of truth.
7. **Migration/rules drift:** old world checkpoints and fingerprints must not
   be replayed under new rules.
8. **Deletion versus audit ledger:** privacy deletion and immutable financial/
   ownership history need a documented tombstone/anonymization boundary.
9. **Future banked Signal:** free and purchased values must not be combined
   before the purchase/refund policy exists.
10. **Provider claim instability:** Google/Microsoft name/email claims may
    change; only issuer/subject is identity.
11. **Cost uncertainty:** ledger/event retention is the main DB-growth driver,
    not account rows.
12. **Outage catch-up:** full virtual-time replay could overload recovery and
    surprise players; only in-flight recovery is recommended.
13. **Balance harness contamination:** database/network time or generated
    IDs would destroy byte-identical measurements.
14. **Live deployment topology:** the present one-replica app is restart-safe
    only after S6-6; autoscaling remains dangerous before then.

## Designer-only questions

1. Is a simple 16+ age attestation legally sufficient for the target regions?
2. Should a Raider returning after a long outage enter Home immediately and
   wait the normal interval, or remain ready for the next admission pulse?
3. Should the user be offered export in addition to the approved 30-day
   private journal retention?
4. Is opaque anonymized balance/accounting retention required for 13 months,
   and what legal regime governs deletion?
5. May a rule change retain existing Raider state by default, with no reset,
   until an explicit migration exists?
6. When payments eventually exist, must unspent purchased Signal ever be
    refundable?
7. Are names immutable after creation? The slice plan recommends no rename
    until a later moderation/security decision.
8. Which exact regions, age/consent rules and privacy-policy jurisdictions
    must be supported before public alpha?

## Frozen invariants for the S6 implementation

S6 must not change:

- the autonomous zero-player model or Handler's limited Signal interaction;
- served BAL-4 Arm 3 gameplay values;
- `desperanza-bal-4-arm3-econ3b-v1` and its compatibility fingerprint unless a
  separately approved gameplay step requires a version change;
- trader-only Temptrest;
- once-per-raid weapon wear;
- deterministic ownership, unique item IDs and allocation ties;
- once-only settlement, extraction/KO/pocket semantics and no PvP/theft;
- stash, equipment, shield, supply, repair and economy decision rules beyond
  persistence-preserving equivalents;
- diary pacing: production selection remains off;
- A.R.C. spelling with periods in player-facing content;
- the in-memory balance harness's output and deterministic inputs;
- the absence of real-money payments, checkout or automatic Signal purchase.

Any proposed departure from these invariants is a new decision, not an
implementation detail.

## Recommended approval record

Before S6-1 begins, the designer should approve or revise:

- D1 provider/session/age/deletion package;
- D2 PostgreSQL + EF Core;
- D3 append-only ledger + snapshots and two-bucket Signal model;
- D4 optimistic concurrency + world leases + one alpha replica;
- D6 outage catch-up boundary;
- D7/D8 30-day private event retention and deletion grace;
- D10 private networking, managed identity, backup retention and migration
  approval environment.

Approval of this pack authorizes design direction only. Each implementation
slice still requires its own bounded implementation authorization.
