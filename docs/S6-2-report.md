# S6-2: Handler race and identity

**Status:** **COMPLETE for Microsoft** (designer verified on the live site on
2026-12-05: sign-in, sign-out, revoke-all and delete account). Google is
deferred. S6-1 was approved by the designer on 2026-12-04.

## S6-2c follow-up (2026-12-04)

Microsoft-only hosted sign-in is the approved current scope; Google and Key
Vault are deferred. Provider keys remain `Identity:Microsoft:ClientId` and
`Identity:Microsoft:ClientSecret`, with Container Apps secret references.
The [operator checklist](S6-2-identity-setup.md) supersedes the earlier
both-provider/Key Vault setup and includes the exact callback, portal setup,
rotation and manual personal-account/revoke-all verification.

Optional-provider startup/rendering, disabled route 404s, Microsoft's actual
common-authority issuer validator, and HTTPS behind the observed exact ingress
peer are covered by the S6-2c tests. Disabled callbacks no longer fall through
to the SPA; provider failures return a sanitized 400 with a provider-only
warning. Image deployment suppresses resource output and preserves existing
secrets/environment variables. No live deployment/restart was performed.
See the [progress checkpoint](IMPLEMENTATION_PROGRESS.md) for current
verification evidence: the full server suite passed 711/711, web tests passed
41 with two Windows Bash skips, type-check/build and `git diff --check` passed,
and the eight-seed parity SHA-256 remained
`7048D6B5E826FDB8C87160053913C902643F947A0A3A53F728BAB25A434BCB98`.
Real deployed personal-account sign-in, post-revision
ingress peer confirmation, and the earlier deletion/isolation/age-text
acceptance checks remain separate; this does not complete broader S6-2.

### Designer live acceptance (2026-12-05)

The designer completed the Microsoft live-site acceptance for sign-in,
sign-out, revoke-all and account deletion. This closes S6-2 for the currently
approved Microsoft-only scope. Google remains explicitly deferred; this
completion does not authorize Google, Key Vault, Production gameplay or any
database migration by itself.

## Investigation

### S6-2e ingress/hosting follow-up (2026-12-05)

Live revision 7 reports LiveTesting in Azure configuration, health and startup
logs. The previous DEVELOPMENT header was cosmetic; HTTPS provider discovery
returns 400 `HttpsRequired`. Socket evidence shows a loopback app hop and
platform upstream peers `.23`/`.33`; request-level log confirmation is pending
the reviewed deployment, not inferred from socket tables.

The reviewed change adds narrowly scoped peer/protocol-presence diagnostics,
bounded platform/loopback forwarding trust, Production deployment environment
upserts without changing secrets, and an HTTPS Microsoft readiness smoke.
Production gameplay remains disabled; the client uses real health metadata
and presents identity-only account controls. See the
[setup guide](S6-2-identity-setup.md) for the documented trust boundary, exact
deploy changes, stale environment overrides and safe ingress recheck steps.
Local verification and pending designer/live acceptance are recorded in the
[progress ledger](IMPLEMENTATION_PROGRESS.md). No deployment/restart, commit
or push is authorized by this handoff.

- The isolated current
  `G6RiskRewardTests.FrozenEightHourRecurringCohortMeasuresSettlementsAndNonnegativeBalances`
  passed 1/1 on 2026-12-04 (`dotnet test` with `--no-restore` and a filter);
  this does not establish that the full suite is race-free.
- The cohort uses a manually advanced clock and calls `AdvanceRaids`, gets a
  projection, and sends actions sequentially; it does not itself run a
  concurrent `RaidClock`.
- The prior ledger records G6 failures where a returned Raider's shared world
  projection still existed. Commit `a5a8d65` added the current `p.IsHome`
  guard and fixed trader seeding. The prior explanation is not proof of the
  cause of any failure after that change.
- Both the tick and `ExecuteSupportAction` take the coordinator's `gate`.
  The command queues an action, spends Signal, advances the simulation, stores
  the receipt and commits the unit of work. `QueueHandlerAction` returns
  `false` both for an unavailable/terminal Raider and for an existing pending
  action, so the resulting `HandlerActionPending` message alone does not
  distinguish them.
- A forced delayed-command interleaving reproduced a production failure: after
  the last tick, advance the injected clock beyond the raid's terminal
  deadline, then submit Calm before the next tick. The command queues and
  debits Signal, then advances the simulation through the terminal event.
  `NextActivityAt` stops on a completed world before the queued action can
  execute. The command transaction nevertheless commits a successful receipt.
  Membership has not yet been refreshed; a second Calm returns
  `HandlerActionPending` because `QueueHandlerAction` also returns false for
  a terminal Raider. This reproduces the error and a lost action, but it does
  not establish that the earlier sequential G6 failure had this same cause.
- Field actions now advance the scheduler through the command's captured
  timestamp and commit autonomous settlement before opening their own
  transaction. If the original raid no longer contains an active Raider, the
  action is rejected without charging Signal. Existing receipts still replay
  before advancement. A focused regression covers the forced interleaving,
  Signal preservation and repeated settlement.
- The two named inference tests use an injected deadline clock and explicit
  gates rather than short real-time deadlines or sleeps. Focused race, support,
  rollback, economy and inference tests passed 17/17 on 2026-12-04.
- Three consecutive full server suites passed 679/679 each on 2026-12-04
  (8m46s, 3m35s, 4m02s).

## Identity implementation in progress

- Microsoft and Google OIDC use separate provider configuration and an
  in-memory, revocable cookie ticket store. No provider email or name is
  retained; provider issuer and subject hash identify an account. There is no
  provider linking or database package. The prototype supports only the two
  existing Raider slots, so a third account is rejected.
- Account cookies are Secure, HttpOnly and SameSite=Lax, with a 14-day sliding
  expiry. A separate short-lived pending identity supports the first-sign-in
  draft 16+ confirmation and account recovery. Sign-out, revoke-all, soft
  deletion and hourly cleanup are implemented in memory. Account session
  generations prevent an in-flight sign-in snapshot from becoming valid
  again after revocation or deletion/recovery. Restart destroys the accounts
  and sessions.
- Handler routes and raid projections resolve the cookie account; SignalR
  checks the owner's raid and closes connections when sessions are revoked.
  State-changing API and hub requests require antiforgery; Origin headers are
  checked against the configured same origin. Sign-in attempts are limited to
  20 per minute per observed peer address. Behind a proxy this address may be
  shared across users, so the policy needs deployment-specific review.
- Fake sign-in is both Development-only and configuration-gated. Local Vite
  now has an explicit HTTPS configuration and proxies OIDC callbacks.
  Trusted-proxy configuration accepts the forwarded protocol only from
  explicitly configured IPs or CIDR ranges. Registration and secret-handling
  instructions are in
  [the designer checklist](S6-2-identity-setup.md).

## Verification and limitations

- The final eight-seed parity rerun after the cleanup and authorization
  changes matched SHA-256
  `7048D6B5E826FDB8C87160053913C902643F947A0A3A53F728BAB25A434BCB98`.
- Five mock-provider tests passed for Microsoft and Google authorization-code
  callbacks, including PKCE, nonce, correlation, issuer rejection, and
  separate provider identities. Microsoft issuer validation is replaced by a
  test issuer validator in these tests; actual Entra validation and real
  provider registrations remain unverified.
- Hard deletion now checkpoints and rolls back account, Raider, inventory,
  balance, ledger/index, receipt and private-event removal. A fault injected
  after private-event removal verifies rollback and successful repeated
  cleanup. The focused storage and identity selection passed 31/31.
- Authorization and the corresponding Handler operation now run under the
  same coordinator lock. Previously, a request could obtain a Raider token,
  then commit an operation after account deletion or revoke-all committed.
  Stale-generation regressions and the expanded identity, storage and hosting
  selection passed 40/40.
- A focused test also deletes an active Raider, advances the normal scheduler
  until the Raider returns home, then verifies hard deletion after the
  retention period. It passed 1/1.
- Focused identity/hosting tests passed 22/22, including a real test-server
  WebSocket: a second account cannot join the owner's raid, and revocation
  closes the owner's connection. Tests cover HTTPS, antiforgery, cookie flags,
  sliding expiry, the production fake-sign-in guard, age confirmation,
  deletion/recovery, trusted and untrusted proxies, and authentication of
  each Handler route. The WebSocket regression also passed three repeated
  focused runs. Additional adversarial, deletion and provider tests remain
  necessary.
- The first full run after initial identity changes failed 4 hosting tests
  because they still used the old HTTP/bearer flow; 679 other tests passed.
  The updated HTTPS/cookie hosting tests passed in the focused selection.
  A subsequent run exposed a test assumption that the SignalR handshake
  and close always occupy separate WebSocket frames. The test now parses
  the protocol stream. Three final full-suite runs passed 692/692 each
  (3m41s, 3m17s and 3m11s) before the later changes. After those changes,
  three consecutive full runs passed 698/698. After the additional active
  Raider deletion regression, three consecutive full runs passed 699/699
  (2m45s, 2m55s and 3m08s).
- Web tests passed 38 with two Windows Bash skips; the web build passed.
  An isolated HTTPS browser verified Development sign-in, the draft age gate,
  authenticated home and sign-out. It did not test real providers or two
  independent browser sessions. Temporary verification servers were stopped
  and their exported local certificate files removed.
- **Not ready for designer acceptance or deployment:** neither real OIDC
  callback has been verified; the actual Container Apps TLS-termination hop
  and trusted-proxy configuration have not been verified. Scheduled cleanup
  and removal of all retained shared references need further verification.
  A separate probe of cleanup with an active Raider and no intervening ticks
  did not finish in two minutes when advancing the clock by 30 days and was
  stopped; that stalled-scheduler scenario remains unverified. Revocation
  races and cross-account cases need stronger coverage.
  The draft age text needs designer/legal review. Production gameplay remains disabled.
- `git diff --check` passed; repeat it after any edits.
  No gameplay rules version, balance values, diary pacing, database, payments,
  replica configuration, commit or push was changed.

## Resume

Review the two-account capacity and shared-reference deletion guarantees,
and verify scheduled and stalled-scheduler cleanup and remaining isolation cases.
Real-provider and hosted proxy checks require operator-supplied registrations
and deployment details. Rerun affected gates after further code changes.
Stop for designer review rather than deploying.
