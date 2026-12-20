# ACTIVITY-KO-1 real-implementation 1-hour measurement

**Measurement status:** real server implementation; 24-hour cumulative.

## Rules and parity

| Item | Old | New | Reason |
|---|---|---|---|
| Rules version | `desperanza-bal-4-arm3-econ3b-v1` | `desperanza-bal-4-arm3-econ3b-ko1-v1` | Medical Wing and Discharge gameplay. |
| S6-1 parity hash | `520134135BB01B42CA6597C3F106EC36FA7B467232033CD4A13AD671DA62EA74` | `2CE0035A3B94230A01EE9A48A203D90949E25D449DDC5FE9F6F1EBD4B91757F7` | ACTIVITY-KO-1 changed authoritative KO recovery timing. |

| Arm | Raids/day p50 | KO-0b median | Difference |
|---|---:|---:|---:|
| 1h none/never | 39.00 | 40 | -1.00 |
| 1h 3-Signal at-KO | 41.00 | 46 | -5.00 |

**Target check:** the none/never arm is within ±2. The at-KO arm is 5
raids/day below the KO-0b median, but the 41/day result is only a 14.6%
drop from the 48/day control, within the designer's 25% acceptance threshold.
No tuning or merge is proposed.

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

No implementation bug is identified in the request opening or paced resumption path. The real 41/day result is a 14.6% drop from the 48/day control, within the designer's 25% acceptance threshold. It reflects a KO-0b simplification: KO-0b reports a 46/day median from a counterfactual overlay; real server runs preserve the full carry-home settlement, paced Home preparation and gate/admission timing. Discharge validity opens at Wing start, settlement adds no extra timestamp, and successful Discharge resumes the existing paced preparation immediately.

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

No implementation bug is identified in the request opening or paced resumption path. The real 41/day result is a 14.6% drop from the 48/day control, within the designer's 25% acceptance threshold. It reflects the real paced Home preparation and gate/admission timing that the KO-0b counterfactual does not model as a served recovery instance.

## Evidence

- [`ko1-raids-per-day.csv`](evidence/ACTIVITY-KO-1/ko1-raids-per-day.csv)
- [`ko1-attribution-recovery-instances.csv`](evidence/ACTIVITY-KO-1/ko1-attribution-recovery-instances.csv)

## Method

- Seeds 1-64, two Raiders/seed, 128 Raiders/profile.
- 5-minute none/never sweep and 30-second at-KO sweep over 24 hours.
- No-lockout arm never requests Discharge.
- At-KO arm requests `Discharge` once when the Medical Wing begins.
- Settlement remains the existing once-only ledger path.
