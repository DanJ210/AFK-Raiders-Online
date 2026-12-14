<script setup lang="ts">
import { computed } from 'vue'

export type DangerStatsView = {
  danger: string; raids: number; extractions: number; knockOuts: number
  hpLostToRobot: number; hpLostToHazards: number
  medicalUsed: number; revivesUsed: number; shieldRechargersUsed: number; medicalCarried: number
  robotFights: number; robotsDefeated: number; robotsEscaped: number; robotFightsUnresolved: number
  robotDamageDealt: number; sharedRobotFights: number
  crossedPaths: number; sharedSearches: number; contestsWon: number; contestsLost: number
  itemsSecured: number; valueSecured: number; itemsLost: number; valueLost: number
  weaponsFound: number; weaponsLost: number
  shieldDurabilityLostCenti?: number; unshieldedRaids?: number; lightShieldRaids?: number
  mediumShieldRaids?: number; heavyShieldRaids?: number; weakShieldRaids?: number
  brokenShieldRaids?: number; shieldsLost?: number
}
export type EconomyStatsView = {
  weaponsBought: number; coinsOnWeapons: number; repairs: number; coinsOnRepairs: number
  loanerKettles: number; suppliesBought: number; coinsOnSupplies: number
  itemsSold: number; coinsFromSales: number
  lightShieldsBought?: number; mediumShieldsBought?: number; heavyShieldsBought?: number
  emergencyShieldsBought?: number; shieldUpgrades?: number; coinsOnShields?: number
  shieldRepairs?: number; coinsOnShieldRepairs?: number; shieldPointsRepaired?: number
  unshieldedDeployDecisions?: number
  weaponInstancesLiquidated?: number; coinsFromWeaponLiquidations?: number
}
export type ShieldStreakView = { current: number; longest: number; streaks: number }
export type RaiderStatsView = {
  scope: string; since: string | null; total: DangerStatsView
  byDanger: DangerStatsView[]; economy: EconomyStatsView
  shieldStreaks?: ShieldStreakView | null
}

const props = defineProps<{ stats: RaiderStatsView | null | undefined }>()

const columns = computed(() => props.stats
  ? [{ ...props.stats.total, danger: 'All' }, ...props.stats.byDanger]
  : [])
const dangerColumns = computed(() => {
  if (!props.stats) return []
  return props.stats.byDanger.length > 0
    ? props.stats.byDanger
    : [props.stats.total]
})

const perRaid = (value: number, raids: number) => raids ? (value / raids).toFixed(1) : '—'
const percent = (value: number, raids: number) => raids ? `${Math.round((value / raids) * 100)}%` : '—'

const rows: { group: string; label: string; value: (s: DangerStatsView) => string | number }[] = [
  { group: 'Survival', label: 'Raids', value: s => s.raids },
  { group: 'Survival', label: 'Extracted / knocked out', value: s => `${s.extractions} / ${s.knockOuts}` },
  { group: 'Survival', label: 'Knockout rate', value: s => percent(s.knockOuts, s.raids) },
  { group: 'Survival', label: 'HP lost to robots (per raid)', value: s => `${s.hpLostToRobot} (${perRaid(s.hpLostToRobot, s.raids)})` },
  { group: 'Survival', label: 'HP lost to hazards (per raid)', value: s => `${s.hpLostToHazards} (${perRaid(s.hpLostToHazards, s.raids)})` },
  { group: 'Healing', label: 'Medical used / carried', value: s => `${s.medicalUsed} / ${s.medicalCarried}` },
  { group: 'Healing', label: 'Revives used', value: s => s.revivesUsed },
  { group: 'Healing', label: 'Shield rechargers used', value: s => s.shieldRechargersUsed },
  { group: 'Robots', label: 'Robot fights (shared)', value: s => `${s.robotFights} (${s.sharedRobotFights})` },
  { group: 'Robots', label: 'Defeated / escaped / unresolved', value: s => `${s.robotsDefeated} / ${s.robotsEscaped} / ${s.robotFightsUnresolved}` },
  { group: 'Robots', label: 'Damage dealt to robots', value: s => s.robotDamageDealt },
  { group: 'Raiders', label: 'Crossed paths', value: s => s.crossedPaths },
  { group: 'Raiders', label: 'Shared searches', value: s => s.sharedSearches },
  { group: 'Raiders', label: 'Contests won / lost', value: s => `${s.contestsWon} / ${s.contestsLost}` },
  { group: 'Loot', label: 'Items / value secured', value: s => `${s.itemsSecured} / ${s.valueSecured}` },
  { group: 'Loot', label: 'Items / value lost', value: s => `${s.itemsLost} / ${s.valueLost}` },
  { group: 'Loot', label: 'Weapons found / lost', value: s => `${s.weaponsFound} / ${s.weaponsLost}` },
  { group: 'Shields', label: 'Deployed none / light / medium / heavy', value: s => `${s.unshieldedRaids ?? 0} / ${s.lightShieldRaids ?? 0} / ${s.mediumShieldRaids ?? 0} / ${s.heavyShieldRaids ?? 0}` },
  { group: 'Shields', label: 'Deployed weak (25 or less) / broken', value: s => `${s.weakShieldRaids ?? 0} / ${s.brokenShieldRaids ?? 0}` },
  { group: 'Shields', label: 'Durability lost (per raid)', value: s => `${((s.shieldDurabilityLostCenti ?? 0) / 100).toFixed(1)} (${perRaid((s.shieldDurabilityLostCenti ?? 0) / 100, s.raids)})` },
  { group: 'Shields', label: 'Shields lost to knockouts', value: s => s.shieldsLost ?? 0 },
]

const economyRows = computed(() => {
  const e = props.stats?.economy
  if (!e) return []
  return [
    { label: 'Weapons bought', value: `${e.weaponsBought} for ${e.coinsOnWeapons} cr` },
    { label: 'Repairs', value: `${e.repairs} for ${e.coinsOnRepairs} cr` },
    { label: 'Supplies bought', value: `${e.suppliesBought} for ${e.coinsOnSupplies} cr` },
    { label: 'Items sold', value: `${e.itemsSold} for ${e.coinsFromSales} cr` },
    { label: 'Weapons liquidated at inventory cap', value: `${e.weaponInstancesLiquidated ?? 0} for ${e.coinsFromWeaponLiquidations ?? 0} cr` },
    { label: 'Loaner Tea Kettles', value: `${e.loanerKettles}` },
    { label: 'Shields bought (light / medium / heavy)', value: `${e.lightShieldsBought ?? 0} / ${e.mediumShieldsBought ?? 0} / ${e.heavyShieldsBought ?? 0} for ${e.coinsOnShields ?? 0} cr` },
    { label: 'Emergency shields / upgrades', value: `${e.emergencyShieldsBought ?? 0} / ${e.shieldUpgrades ?? 0}` },
    { label: 'Shield repairs', value: `${e.shieldRepairs ?? 0} (${e.shieldPointsRepaired ?? 0} points) for ${e.coinsOnShieldRepairs ?? 0} cr` },
    { label: 'Unshielded deployments (streak / longest)', value: `${e.unshieldedDeployDecisions ?? 0} (${props.stats?.shieldStreaks?.current ?? 0} / ${props.stats?.shieldStreaks?.longest ?? 0})` },
  ]
})

const creditsEarned = computed(() => {
  const economy = props.stats?.economy
  return (economy?.coinsFromSales ?? 0) + (economy?.coinsFromWeaponLiquidations ?? 0)
})
</script>

<template>
  <div class="raider-stats">
    <template v-if="stats && stats.total.raids > 0">
      <div class="career-tier-grid" data-ui-surface="records-career-tiers">
        <article v-for="column in dangerColumns" :key="column.danger" class="career-tier">
          <span class="eyebrow">{{ column.danger === 'All' ? 'All danger tiers' : column.danger }}</span>
          <dl>
            <div><dt>Raids</dt><dd>{{ column.raids }}</dd></div>
            <div><dt>Extracted</dt><dd>{{ column.extractions }}</dd></div>
            <div><dt>Knocked out</dt><dd>{{ column.knockOuts }}</dd></div>
            <div><dt>Robots defeated</dt><dd>{{ column.robotsDefeated }}</dd></div>
          </dl>
        </article>
      </div>
      <p class="career-earned">
        <span>Credits earned across all tiers</span>
        <strong>{{ creditsEarned.toLocaleString() }} cr</strong>
      </p>
      <details class="career-more" data-ui-surface="records-career-more">
        <summary>More</summary>
        <div class="table-scroll">
          <table class="stats-table">
            <caption class="sr-only">Committed career statistics by danger tier</caption>
            <thead>
              <tr>
                <th scope="col">Metric</th>
                <th v-for="column in columns" :key="column.danger" scope="col">{{ column.danger }}</th>
              </tr>
            </thead>
            <tbody>
              <tr v-for="row in rows" :key="row.label">
                <th scope="row"><small>{{ row.group }}</small> {{ row.label }}</th>
                <td v-for="column in columns" :key="column.danger">{{ row.value(column) }}</td>
              </tr>
            </tbody>
          </table>
        </div>
        <p class="eyebrow stats-economy-heading">AUTONOMOUS ECONOMY</p>
        <div class="stats-economy">
          <span v-for="row in economyRows" :key="row.label">
            <small>{{ row.label }}</small><strong>{{ row.value }}</strong>
          </span>
        </div>
      </details>
    </template>
    <p v-else class="empty">No settled raids yet. Stats appear after the Raider's first extraction or knockout.</p>
  </div>
</template>

<style scoped>
.career-tier-grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(150px, 1fr)); gap: 8px; margin-top: 14px; }
.career-tier { padding: 10px; border: 1px solid var(--line); background: var(--panel-2); }
.career-tier dl { display: grid; grid-template-columns: repeat(2, minmax(0, 1fr)); gap: 8px; margin: 10px 0 0; }
.career-tier dl div { min-width: 0; }
.career-tier dt { color: var(--muted); font-size: 10px; }
.career-tier dd { margin: 2px 0 0; color: var(--text); font: 700 15px Consolas, monospace; }
.career-earned { display: flex; justify-content: space-between; gap: 12px; margin: 12px 0 0; color: var(--muted); }
.career-earned strong { color: var(--good); }
.career-more { margin-top: 12px; border-top: 1px solid var(--line); padding-top: 10px; }
.career-more summary { min-height: 44px; display: flex; align-items: center; color: var(--accent); font-weight: 700; cursor: pointer; }
.stats-table th[scope="row"] { color: #c8c5d9; font-weight: 400; }
.stats-table th[scope="row"] small { display: inline-block; min-width: 56px; color: var(--muted); font: 9px Consolas, monospace; text-transform: uppercase; }
.stats-economy-heading { margin-top: 16px; }
.stats-economy { display: grid; grid-template-columns: repeat(auto-fit, minmax(170px, 1fr)); gap: 8px; margin-top: 8px; }
.stats-economy span { display: flex; flex-direction: column; gap: 3px; padding: 8px 10px; border: 1px solid var(--line); }
.stats-economy small { color: var(--muted); font-size: 10px; }
.stats-economy strong { color: #e6e5f3; font: 12px Consolas, monospace; }
</style>
