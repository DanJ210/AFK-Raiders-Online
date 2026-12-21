# ACTIVITY-KO-1 real-implementation 1-hour measurement

**Measurement status:** real server implementation; 24-hour cumulative.

## Rules and parity

| Item | Old | New | Reason |
|---|---|---|---|
| Rules version | `desperanza-bal-4-arm3-econ3b-v1` | `desperanza-bal-4-arm3-econ3b-ko1-v1` | Medical Wing and Discharge gameplay. |
| S6-1 parity hash | `520134135BB01B42CA6597C3F106EC36FA7B467232033CD4A13AD671DA62EA74` | `EDA9EFE1492108DB8190EE8A663DEE6396939DC630ACAAA474C5B6F64AD3958D` | ACTIVITY-KO-1 changed authoritative KO recovery timing; the previously pinned 2CE0035 candidate did not match the current implementation report. |

**Parity remediation:** the previous KO-1 candidate pin
`2CE0035A3B94230A01EE9A48A203D90949E25D449DDC5FE9F6F1EBD4B91757F7`
did not match the current Windows line-ending report. The regenerated
8-seed/24-hour evidence is 55,262 bytes and hashes to
`EDA9EFE1492108DB8190EE8A663DEE6396939DC630ACAAA474C5B6F64AD3958D`.
The changed outcome is the authoritative post-KO-1 replay report, not a tuning
acceptance or rules change.

| Arm | Raids/day p50 | KO-0b median | Difference |
|---|---:|---:|---:|
| 1h none/never | 39.00 | 40 | -1.00 |
| 1h 3-Signal at-KO | 41.00 | 46 | -5.00 |

**Target check:** the none/never arm was within ±2 in the original run. The
at-KO result remains pending until replay-safe, matched-sweep evidence is
regenerated. No tuning or merge is proposed.

**Report size:** 3219 bytes.

## Before/after outcome

| Policy | Before | After | Outcome |
|---|---|---|---|
| No lockout | Historical 40/day KO-0b median | Original 39/day none/never run | Within ±2, but pending remeasurement |
| 1h/3-Signal at-KO | Historical 46/day KO-0b median | Original 41/day run | Pending correction and acceptance |
| Rules/deployment | Pre-KO1 Arm 3 rules and in-flight checkpoint compatibility | KO1 rules with a compatible Arm 3 checkpoint policy | Active rollout guard required |

## Per-recovery attribution (seeds 1-6)

| Cause | Observed attribution |
|---|---:|
| Carry-home/settlement delay | 0 s (real terminal KO and settlement share the same committed timestamp) |
| Request-window delay | 0 s (Discharge availability starts when the Wing starts) |
| Discharge success / insufficient | 69/69 success (100.0%), KO-0b 76.0% (real success is not the cause) |
| Successful Discharge to next deploy | 3663 s mean across observed instances; includes paced Home preparation and gate queue |
| Pacing/gate difference vs 10-minute baseline | about 3063 s lost per successful KO in this sample |
| Timeout/insufficient to next deploy | 0 s mean across observed timeout instances |
| Sweep alignment | Real recovery sweep: 30 s; KO-0b: exact KO/request/timeout plus 30 s sweep |

### Attribution conclusion

The original attribution sample found no carry-home or request-window delay.
Its 69/69 success figure is not accepted because the harness reused discharge
command IDs. Recovered instances must use one distinct ID per recovery and
matched 30-second sweeps before this evidence can support a balance decision.

## Evidence

- [`ko1-raids-per-day.csv`](evidence/ACTIVITY-KO-1/ko1-raids-per-day.csv)
- [`ko1-attribution-recovery-instances.csv`](evidence/ACTIVITY-KO-1/ko1-attribution-recovery-instances.csv)
- [`s61-parity.txt`](evidence/ACTIVITY-KO-1/s61-parity.txt)
- [ACTIVITY-KO-0b control report](ACTIVITY-KO-0b-report.md)

## Method

- Seeds 1-64, two Raiders/seed, 128 Raiders/profile.
- Matched 30-second sweeps for both profiles over 24 hours.
- No-lockout arm never requests Discharge.
- At-KO arm requests `Discharge` once when the Medical Wing begins.
- Settlement remains the existing once-only ledger path.
