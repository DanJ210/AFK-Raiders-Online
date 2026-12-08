# OPS-2 Production gameplay for the operator account

**Status:** Approved, merged, migrated, deployed and live on 2026-12-07.
Production runs `Gameplay__Mode=AllowList`; the designer's Microsoft account is
allowlisted and completed autonomous solo gameplay successfully.

The reviewed OPS-2 change followed the normal reviewed build/migration/deploy
path. `Off` remains the application default for an unconfigured Production
deployment; the live Container App environment is the explicit AllowList
exception. No game rules or capacity values changed.

## Approved boundary

OPS-2 enables the existing authoritative gameplay only for explicitly selected
Production accounts. It does not authorize S6-5, Raider naming, the Signal
split, Google, payments, a gameplay-rules change or a live S1 load test. S6-3
SQL durability, S6-4 world checkpoints/ledger/recovery and the existing alpha
reset remain the operational safety controls.

## Production gate

| `Gameplay:Mode` | Runtime behavior |
|---|---|
| `Off` | Current Production behavior: gameplay routes and `RaidClock` are not registered. |
| `AllowList` | Routes and the clock are registered, but only exact internal account IDs in `Gameplay:AllowedAccountIds` can use gameplay or SignalR. |
| `Everyone` | Every authenticated active account can use gameplay. |

`AllowedAccountIds` accepts a comma- or semicolon-separated string or indexed
configuration children. Matching is ordinal and exact. The list is never
returned by `/health`, `/api/auth/session`, the client or smoke output.

Development and the explicitly enabled LiveTesting environment continue to act
as `Everyone`; this preserves their test-harness behavior. Production
`Gameplay:Mode` defaults to `Off`.

## Server enforcement

The gate is an ASP.NET authorization policy, not a UI-only condition. It
protects:

- gameplay status and catalog;
- Handler projection and paged comms;
- duty, Ready Up, appraisal, support action and pocket commands;
- raid projection;
- SignalR negotiate/connect.

`RaidHub.OnConnectedAsync` repeats the account check before authorizing a raid
group. A non-listed signed-in account receives 403 on every gameplay endpoint
and hub negotiation; a direct WebSocket handshake is rejected with 403.
In `Off`, routes remain 404 as before.

The authenticated `/api/auth/session` response now includes:

- `accountId`: the opaque internal account ID;
- `gameplayMode`;
- `gameplayAccessEnabled`.

The ID is visible only to the signed-in account and contains no email,
provider subject or display name. The authenticated UI labels it **My account**
in the identity-only and gameplay views.

## Solo operator behavior

A second Raider is a maximum, not a prerequisite. The first eligible Raider
creates a world and enters on the next 30-second admission pulse. The
deterministic solo test observed one participant in an active world and
retained the frozen `RaidSimulation.MaxRaiders = 2`.

The operator's Raider therefore runs the existing autonomous sequence alone:
home preparation and Ready Up, pod/tunnel admission, autonomous movement,
opportunities, robot/hazard resolution, extraction or knockout, home settlement
and the next duty/home interval. No saved opponent snapshot is fabricated.
`RaidSimulation` already supports solo salvage and combat. The global
S6-4/S6-5 multi-world concurrency finding remains a future throughput issue,
not a solo-play blocker.

The Production cap remains 200 and the deployment gate still requires
`minReplicas = 1` and `maxReplicas = 1`.

## Operator enablement

1. Deploy the reviewed build.
2. Sign in as the designer through Microsoft. On the **Signed in** page, copy
   the `My account` value. Alternatively, while signed in, read only the
   `accountId` property from `/api/auth/session`. Do not use an email, provider
   subject, Handler name or player ID.
3. In the Container App environment variables, set:

   ```text
   Gameplay__Mode=AllowList
   Gameplay__AllowedAccountIds=<copied-internal-account-id>
   ```

   Paste the copied value verbatim, including its `account:` prefix. For multiple
   IDs, use an exact comma- or semicolon-separated list. Values
   are environment/configuration values; do not add an allowlist API or encode
   IDs in client code.
4. Save the Container App configuration so Azure creates a new revision.
5. Confirm `/health` reports `Production`, SQL Server persistence,
   `gameplayMode: "AllowList"` and `gameplayEndpointsEnabled: true`; the
   allowlist itself must not appear.
6. Sign in as the operator and confirm the gameplay console loads. Sign in as a
   different account and confirm it sees identity/session controls plus
   **Alpha testing is invite-only right now.**
7. When the designer later approves general access, set only:

   ```text
   Gameplay__Mode=Everyone
   ```

   The prior allowlist is ignored in `Everyone`. Set `Gameplay__Mode=Off` to
   restore the current identity-only Production behavior.

## Restart safety

A Container App environment-variable revision update restarts the one
replica. S6-4 recovery restores a valid in-flight world checkpoint, advances
only that committed world through the server-time recovery boundary, settles
it and closes it. It does not synthesize future Home errands or offline raids.
Invalid/missing checkpoints use the separately approved atomic void/fallback
policy. Keep one replica, Production HTTPS and the S6-4 migration/schema.

## Verification

- [x] Full Release server suite: **733/733 passed** in 14m27s.
- [x] SQL Server integration/crash suite: **54/54 passed** in 3m17s against a
      disposable SQL Server 2022 container.
- [x] Focused OPS-2 server gate suite: **54/54 passed**.
- [x] Web suite: **47 passed, 9 expected Windows skips, 0 failures**.
- [x] Vue type-check/production build passed.
- [x] Frozen eight-seed/four-policy/24-hour parity report SHA:
      `7048D6B5E826FDB8C87160053913C902643F947A0A3A53F728BAB25A434BCB98`.
- [x] Smoke tests cover `Off`, `AllowList` and `Everyone` mode reporting
      without exposing list contents.
- [x] `git diff --check` passed after the final documentation edit.

Live operator acceptance on 2026-12-07 confirmed `AllowList`, the designer's
own account ID, a successful solo raid, and no second Raider requirement.
