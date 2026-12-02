# DIARY PACING P3 volume, tiering and coverage report (2026-11-30)

Status: **implemented locally, default-off, uncommitted, and stopped for
designer review**. No gameplay or authoritative timing/outcome change was
made. No commit or push occurred.

## Frozen scope

P3 changed only pacing-on journal/thread presentation:

- every committed raid/Hub event was assigned to DIARY, THREAD or DETAILS;
- Tier 2 events became facts-only current-thread logs with no journal aside;
- Tier 3 events remained available in authoritative/Event detail records;
- Hub fallback threads cover settling, gate waiting and paused holding spans;
- pacing releases use only the bounded P3 levers authorized by the designer;
- the disabled path does not allocate P3 pacing state or route presentation.

Gameplay, simulator RNG and timers, items, rewards, Signal, balance, ownership,
settlement, admission, rules version and fingerprints remain unchanged.
`DiaryVariety:PacingEnabled` remains `false`.

## Part A - P1+P2 diagnosis

The P1+P2 journal was dominated by routine area, travel, mechanical mitigation,
packing, preparation and sub-threshold personality rows. Complete per-trait
kind tables, sorted descending for that trait, are below.

## Journal rows

### Cautious

| Kind | Count/day | Share |
|---|---:|---:|
| AreaActivityStarted | 658.7 | 12.93% |
| AreaActivityCompleted | 610.7 | 11.98% |
| PersonalityChanged | 289.7 | 5.68% |
| ItemAllocated | 278.0 | 5.46% |
| Arrived | 259.0 | 5.08% |
| Travel | 259.0 | 5.08% |
| ShieldAbsorbed | 189.7 | 3.72% |
| Resilience | 157.7 | 3.09% |
| PackingCompleted | 139.0 | 2.73% |
| PackingStarted | 139.0 | 2.73% |
| ExtractionDecision | 132.7 | 2.60% |
| PreparationSale | 131.0 | 2.57% |
| RobotRound | 110.0 | 2.16% |
| Search | 105.0 | 2.06% |
| ConsumableUsed | 101.3 | 1.99% |
| ConditionImpact | 91.7 | 1.80% |
| HazardWarning | 88.0 | 1.73% |
| PreparationSupplyPurchase | 63.7 | 1.25% |
| PreparationReady | 57.0 | 1.12% |
| DutyAdmission | 56.7 | 1.11% |
| HubReady | 56.7 | 1.11% |
| RaidAdmission | 56.7 | 1.11% |
| SearchCompleted | 56.7 | 1.11% |
| WorldCondition | 56.7 | 1.11% |
| PreparationRecover | 56.0 | 1.10% |
| PreparationRest | 56.0 | 1.10% |
| RaidWorldClosed | 56.0 | 1.10% |
| RobotCombatStarted | 52.7 | 1.03% |
| RobotParticipantJoined | 52.7 | 1.03% |
| ExtractionStarted | 52.0 | 1.02% |
| SharedExtractionCalled | 52.0 | 1.02% |
| ActivityInterrupted | 51.7 | 1.01% |
| ExtractionVehicleArrived | 50.0 | 0.98% |
| EncounterResolved | 48.3 | 0.95% |
| Extracted | 48.3 | 0.95% |
| ReturnedHome | 48.3 | 0.95% |
| PreparationSuppliesStaged | 43.0 | 0.84% |
| HubActivityInterrupted | 37.0 | 0.73% |
| RobotDefeatCargoResolved | 34.0 | 0.67% |
| RobotDefeated | 34.0 | 0.67% |
| PreparationRepair | 18.7 | 0.37% |
| RobotEscaped | 18.7 | 0.37% |
| PreparationShieldRepair | 17.7 | 0.35% |
| PreparationWeaponEquipped | 14.0 | 0.27% |
| PreparationPurchaseSubstitute | 13.7 | 0.27% |
| UnmitigatedDamage | 12.0 | 0.24% |
| PreparationShieldPurchase | 11.7 | 0.23% |
| FoundWeapon | 8.7 | 0.17% |
| Downed | 8.0 | 0.16% |
| HiddenPocketEmpty | 7.7 | 0.15% |
| KnockedOut | 7.7 | 0.15% |
| KnockedOutReturn | 7.7 | 0.15% |
| WeaponLost | 7.7 | 0.15% |
| ShieldLost | 7.0 | 0.14% |
| PreparationPurchaseUnavailable | 5.7 | 0.11% |
| QuietCap | 4.0 | 0.08% |
| WeaponLiquidated | 2.7 | 0.05% |
| PreparationWeaponFallback | 2.3 | 0.05% |
| PreparationWeaponPurchase | 2.0 | 0.04% |
| PreparationShieldUnaffordable | 1.7 | 0.03% |
| DutyEnabled | 1.0 | 0.02% |

### Hoarder

| Kind | Count/day | Share |
|---|---:|---:|
| AreaActivityStarted | 652.3 | 12.97% |
| AreaActivityCompleted | 604.7 | 12.02% |
| ItemAllocated | 278.7 | 5.54% |
| PersonalityChanged | 268.3 | 5.33% |
| Arrived | 260.3 | 5.17% |
| Travel | 260.3 | 5.17% |
| ShieldAbsorbed | 185.0 | 3.68% |
| Resilience | 150.7 | 2.99% |
| ExtractionDecision | 144.0 | 2.86% |
| PackingCompleted | 139.3 | 2.77% |
| PackingStarted | 139.3 | 2.77% |
| PreparationSale | 128.7 | 2.56% |
| RobotRound | 111.7 | 2.22% |
| Search | 105.7 | 2.10% |
| ConsumableUsed | 94.7 | 1.88% |
| ConditionImpact | 86.0 | 1.71% |
| HazardWarning | 80.3 | 1.60% |
| PreparationSupplyPurchase | 68.7 | 1.36% |
| DutyAdmission | 57.3 | 1.14% |
| HubReady | 57.3 | 1.14% |
| PreparationReady | 57.3 | 1.14% |
| RaidAdmission | 57.3 | 1.14% |
| WorldCondition | 57.3 | 1.14% |
| SearchCompleted | 57.0 | 1.13% |
| PreparationRecover | 56.7 | 1.13% |
| RaidWorldClosed | 56.7 | 1.13% |
| PreparationRest | 56.3 | 1.12% |
| RobotCombatStarted | 53.0 | 1.05% |
| RobotParticipantJoined | 53.0 | 1.05% |
| ExtractionStarted | 52.3 | 1.04% |
| SharedExtractionCalled | 52.3 | 1.04% |
| ActivityInterrupted | 51.7 | 1.03% |
| ExtractionVehicleArrived | 48.7 | 0.97% |
| EncounterResolved | 48.3 | 0.96% |
| Extracted | 48.0 | 0.95% |
| ReturnedHome | 48.0 | 0.95% |
| PreparationSuppliesStaged | 43.3 | 0.86% |
| RobotDefeatCargoResolved | 34.0 | 0.68% |
| RobotDefeated | 34.0 | 0.68% |
| PreparationPurchaseSubstitute | 19.0 | 0.38% |
| RobotEscaped | 19.0 | 0.38% |
| PreparationWeaponEquipped | 14.7 | 0.29% |
| UnmitigatedDamage | 12.7 | 0.25% |
| PreparationShieldPurchase | 11.7 | 0.23% |
| HubActivityInterrupted | 10.7 | 0.21% |
| PreparationRepair | 10.7 | 0.21% |
| PreparationShieldRepair | 10.7 | 0.21% |
| FoundWeapon | 9.3 | 0.19% |
| Downed | 8.7 | 0.17% |
| HiddenPocketEmpty | 8.7 | 0.17% |
| KnockedOut | 8.7 | 0.17% |
| KnockedOutReturn | 8.7 | 0.17% |
| WeaponLost | 8.7 | 0.17% |
| ShieldLost | 8.0 | 0.16% |
| PreparationPurchaseUnavailable | 7.0 | 0.14% |
| QuietCap | 4.0 | 0.08% |
| PreparationWeaponFallback | 3.3 | 0.07% |
| WeaponLiquidated | 3.3 | 0.07% |
| PreparationShieldUnaffordable | 2.3 | 0.05% |
| PreparationWeaponPurchase | 1.3 | 0.03% |
| DutyEnabled | 1.0 | 0.02% |

### Brawler

| Kind | Count/day | Share |
|---|---:|---:|
| AreaActivityStarted | 652.7 | 13.01% |
| AreaActivityCompleted | 602.7 | 12.02% |
| ItemAllocated | 276.0 | 5.50% |
| PersonalityChanged | 273.0 | 5.44% |
| Arrived | 257.3 | 5.13% |
| Travel | 257.3 | 5.13% |
| ShieldAbsorbed | 178.0 | 3.55% |
| Resilience | 148.7 | 2.96% |
| ExtractionDecision | 140.3 | 2.80% |
| PackingCompleted | 138.0 | 2.75% |
| PackingStarted | 138.0 | 2.75% |
| PreparationSale | 124.0 | 2.47% |
| RobotRound | 108.0 | 2.15% |
| Search | 106.0 | 2.11% |
| ConditionImpact | 93.0 | 1.85% |
| ConsumableUsed | 92.3 | 1.84% |
| HazardWarning | 88.3 | 1.76% |
| PreparationSupplyPurchase | 58.7 | 1.17% |
| DutyAdmission | 58.0 | 1.16% |
| HubReady | 58.0 | 1.16% |
| PreparationReady | 58.0 | 1.16% |
| RaidAdmission | 58.0 | 1.16% |
| SearchCompleted | 58.0 | 1.16% |
| WorldCondition | 58.0 | 1.16% |
| PreparationRecover | 57.0 | 1.14% |
| PreparationRest | 57.0 | 1.14% |
| RaidWorldClosed | 57.0 | 1.14% |
| RobotCombatStarted | 51.3 | 1.02% |
| RobotParticipantJoined | 51.3 | 1.02% |
| ExtractionStarted | 51.0 | 1.02% |
| SharedExtractionCalled | 51.0 | 1.02% |
| ActivityInterrupted | 50.7 | 1.01% |
| ExtractionVehicleArrived | 48.3 | 0.96% |
| EncounterResolved | 47.7 | 0.95% |
| Extracted | 47.3 | 0.94% |
| ReturnedHome | 47.3 | 0.94% |
| PreparationSuppliesStaged | 41.0 | 0.82% |
| RobotDefeatCargoResolved | 32.3 | 0.64% |
| RobotDefeated | 32.3 | 0.64% |
| HubActivityInterrupted | 24.0 | 0.48% |
| UnmitigatedDamage | 23.0 | 0.46% |
| RobotEscaped | 19.0 | 0.38% |
| PreparationWeaponEquipped | 16.0 | 0.32% |
| PreparationPurchaseSubstitute | 15.3 | 0.31% |
| PreparationShieldPurchase | 13.3 | 0.27% |
| Downed | 9.7 | 0.19% |
| HiddenPocketEmpty | 9.7 | 0.19% |
| KnockedOut | 9.7 | 0.19% |
| KnockedOutReturn | 9.7 | 0.19% |
| WeaponLost | 9.7 | 0.19% |
| PreparationPurchaseUnavailable | 8.7 | 0.17% |
| ShieldLost | 8.0 | 0.16% |
| FoundWeapon | 7.0 | 0.14% |
| PreparationRepair | 5.7 | 0.11% |
| PreparationShieldUnaffordable | 5.0 | 0.10% |
| QuietCap | 5.0 | 0.10% |
| PreparationShieldRepair | 4.7 | 0.09% |
| PreparationWeaponFallback | 4.3 | 0.09% |
| WeaponLiquidated | 2.3 | 0.05% |
| PreparationWeaponPurchase | 1.7 | 0.03% |
| DutyEnabled | 1.0 | 0.02% |

### Gadgeteer

| Kind | Count/day | Share |
|---|---:|---:|
| AreaActivityStarted | 651.3 | 12.98% |
| AreaActivityCompleted | 603.7 | 12.03% |
| ItemAllocated | 280.0 | 5.58% |
| PersonalityChanged | 264.7 | 5.27% |
| Arrived | 261.3 | 5.21% |
| Travel | 261.3 | 5.21% |
| ShieldAbsorbed | 174.7 | 3.48% |
| ExtractionDecision | 146.0 | 2.91% |
| PackingCompleted | 140.0 | 2.79% |
| PackingStarted | 140.0 | 2.79% |
| Resilience | 136.3 | 2.72% |
| PreparationSale | 127.0 | 2.53% |
| RobotRound | 107.7 | 2.15% |
| Search | 106.7 | 2.13% |
| ConsumableUsed | 97.0 | 1.93% |
| ConditionImpact | 85.7 | 1.71% |
| HazardWarning | 81.0 | 1.61% |
| PreparationSupplyPurchase | 62.0 | 1.24% |
| DutyAdmission | 57.3 | 1.14% |
| HubReady | 57.3 | 1.14% |
| PreparationReady | 57.3 | 1.14% |
| RaidAdmission | 57.3 | 1.14% |
| SearchCompleted | 57.3 | 1.14% |
| WorldCondition | 57.3 | 1.14% |
| RaidWorldClosed | 56.7 | 1.13% |
| PreparationRecover | 56.3 | 1.12% |
| PreparationRest | 56.3 | 1.12% |
| ExtractionStarted | 53.3 | 1.06% |
| SharedExtractionCalled | 53.3 | 1.06% |
| RobotCombatStarted | 53.0 | 1.06% |
| RobotParticipantJoined | 53.0 | 1.06% |
| ActivityInterrupted | 52.7 | 1.05% |
| ExtractionVehicleArrived | 50.0 | 1.00% |
| EncounterResolved | 49.3 | 0.98% |
| Extracted | 47.7 | 0.95% |
| ReturnedHome | 47.7 | 0.95% |
| PreparationSuppliesStaged | 42.7 | 0.85% |
| RobotDefeatCargoResolved | 33.3 | 0.66% |
| RobotDefeated | 33.3 | 0.66% |
| HubActivityInterrupted | 28.0 | 0.56% |
| RobotEscaped | 19.7 | 0.39% |
| UnmitigatedDamage | 18.7 | 0.37% |
| PreparationWeaponEquipped | 15.7 | 0.31% |
| PreparationPurchaseSubstitute | 14.3 | 0.29% |
| PreparationShieldPurchase | 11.0 | 0.22% |
| PreparationRepair | 10.0 | 0.20% |
| Downed | 9.0 | 0.18% |
| HiddenPocketEmpty | 9.0 | 0.18% |
| KnockedOut | 9.0 | 0.18% |
| KnockedOutReturn | 9.0 | 0.18% |
| WeaponLost | 9.0 | 0.18% |
| FoundWeapon | 8.3 | 0.17% |
| PreparationShieldRepair | 8.0 | 0.16% |
| ShieldLost | 7.3 | 0.15% |
| PreparationPurchaseUnavailable | 4.3 | 0.09% |
| PreparationShieldUnaffordable | 4.3 | 0.09% |
| QuietCap | 4.3 | 0.09% |
| WeaponLiquidated | 3.3 | 0.07% |
| PreparationWeaponFallback | 3.0 | 0.06% |
| PreparationWeaponPurchase | 2.3 | 0.05% |
| DutyEnabled | 1.0 | 0.02% |
## Pacing releases

### Cautious

| Kind | Count/day | Share |
|---|---:|---:|
| AreaActivityStarted | 277.7 | 15.22% |
| AreaActivityCompleted | 256.0 | 14.03% |
| ItemAllocated | 117.7 | 6.45% |
| Travel | 112.0 | 6.14% |
| Arrived | 111.7 | 6.12% |
| PersonalityChanged | 98.7 | 5.41% |
| ShieldAbsorbed | 74.0 | 4.06% |
| PackingCompleted | 58.7 | 3.22% |
| PackingStarted | 58.7 | 3.22% |
| ExtractionDecision | 53.0 | 2.90% |
| RobotRound | 51.7 | 2.83% |
| Resilience | 50.0 | 2.74% |
| Search | 45.7 | 2.50% |
| ConditionImpact | 40.3 | 2.21% |
| HazardWarning | 40.3 | 2.21% |
| ExtractionStarted | 31.7 | 1.74% |
| ConsumableUsed | 31.3 | 1.72% |
| RobotDefeated | 29.0 | 1.59% |
| Extracted | 26.3 | 1.44% |
| DutyAdmission | 25.3 | 1.39% |
| SearchCompleted | 25.3 | 1.39% |
| WorldCondition | 25.3 | 1.39% |
| RobotCombatStarted | 22.7 | 1.24% |
| RobotParticipantJoined | 22.7 | 1.24% |
| ActivityInterrupted | 22.3 | 1.22% |
| SharedExtractionCalled | 22.3 | 1.22% |
| EncounterResolved | 20.3 | 1.11% |
| ExtractionVehicleArrived | 20.3 | 1.11% |
| RobotDefeatCargoResolved | 13.3 | 0.73% |
| RobotEscaped | 10.3 | 0.57% |
| UnmitigatedDamage | 9.7 | 0.53% |
| KnockedOut | 6.0 | 0.33% |
| Downed | 5.3 | 0.29% |
| HiddenPocketEmpty | 5.0 | 0.27% |
| QuietCap | 4.0 | 0.22% |

### Hoarder

| Kind | Count/day | Share |
|---|---:|---:|
| AreaActivityStarted | 243.3 | 14.74% |
| AreaActivityCompleted | 225.3 | 13.65% |
| ItemAllocated | 104.7 | 6.34% |
| Arrived | 98.3 | 5.95% |
| Travel | 98.3 | 5.95% |
| PersonalityChanged | 87.3 | 5.29% |
| ShieldAbsorbed | 64.7 | 3.92% |
| ExtractionDecision | 62.0 | 3.75% |
| PackingCompleted | 52.0 | 3.15% |
| PackingStarted | 52.0 | 3.15% |
| ConditionImpact | 45.0 | 2.73% |
| Resilience | 45.0 | 2.73% |
| RobotRound | 44.0 | 2.66% |
| Search | 41.3 | 2.50% |
| HazardWarning | 38.7 | 2.34% |
| ConsumableUsed | 28.0 | 1.70% |
| RobotDefeated | 28.0 | 1.70% |
| ExtractionStarted | 27.3 | 1.66% |
| Extracted | 26.3 | 1.59% |
| DutyAdmission | 23.3 | 1.41% |
| WorldCondition | 23.3 | 1.41% |
| SearchCompleted | 23.0 | 1.39% |
| ActivityInterrupted | 19.7 | 1.19% |
| RobotCombatStarted | 19.7 | 1.19% |
| RobotParticipantJoined | 19.7 | 1.19% |
| SharedExtractionCalled | 19.7 | 1.19% |
| EncounterResolved | 18.0 | 1.09% |
| ExtractionVehicleArrived | 18.0 | 1.09% |
| RobotEscaped | 15.0 | 0.91% |
| RobotDefeatCargoResolved | 11.3 | 0.69% |
| UnmitigatedDamage | 10.0 | 0.61% |
| KnockedOut | 5.7 | 0.34% |
| Downed | 4.7 | 0.28% |
| HiddenPocketEmpty | 4.7 | 0.28% |
| QuietCap | 4.0 | 0.24% |

### Brawler

| Kind | Count/day | Share |
|---|---:|---:|
| AreaActivityStarted | 268.0 | 14.94% |
| AreaActivityCompleted | 247.3 | 13.78% |
| ItemAllocated | 112.7 | 6.28% |
| Arrived | 107.7 | 6.00% |
| Travel | 107.7 | 6.00% |
| PersonalityChanged | 103.0 | 5.74% |
| ShieldAbsorbed | 70.0 | 3.90% |
| PackingCompleted | 56.3 | 3.14% |
| PackingStarted | 56.3 | 3.14% |
| Resilience | 56.3 | 3.14% |
| ExtractionDecision | 55.7 | 3.10% |
| RobotRound | 48.7 | 2.71% |
| ConditionImpact | 48.0 | 2.68% |
| HazardWarning | 45.7 | 2.55% |
| Search | 44.0 | 2.45% |
| ConsumableUsed | 33.7 | 1.88% |
| ExtractionStarted | 27.3 | 1.52% |
| RobotDefeated | 26.3 | 1.47% |
| Extracted | 24.7 | 1.37% |
| DutyAdmission | 24.3 | 1.36% |
| SearchCompleted | 24.3 | 1.36% |
| WorldCondition | 24.3 | 1.36% |
| RobotCombatStarted | 21.7 | 1.21% |
| RobotParticipantJoined | 21.7 | 1.21% |
| SharedExtractionCalled | 20.7 | 1.15% |
| ActivityInterrupted | 20.3 | 1.13% |
| ExtractionVehicleArrived | 19.7 | 1.10% |
| EncounterResolved | 19.0 | 1.06% |
| UnmitigatedDamage | 15.0 | 0.84% |
| RobotDefeatCargoResolved | 13.0 | 0.72% |
| RobotEscaped | 12.3 | 0.69% |
| QuietCap | 5.0 | 0.28% |
| Downed | 4.7 | 0.26% |
| KnockedOut | 4.7 | 0.26% |
| HiddenPocketEmpty | 4.3 | 0.24% |

### Gadgeteer

| Kind | Count/day | Share |
|---|---:|---:|
| AreaActivityStarted | 267.3 | 14.81% |
| AreaActivityCompleted | 246.0 | 13.62% |
| ItemAllocated | 112.7 | 6.24% |
| Arrived | 110.3 | 6.11% |
| Travel | 110.3 | 6.11% |
| PersonalityChanged | 96.0 | 5.32% |
| ShieldAbsorbed | 69.7 | 3.86% |
| ExtractionDecision | 63.0 | 3.49% |
| PackingCompleted | 56.3 | 3.12% |
| PackingStarted | 56.3 | 3.12% |
| RobotRound | 51.7 | 2.86% |
| Resilience | 47.3 | 2.62% |
| Search | 46.0 | 2.55% |
| ConditionImpact | 45.3 | 2.51% |
| HazardWarning | 42.3 | 2.34% |
| ConsumableUsed | 32.0 | 1.77% |
| ExtractionStarted | 30.0 | 1.66% |
| Extracted | 28.0 | 1.55% |
| RobotDefeated | 28.0 | 1.55% |
| DutyAdmission | 25.7 | 1.42% |
| SearchCompleted | 25.7 | 1.42% |
| WorldCondition | 25.7 | 1.42% |
| RobotCombatStarted | 22.3 | 1.24% |
| RobotParticipantJoined | 22.3 | 1.24% |
| SharedExtractionCalled | 22.3 | 1.24% |
| ActivityInterrupted | 22.0 | 1.22% |
| ExtractionVehicleArrived | 21.3 | 1.18% |
| EncounterResolved | 20.0 | 1.11% |
| UnmitigatedDamage | 15.7 | 0.87% |
| RobotEscaped | 14.3 | 0.79% |
| RobotDefeatCargoResolved | 10.7 | 0.59% |
| KnockedOut | 5.3 | 0.30% |
| Downed | 4.7 | 0.26% |
| HiddenPocketEmpty | 4.7 | 0.26% |
| QuietCap | 4.3 | 0.24% |

Pacing releases had the same shape before P3 tiering. Area start/completion,
travel, packing, personality ticks and robot rounds consumed most of the
release stream; final robot/hazard/extraction moments were only a minority.

### Hoarder null-thread explanation

Hoarder's P1+P2 missing coverage was 82.66%, leaving about 17.34% of the day
without a current thread. All missing time was at Home; raid threads were not
the cause.

| Null state | Spans | Mean null seconds/day | Share of all null time |
|---|---:|---:|---:|
| Hanging out / no Hub errand | 49 | 9,765.0 | 65.19% |
| Shopping at Stitch-It Aid Window | 17 | 1,691.7 | 11.29% |
| Packing supplies at Field Depot Counter | 15 | 1,505.0 | 10.05% |
| Wrapping up errands | 7 | 688.3 | 4.60% |
| Resting at Last Call Canteen | 17 | 635.0 | 4.24% |
| Resting at Hatch Outpost | 6 | 213.3 | 1.42% |
| Shopping at Bravado Battery Kiosk | 2 | 210.0 | 1.40% |
| Checking gear at the locker | 1 | 98.3 | 0.66% |
| On Duty / resting at Hatch Outpost | 14 | 88.3 | 0.59% |
| On Duty / resting at Last Call Canteen | 13 | 83.3 | 0.56% |

The root cause was the approved Hub visit start rules: after a successful
Hoarder return, no pub/rest/browse/outpost/upkeep candidate could remain while
minutes still separated the Raider from admission. P3 now supplies a
presentation-only `Waiting at Desperanza gate`, `Settling in`, or `Holding in
Desperanza` thread for that interval.

## Part B - event tiers

Dynamic rows:

- `Arrived`: Tier 1 only for the first committed visit to that location in a
  raid; a revisit is Tier 2.
- `SearchCompleted`: Tier 1 only when the same opportunity produced an
  `ItemAllocated`; an empty result is Tier 2.
- `PersonalityChanged`: Tier 1 only when Greed crosses a 10-point band or Mood
  changes the resilience tier; otherwise Tier 2.

### Complete raid-event classification

| Tier | Event kinds |
|---|---|
| Tier 1 DIARY | `Arrived` (new), `ConditionImpact`, `ConsumableUsed`, `Downed`, `EncounterResolved`, `Extracted`, `ExtractionStarted`, `FoundWeapon`, `HiddenPocketEmpty`, `HiddenPocketSalvaged`, `ItemAllocated`, `KnockedOut`, `PersonalityChanged` (meaningful), `RobotCombatStarted`, `RobotDefeatCargoResolved`, `RobotDefeated`, `RobotEscaped`, `SearchCompleted` (loot), `ShieldAbsorbed`, `UnmitigatedDamage`, `DeadlineExpired` |
| Tier 2 THREAD | `ActivityInterrupted`, `AreaActivityCompleted`, `AreaActivityStarted`, `AreaDiary`, `Arrived` (revisit), `CrossedPaths`, `Departure`, `ExtractionDecision`, `ExtractionJoined`, `ExtractionVehicleArrived`, `HandlerAction`, `HazardWarning`, `OpportunityExhausted`, `PackingCompleted`, `PackingStarted`, `PersonalityChanged` (sub-threshold), `RecoveryCompleted`, `RecoveryStarted`, `RobotParticipantJoined`, `RobotRound`, `Search`, `SearchCompleted` (empty), `SharedExtractionCalled`, `Travel`, `WorldCondition` |
| Tier 3 DETAILS | `Deployment`, `DutyAdmission`, `Resilience` |

`CrossedPaths`, `HandlerAction`, `WorldCondition`, `ExtractionDecision`,
`ActivityInterrupted`, `OpportunityExhausted` and `SharedExtractionCalled`
were ambiguous between material and routine; as directed, P3 puts them in
Tier 2 for designer review.

### Complete Hub/Handler classification

| Tier | Event kinds |
|---|---|
| Tier 1 DIARY | `DutyEnabled`, `DutyPaused`, `FoundWeapon`, `HandlerReadyUp`, `HandlerSupportAction`, `HiddenPocketDesignated`, `HubActivityInterrupted`, `HubVisitStarted`, `KnockedOutReturn`, `RaidAdmission`, `ReturnedHome`, `ShieldLost`, `StashOverflow`, `WeaponLost` |
| Tier 2 THREAD | `HubActivity`, `HubReady`, `PreparationPurchaseSubstitute`, `PreparationPurchaseUnavailable`, `PreparationReady`, `PreparationRecover`, `PreparationRepair`, `PreparationRest`, `PreparationSale`, `PreparationShieldPurchase`, `PreparationShieldRepair`, `PreparationShieldUnaffordable`, `PreparationSuppliesStaged`, `PreparationSupplyPurchase`, `PreparationWeaponEquipped`, `PreparationWeaponFallback`, `PreparationWeaponPurchase`, `WeaponLiquidated` |
| Tier 3 DETAILS | `ItemAppraisal`, `RaidWorldClosed` |

Shared events retain one authoritative source ID and fact payload. Shared
reactions may appear at different recipient-owned pacing times, but their
facts and generated flavor remain identical. Private `ItemAllocated` source
IDs remain owner-only.

## Part C - thread coverage

P3 adds these server-timestamp-only presentation states:

- `Settling in` while committed preparation errands are pending;
- `Waiting at Desperanza gate` while the Raider awaits the next server-owned
  admission pulse;
- `Holding in Desperanza` while autonomous duty is paused;
- the five P1/P2 Hub visits, with one Tier 1 `HubVisitStarted` row per visit.

Existing raid threads cover packing, recovery, extraction, combat and movement.
The new coverage states are effect-free and cannot be started or extended by a
Handler. Null is allowed only for transitions under 10 seconds.

### Special diary exceptions

Material diary facts are never limited to one entry per pacing period. The
ordinary/burst pressure cap limits only the timing of optional Raider asides;
it never merges or suppresses committed Tier 1 rows. Multiple healing uses,
item allocations or weapon discoveries at one server timestamp therefore each
remain separate diary entries.

The explicit special cases are:

- `ConsumableUsed` for committed healing, revival or shield recharge;
- `ItemAllocated` for any committed owner-private recovery/allocation;
- `FoundWeapon` for a committed weapon retained at return;
- `HiddenPocketSalvaged` for the exceptional KO-pocket recovery.

New exceptional committed outcome kinds should be added to Tier 1 explicitly
with a focused factual/privacy test rather than folded into a routine catch-all.

## Part D - bounded pacing retune

Tiering reduced journal rows but still left approximately 1,484-1,502 releases
per day, so P3 used every permitted upper/lower bound:

| Lever | P1/P2 | P3 |
|---|---:|---:|
| Ordinary release threshold | 1.50 | **3.00** |
| Ordinary minimum gap | 20s | **60s** |
| Soft quiet gap | 45-105s | **60-180s** |
| Burst maximum | 3 / 90s | **2 / 90s** |

The hard-cap logic now requires neither a diary presentation nor a thread log
for 120 seconds. It did not fire in the final cohort because thread ticks or
material diary rows kept arriving within the cap.

These values were chosen because the post-tier release count remained above
400/day and the designer authorized no further lever. No pressure weights,
pressure cap, release cost or other pacing rule changed.

## Part E - final 24-hour measurement

Method:

- 24 hours and 5-second advancement;
- seeds 101/202/303 and all four traits;
- default-off D3 new pool;
- matched off/on one-Raider unattended runs;
- thread coverage sampled every 5 seconds;
- thread-log count includes Tier 2 committed events, Hub ticks and presentation
  coverage logs;
- repeat rates and top lines use visible Raider asides;
- diary gaps use Tier 1 journal row timestamps.

### Pacing-on results

| Trait | Journal rows/day | Asides/day | Raid / Hub rows | p10 / median / p90 diary gap | Longest diary silence | Active no diary-or-log gap | Thread coverage | Thread logs/day | Repeat 20 / 50 |
|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|
| Cautious | 1,844.0 | 1,018.7 | 1,541.0 / 303.0 | 0s / 0s / 193s | 620s | 70s | 100.00% | 6,034.3 | 59.75% / 78.32% |
| Hoarder | 1,773.7 | 1,008.3 | 1,508.0 / 265.7 | 0s / 0s / 189.3s | 622s | 90s | 100.00% | 6,200.3 | 67.09% / 84.25% |
| Brawler | 1,814.0 | 1,021.7 | 1,512.0 / 302.0 | 0s / 0s / 196.3s | 620s | 90s | 100.00% | 6,033.0 | 67.80% / 83.80% |
| Gadgeteer | 1,807.3 | 1,013.0 | 1,508.0 / 299.3 | 0s / 0s / 194.3s | 620s | 90s | 100.00% | 6,027.7 | 69.54% / 84.42% |

Burst result:

| Trait | Burst windows/day | Big/follow-up releases/day |
|---|---:|---:|
| Cautious | 123.0 | 168.3 |
| Hoarder | 118.7 | 168.3 |
| Brawler | 119.3 | 162.0 |
| Gadgeteer | 119.3 | 160.3 |

### Top 10 visible lines

Counts below are total across the three seeds.

| Trait | Top ten `(count)` |
|---|---|
| Cautious | We both have a maintenance schedule. Only one of us brought tools. (39); I'm reserving my dignity for the performance review. (38); I consider confidence a defense strategy with disappointing peer review. (37); I'm rating this exit strategy above the alternative. (30); The Hatch Authority calls it a departure. My knees call it a negotiation. (30); The Exit Strategy Booth charges extra for maps that acknowledge distance. (29); I consider leaving a tactical investment in future rummaging. (23); I will board when ready. My dignity will require separate transport. (20); I'm ready for Desperanza. My dignity can take the next shuttle. (19); I would like my paperwork waterproof. (18) |
| Hoarder | I consider confidence a defense strategy with disappointing peer review. (41); We both have a maintenance schedule. Only one of us brought tools. (41); I'm emotionally invested in the phrase 'could be useful'. (35); I'm rating this exit strategy above the alternative. (34); I'm reserving my dignity for the performance review. (31); I'm ready for Desperanza. My dignity can take the next shuttle. (28); I have a system. Please don't audit it. (27); The Exit Strategy Booth charges extra for maps that acknowledge distance. (24); I consider hoarding a form of long-term strategic planning. (23); The Hatch Authority calls it a departure. My knees call it a negotiation. (22) |
| Brawler | I have elected to make this problem regret its posture. (38); We both have a maintenance schedule. Only one of us brought tools. (38); The plan is direct. The paperwork can catch up afterward. (36); I consider confidence a defense strategy with disappointing peer review. (34); I am keeping my shield charged and my argument louder. (31); I'm reserving my dignity for the performance review. (31); I'm rating this exit strategy above the alternative. (30); I am applying confidence at a range best measured in apologies. (27); I heard a problem. It appears to have volunteered for a meeting. (27); The Hatch Authority calls it a departure. My knees call it a negotiation. (27) |
| Gadgeteer | We both have a maintenance schedule. Only one of us brought tools. (44); I'm reserving my dignity for the performance review. (41); I have a tool for this. The tool is currently evaluating me. (34); I packed the adapter. Now I need to identify what it adapts. (32); I consider confidence a defense strategy with disappointing peer review. (28); The Exit Strategy Booth charges extra for maps that acknowledge distance. (28); The Hatch Authority calls it a departure. My knees call it a negotiation. (27); This battery has been assigned three jobs and a supervisory title. (25); I am optimizing the plan around the device I brought by mistake. (23); I'm ready for Desperanza. My dignity can take the next shuttle. (23) |

### Target result

- **150-400 journal rows/day:** not met. Authorized Tier 1 material receipts
  alone produce about 1,774-1,844 rows/day.
- **150-400 asides/day:** not met. Even the four maximum permitted retunes
  leave 1,008-1,022 visible releases/day.
- **120-second cap:** met as specified in P3. The longest active interval
  with no diary OR thread log is 70-90 seconds.
- **Thread coverage:** met. All traits measured 100.00%.
- **Uneven spacing:** not met as a Godville feed target. Simultaneous Tier 1
  material bursts retain a 0s median while p90 is about 189-196s.
- **Repeat-20/50:** not met; P3 is 59.75-69.54% / 78.32-84.42%.

No further retune is possible inside the P3 authorization. Reaching the
150-400 target requires a designer decision that changes the permitted material
row set, the definition of a journal row/release, or the pacing leverage beyond
the four bounded P3 values.

## 30-minute seed-101 excerpts

Each excerpt runs 00:10-00:27:30 and contains a robot fight and extraction.

### Cautious

| Time | Journal | Current thread |
|---|---|---|
| 00:14:25 | `RobotCombatStarted`: Anxietick at Service Depot. | Fight rounds are Tier 2 facts-only logs; the material start remains in the diary. |
| 00:14:40 | `RobotDefeated`: "We both have a maintenance schedule. Only one of us brought tools." | Thread continues facts-only cargo/damage logs; no per-round journal rows. |
| 00:26:00 | `ExtractionStarted`: service elevator called. | `Calling Train / Service Elevator`, 0/3 ticks; extraction/personality checks and interruption remain thread facts. |
| 00:27:30 | `Extracted`: loot made it home. | Completed extraction; Tier 1 receipt remains in the diary. |

### Hoarder

| Time | Journal | Current thread |
|---|---|---|
| 00:14:25 | `RobotCombatStarted`: Anxietick at Service Depot. | Tier 2 round facts only. |
| 00:14:40 | `RobotDefeated`; cargo material outcome journaled. | Fight/cargo thread logs remain factual; no round rows. |
| 00:26:00 | `ExtractionStarted`; Greed 55 exit decision remains thread-only. | `Calling Train / Service Elevator`, 0/3. |
| 00:27:30 | `Extracted`; dignity remains unaccounted for. | Completed extraction. |

### Brawler

| Time | Journal | Current thread |
|---|---|---|
| 00:14:25 | `RobotCombatStarted`: Anxietick at Service Depot. | Fight rounds Tier 2 only. |
| 00:14:40 | `RobotEscaped`; material final outcome journaled. | Thread records remaining health/damage facts without an aside. |
| 00:26:00 | `ExtractionStarted`; service elevator called. | `Calling Train / Service Elevator`, 0/3. |
| 00:27:30 | `Extracted`: "I'm rating this exit strategy above the alternative." | Completed extraction. |

### Gadgeteer

| Time | Journal | Current thread |
|---|---|---|
| 00:14:25 | `RobotCombatStarted`: Anxietick at Service Depot. | Fight rounds Tier 2 only. |
| 00:14:40 | `RobotEscaped`; material final outcome journaled. | Remaining health and damage continue as facts-only thread logs. |
| 00:26:00 | `ExtractionStarted`; service elevator called. | `Calling Train / Service Elevator`, 0/3. |
| 00:27:30 | `Extracted`: "I'm rating this exit strategy above the alternative." | Completed extraction. |

## Identity and compatibility

All 12 matched P3 off/on pairs had identical committed raid event archives,
Hub-activity commits and canonical gameplay fingerprints. The seed outcome
arrays below are identical off/on:

| Trait | Reward value | KOs | Extractions |
|---|---|---|---|
| Cautious | 4,707 / 4,969 / 5,632 | 7 / 11 / 5 | 50 / 45 / 50 |
| Hoarder | 5,441 / 4,332 / 5,792 | 5 / 13 / 8 | 50 / 46 / 48 |
| Brawler | 4,738 / 3,513 / 5,628 | 8 / 16 / 5 | 48 / 45 / 49 |
| Gadgeteer | 4,479 / 4,741 / 5,652 | 10 / 11 / 6 | 47 / 47 / 49 |

A P1/P2-to-P3 comparison of all 12 flag-off projections normalized only the
pre-existing run-generated AAR timestamp and starter weapon suffix. Journal
rows, source IDs, timestamps, text, thread state and canonical projection
content were identical 12/12.

## Verification

- Tier-router tests for material, routine and details classes.
- Special material receipts (`ConsumableUsed`, `ItemAllocated`, `FoundWeapon`)
  can coexist at one committed timestamp; they are not collapsed to one message
  per pacing period.
- No-hidden-fact test: Tier 2 `Travel`/`Search`/`RobotRound` remained in committed
  thread-log telemetry and absent from the journal.
- Owner-private `ItemAllocated` rows remained owner-only; shared facts/flavor
  stayed common.
- Coverage test: Hoarder had no null span of 10 seconds or longer.
- Fixed-seed replay, burst cap, no-gameplay-RNG, Hub interruption and flag-off
  polling stability remain covered.
- Focused pacing suite: 10/10.
- Full server run: 632/633 on the first pass; the known
  `CancellationTerminatesStartedInferenceAndDoesNotOrphanOrOverlapIt` timing
  test failed, then passed immediately in isolation. No P3 test failed.
- Web tests: 29/29; Vue/Vite build pass.
- Markdown relative links and `git diff --check`: pass.
- 24-hour 12-pair measurement command:
  `dotnet run --project tools\DiaryVarietyReadOnlyAnalysis\DiaryVarietyReadOnlyAnalysis.csproj -c Release -- --pacing`.

## Review stop

P3 stops for review because the authorized tier set and bounded retune cannot
reach the 150-400 row/aside target without a new designer ruling. The next
decision is which of these must change: material Tier 1 membership, the
meaning/visibility of a “journal row,” or pacing limits beyond ordinary
threshold 3.0 / 60s, soft 60-180s and burst 2/90s.
