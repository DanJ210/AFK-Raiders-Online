<script setup lang="ts">
defineProps<{
  displayName: string
  trait: string
  nowSentence: string
  raids: number
  extractions: number
  knockouts: number
  creditsEarned: number
  nearby: string[]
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
    <article class="console-card identity-card">
      <div class="avatar-large">{{ displayName.split(/\s/).slice(0, 2).map(part => part[0]).join('') }}</div>
      <div>
        <span class="eyebrow">Current Raider</span>
        <h3>{{ displayName }}</h3>
        <span class="trait-badge">{{ trait }}</span>
      </div>
    </article>
    <article class="console-card">
      <span class="eyebrow">Current goal</span>
      <h3>{{ nowSentence }}</h3>
      <p>The Raider chooses the route and keeps moving without waiting for the Handler.</p>
    </article>
    <article class="console-card">
      <span class="eyebrow">Career at a glance</span>
      <div class="stat-grid">
        <div><span>Raids</span><strong>{{ raids }}</strong></div>
        <div><span>Extracted</span><strong>{{ extractions }}</strong></div>
        <div><span>Knocked out</span><strong>{{ knockouts }}</strong></div>
        <div><span>Credits earned</span><strong>{{ creditsEarned.toLocaleString() }} cr</strong></div>
      </div>
    </article>
    <article class="console-card">
      <span class="eyebrow">Nearby Raiders</span>
      <p v-if="nearby.length">{{ nearby.join(' · ') }}</p>
      <p v-else>The Raider is currently on an independent route.</p>
    </article>
  </section>
</template>
