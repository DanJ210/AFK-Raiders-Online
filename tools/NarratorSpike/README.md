# NarratorSpike

Standalone, offline-evaluation console tool for the approved AI narrator spike.
It does not reference or start the game server and does not read player,
journal, identity or production data.

The run contains:

- 20 Appendix A packets (`N01`-`N20`; N20 has four trait variants);
- 20 consecutive packets for one Gadgeteer Raider (`S01`-`S20`);
- the six approved Foundry candidates;
- a direct local Phi-3.5 ONNX control;
- authored-template controls;
- deterministic facts, `A.R.C.`, proper-noun, safety and length validation;
- one similarity-only retry;
- blinded Markdown/CSV scoring artifacts;
- a separate sealed key with model labels and p50/p95/token/cost metrics.

The canonical portal and RBAC instructions are in
[`docs/NARRATOR-SPIKE-setup.md`](../../docs/NARRATOR-SPIKE-setup.md).
Copy the example config to the ignored local file, fill in the endpoint and
local Phi path, then run `--estimate` before the actual run.

```powershell
Copy-Item tools\NarratorSpike\narrator-spike.example.json tools\NarratorSpike\narrator-spike.local.json
dotnet run --project tools\NarratorSpike\NarratorSpike.csproj -c Release -- --self-test
dotnet run --project tools\NarratorSpike\NarratorSpike.csproj -c Release -- --config tools\NarratorSpike\narrator-spike.example.json --estimate
dotnet run --project tools\NarratorSpike\NarratorSpike.csproj -c Release -- --config tools\NarratorSpike\narrator-spike.local.json
```

`--self-test` makes no model call. A real run fails unless all six hosted
deployments and the local Phi directory are configured, so a partial,
misleading control sample is not labeled complete.

