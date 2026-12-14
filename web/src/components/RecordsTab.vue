<script setup lang="ts">
import type { ReturnSummaryView } from '../ux3'
import RaidResultCard from './RaidResultCard.vue'
import RaiderStatsPanel, { type RaiderStatsView } from './RaiderStatsPanel.vue'

defineProps<{
  latestSettlement?: ReturnSummaryView | null
  raids: number
  extractions: number
  knockouts: number
  creditsEarned: number
  stats?: RaiderStatsView | null
}>()
</script>

<template>
  <section class="tab-screen records-screen" aria-labelledby="records-heading">
    <header class="screen-heading">
      <div>
        <span class="eyebrow">Committed settled raids</span>
        <h2 id="records-heading">Records</h2>
        <p>What is worth remembering?</p>
      </div>
    </header>
    <RaidResultCard v-if="latestSettlement?.raidResult"
      :result="latestSettlement.raidResult"
      :settlement="latestSettlement"
      :link="false" />
    <article v-else class="console-card" data-ui-surface="records-no-result">
      <h3>No raid result yet</h3>
      <p>The first result appears after the Raider Extracts or is Knocked out.</p>
    </article>
    <article class="console-card" data-ui-surface="records-career">
      <span class="eyebrow">Career summary</span>
      <div class="stat-grid">
        <div><span>Raids</span><strong>{{ raids }}</strong></div>
        <div><span>Extracted</span><strong>{{ extractions }}</strong></div>
        <div><span>Knocked out</span><strong>{{ knockouts }}</strong></div>
        <div><span>Credits earned</span><strong>{{ creditsEarned.toLocaleString() }} cr</strong></div>
      </div>
      <RaiderStatsPanel v-if="stats" :stats="stats" />
    </article>
    <article class="console-card muted-card">
      <span class="eyebrow">Later</span>
      <p>Trends and personal bests appear after durable settled-raid history is available.</p>
    </article>
  </section>
</template>
