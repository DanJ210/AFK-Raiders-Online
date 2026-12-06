# S6-3 Azure SQL and durable-state setup

**Status:** Local S6-3 implementation stopped for designer review. No resource,
image, migration or reset was applied by this change.

## Recommended alpha database

Create one Azure SQL single database in **Standard S1 (20 DTUs)** in the same
region as the Container App. S1 is the recommended fixed alpha floor:

- the S6-3 local SQL Server probe at 200 live Raiders completed steady 30-second
  ticks in a few milliseconds and the first two-admission burst in 1.95 seconds;
- S1 gives more execution headroom than Basic 5 DTU while remaining low cost;
- the free offer has a 100,000-vCore-second monthly compute allowance, 32 GB
  limits and can auto-pause when the allowance is exhausted;
- the game is continuously active, so free/serverless should not be budgeted as
  an always-sleeping database.

The official single-database page lists Basic at about **$4.90/month**, S0 at
**$14.72/month**, S1 at **$29.43/month** and S2 at **$73.61/month** in the
referenced US-dollar view. Prices/region/discounts are not quotes.

Sources:

- [Azure SQL Database single-database pricing](https://azure.microsoft.com/en-us/pricing/details/azure-sql-database/single/)
- [Azure SQL Database free tier](https://learn.microsoft.com/en-us/azure/azure-sql/database/free-tier?view=azuresql)
- [Serverless auto-pause and resume](https://learn.microsoft.com/en-us/azure/azure-sql/database/serverless-tier-auto-pause-resume?view=azuresql)

## 1. Create the logical server and database

1. In Azure portal open **Create a resource** and select **SQL Database**.
2. Use the live-test subscription and the same resource group as the Container
   App.
3. Set a unique database name and choose **Create new** under Server.
4. Put the server in the **same region as the Container Apps environment**.
5. Select **Microsoft Entra-only authentication**. Set the approved Microsoft
   Entra administrator; do not create or record a SQL login password.
6. On **Compute + storage**, select **DTU** and choose **Standard S1 (20
   DTUs)**. Start with the included storage, locally redundant backup/storage
   and seven-day point-in-time restore.
7. On **Networking**, select **Public endpoint**. Enable **Allow Azure
   services and resources to access this server** for the D10 alpha rule.
   Do **not** add `0.0.0.0/0`. Do not add a private endpoint until the
   approved pre-launch networking phase.
8. Create the server and database. Record only the logical server name,
   database name, resource IDs and region in operator notes; no credential
   belongs in repository files.

## 2. Enable the Container App managed identity

1. Open the Container App.
2. Open **Settings > Identity**.
3. Enable **System assigned** and select **Save**.
4. Copy the identity principal object ID and confirm that the directory
   principal uses the Container App resource name. Do not create a client
   secret for the app identity.

## 3. Grant database access without a SQL password

Open the database in **Query editor**, sign in as the configured Entra admin
and run this in the application database. Replace the bracketed principal with
the exact Container App name shown for its system-assigned identity.

```sql
CREATE USER [afk-raiders-live-test] FROM EXTERNAL PROVIDER;
ALTER ROLE db_datareader ADD MEMBER [afk-raiders-live-test];
ALTER ROLE db_datawriter ADD MEMBER [afk-raiders-live-test];
```

Do not grant `db_owner` or `db_ddladmin` to the running app. The application
only needs DML access because migrations run separately.

The GitHub migration identity is separate. After setting the protected
`live-test-database` environment's OIDC service principal, run:

```sql
CREATE USER [AFK Raiders GitHub Live Test Deploy] FROM EXTERNAL PROVIDER;
ALTER ROLE db_datareader ADD MEMBER [AFK Raiders GitHub Live Test Deploy];
ALTER ROLE db_datawriter ADD MEMBER [AFK Raiders GitHub Live Test Deploy];
ALTER ROLE db_ddladmin ADD MEMBER [AFK Raiders GitHub Live Test Deploy];
```

Verify the two users exist:

```sql
SELECT name, type_desc
FROM sys.database_principals
WHERE name IN
(
    N'afk-raiders-live-test',
    N'AFK Raiders GitHub Live Test Deploy'
)
ORDER BY name;
```

## 4. Configure the Container App

Add these non-secret environment entries. The connection string contains an
Azure resource name but no SQL password or user token.

| Environment name | Value |
|---|---|
| `Persistence__ConnectionStringName` | `AfkRaidersSql` |
| `Persistence__SqlEngine` | `SqlServer` |
| `ConnectionStrings__AfkRaidersSql` | `Server=tcp:<logical-server>.database.windows.net,1433;Initial Catalog=<database>;Authentication=Active Directory Default;Encrypt=Mandatory;TrustServerCertificate=False` |
| `Alpha__LiveRaiderCap` | `200` |
| `ASPNETCORE_ENVIRONMENT` | `Production` |
| `DOTNET_ENVIRONMENT` | `Production` |
| `Identity__DevelopmentSignInEnabled` | `false` |

Keep the existing Microsoft OIDC client ID and client-secret reference. Google
and Key Vault remain deferred. Production gameplay remains disabled by code.

## 5. Configure the protected migration environment

1. In GitHub **Settings > Environments**, create `live-test-database`.
2. Require at least one designer/operator approval.
3. Add these variables to the `live-test-database` environment:
   - `AZURE_RESOURCE_GROUP`
   - `AZURE_CLIENT_ID`
   - `AZURE_TENANT_ID`
   - `AZURE_SUBSCRIPTION_ID`
   - `AZURE_SQL_SERVER`
   - `AZURE_SQL_DATABASE`
4. Add `AZURE_SQL_SERVER` and `AZURE_SQL_DATABASE` to the `live-test`
   environment as well. That environment uses the same values when it updates
   the Container App connection string.
5. `AZURE_SQL_SERVER` is the logical server name without
   `.database.windows.net`.
6. SQL-container CI uses an ephemeral, CI-only throwaway password embedded in
   the workflow. It has no repository or production privileges.

The GitHub migration identity needs `SQL Server Contributor` at the logical
SQL server scope. The deploy and reset workflows use that narrow control-plane
permission to create one exact-IP firewall rule for each GitHub-hosted runner,
wait for Azure SQL rule propagation when `40615` is returned, and remove the
rule in an `always()` cleanup step. Do not leave a static runner-IP rule in
place: GitHub-hosted runner addresses can change.

The deploy workflow downloads the exact `afk-migrate` EF Core bundle produced
by the matching CI run. Its approved `live-test-database` job applies the
idempotent migration **before** the `live-test` job updates the image. The
application never calls `Migrate()` or `EnsureCreated()` at startup in
Production.

To inspect pending model drift locally:

```powershell
dotnet ef migrations has-pending-model-changes `
  --project server\AFKRaiders.Server\AFKRaiders.Server.csproj `
  --startup-project server\AFKRaiders.Server\AFKRaiders.Server.csproj
```

## 6. Run the explicit alpha reset

The reset is never automatic on deploy or application startup.

The workflow is preferred because it deactivates the active Container App
revision, waits until its replicas terminate, resets, then reactivates that
exact revision. This prevents its process-local working set from reauthorizing
stale accounts after the database reset. If running the CLI locally, first
stop/quiesce the live app in the approved operator window, then use an Azure
CLI/Entra identity that has DML rights:

```powershell
$env:ConnectionStrings__AfkRaidersSql = 'Server=tcp:afk-raiders-online-server.database.windows.net,1433;Initial Catalog=afk-raiders-online-database;Authentication=Active Directory Default;Encrypt=Mandatory;TrustServerCertificate=False'
>> dotnet run --project tools\AFKRaiders.AlphaReset\AFKRaiders.AlphaReset.csproj -- `
>>   --confirm RESET_ALPHA_GAME_STATE `
>>   --keep-accounts false
```

Set `--keep-accounts true` to retain provider identities/accounts while wiping
Raider state, inventory, balances, receipts, stock, active-recovery rows and
sessions. The next successful sign-in creates a fresh Raider for each retained
account. Set `false` to wipe accounts too.

The `Alpha reset` GitHub workflow provides the same operation through explicit
`workflow_dispatch` inputs in the protected `live-test-database` environment.
Its confirmation must be exactly `RESET_ALPHA_GAME_STATE`. It runs only while
the active Container App revision is deactivated, waits for its replicas to
terminate, and reactivates that revision in an exit trap even if reset fails.
The reset and deployment workflows share the
`afk-raiders-live-database` concurrency group with cancellation disabled, so a
deployment cannot reactivate/start a revision while reset deletion is in
progress.

## 7. Local SQL Server integration check

Set a local test-only connection through environment variables, not source:

```powershell
$env:AFK_SQL_INTEGRATION_CONNECTION = 'Server=localhost,14333;Database=afk_raiders_tests;User Id=sa;Password=<local-test-only>;Encrypt=False;TrustServerCertificate=True'
dotnet test tests\AFKRaiders.SqlServer.IntegrationTests\AFKRaiders.SqlServer.IntegrationTests.csproj
```

The suite owns and recreates its named test database. Do not point it at the
live Azure database.

## Verification after setup

1. Confirm the protected migration job passed before the image job.
2. Confirm `/health` reports `Production`, `statePersistence: "SqlServer"` and
   `gameplayEndpointsEnabled: false`.
3. Confirm `/api/auth/providers` reports Microsoft enabled and development
   disabled; the post-deploy smoke fails otherwise.
4. Perform the approved designer Microsoft sign-in, sign-out, revoke-all and
   delete-account checks.
5. Leave Production gameplay disabled until the S6-3 report is reviewed. No
   S6-3 code path enables it automatically.

ASP.NET Data Protection keys are stored in Azure SQL using the same durable
schema, with a stable `AFK-Raiders-Online` application name. This keeps an
existing HttpOnly cookie decryptable when a Container App image/revision is
replaced. Do not include the `DataProtectionKeys` table in alpha reset
deletion.
