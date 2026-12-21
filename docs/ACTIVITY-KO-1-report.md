# ACTIVITY-KO-1 real-implementation 1-hour measurement

**Measurement status:** real server implementation; 24-hour cumulative.

## Rules and parity

| Item | Old | New | Reason |
|---|---|---|---|
| Rules version | `desperanza-bal-4-arm3-econ3b-v1` | `desperanza-bal-4-arm3-econ3b-ko1-v1` | Medical Wing and Discharge gameplay. |
| S6-1 parity hash | `520134135BB01B42CA6597C3F106EC36FA7B467232033CD4A13AD671DA62EA74` | `EDA9EFE1492108DB8190EE8A663DEE6396939DC630ACAAA474C5B6F64AD3958D` | ACTIVITY-KO-1 changed authoritative KO recovery timing; the previously pinned 2CE0035 candidate did not match the current implementation report. |

## Acceptance guard

| Arm | Raids/day p50 | KO-0b median | Difference |
|---|---:|---:|---:|
| 1h none/never | 40.00 | 40 | 0.00 |
| 1h 3-Signal at-KO | 46.00 | 46 | 0.00 |

**Target check:** passed. The 1h none/never arm is unchanged at 40/day, and the replay-safe 1h 3-Signal at-KO arm is 46/day, exactly matching KO-0b. The old 41/day real-implementation result is superseded by the corrected replay-safe run; it is not evidence of a 5/day remaining gap.

The pre-change/after-change outcome comparison is:

| Policy | Old outcome | KO-1 outcome | Disposition |
|---|---|---|---|
| Pre-KO-1 no-lockout baseline | 48 raids/day no-lockout control | 40 raids/day real 1h none/never vs 40/day KO-0b | Passes the ±2/day guard |
| 1h/3-Signal at-KO | Historical 46 raids/day KO-0b median | 46 raids/day real vs 46/day KO-0b | No reproducible gap; no tune |

**Report size:** `3603 bytes`.

## Per-recovery attribution (seeds 1-6)

| Cause | Observed attribution |
|---|---:|
| Carry-home/settlement delay | 0 s (real terminal KO and settlement share the same committed timestamp) |
| Request-window delay | 0 s (Discharge availability starts when the Wing starts) |
| Discharge success / insufficient | 65/78 success (83.3%), KO-0b 76.0% (real success is not the cause) |
| Successful Discharge to next deploy | 927 s mean across observed instances; includes paced Home preparation and gate queue |
| Pacing/gate difference vs 10-minute baseline | Successful real mean 927 s vs KO-0b mean 885 s (about +42 s); gate/pace, not carry-home or settlement |
| Timeout/insufficient to next deploy | 4258 s mean across observed timeout instances |
| Sweep alignment | Real recovery sweep: 30 s; KO-0b: exact KO/request/timeout plus 30 s sweep |

### Attribution conclusion

The replay-safe rerun removes the claimed 41-versus-46 gap: real at-KO matches KO-0b at 46/day. Carry-home and settlement add 0 s, the request window opens at the real Wing start, and the observed successful sample is 83.3% versus KO-0b 76.0%. Successful real-to-deploy timing averages 927 s versus 885 s in the matched control; timeout/insufficient real-to-deploy timing averages 4258 s versus 4312 s. No tuning is proposed.

## Evidence

- [`ko1-raids-per-day.csv`](evidence/ACTIVITY-KO-1/ko1-raids-per-day.csv)
- [`ko1-attribution-recovery-instances.csv`](evidence/ACTIVITY-KO-1/ko1-attribution-recovery-instances.csv)
- [`s61-parity.txt`](evidence/ACTIVITY-KO-1/s61-parity.txt)
- [ACTIVITY-KO-0b control report](ACTIVITY-KO-0b-report.md)

## Method

- Seeds 1-64, two Raiders/seed, 128 Raiders/profile.
- Matched 30-second server sweeps for both profiles over 24 hours.
- No-lockout arm never requests Discharge.
- At-KO arm requests `Discharge` once when the Medical Wing begins.
- Settlement remains the existing once-only ledger path.
- Discharge command IDs include the recovery start, so replay receipts are scoped to one recovery.
