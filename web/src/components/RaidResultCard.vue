<script setup lang="ts">
import type { RaidResultView } from '../ux3'

withDefaults(defineProps<{
  result: RaidResultView
  compact?: boolean
  link?: boolean
}>(), { link: true })
const emit = defineEmits<{ openRecords: [] }>()
</script>

<template>
  <article class="raid-result-card"
    :class="{ 'is-knocked-out': result.outcome === 'KnockedOut' }"
    data-ui-surface="raid-result-card"
    :data-result-context="compact ? 'diary' : 'records'">
    <div class="raid-result-heading">
      <div>
        <span class="eyebrow">Raid complete</span>
        <strong>{{ result.outcome === 'KnockedOut' ? 'Knocked out' : 'Extracted' }}</strong>
      </div>
      <strong v-if="result.creditsDelta !== null && result.creditsDelta !== undefined"
        class="credits-delta">
        {{ result.creditsDelta >= 0 ? '+' : '' }}{{ result.creditsDelta.toLocaleString() }} cr
      </strong>
    </div>
    <div class="raid-result-facts">
      <span><strong>{{ result.securedCount }}</strong> secured</span>
      <span v-if="result.wear.length"><strong>{{ result.wear.length }}</strong> wear changes</span>
    </div>
    <ul v-if="result.highlights.length" class="raid-result-highlights">
      <li v-for="highlight in result.highlights.slice(0, 2)" :key="highlight">
        {{ highlight }}
      </li>
    </ul>
    <p v-if="result.wear.length" class="raid-result-wear">
      Wear: {{ result.wear.join(' · ') }}
    </p>
    <p v-if="result.funnyLine" class="raid-result-line">{{ result.funnyLine }}</p>
    <button v-if="link" type="button" class="text-button result-link" @click="emit('openRecords')">
      See full raid result →
    </button>
  </article>
</template>
