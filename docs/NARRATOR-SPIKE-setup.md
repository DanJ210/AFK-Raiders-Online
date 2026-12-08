# NARRATOR-SPIKE setup

**Status:** Offline evaluation setup only. The designer creates and runs the
Foundry deployments; the repository does not provision, deploy, call a model
or send live game data. No API key belongs in the repository.

Checked against Microsoft documentation on 2026-12-08:

- [Foundry Models sold directly by Azure](https://learn.microsoft.com/azure/foundry/foundry-models/concepts/models-sold-directly-by-azure)
- [Deploy Microsoft Foundry Models in the Foundry portal](https://learn.microsoft.com/azure/foundry/foundry-models/how-to/deploy-foundry-models)
- [Configure keyless authentication with Microsoft Entra ID](https://learn.microsoft.com/azure/foundry/foundry-models/how-to/configure-entra-id)
- [Azure OpenAI pricing](https://azure.microsoft.com/pricing/details/azure-openai/)

The 2026-12-08 catalog check lists `gpt-4.1`, `gpt-4.1-mini`,
`gpt-4.1-nano`, `gpt-5.4`, `gpt-5.4-mini` and `gpt-5.4-nano`. GPT-5.4 is the
newest complete nano/mini/quality family: newer model names do not preserve
that three-tier shape. The older GPT-4.1 trio is retained exactly as required
by the designer rulings.

## 1. Prerequisites

1. Use an Azure subscription with a valid payment method.
2. Have an identity with:
   - `Cognitive Services Contributor`, or equivalent, to create deployments;
   - permission to assign roles (`Owner` or `User Access Administrator`) if
     the designer cannot grant their own inference role.
3. Install Azure CLI and verify the signed-in identity:

   ```powershell
   az version
   az login
   az account show --query "{subscription:name, tenant:tenantId, user:user.name}" -o json
   ```

4. Select the intended subscription explicitly if more than one appears:

   ```powershell
   az account set --subscription "<subscription-id>"
   ```

5. Install .NET 10. The tool uses only an existing local Phi-3.5 model directory
   plus Microsoft Foundry model deployments; it has no dependency on a game
   server process.

## 2. Create the Foundry resource and project

1. Open [Microsoft Foundry](https://ai.azure.com) and turn **New Foundry** on.
2. Select **Create a project**. If the portal first asks for a resource, select
   **Microsoft Foundry resource** and create it before continuing.
3. Select the intended subscription and either:
   - choose an existing empty resource group for this spike, or
   - create a new resource group such as `rg-afk-narrator-spike`.
4. Use a unique Foundry resource name and project name, for example
   `afk-narrator-spike` and `narrator-spike`.
5. Choose a region that the catalog shows for every selected model and for
   **Global Standard** quota. The `gpt-4.1` and `gpt-5.4` series are sold
   directly by Azure, so no Marketplace subscription is needed.
6. Keep public access enabled for this local developer spike; do not configure a
   private endpoint for a one-time workstation run.
7. Leave optional connected search, storage and agent capability hosts out.
   This task uses model inference only.
8. Review and create the resource/project. Wait for provisioning to complete.
9. Open the new project and record the parent **Foundry resource name** and
   resource group. Do not copy a key from the resource's endpoint page.

The portal's exact labels are updated independently of this repository. Match
the following outcomes rather than accepting a similarly named resource:
one Foundry resource, one project, model deployments visible under
**Build > Models**, and an OpenAI-compatible project/resource endpoint.

## 3. Grant the designer identity keyless inference access

The designer who provisions the models is not automatically guaranteed data
plane inference access. Grant it explicitly at the Foundry resource scope:

1. Open the [Azure portal](https://portal.azure.com).
2. Find the parent Foundry resource created in step 2 (not only the project
   card and not the resource group).
3. Select **Access control (IAM)**.
4. Select **Add > Add role assignment**.
5. Search **Job function roles** for **Cognitive Services User**.
6. Select that role and choose **Next**.
7. Under **Members**, assign access to **User, group, or service principal** and
   select the designer's signed-in Entra identity. A group is preferable if
   more than one evaluator will eventually run the tool.
8. Select **Next**, review, and assign.
9. Return to **Access control (IAM) > Check access**, search for the identity
   and verify **Cognitive Services User** appears.
10. Allow up to five minutes for propagation. Do not add `Cognitive Services
    OpenAI User` as a substitute for the documented Foundry Models role.

The designer may additionally need `Cognitive Services Contributor` for
deployment administration. That is a management role and is not a reason to
store or use an API key. The tool requests a short-lived token with Azure CLI
at run time and never writes the token.

## 4. Deploy all six hosted candidates

Repeat these steps for each model:

1. In Microsoft Foundry, verify the **New Foundry** toggle is on.
2. Open **Build > Catalog > Model Catalog**.
3. Search the exact model ID in the table below.
4. Open the card and verify it supports **Global Standard** and that the
   displayed version is the version shown below (or a later GA replacement
   explicitly recorded in the sealed run metadata).
5. Select **Deploy > Custom settings**.
6. Set the deployment name exactly as shown. The deployment name, not the
   display label, is the `model` routing value used by the tool.
7. Select **Global Standard**. This is the approved alpha deployment type;
   Regional/Data Zone is a pre-production/privacy revisit, not a spike
   requirement.
8. Leave the default content filter enabled. Do not disable provider safety.
9. Allocate the smallest practical TPM that still permits a short one-pass
   run. A 20K-50K TPM allocation is convenient and does not itself imply
   equivalent token billing.
10. Deploy and wait for **Succeeded**. Do not continue past a failed or
    quota-limited deployment; record the model as unavailable instead of
    silently substituting it.
11. In **Build > Models**, open the deployment and then **Code**. Copy only the
    resource endpoint in the form
    `https://<resource>.openai.azure.com`; never copy an endpoint key.

| Approved role | Model ID | Catalog version checked | Deployment name |
|---|---|---|---|
| Normal | `gpt-4.1-nano` | 2025-04-14 | `narrator-gpt-4-1-nano` |
| Mini | `gpt-4.1-mini` | 2025-04-14 | `narrator-gpt-4-1-mini` |
| Quality | `gpt-4.1` | 2025-04-14 | `narrator-gpt-4-1` |
| Current normal | `gpt-5.4-nano` | 2026-03-17 | `narrator-gpt-5-4-nano` |
| Current mini | `gpt-5.4-mini` | 2026-03-17 | `narrator-gpt-5-4-mini` |
| Current quality | `gpt-5.4` | 2026-03-05 | `narrator-gpt-5-4` |

If the portal has moved to a later model version, do not edit the model ID in
place. Record the shown version in the run notes and update the config only
after confirming the six roles remain comparable.

## 5. Prepare the local Phi-3.5 control

Set `phi35ModelPath` to an existing local Phi-3.5 mini ONNX GenAI directory.
This is the same class of local model described by the existing README, but
the spike runs it directly in the isolated console tool rather than through
the game server:

```powershell
$env:AFK_AI_MODEL_PATH = 'C:\Users\DanJ2\Models\Phi-3.5-mini-onnx'
Test-Path $env:AFK_AI_MODEL_PATH
```

No model weights are included in this repository.

## 6. Configure the tool locally

From the repository root:

```powershell
Copy-Item tools\NarratorSpike\narrator-spike.example.json tools\NarratorSpike\narrator-spike.local.json
```

Edit only the ignored local file:

```json
{
  "foundryEndpoint": "https://YOUR-RESOURCE-NAME.openai.azure.com",
  "tokenResource": "https://ai.azure.com",
  "phi35ModelPath": "C:\\Users\\YOUR-NAME\\Models\\Phi-3.5-mini-onnx"
}
```

Keep the six deployment names synchronized with the portal. Verify pricing
against the live Azure pricing page before the run; the checked rates in the
example are the planning inputs used for the estimate, not an invoice quote.

The tool's `.gitignore` prevents
`narrator-spike.local.json` and generated `output/` from being committed.
The endpoint is not a credential, but the local config stays ignored by design.

## 7. Verify before calling a model

```powershell
dotnet run --project tools\NarratorSpike\NarratorSpike.csproj -c Release -- --self-test
dotnet run --project tools\NarratorSpike\NarratorSpike.csproj -c Release -- --config tools\NarratorSpike\narrator-spike.example.json --estimate
```

The self-test must report 23 blind cases (N01-N19 plus four trait variants
under N20), 20 consecutive-sequence cases, and the current loot catalog
version. The estimate command must pass with all six approved model IDs.

## 8. Run the offline spike

Sign in and select the intended account/subscription in the same terminal:

```powershell
az login
az account set --subscription "<subscription-id>"
dotnet run --project tools\NarratorSpike\NarratorSpike.csproj -c Release -- --config tools\NarratorSpike\narrator-spike.local.json
```

The tool:

1. requests a short-lived token for `https://ai.azure.com`;
2. reads only versioned local lore/catalog files and synthetic fact packets;
3. performs 23 blind cases and 20 sequence cases for each hosted model;
4. runs the same cases through local Phi-3.5 and authored templates;
5. performs one similarity-only retry when that validator is the failure;
6. records provider-reported tokens, end-to-end latency, 429/timeout/provider
   failures and calculated cost;
7. writes blinded Markdown/CSV review files, blinded metrics and a separate
   `sealed-key.json`.

Do not open `sealed-key.json` until scoring the blinded files is complete.
The key is separate for procedural blinding, not encrypted secret storage.
Delete the generated output after it has been archived outside the repository
if raw prose should not remain on the workstation.

## 9. Spike cost

Planning input: six hosted models x 43 cases/model = 258 requests, assuming
1,800 input plus 70 output tokens per request, no cache credit and all retries
counted as additional attempts. The tool uses the actual provider token counts
after the run.

| Model | Global Standard input / 1M | Output / 1M | Estimated spike |
|---|---:|---:|---:|
| `gpt-4.1-nano` | $0.10 | $0.40 | $0.0089 |
| `gpt-4.1-mini` | $0.40 | $1.60 | $0.0358 |
| `gpt-4.1` | $2.00 | $8.00 | $0.1789 |
| `gpt-5.4-nano` | $0.20 | $1.25 | $0.0192 |
| `gpt-5.4-mini` | $0.75 | $4.50 | $0.0716 |
| `gpt-5.4` | $2.50 | $15.00 | $0.2387 |
| **Total** |  |  | **about $0.55** |

This should be cents, not dollars. Use `$1` as a conservative review ceiling
for the planned no-cache run; stop rather than continuing an accidental loop
if the portal shows materially different rates or the tool begins retrying
anything except a single similarity retry. Taxes, CLI/local CPU use, Azure
resource networking and later production hosting are excluded. A Global
Standard token-metered deployment does not create a fixed model-hosting bill.

## 10. Score and unseal

1. Open `blind-review.md` and `sequence-review.md`, or their CSV equivalents.
2. Score each output 1-5 for voice, variety, fact accuracy and humor.
3. Treat any factual validator or human factual failure as a model failure,
   regardless of humor.
4. Judge sequence variety in order for one Gadgeteer Raider; do not reshuffle
   `sequence-review.csv`.
5. Save scores.
6. Only then open `sealed-key.json`.
7. Calculate model averages. Passing averages are:
   - voice >= 4;
   - variety >= 4;
   - humor >= 3.5;
   - zero accepted factual failures.

The blind files do not show model names. The sealed key maps candidate labels
to actual model IDs and contains per-model p50/p95 latency, token and cost
metrics.

