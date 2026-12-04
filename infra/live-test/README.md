# OPS-1 private live-test infrastructure

The reviewed App Service Bicep remains in [main.bicep](main.bicep), using AVM
`web/serverfarm:0.7.1` and `web/site:0.24.1`. During the 2026-11-30 live
deployment, both B1 and F1 creation were blocked by zero operational App
Service quota on every tested US region/subscription. The active private
fallback is one Azure Container App replica in an existing Container Apps
environment. It uses external HTTPS ingress with one IPv4 `/32` allow rule,
WebSockets, and one minimum/maximum replica. No Azure SQL, account database,
migration, identity grant or local model is created.

## Stop-before-provisioning gate

Do not run a real deployment until a human provides and approves all of:

1. Confirm the target subscription and cost commitment.
2. Confirm the operator public IPv4 address or CIDR allowed to reach ingress.
3. Create/configure the Container Apps environment, ACR and one Container App
   before enabling the GitHub deployment gate.
4. Configure a distinct GitHub OIDC application with the exact federated
   subject below.
5. Create a GitHub `live-test` environment for the dedicated OIDC subject and
   deployment branch policy.

The observed GitHub OIDC immutable prefix is:

```text
repo:DanJ210@16159685/AFK-Raiders-Online@1421607075
```

Configure the GitHub federated credential subject as exactly:

```text
repo:DanJ210@16159685/AFK-Raiders-Online@1421607075:environment:live-test
```

Use audience `api://AzureADTokenExchange` and issuer
`https://token.actions.githubusercontent.com`.

## App Service fallback validation

```powershell
az bicep build --file infra\live-test\main.bicep --outdir artifacts\bicep
```

The installed Bicep 0.38 validation can emit `BCP081` warnings for AVM resources
using `Microsoft.Web/*@2025-03-01`; the template still compiles. No warning is a
deployment approval.

If quota becomes available, preview App Service with:

```powershell
az deployment group what-if `
  --resource-group <approved-resource-group> `
  --template-file infra\live-test\main.bicep `
  --parameters `
    appServicePlanName="<approved-plan-name>" `
    appServiceName="<approved-app-name>" `
    entraTenantId="<approved-tenant-guid>" `
    entraClientId="<approved-easy-auth-client-guid>" `
    entraClientSecret="<secret-supplied-securely>" `
    entraAllowedPrincipalObjectIds="['<approved-user-or-application-object-guid>']"
```

Review the preview, cost and ingress identity scope before replacing `what-if`
with `az deployment group create`. The Easy Auth secret is a provisioning
input, not a committed parameter value. Rotate it according to the owning
tenant's credential policy.

## Active Azure resources (2026-11-30)

- Subscription: **Azure subscription 1**
  (`a88e8a15-c451-4d02-9290-f590345dd878`).
- Resource group: `rg-afk-raiders-live-test`, East US 2.
- Container App: `afk-raiders-live-test`.
- Environment: `afk-raiders-live-test-env`.
- Registry: `ca731a1a61abacr.azurecr.io`.
- Log Analytics workspace: auto-created in the resource group.
- Live URL:
  `https://afk-raiders-live-test.graysky-c3b9c7e8.eastus2.azurecontainerapps.io`
- Scale: 0.5 CPU, 1 GiB, exactly one minimum and maximum replica.
- Private ingress: one allow rule, `107.209.11.183/32`.

The active deployment uses IP restriction rather than Easy Auth because the
Container Apps Easy Auth callback could not complete for this personal-account
guest identity. The Easy Auth registrations created during investigation should
be rotated or removed if not otherwise retained.

## GitHub environment variables

Create the `live-test` environment and define:

- `AZURE_CLIENT_ID`: the OIDC deployment application, not necessarily the Easy
  Auth client.
- `AZURE_TENANT_ID`.
- `AZURE_SUBSCRIPTION_ID`.
- `AZURE_RESOURCE_GROUP`.
- `AZURE_CONTAINER_APP_NAME`.
- `AZURE_CONTAINER_ENVIRONMENT_NAME`.
- `AZURE_CONTAINER_REGISTRY_NAME`.

Every successful same-repository `main` CI run deploys automatically. The
`live-test` environment remains the OIDC boundary but has no manual reviewer;
the workflow still fails closed on Container Apps configuration and private
ingress. The environment uses OIDC application
`3674676f-07cc-42d1-b91a-e13f6b34ca06` with the exact immutable environment
subject. The former `LIVE_TEST_DEPLOYMENT_APPROVED` variable is not consulted.

The deployment identity needs only:

- `Container Apps Contributor` scoped to the target Container App.
- `AcrPush` scoped to the target ACR.
- `Reader` scoped to the Container Apps environment.

```powershell
az role assignment create `
  --assignee-object-id <oidc-service-principal-object-id> `
  --assignee-principal-type ServicePrincipal `
  --role "Container Apps Contributor" `
  --scope "/subscriptions/<subscription>/resourceGroups/<group>/providers/Microsoft.App/containerApps/<app>"

az role assignment create `
  --assignee-object-id <oidc-service-principal-object-id> `
  --assignee-principal-type ServicePrincipal `
  --role "AcrPush" `
  --scope "/subscriptions/<subscription>/resourceGroups/<group>/providers/Microsoft.ContainerRegistry/registries/<registry>"
```

Do not grant subscription Contributor.

## Ingress and deployment behavior

The Container App restricts all ingress to the configured IPv4 `/32` allowlist.
The CD workflow fails before deployment unless:

- the environment is `LiveTesting` with `LiveTesting__Enabled=true`;
- minimum and maximum replicas are both one;
- port is 8080 and external ingress is enabled.

The CD workflow does not query or require ingress access-restriction rules.

It never rebuilds the application during deployment. It downloads the
`combined-release` artifact from the successful `main` CI run that triggered
it, builds the container image on the GitHub-hosted runner from that exact
directory and its included Dockerfile, and pushes the image to ACR. The
existing `AcrPush` role authorizes that registry login and push; ACR does not
schedule a separate build task.

## Smoke and restart limitation

On 2026-11-30, two independent browser sessions loaded the active allowlisted
URL, enrolled Raider One and Raider Two, joined one authoritative raid,
reported `Connected live`, advanced revision, and confirmed HTTP snapshot
polling returned 200 for the same two-player raid. If the operator IP changes,
replace the `/32` rule before attempting access.

Every deployment/restart/recycle erases all in-memory game state and invalidates
development access. That is expected and deliberately visible. OPS-1 does not
implement recovery and does not remove the S6 account/persistence blocker.
