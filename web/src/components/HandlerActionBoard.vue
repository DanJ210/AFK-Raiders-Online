<script setup lang="ts">
import { computed, ref } from 'vue'
import {
  actionCopy,
  type ActionAvailabilityView,
  type ActionReceipt,
} from '../ux3'

const props = defineProps<{
  actions: ActionAvailabilityView[]
  atHome: boolean
  signal: number
  maxSignal: number
  pendingAction?: string | null
  receipts: Record<string, ActionReceipt>
}>()

const emit = defineEmits<{ useAction: [action: string] }>()
const openHelp = ref<string | null>(null)
const visibleActions = computed(() => props.actions.filter(action => {
  if (action.action === 'Board') return action.available
  if (props.atHome && ['Calm', 'Pressure', 'CallExtract'].includes(action.action)) return false
  return action.action !== 'ReadyUp' || props.atHome
}).concat(
  props.receipts.Discharge?.state === 'applied'
    && !props.actions.some(action => action.action === 'Discharge')
    ? [{
        action: 'Discharge',
        available: false,
        reasonCode: 'already_recovered',
        reasonText: 'Recovery is complete.',
        cost: 3,
      }]
    : [],
))
const receiptLabels: Record<ActionReceipt['state'], string> = {
  accepted: 'Accepted',
  pending: 'Accepted · pending',
  applied: 'Applied',
  rejected: 'Rejected',
  expired: 'Expired',
}

function displayCost(action: ActionAvailabilityView) {
  return `${action.cost} Signal`
}
</script>

<template>
  <section class="handler-board" aria-labelledby="handler-board-heading"
    data-ui-surface="handler-actions">
    <header class="screen-heading">
      <div>
        <span class="eyebrow">Spendable radio budget</span>
        <h2 id="handler-board-heading">Handler</h2>
        <p>What can you do right now, and why?</p>
      </div>
      <div class="handler-signal">
        <span>Signal</span>
        <strong>{{ signal }}/{{ maxSignal }}</strong>
      </div>
    </header>

    <p v-if="atHome" class="field-actions-note">
      Field actions open when the Raider deploys.
    </p>

    <div class="handler-action-grid">
      <article v-for="action in visibleActions" :key="action.action"
        class="handler-action-card"
        data-ui-surface="handler-action-card"
        :class="{ unavailable: !action.available }">
        <div class="action-title-row">
          <div>
            <h3>{{ actionCopy[action.action]?.name ?? action.action }}</h3>
            <span class="action-cost">{{ displayCost(action) }}</span>
          </div>
          <button type="button" class="help-button"
            data-ui-surface="handler-action-help"
            :aria-label="`About ${actionCopy[action.action]?.name ?? action.action}`"
            :aria-expanded="openHelp === action.action"
            @click="openHelp = openHelp === action.action ? null : action.action">?</button>
        </div>
        <p>{{ actionCopy[action.action]?.description }}</p>
        <p v-if="openHelp === action.action" class="inline-help">
          {{ actionCopy[action.action]?.help }}
        </p>
        <button
          type="button"
          class="primary action-submit"
          :disabled="!action.available || !!pendingAction"
          @click="emit('useAction', action.action)">
          {{ pendingAction === action.action ? 'Sending…' : action.available ? actionCopy[action.action]?.name : 'Unavailable' }}
        </button>
        <p class="action-state">
          {{ action.available ? 'Available now.' : action.reasonText }}
        </p>
        <p v-if="receipts[action.action]" class="action-receipt"
          data-ui-surface="handler-action-receipt"
          :class="`receipt-${receipts[action.action].state}`" role="status">
          <strong>{{ receiptLabels[receipts[action.action].state] }}</strong>
          <span>{{ receipts[action.action].text }}</span>
          <span v-if="receipts[action.action].remainingSignal !== undefined">
            {{ receipts[action.action].remainingSignal }} Signal remaining
          </span>
        </p>
      </article>
    </div>
  </section>
</template>
