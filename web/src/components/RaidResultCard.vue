<script setup lang="ts">
import { computed } from 'vue'
import type { RaidResultView, ReturnSummaryView } from '../ux3'

const props = withDefaults(defineProps<{
  result: RaidResultView
  settlement?: ReturnSummaryView | null
  compact?: boolean
  link?: boolean
}>(), { link: true, settlement: null })
const emit = defineEmits<{ openRecords: [] }>()

const payoff = computed(() => props.settlement?.payoff ?? null)
const manifest = computed(() => props.settlement?.items ?? [])
const appraisal = computed(() => props.settlement?.topItemAppraisal ?? null)
const raidNotes = computed(() => (props.settlement?.aarDebrief?.bullets ?? [])
  // Legacy AAR templates expose hidden modifiers and hard-code encounter facts.
  .filter(note => !note.startsWith('Greed factor peaked at ')
    && !note.startsWith('Roomba Prime was disabled at Service Depot.')
    && !note.startsWith('Roomba Prime escaped after 3 rounds.')))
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
    <ul v-if="result.highlights.length" class="raid-result-highlights"
      data-ui-surface="diary-nested-settlement">
      <li v-for="highlight in result.highlights.slice(0, compact ? 2 : result.highlights.length)" :key="highlight">
        {{ highlight }}
      </li>
    </ul>
    <p v-if="result.wear.length" class="raid-result-wear">
      Wear: {{ result.wear.join(' · ') }}
    </p>
    <p v-if="result.funnyLine" class="raid-result-line">{{ result.funnyLine }}</p>
    <details v-if="settlement" class="settlement-details"
      :open="!compact" data-ui-surface="settlement-details">
      <summary>Settlement details</summary>
      <div class="settlement-summary">
        <p v-if="settlement.debriefSummary">{{ settlement.debriefSummary }}</p>
        <div class="settlement-facts" data-ui-surface="settlement-facts">
          <span v-if="result.outcome === 'KnockedOut' && settlement.causeOfDefeat">
            <small>Knocked out by</small>
            <strong>{{ settlement.causeOfDefeat }}</strong>
          </span>
          <span v-if="result.outcome === 'KnockedOut'">
            <small>Lost Backpack value</small>
            <strong>{{ (settlement.lostHaulValue ?? 0).toLocaleString() }} cr</strong>
          </span>
          <span v-if="settlement.pocketSalvagedItem">
            <small>Hidden Pocket saved</small>
            <strong>{{ settlement.pocketSalvagedItem.name }}</strong>
          </span>
          <span>
            <small>Secured value</small>
            <strong>{{ settlement.totalValue.toLocaleString() }} cr</strong>
          </span>
        </div>

        <section v-if="payoff" class="settlement-section" data-ui-surface="settlement-payoff">
          <h4>Payout</h4>
          <div class="settlement-facts">
            <span><small>Kept in Stash</small><strong>{{ payoff.unitsRetainedInStash }}</strong></span>
            <span><small>Auto-sold</small><strong>{{ payoff.unitsAutoSold }}</strong></span>
            <span><small>Overflow earned</small><strong>+{{ payoff.overflowCoinsEarned.toLocaleString() }} cr</strong></span>
            <span><small>Stash afterwards</small><strong>{{ payoff.stashUnitsAfter }} items · {{ payoff.stashValueAfter.toLocaleString() }} cr</strong></span>
            <span><small>Credits afterwards</small><strong>{{ payoff.coinsBalanceAfter.toLocaleString() }} cr</strong></span>
          </div>
        </section>

        <section v-if="manifest.length" class="settlement-section" data-ui-surface="settlement-manifest">
          <h4>Secured items</h4>
          <ul class="settlement-manifest">
            <li v-for="item in manifest" :key="item.instanceId">
              <div><strong>{{ item.name }}</strong><span>{{ item.value.toLocaleString() }} cr</span></div>
              <p>{{ item.flavor }}</p>
            </li>
          </ul>
        </section>

        <section v-if="appraisal" class="settlement-section" data-ui-surface="settlement-appraisal">
          <h4>Top-item appraisal</h4>
          <strong>{{ appraisal.itemName }} · {{ appraisal.strategicClassification }}</strong>
          <p>{{ appraisal.appraisal }}</p>
        </section>

        <section v-if="raidNotes.length" class="settlement-section" data-ui-surface="settlement-notes">
          <h4>Raid notes</h4>
          <ul><li v-for="note in raidNotes" :key="note">{{ note }}</li></ul>
        </section>
      </div>
    </details>
    <button v-if="link" type="button" class="text-button result-link" @click="emit('openRecords')">
      See full raid result →
    </button>
  </article>
</template>
