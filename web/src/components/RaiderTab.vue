<script setup lang="ts">
import type { AroundMeView, PresenceRow } from '../ux3'
import SharedWorldCard from './SharedWorldCard.vue'

defineProps<{
  displayName: string
  trait: string
  nowSentence: string
  raids: number
  extractions: number
  knockouts: number
  creditsEarned: number
  atHome: boolean
  nearby: PresenceRow[]
  around?: AroundMeView | null
}>()
</script>

<template>
  <section class="tab-screen raider-screen" aria-labelledby="raider-heading">
    <header class="screen-heading">
      <div>
        <span class="eyebrow">Autonomous Raider</span>
        <h2 id="raider-heading">Raider</h2>
        <p>Who are they, and how have they done?</p>
      </div>
    </header>
    <article class="console-card identity-card" data-ui-surface="raider-identity">
      <div class="avatar-large">{{ displayName.split(/\s/).slice(0, 2).map(part => part[0]).join('') }}</div>
      <div>
        <span class="eyebrow">Current Raider</span>
        <h3>{{ displayName }}</h3>
        <span class="trait-badge">{{ trait }}</span>
      </div>
    </article>
    <article class="console-card" data-ui-surface="raider-current-goal">
      <span class="eyebrow">Current goal</span>
      <h3>{{ nowSentence }}</h3>
      <p>The Raider chooses the route and keeps moving without waiting for the Handler.</p>
    </article>
    <SharedWorldCard v-if="around" :view="around" />
    <article class="console-card" data-ui-surface="raider-career">
      <span class="eyebrow">Career at a glance</span>
      <div class="stat-grid">
        <div><span>Raids</span><strong>{{ raids }}</strong></div>
        <div><span>Extracted</span><strong>{{ extractions }}</strong></div>
        <div><span>Knocked out</span><strong>{{ knockouts }}</strong></div>
        <div><span>Credits earned</span><strong>{{ creditsEarned.toLocaleString() }} cr</strong></div>
      </div>
    </article>
    <article class="console-card" data-ui-surface="raider-presence">
      <span class="eyebrow">{{ atHome ? 'In the hub' : 'Nearby Raiders' }}</span>
      <ul v-if="nearby.length" class="presence-list">
        <li v-for="row in nearby" :key="`${row.callsign}:${row.detail ?? ''}`">
          <strong>{{ row.callsign }}</strong>
          <span v-if="row.detail">{{ row.detail }}</span>
        </li>
      </ul>
      <p v-else>
        {{ atHome
          ? 'The hub is quiet. Suspiciously quiet.'
          : 'The Raider is currently on an independent route.' }}
      </p>
    </article>
  </section>
</template>
