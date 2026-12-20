# ACTIVITY-KO-0 Medical Wing lockout measurements

**Measurement only. No Medical Wing, Revive, rule, content, UI, persistence or served gameplay decision has been made.**

> **Supersession note (2026-12-19):** every “Revive” label below is a historical
> ACTIVITY-KO-0 measurement-arm name for the future post-KO Medical Wing action.
> Current direction names that action **Discharge**, provisionally costs
> 3 Signal and rejects 24h/8h natural-timeout candidates. ACTIVITY-KO-0b
> [measured 30m/1h/2h/4h candidates](ACTIVITY-KO-0b-report.md); final
> timeout/request-timing selection remains pending.
> `Revive` is reserved for a possible future in-raid Downed rescue. These
> measurements remain unchanged and are not implementation approval.

## Nine-arm cumulative 24h summary

Each row is one timeout x Revive arm. Timed Revive values are the observed min-max range across at-KO, 2h, 6h and 12h requests; `none` is the never-request control. All values use the cumulative 24h checkpoint. Throughput, economy and idle percentiles are per-Raider rates; recovery and affordability percentiles cover per-KO measurements observed by that checkpoint, and Signal balance percentiles cover successful Revive attempts only.

### Raids/day

| Timeout | Revive | p5 | p50 | p95 |
|---:|---|---:|---:|---:|
| 24h | none | 1.00 | 4.00 | 14.65 |
| 24h | 3-Signal | 2.00-21.35 | 8.00-32.00 | 27.00-56.00 |
| 24h | 5-Signal | 1.00-7.00 | 4.00-15.00 | 27.00-44.00 |
| 8h | none | 5.35 | 13.00 | 27.65 |
| 8h | 3-Signal | 5.35-21.35 | 13.00-35.00 | 27.65-52.65 |
| 8h | 5-Signal | 5.35-11.40 | 13.00-25.00 | 27.65-43.85 |
| 4h | none | 11.00 | 20.00 | 37.30 |
| 4h | 3-Signal | 11.00-29.00 | 20.00-41.00 | 37.30-50.00 |
| 4h | 5-Signal | 11.00-22.00 | 20.00-35.00 | 37.30-46.65 |

### Credits/day

| Timeout | Revive | p5 | p50 | p95 |
|---:|---|---:|---:|---:|
| 24h | none | 0.00 | 28.50 | 129.30 |
| 24h | 3-Signal | 0.00-12.35 | 28.50-92.00 | 189.90-255.25 |
| 24h | 5-Signal | 0.00-8.00 | 24.50-68.50 | 133.25-275.10 |
| 8h | none | 5.00 | 51.50 | 197.95 |
| 8h | 3-Signal | 5.00-18.70 | 51.50-106.00 | 197.30-282.85 |
| 8h | 5-Signal | 5.00-12.00 | 51.50-68.50 | 196.55-281.50 |
| 4h | none | 9.35 | 66.00 | 200.65 |
| 4h | 3-Signal | 9.35-24.35 | 66.00-109.50 | 200.65-303.20 |
| 4h | 5-Signal | 9.35-11.80 | 66.00-102.00 | 200.65-331.95 |

### Net assets/day

| Timeout | Revive | p5 | p50 | p95 |
|---:|---|---:|---:|---:|
| 24h | none | -30.00 | 14.00 | 271.30 |
| 24h | 3-Signal | -30.00 to -4.65 | 22.50-314.00 | 719.90-1128.90 |
| 24h | 5-Signal | -30.00 to -17.65 | 5.00-150.00 | 443.60-938.45 |
| 8h | none | -22.65 | 103.50 | 623.95 |
| 8h | 3-Signal | -22.65-6.55 | 103.50-515.00 | 623.95-1097.70 |
| 8h | 5-Signal | -22.65 to -17.30 | 103.50-223.50 | 623.95-1024.55 |
| 4h | none | -19.65 | 177.50 | 903.35 |
| 4h | 3-Signal | -19.65-23.20 | 177.50-543.00 | 903.35-1221.75 |
| 4h | 5-Signal | -19.65 to -3.65 | 177.50-493.50 | 903.35-1174.75 |

### Home idle h/day

| Timeout | Revive | p5 | p50 | p95 |
|---:|---|---:|---:|---:|
| 24h | none | 0.17 | 0.67 | 2.70 |
| 24h | 3-Signal | 0.34-4.44 | 1.53-6.48 | 5.15-11.87 |
| 24h | 5-Signal | 0.17-1.20 | 0.67-2.95 | 5.15-8.45 |
| 8h | none | 0.91 | 2.39 | 5.27 |
| 8h | 3-Signal | 0.91-4.48 | 2.39-8.12 | 5.27-11.91 |
| 8h | 5-Signal | 0.91-2.30 | 2.39-4.75 | 5.27-8.87 |
| 4h | none | 2.05 | 3.94 | 7.47 |
| 4h | 3-Signal | 2.05-6.45 | 3.94-9.61 | 7.47-12.21 |
| 4h | 5-Signal | 2.05-4.51 | 3.94-7.93 | 7.47-10.55 |

### Medical Wing idle h/day

| Timeout | Revive | p5 | p50 | p95 |
|---:|---|---:|---:|---:|
| 24h | none | 17.80 | 22.65 | 23.72 |
| 24h | 3-Signal | 0.00-12.00 | 10.00-20.72 | 15.34-23.28 |
| 24h | 5-Signal | 4.40-12.00 | 17.85-22.65 | 21.76-23.72 |
| 8h | none | 12.13 | 18.71 | 22.12 |
| 8h | 3-Signal | 0.00-12.13 | 8.00-18.71 | 15.18-22.12 |
| 8h | 5-Signal | 4.51-12.13 | 13.83-18.71 | 19.58-22.12 |
| 4h | none | 8.00 | 16.00 | 20.00 |
| 4h | 3-Signal | 0.00-8.00 | 4.00-16.00 | 12.00-20.00 |
| 4h | 5-Signal | 4.00-8.00 | 8.00-16.00 | 15.30-20.00 |

### Other idle h/day

| Timeout | Revive | p5 | p50 | p95 |
|---:|---|---:|---:|---:|
| 24h | none | 0.00 | 0.00 | 0.00 |
| 24h | 3-Signal | 0.00 | 0.00 | 0.00 |
| 24h | 5-Signal | 0.00 | 0.00 | 0.00 |
| 8h | none | 0.00 | 0.00 | 0.00 |
| 8h | 3-Signal | 0.00 | 0.00 | 0.00 |
| 8h | 5-Signal | 0.00 | 0.00 | 0.00 |
| 4h | none | 0.00 | 0.00 | 0.00 |
| 4h | 3-Signal | 0.00 | 0.00 | 0.00 |
| 4h | 5-Signal | 0.00 | 0.00 | 0.00 |

### KO-to-next-raid delay (hours)

| Timeout | Revive | p5 | p50 | p95 |
|---:|---|---:|---:|---:|
| 24h | none | - | - | - |
| 24h | 3-Signal | 0.17-12.17 | 0.17-12.17 | 0.34-12.21 |
| 24h | 5-Signal | 0.17-12.17 | 0.17-12.17 | 0.32-12.21 |
| 8h | none | 8.17 | 8.17 | 8.25 |
| 8h | 3-Signal | 0.17-8.17 | 0.23-8.17 | 2.32-8.25 |
| 8h | 5-Signal | 0.17-8.17 | 0.25-8.17 | 6.25-8.25 |
| 4h | none | 4.17 | 4.17 | 4.29 |
| 4h | 3-Signal | 0.17-4.17 | 0.25-4.17 | 2.32-4.29 |
| 4h | 5-Signal | 0.17-4.17 | 0.30-4.17 | 4.17-4.29 |

### Revive success vs insufficient-Signal rate

| Timeout | Revive | Success/KOs | Insufficient/attempts |
|---:|---|---:|---:|
| 24h | none | 0.0% | - |
| 24h | 3-Signal | 51.8%-91.8% | 0.0%-24.7% |
| 24h | 5-Signal | 34.2%-78.7% | 0.0%-65.8% |
| 8h | none | 0.0% | - |
| 8h | 3-Signal | 0.0%-91.5% | 0.0%-15.7% |
| 8h | 5-Signal | 0.0%-78.7% | 0.0%-39.2% |
| 4h | none | 0.0% | - |
| 4h | 3-Signal | 0.0%-91.8% | 0.3%-18.1% |
| 4h | 5-Signal | 0.0%-73.8% | 19.9%-39.5% |

### Time to afford Revive (hours)

| Timeout | Revive | p5 | p50 | p95 |
|---:|---|---:|---:|---:|
| 24h | none | - | - | - |
| 24h | 3-Signal | 0.00 | 0.00 | 0.00-2.05 |
| 24h | 5-Signal | 0.00 | 0.00-0.93 | 1.63-4.03 |
| 8h | none | - | - | - |
| 8h | 3-Signal | 0.00 | 0.00 | 0.00-1.75 |
| 8h | 5-Signal | 0.00 | 0.00-0.18 | 1.63-3.96 |
| 4h | none | - | - | - |
| 4h | 3-Signal | 0.00 | 0.00 | 0.00-1.88 |
| 4h | 5-Signal | 0.00 | 0.00 | 1.51-3.27 |

### Signal before Revive attempt

| Timeout | Revive | p5 | p50 | p95 |
|---:|---|---:|---:|---:|
| 24h | none | - | - | - |
| 24h | 3-Signal | 3.00-9.00 | 5.00-9.00 | 9.00 |
| 24h | 5-Signal | 5.00-9.00 | 6.00-9.00 | 9.00 |
| 8h | none | - | - | - |
| 8h | 3-Signal | 3.00-9.00 | 7.00-9.00 | 9.00 |
| 8h | 5-Signal | 5.00-9.00 | 7.00-9.00 | 9.00 |
| 4h | none | - | - | - |
| 4h | 3-Signal | 3.00-4.00 | 6.00-7.00 | 9.00 |
| 4h | 5-Signal | 5.00 | 7.00-8.00 | 9.00 |

### Signal after Revive attempt

| Timeout | Revive | p5 | p50 | p95 |
|---:|---|---:|---:|---:|
| 24h | none | - | - | - |
| 24h | 3-Signal | 0.00-6.00 | 2.00-6.00 | 6.00 |
| 24h | 5-Signal | 0.00-4.00 | 1.00-4.00 | 4.00 |
| 8h | none | - | - | - |
| 8h | 3-Signal | 0.00-6.00 | 4.00-6.00 | 6.00 |
| 8h | 5-Signal | 0.00-4.00 | 2.00-4.00 | 4.00 |
| 4h | none | - | - | - |
| 4h | 3-Signal | 0.00-1.00 | 3.00-4.00 | 6.00 |
| 4h | 5-Signal | 0.00 | 2.00-3.00 | 4.00 |

## Historical designer recommendation table (decision intentionally pending)

Timed-profile columns show the observed p50 range across at-KO, 2h, 6h and 12h requests; they do not select a winner.

| Timeout | Revive | 24h raids/day p50 range | 24h Credits/day p50 range | 24h net assets/day p50 range | 24h Medical Wing h/day p50 range | Immediate success/KOs | Never-profile control | Designer choice |
|---:|---|---|---|---|---|---|---|---|
| 24h | none | 4.00-4.00 | 28.50-28.50 | 14.00-14.00 | 22.65-22.65 |  | 4.00 raids/day | Pending |
| 24h | 3-Signal | 8.00-32.00 | 28.50-92.00 | 22.50-314.00 | 10.00-20.72 | 75.3% | 4.00 raids/day | Pending |
| 24h | 5-Signal | 4.00-15.00 | 24.50-68.50 | 5.00-150.00 | 17.85-22.65 | 34.2% | 4.00 raids/day | Pending |
| 8h | none | 13.00-13.00 | 51.50-51.50 | 103.50-103.50 | 18.71-18.71 |  | 13.00 raids/day | Pending |
| 8h | 3-Signal | 13.00-35.00 | 51.50-106.00 | 103.50-515.00 | 8.00-18.71 | 84.3% | 13.00 raids/day | Pending |
| 8h | 5-Signal | 13.00-25.00 | 51.50-68.50 | 103.50-223.50 | 13.83-18.71 | 60.8% | 13.00 raids/day | Pending |
| 4h | none | 20.00-20.00 | 66.00-66.00 | 177.50-177.50 | 16.00-16.00 |  | 20.00 raids/day | Pending |
| 4h | 3-Signal | 20.00-41.00 | 66.00-109.50 | 177.50-543.00 | 4.00-16.00 | 81.9% | 20.00 raids/day | Pending |
| 4h | 5-Signal | 20.00-35.00 | 66.00-102.00 | 177.50-493.50 | 8.00-16.00 | 60.5% | 20.00 raids/day | Pending |

No row is accepted, rejected, ranked or proposed as the implementation default. The designer must choose
the timeout, Revive cost and interpretation of the timing sensitivity using these measurements.

## Frozen scope

- Served rules: `desperanza-bal-4-arm3-econ3b-v1`.
- Frozen S6-1 parity target: `520134135BB01B42CA6597C3F106EC36FA7B467232033CD4A13AD671DA62EA74`.
- Harness: seeds 1-64, two Raiders/seed, 128 Raiders/profile, 30-second measurement sweeps aligned to the coordinator, pinned IDs/trader seed and fresh state/profile.
- The 30-second sweep is supplemented with exact knockout, Revive-request, natural-timeout and 4h/8h/24h checkpoint instants.
- Five-second-sweep parity coverage is limited to the 8h/3-Signal/2h seed-11 profile; it is not a full-matrix equivalence claim.
- Trait seeds: `raider-one = seed`, `raider-two = seed + 1`; 32 Raiders of each primary trait/profile.
- Horizons: cumulative 4h, 8h and 24h plus separate [0,4), [4,8) and [8,24) windows; all raw cumulative evidence below is retained by profile/seed/Raider/checkpoint.
- Profiles: 3 no-Revive controls plus 6 timeout/cost arms x 5 request profiles = 33 fresh profiles.
- The no-nudge economy is unchanged; the only possible Signal spend is the named measurement Revive attempt.

The overlay observes an authoritative committed `KnockedOut` settlement, then blocks the existing
coordinator autonomy gate before Home preparation, trader errands or re-admission. It does not create
served Medical Wing state or events. A successful attempt spends the existing Signal balance once through
the server's 1-per-60-minute regeneration/cap-9 state; an insufficient attempt spends nothing and never retries.

## Measurement assumptions

- Every KO is a separate recovery instance.
- Requests occur once at the exact configured deadline, including an immediately affordable request at KO.
- A natural timeout wins an exact request tie. A request after natural recovery is not attempted.
- Time to affordability is the first observed affordable instant in the active Medical Wing interval.
- KO-to-next-raid delay ends at the next authoritative admission, not the next settlement.
- Home and Medical Wing idle time are disjoint. Other idle is raid-free time neither at Home nor in the wing.
- Trades/day counts weapon, shield and supply purchase units plus committed item-sale transactions. Emergency shields are already included in their tier counter.
- Supplies/day is reported separately for units bought and units consumed (medical, revive and shield recharger).
- Window values are per-Raider deltas between adjacent cumulative checkpoints, normalized by the window duration before percentile aggregation.
- Throughput, economy and idle percentiles use linear interpolation over per-Raider checkpoint rates.
- Recovery and affordability percentiles sample individual KOs, so a Raider with repeated KOs contributes repeated observations.
- Signal-before and Signal-after percentiles include successful attempts only.
- No threshold below is a recommendation or an implementation decision.

## Evidence files

The complete aggregate, per-seed/checkpoint and per-KO source rows are retained as CSV in [`evidence/ACTIVITY-KO-0/`](evidence/ACTIVITY-KO-0/). The files preserve the report's cell values and row order within their source section, split by timeout so each file remains below 1 MB.

| Evidence | Rows | Bytes |
|---|---:|---:|
| [`arm-throughput-24h.csv`](evidence/ACTIVITY-KO-0/arm-throughput-24h.csv) | 363 | 25078 |
| [`arm-intervals-24h.csv`](evidence/ACTIVITY-KO-0/arm-intervals-24h.csv) | 363 | 27438 |
| [`arm-recovery-24h.csv`](evidence/ACTIVITY-KO-0/arm-recovery-24h.csv) | 33 | 3599 |
| [`arm-danger-trait-24h.csv`](evidence/ACTIVITY-KO-0/arm-danger-trait-24h.csv) | 396 | 29568 |
| [`arm-danger-trait-intervals-24h.csv`](evidence/ACTIVITY-KO-0/arm-danger-trait-intervals-24h.csv) | 396 | 31673 |
| [`raider-checkpoints-24h.csv`](evidence/ACTIVITY-KO-0/raider-checkpoints-24h.csv) | 4224 | 498576 |
| [`ko-recovery-24h.csv`](evidence/ACTIVITY-KO-0/ko-recovery-24h.csv) | 3264 | 374648 |
| [`arm-throughput-8h.csv`](evidence/ACTIVITY-KO-0/arm-throughput-8h.csv) | 363 | 24814 |
| [`arm-intervals-8h.csv`](evidence/ACTIVITY-KO-0/arm-intervals-8h.csv) | 363 | 27296 |
| [`arm-recovery-8h.csv`](evidence/ACTIVITY-KO-0/arm-recovery-8h.csv) | 33 | 3545 |
| [`arm-danger-trait-8h.csv`](evidence/ACTIVITY-KO-0/arm-danger-trait-8h.csv) | 396 | 29202 |
| [`arm-danger-trait-intervals-8h.csv`](evidence/ACTIVITY-KO-0/arm-danger-trait-intervals-8h.csv) | 396 | 31682 |
| [`raider-checkpoints-8h.csv`](evidence/ACTIVITY-KO-0/raider-checkpoints-8h.csv) | 4224 | 498107 |
| [`ko-recovery-8h.csv`](evidence/ACTIVITY-KO-0/ko-recovery-8h.csv) | 5025 | 593983 |
| [`arm-throughput-4h.csv`](evidence/ACTIVITY-KO-0/arm-throughput-4h.csv) | 363 | 24939 |
| [`arm-intervals-4h.csv`](evidence/ACTIVITY-KO-0/arm-intervals-4h.csv) | 363 | 27468 |
| [`arm-recovery-4h.csv`](evidence/ACTIVITY-KO-0/arm-recovery-4h.csv) | 33 | 3493 |
| [`arm-danger-trait-4h.csv`](evidence/ACTIVITY-KO-0/arm-danger-trait-4h.csv) | 396 | 29252 |
| [`arm-danger-trait-intervals-4h.csv`](evidence/ACTIVITY-KO-0/arm-danger-trait-intervals-4h.csv) | 396 | 31845 |
| [`raider-checkpoints-4h.csv`](evidence/ACTIVITY-KO-0/raider-checkpoints-4h.csv) | 4224 | 502071 |
| [`ko-recovery-4h.csv`](evidence/ACTIVITY-KO-0/ko-recovery-4h.csv) | 6333 | 771979 |

## Re-run command

```powershell
$env:AFK_BALANCE_KO_REPORT_PATH = Join-Path $PWD 'docs\ACTIVITY-KO-0-report.md'
$env:AFK_BALANCE_KO_EVIDENCE_DIR = Join-Path $PWD 'docs\evidence\ACTIVITY-KO-0'
dotnet test tests\AFKRaiders.Server.Tests\AFKRaiders.Server.Tests.csproj -c Release --filter "FullyQualifiedName~WriteActivityKoReportWhenRequested"
```
