# S6-2c identity setup - Microsoft only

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
| `Identity:TrustedProxies:0` | `Identity__TrustedProxies__0` | Verified immediate ingress peer; see below |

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
   - `Identity__TrustedProxies__0`: `100.100.1.33`, after verifying that the
     current ingress still uses this peer.
   Remove obsolete `Authentication__Microsoft__*` names and leave Google absent.
   Preserve all unrelated variables, secret references, ingress restrictions,
   `ASPNETCORE_ENVIRONMENT=LiveTesting`, `LiveTesting__Enabled=true`,
   and the one-replica limit.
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

Read-only HTTPS probes and the active container's TCP socket table on
2026-12-04 showed the app port 8080 receiving ingress from
`::ffff:100.100.1.33` (IPv4 `100.100.1.33`). The bounded
[LiveTesting settings](../server/AFKRaiders.Server/appsettings.LiveTesting.json)
set that exact trusted proxy and the approved origin, with no credentials.
IPv4-mapped peers are recognized by the forwarded-header middleware.
This observation is for revision `afk-raiders-live-test--0000005`, not a
guarantee about future revisions or every ingress instance.

Before enabling the reviewed revision, verify the immediate peer again
using a harmless HTTPS `/health` probe and the container console's
`cat /proc/net/tcp6` (look for local port `1F90`, hexadecimal 8080).
Add only observed/verified ingress peers as indexed
`Identity__TrustedProxies__0`, `Identity__TrustedProxies__1`, etc.
For a verified infrastructure network, `Identity:TrustedProxyNetworks`
accepts indexed CIDRs, but this environment's exposed VNet configuration is
null, so no CIDR is inferred. The public environment IP is not the immediate
proxy peer. If the peer changes, identity fails closed until trust is updated.
Never use `/0`, trust all proxies, enable unrestricted
`ASPNETCORE_FORWARDEDHEADERS_ENABLED`, or expose a direct HTTP/TCP bypass.
Keep the approved ingress access restrictions and verify there are no
additional externally exposed container ports.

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
with resource group/name and `--output none`. It does **not** use YAML, replace
the environment array, create/delete secrets, update env vars, change ingress,
resize replicas, or provision infrastructure. Existing portal-managed secrets
and environment variables/references are preserved. New image contents include
the LiveTesting identity defaults; environment overrides remain higher priority.
The active app was read-only verified in **Single** revision mode, with no
additional ingress ports. An image change creates a revision, replaces the
active image under that policy and restarts the volatile application.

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
   access. After confirmation, expect your own Raider/Handler projection,
   not another account's private inventory or messages. Age wording still
   needs designer/legal acceptance.
4. Select **Sign out**. Reload: private Raider access is gone.
5. Sign in with the same Microsoft account again. Expect the same Raider
   within this unchanged server lifetime, without another age confirmation.
6. Before revoke-all, optionally sign into the same account in a second
   independent private browser session. In the first session select
   **Sign out all sessions** and confirm. Reload both: neither may access
   the Raider; any owner SignalR connection must close.
7. Record only pass/fail, time and revision, not personal identity or secret
   material. Stop for designer review. Repeat with an approved work/school
   account if available; real tenant consent/policies are not simulated by tests.

If the current deployed image still returns 404 for `/api/auth/providers`,
it does not contain these identity routes; do not diagnose that as an Entra
secret failure. The read-only probe on 2026-12-04 returned 404 while `/health`
returned 200. A real callback on the reviewed deployment remains unverified.
