# ACTIVITY-KO-0b Medical Wing timeout comparison

**Historical measurement only. ACTIVITY-KO-1 is implemented separately with a 1-hour Medical Wing and 3-Signal Discharge. This report remains the pre-KO-1 control under `desperanza-bal-4-arm3-econ3b-v1`; it does not authorize tuning or merge.**

Historical “Revive” labels in this follow-up are the measured name for the future post-KO Discharge action; they do not refer to an in-raid Downed rescue.

## 24h cumulative summary

The control is the unmodified no-lockout current behavior. Percentage change columns compare each arm's percentile with the corresponding control percentile.

| Arm | Lockout | Revive (future Discharge) | Request | Raids/day p5 | p50 | p95 | Raids % change p5 | p50 | p95 | Credits/day p5 | p50 | p95 | Credits % change p5 | p50 | p95 | Net assets/day p5 | p50 | p95 | Medical Wing h/day p5 | p50 | p95 | Revive (future Discharge) success/KOs |
|---|---|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Control | none | none | not applicable | 45.35 | 48.00 | 51.00 | 0.0% | 0.0% | 0.0% | 26.00 | 115.50 | 402.40 | 0.0% | 0.0% | 0.0% | 281.00 | 705.00 | 1305.20 | 0.00 | 0.00 | 0.00 | 0.0% |
| Timeout | 30m | none | never | 39.00 | 43.00 | 47.65 | -14.0% | -10.4% | -6.6% | 26.75 | 108.00 | 344.25 | +2.9% | -6.5% | -14.5% | 114.50 | 647.00 | 1216.65 | 1.18 | 3.00 | 5.50 | 0.0% |
| Timeout | 30m | 3-Signal | at-KO | 44.00 | 47.00 | 50.00 | -3.0% | -2.1% | -2.0% | 30.70 | 116.00 | 851.25 | +18.1% | +0.4% | +111.5% | 178.85 | 677.00 | 2067.10 | 0.00 | 1.00 | 2.50 | 73.7% |
| Timeout | 30m | 3-Signal | never | 39.00 | 43.00 | 47.65 | -14.0% | -10.4% | -6.6% | 26.75 | 108.00 | 344.25 | +2.9% | -6.5% | -14.5% | 114.50 | 647.00 | 1216.65 | 1.18 | 3.00 | 5.50 | 0.0% |
| Timeout | 1h | none | never | 33.00 | 40.00 | 45.65 | -27.2% | -16.7% | -10.5% | 24.00 | 104.00 | 403.70 | -7.7% | -10.0% | +0.3% | 25.75 | 531.00 | 1193.35 | 3.00 | 5.00 | 10.00 | 0.0% |
| Timeout | 1h | 3-Signal | at-KO | 42.00 | 46.00 | 51.00 | -7.4% | -4.2% | 0.0% | 26.75 | 129.00 | 345.05 | +2.9% | +11.7% | -14.3% | 207.65 | 672.00 | 1267.25 | 0.00 | 1.00 | 4.00 | 76.0% |
| Timeout | 1h | 3-Signal | never | 33.00 | 40.00 | 45.65 | -27.2% | -16.7% | -10.5% | 24.00 | 104.00 | 403.70 | -7.7% | -10.0% | +0.3% | 25.75 | 531.00 | 1193.35 | 3.00 | 5.00 | 10.00 | 0.0% |
| Timeout | 2h | none | never | 22.00 | 32.00 | 42.00 | -51.5% | -33.3% | -17.6% | 14.40 | 92.00 | 247.80 | -44.6% | -20.3% | -38.4% | -3.30 | 314.00 | 994.00 | 4.00 | 10.00 | 15.03 | 0.0% |
| Timeout | 2h | 3-Signal | at-KO | 36.00 | 43.00 | 51.00 | -20.6% | -10.4% | 0.0% | 25.75 | 120.00 | 320.05 | -1.0% | +3.9% | -20.5% | 79.00 | 641.50 | 1159.15 | 0.00 | 2.00 | 8.00 | 76.7% |
| Timeout | 2h | 3-Signal | never | 22.00 | 32.00 | 42.00 | -51.5% | -33.3% | -17.6% | 14.40 | 92.00 | 247.80 | -44.6% | -20.3% | -38.4% | -3.30 | 314.00 | 994.00 | 4.00 | 10.00 | 15.03 | 0.0% |
| Timeout | 4h | none | never | 11.00 | 20.00 | 37.30 | -75.7% | -58.3% | -26.9% | 9.35 | 66.00 | 200.65 | -64.0% | -42.9% | -50.1% | -19.65 | 177.50 | 903.35 | 8.00 | 16.00 | 20.00 | 0.0% |
| Timeout | 4h | 3-Signal | at-KO | 29.00 | 41.00 | 50.00 | -36.1% | -14.6% | -2.0% | 24.35 | 109.50 | 303.20 | -6.3% | -5.2% | -24.7% | 23.20 | 543.00 | 1221.75 | 0.00 | 4.00 | 12.00 | 81.9% |
| Timeout | 4h | 3-Signal | never | 11.00 | 20.00 | 37.30 | -75.7% | -58.3% | -26.9% | 9.35 | 66.00 | 200.65 | -64.0% | -42.9% | -50.1% | -19.65 | 177.50 | 903.35 | 8.00 | 16.00 | 20.00 | 0.0% |

## Designer rulings and limits

- 24h and 8h timeout options are rejected for this follow-up.
- Post-KO action cost is fixed at 3 Signal. Under the historical KO-0 “Revive” label, the three lockout rows per timeout are no action, 3-Signal at-KO and 3-Signal never; the current direction names that action Discharge.
- The 3-Signal never rows are never-request controls for the same lockout, not a new served behavior.
- No row is selected, accepted or proposed as the runtime default by this report.
- ACTIVITY-KO-1 is implemented separately with a 1-hour timeout and 3-Signal Discharge. This historical KO-0b control is not a rerun target and does not authorize tuning or merge.

## Method and assumptions

- Served rules: `desperanza-bal-4-arm3-econ3b-v1`.
- Frozen S6-1 parity target: `520134135BB01B42CA6597C3F106EC36FA7B467232033CD4A13AD671DA62EA74`.
- Seeds 1-64, two Raiders/seed, 128 Raiders/profile, fresh state/profile, pinned IDs and trader seed.
- The no-lockout control passes no autonomy overlay to the coordinator and follows the current served Arm 3 behavior.
- Lockout arms use the existing counterfactual overlay, 30-second aligned sweeps plus exact KO, Discharge-request, natural-timeout and 24h checkpoint instants.
- Focused five-second parity covers the control plus 30m none/never, 1h none/never, 2h 3-Signal/at-KO and 4h 3-Signal/never on seed 11. It is not a full-matrix equivalence claim.
- Every KO is a separate recovery instance. A natural timeout wins an exact request tie; insufficient Signal spends nothing and never retries.
- Medical Wing h/day is disjoint from raid and Home time in this test overlay. A successful request resumes the existing paced Home preparation at the recovery instant.
- Percentiles use linear interpolation over per-Raider 24h values. A percentage change is omitted when the control percentile is zero.

## Evidence

| File | Rows | Bytes |
|---|---:|---:|
| [`raider-checkpoints-24h.csv`](evidence/ACTIVITY-KO-0b/raider-checkpoints-24h.csv) | 1664 | 112358 |
| [`ko-current-no-lockout.csv`](evidence/ACTIVITY-KO-0b/ko-current-no-lockout.csv) | 862 | 64138 |
| [`ko-recovery-30m.csv`](evidence/ACTIVITY-KO-0b/ko-recovery-30m.csv) | 2561 | 283278 |
| [`ko-recovery-1h.csv`](evidence/ACTIVITY-KO-0b/ko-recovery-1h.csv) | 2329 | 255400 |
| [`ko-recovery-2h.csv`](evidence/ACTIVITY-KO-0b/ko-recovery-2h.csv) | 2181 | 239129 |
| [`ko-recovery-4h.csv`](evidence/ACTIVITY-KO-0b/ko-recovery-4h.csv) | 1850 | 203112 |

## Re-run status

This historical exporter is retired. The current served Arm 3 runtime includes
Medical Wing recovery, so its old no-lockout overlay must not be paired with
KO-1 rules or regenerated as a live control. Use the checked-in report and CSV
evidence above; do not use `WriteActivityKo0bReportWhenRequested` as a current
rerun command.
