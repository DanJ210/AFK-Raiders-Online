# S6-2c / S6-2e identity setup - Microsoft only

**Stop for designer review; not final deployment acceptance.** Google sign-in
and Key Vault are deferred. Accounts and revocable sessions remain in memory,
limited to two Raider slots; restart/new revision erases them. Production
gameplay remains disabled. See [the report](S6-2-report.md) for remaining checks.
Never put secret values in source, documentation, chat, screenshots or logs.

The approved S6-2 identity origin is:
`https://afk-raiders-live-test.graysky-c3b9c7e8.eastus2.azurecontainerapps.io`.
Hostname approval does not establish successful real-provider sign-in.

## Exact configuration names

The server reads **Identity**, not **Authentication**:

| Server key | Container Apps environment variable | Value source |
| --- | --- | --- |
| `Identity:Microsoft:ClientId` | `Identity__Microsoft__ClientId` | Application (client) ID; manual value or existing secret reference |
| `Identity:Microsoft:ClientSecret` | `Identity__Microsoft__ClientSecret` | Secret reference, e.g. `microsoft-client-secret` |
| `Identity:PublicOrigin` | `Identity__PublicOrigin` | Approved HTTPS origin above |
| `Identity:TrustedProxies:0` | `Identity__TrustedProxies__0` | Local managed proxy: `127.0.0.1` |
| `Identity:TrustedProxies:1` | `Identity__TrustedProxies__1` | Local managed proxy: `::1` |
| `Identity:TrustedProxyNetworks:0` | `Identity__TrustedProxyNetworks__0` | Bounded platform range: `100.100.0.0/17`; see trust boundary below |
| Hosting environment | `ASPNETCORE_ENVIRONMENT` and `DOTNET_ENVIRONMENT` | Both `Production` on the hosted app |
| `Identity:DevelopmentSignInEnabled` | `Identity__DevelopmentSignInEnabled` | `false` on the hosted app; Production also blocks fake sign-in independently |

`Authentication__Microsoft__ClientId` and
`Authentication__Microsoft__ClientSecret` are **not read**. Rename them to
the `Identity__Microsoft__*` names without changing/revealing their values.
The secret's Container Apps resource name is independent of the environment
variable name; keep the environment variable's value source as **Secret reference**.

A read-only Azure inspection on 2026-12-04 found the correct names already
present on the active revision, with references `identity-microsoft-clientid`
and `identity-microsoft-clientsecret`. Those references are valid; no rename
to `microsoft-client-secret` is required if the existing secret is the intended
credential. No secret values were retrieved.

Each provider is independently optional. Leave both Google keys
(`Identity:Google:ClientId` and `Identity:Google:ClientSecret`) absent/blank.
Missing both disables that provider, hides its button, and returns 404 for its
sign-in and callback routes. Supplying only one key is a startup error, not a
silent disable. Google code/tests remain available for a later approved slice.

## Microsoft Entra

- [x] Create an app registration. Its supported account types must be
      **Accounts in any organizational directory and personal Microsoft
      accounts** (`AzureADandPersonalMicrosoftAccount`).
- [x] Add these **Web** redirect URIs:
  - `https://localhost:5173/signin-microsoft`
  - `https://afk-raiders-live-test.graysky-c3b9c7e8.eastus2.azurecontainerapps.io/signin-microsoft`
- [x] Create a client secret. Use its **Value**, not its Secret ID, only in
      the approved local/Container Apps secret store. Record expiry privately.

The server authority is `https://login.microsoftonline.com/common/v2.0`.
`common` permits consumers and work/school accounts subject to the registration
audience above. Production uses Microsoft's `AadIssuerValidator`, which matches
the tenanted issuer against Microsoft metadata and the token's `tid`; issuer,
signature, audience, lifetime, nonce and correlation checks are not disabled.
Tests cover the consumer tenant and an organizational tenant using that actual
validator with signed mock tokens/metadata, not a replacement issuer validator.
This is not evidence of a successful real personal-account callback.

## Local user-secrets

Run from the workspace root. The server project already has a `UserSecretsId`;
no `user-secrets init` is needed. User-secrets are development storage, not an
encrypted production vault. In a private PowerShell terminal:

```powershell
$credentials = @{
    'Identity:Microsoft:ClientId' = Read-Host 'Application (client) ID'
    'Identity:Microsoft:ClientSecret' = [System.Net.NetworkCredential]::new(
        '', (Read-Host 'Client secret value (local store only)' -AsSecureString)).Password
}
$credentials | ConvertTo-Json -Compress |
    dotnet user-secrets set --project server\AFKRaiders.Server\AFKRaiders.Server.csproj
Remove-Variable credentials
dotnet user-secrets set 'Identity:PublicOrigin' 'https://localhost:5173' --project server\AFKRaiders.Server\AFKRaiders.Server.csproj
```

This sends the credentials via standard input, not a literal secret in shell
history or command arguments. Do not run `user-secrets list`, echo the
credentials, or capture a terminal transcript. Remove any old Google settings
from all local configuration sources if Microsoft-only testing is intended.
Follow the HTTPS server/Vite steps in [README](../README.md). Development also
has explicitly gated fake identities; hosted LiveTesting never enables them.

## Azure portal: Secrets, environment variables, new revision

1. Open Container App **afk-raiders-live-test** in
   **rg-afk-raiders-live-test**. Under **Secrets**, use the designer-created
   `microsoft-client-secret` or preserve the existing intended secret reference.
   Add/update the credential privately; never screenshot or expose its value.
   **Container Apps secrets are the approved hosted secret store; Key Vault is deferred.**
2. Under **Containers**, choose **Edit and deploy** and the app container.
   In **Environment variables**, configure:
   - `Identity__Microsoft__ClientId`: the registration's Application (client) ID,
     manually or via the existing client-ID secret reference.
   - `Identity__Microsoft__ClientSecret`: choose **Secret reference**, then select
     the intended secret (e.g. `microsoft-client-secret`).
   - `Identity__PublicOrigin`: the approved HTTPS origin, with no callback path.
   - `Identity__TrustedProxies__0`: `127.0.0.1`.
   - `Identity__TrustedProxies__1`: `::1`.
   - `Identity__TrustedProxyNetworks__0`: `100.100.0.0/17`.
     These also ship in Production/LiveTesting appsettings. Replace any old
     indexed exact-peer override rather than leaving a stale higher-priority
     value or extra entries; never widen to arbitrary sources.
   - `ASPNETCORE_ENVIRONMENT` and `DOTNET_ENVIRONMENT`: both `Production`.
   - `Identity__DevelopmentSignInEnabled`: `false`.
   Remove obsolete `Authentication__Microsoft__*` names and leave Google absent.
   Preserve all unrelated variables, secret references, ingress restrictions,
   and the one-replica limit. A retained `LiveTesting__Enabled` variable does
   not enable gameplay or fake identities in Production.
3. Save/deploy a **new revision** with the reviewed image. Changing only an
   application-level secret does not create a revision or restart containers.
   After a secret update, restart the intended active revision or deploy a new
   revision so the container resolves the updated value. Coordinate this with
   the designer: restart destroys the current in-memory accounts/raid state.
4. Confirm traffic reaches the intended new revision, then perform the manual
   checks below. No cloud settings or running revision were changed by this slice.

### Ingress HTTPS and trust

[Container Apps HTTP ingress](https://learn.microsoft.com/en-us/azure/container-apps/ingress-overview#http-headers)
terminates TLS and **overwrites** `X-Forwarded-Proto`. The app processes only
that header, from an explicitly trusted immediate peer, with a one-hop limit.
It ignores `X-Forwarded-Host` and `X-Forwarded-For`; the canonical callback
origin comes from `Identity:PublicOrigin`.

The exact `.33` trust from S6-2c was revision-fragile. On 2026-12-05,
revision `afk-raiders-live-test--0000007` returned 400 `HttpsRequired` over
HTTPS. Its app-port socket table showed `::ffff:127.0.0.1`; the local managed
proxy's upstream sockets showed `100.100.1.23` and `.33`. These are socket
observations, not request-level log proof; some connections may be probes.
Existing startup logs confirm LiveTesting but contain no such request diagnostic.

[Microsoft's subnet range restrictions](https://learn.microsoft.com/en-us/azure/container-apps/custom-virtual-networks#restrictions-for-subnet-address-ranges)
document `100.100.0.0/17` as a **workload-profile platform-reserved range**.
It contains the observed upstream peers but is **not documented as ingress-only**.
Read-only Azure inspection confirms a configured Consumption workload profile
(a workload-profile environment, not the legacy consumption-only environment).
The environment exposes no custom VNet configuration; do not invent a custom
ingress CIDR. The reviewed
[Production settings](../server/AFKRaiders.Server/appsettings.Production.json)
and [LiveTesting settings](../server/AFKRaiders.Server/appsettings.LiveTesting.json)
trust only this bounded range plus IPv4/IPv6 loopback for the managed local hop.
IPv4-mapped peers are handled by the middleware. This avoids pinning one ingress
instance while rejecting addresses outside the boundary. It trusts the managed
platform/local proxy, not arbitrary app workloads: retain environment isolation,
no untrusted sidecars, and no direct external port bypass. The other three
reserved ranges are not trusted. A peer outside this boundary fails closed;
do not automatically broaden trust if platform topology changes.

**Recheck after the reviewed deployment (and any ingress/topology change):**

1. Confirm `/health` reports `Production`, `gameplayEndpointsEnabled=false`.
   Azure **Revisions and replicas** must show the intended ready revision
   serving traffic. Both hosting environment variables must be `Production`.
2. From an allowlisted network issue one harmless HTTPS
   `GET /api/auth/providers`. Expect 200 with `microsoft=true`,
   `development=false`. This request logs **only** the original
   `RemoteIpAddress` and boolean `XForwardedProtoPresent`, before forwarding
   consumes the protocol header. It logs neither header values nor URLs,
   callback parameters, identities, cookies or tokens.
3. In the Container Apps console logs filter for `Identity ingress:` for the
   intended revision. If using Azure CLI, capture/filter locally first because
   `az containerapp logs show --query` does not reliably filter streaming
   records. This PowerShell prints only the requested diagnostic fields:

   ```powershell
   $records = az containerapp logs show --name afk-raiders-live-test --resource-group rg-afk-raiders-live-test --type console --tail 100 --format json 2>$null
   if ($LASTEXITCODE -ne 0) { throw 'Container Apps log query failed; inspect Azure CLI errors privately.' }
   $found = $false
   foreach ($record in $records) {
       if ($record -match 'Identity ingress: RemoteIpAddress=([^;]+); XForwardedProtoPresent=(True|False)') {
           "RemoteIpAddress=$($Matches[1]); XForwardedProtoPresent=$($Matches[2])"
           $found = $true
       }
   }
   if (!$found) { Write-Warning 'No ingress diagnostic found; peer remains unconfirmed. Check the active reviewed revision.' }
   Remove-Variable records, found
   ```

   If no diagnostic appears, check CLI errors privately and the active revision;
   missing logs do not establish a peer. Do not paste unfiltered console output.
   Confirm the peer is loopback (including IPv4-mapped loopback) or inside
   `100.100.0.0/17`, and header presence is `True`. The public environment IP is
   not the immediate peer. Socket-table inspection of local port `1F90` (8080)
   is a supplementary check, not proof about a particular HTTPS request.
4. Recheck Microsoft documentation and environment isolation before accepting
   a changed trust boundary; keep the untrusted-peer spoof tests passing.

Never use `/0`, trust all proxies, enable unrestricted
`ASPNETCORE_FORWARDEDHEADERS_ENABLED`, or expose a direct HTTP/TCP bypass.
Keep the approved ingress access restrictions and verify there are no
additional externally exposed container ports.

### Hosting environment and the header

The failing live revision actually runs **LiveTesting**, not Development:
Azure env configuration, startup logs and `/health` agree. The old DEVELOPMENT
header was cosmetic, hard-coded Vue text. The reviewed UI uses `/health` to
display the real environment and whether gameplay is enabled.

Future reviewed deploys set both environment names to **Production** and the
fake-sign-in flag to false. The server's independent Production guard still
rejects fake sign-in even if the flag is mistakenly true. Production intentionally
does not register `RaidClock`, volatile gameplay/dev routes or the SignalR hub.
The UI therefore shows **IDENTITY ONLY / PRODUCTION**, sign-in/16+ completion,
the account's own Handler name and sign-out/revoke/delete controls, without
catalog fetching, gameplay polling or hub connections. This does not authorize
Production gameplay or durable-account/recovery infrastructure. No shared
live app was restarted or modified to verify this change.

### Secret expiry and rotation

1. Record the Entra credential's expiry privately and schedule rotation before
   it expires. Container Apps does not renew the Entra credential for you.
2. Create a replacement Entra client secret while the old one remains valid.
3. Update the intended Container Apps secret privately. Preserve the env var's
   secret reference (or select a newly named secret in a new revision).
4. Coordinate a new revision/restart and verify fresh personal-account sign-in.
   Existing cookies alone do not prove the replacement credential works.
5. Only after success, remove/revoke the old Entra secret and remove any
   unreferenced old Container Apps secret. Never delete an actively referenced
   secret. Update the private expiry/rotation reminder.

## What GitHub deployment changes

The [deploy workflow](../.github/workflows/deploy-live-test.yml) downloads the
exact tested artifact, checks the existing topology, builds/pushes a tagged
image to the existing registry, and runs `az containerapp update --image`
with resource group/name, `--output none`, and these **merge/upsert** settings:
`--set-env-vars ASPNETCORE_ENVIRONMENT=Production DOTNET_ENVIRONMENT=Production Identity__DevelopmentSignInEnabled=false`.
It changes the image and exactly these three nonsecret variables. It does **not**
use YAML, replace/remove the environment array, create/delete secrets, change
provider credential/reference variables, alter ingress, resize replicas or
provision infrastructure. All unrelated portal-managed variables/references and
secrets remain intact. The image contains the new Production identity/trust
defaults; existing environment overrides remain higher priority, so clear stale
indexed proxy overrides through the portal steps above.
The active app was read-only verified in **Single** revision mode, with no
additional ingress ports. An image change creates a revision, replaces the
active image under that policy and restarts the volatile application.

After update, the tested artifact's
[identity smoke checker](../tools/verify-live-identity.mjs) checks the app FQDN
over HTTPS, without redirect following or dumping response bodies. `/health`
must return 200, Production, and gameplay disabled; `/api/auth/providers` must
return 200 with Microsoft true and development false. It retries at most 12
times (10-second delays, 15-second timeout per request), then fails the run if
unreachable or wrong. This is a readiness/provider check, not a real OIDC callback.
An operator-only ingress allowlist may block GitHub runners: the run then fails
honestly; it does not loosen ingress. A smoke failure does not roll back the
already-updated revision. From an allowlisted operator network, independently run:

```powershell
node tools\verify-live-identity.mjs 'https://afk-raiders-live-test.graysky-c3b9c7e8.eastus2.azurecontainerapps.io'
```

There is no Container Apps YAML/Bicep in this repo. The existing
[main.bicep](../infra/live-test/main.bicep) is the historical **App Service**
Easy Auth template, not part of this deployment. Applying it separately would
provision/update App Service and its app settings/auth configuration; do not use
it to configure this Container App.

## Designer manual verification script

After designer approval and deployment of the reviewed image:

1. Open the approved site in a private browser window. Expect **Continue with
   Microsoft**, no Google button and no development identity selector.
2. Choose Microsoft and sign in with a **personal Microsoft account**. Verify
   the authorization request uses `common` and the exact Azure Web callback
   registered above. Do not copy callback codes, state, tokens or cookies.
3. On first sign-in, confirm the draft **16+** gate. Declining it must not grant
   access. After confirmation on Production, expect **Signed in**, your own
   Handler name and identity-only account controls; gameplay remains disabled.
   The server returns your own projection, never another account's private data.
   Full Raider gameplay inspection requires separately approved non-Production
   testing; do not enable it in Production to complete this check. Age wording still
   needs designer/legal acceptance.
4. Select **Sign out**. Reload: private Raider access is gone.
5. Sign in with the same Microsoft account again. Expect the same Raider
   within this unchanged server lifetime, without another age confirmation.
6. Before revoke-all, optionally sign into the same account in a second
   independent private browser session. In the first session select
   **Sign out all sessions** and confirm. Reload both: neither may access
   private account projection. Production has no owner SignalR connection;
   the existing disconnect/revocation behavior remains tested for gameplay hosts.
7. Record only pass/fail, time and revision, not personal identity or secret
   material. Stop for designer review. Repeat with an approved work/school
   account if available; real tenant consent/policies are not simulated by tests.

The earlier 2026-12-04 revision returned provider 404 before identity routes
were deployed. Revision 7 now returns 400 `HttpsRequired`; do not diagnose
either as a secret-value failure. A real callback and request-level ingress
log confirmation on the S6-2e deployment remain pending designer review/deployment.
