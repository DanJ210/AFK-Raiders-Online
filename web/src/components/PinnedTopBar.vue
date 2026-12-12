<script setup lang="ts">
import { computed, ref } from 'vue'
import {
  formatRelativeWait,
  raiderConditionWord,
  type ConditionPresentation,
} from '../ux3'

const props = defineProps<{
  condition: ConditionPresentation
  signal: number
  maxSignal: number
  nextSignalAt?: string | null
  backpackCount: number
  backpackValue: number
  credits: number
  clientNow: number
  serverOffset: number
}>()

const help = ref<string | null>(null)
const conditionPercent = computed(() => props.condition.maxCondition
  && props.condition.condition !== null
  && props.condition.maxCondition > 0
  ? Math.max(0, Math.min(
      100,
      Math.round(props.condition.condition / props.condition.maxCondition * 100),
    ))
  : 0)
const nextSignal = computed(() => formatRelativeWait(
  props.nextSignalAt, props.clientNow, props.serverOffset,
))

function toggleHelp(topic: string) {
  help.value = help.value === topic ? null : topic
}
</script>

<template>
  <div class="pinned-wrap">
    <section class="pinned-bar" aria-label="Raider at a glance">
      <button v-if="condition.mode !== 'unavailable'"
        class="pinned-stat pinned-condition"
        :class="{ 'is-historical': condition.mode === 'last-raid' }"
        data-ui-surface="pinned-condition"
        :data-condition-mode="condition.mode"
        type="button"
        aria-haspopup="true" :aria-expanded="help === 'condition'"
        @click="toggleHelp('condition')">
        <template v-if="condition.mode === 'live'">
          <span class="stat-label">Condition</span>
          <strong>{{ condition.condition }}/{{ condition.maxCondition }}</strong>
          <span class="stat-word">{{ raiderConditionWord(conditionPercent) }}</span>
          <span class="microbar"><i :style="{ width: `${conditionPercent}%` }" /></span>
        </template>
        <template v-else>
          <span class="stat-label">Condition</span>
          <strong>{{ condition.label }}</strong>
          <span class="stat-word">Recorded when the raid ended</span>
        </template>
      </button>
      <button class="pinned-stat" type="button" data-ui-surface="pinned-signal"
        aria-haspopup="true" :aria-expanded="help === 'signal'"
        @click="toggleHelp('signal')">
        <span class="stat-label">Signal</span>
        <strong>{{ signal }}/{{ maxSignal }}</strong>
        <span class="stat-word">{{ nextSignal ? `+1 in ${nextSignal}` : 'Full' }}</span>
        <span class="microbar"><i class="signal-fill"
          :style="{ width: `${maxSignal ? signal / maxSignal * 100 : 0}%` }" /></span>
      </button>
      <button class="pinned-stat" type="button" data-ui-surface="pinned-backpack"
        aria-haspopup="true" :aria-expanded="help === 'backpack'"
        @click="toggleHelp('backpack')">
        <span class="stat-label">Backpack</span>
        <strong>{{ backpackCount }} {{ backpackCount === 1 ? 'item' : 'items' }}</strong>
        <span class="stat-word">{{ backpackValue.toLocaleString() }} cr at risk</span>
      </button>
      <button class="pinned-stat" type="button" data-ui-surface="pinned-credits"
        aria-haspopup="true" :aria-expanded="help === 'credits'"
        @click="toggleHelp('credits')">
        <span class="stat-label">Credits</span>
        <strong>{{ credits.toLocaleString() }} cr</strong>
        <span class="stat-word">Raider-owned</span>
      </button>
    </section>
    <aside v-if="help" class="pinned-help" role="status">
      <p v-if="help === 'condition'">
        <template v-if="condition.mode === 'last-raid'">
          This is the Raider's Condition when the last raid ended, not a current
          Home or recovery value.
        </template>
        <template v-else>
          Condition tracks how much trouble the Raider's body can still accept.
          It is separate from gear condition.
        </template>
      </p>
      <p v-else-if="help === 'signal'">
        Signal is your limited radio budget. It regenerates by one per hour and is
        spent only when the server accepts an action.
      </p>
      <p v-else-if="help === 'backpack'">
        Only items currently carried in this raid count here. Home Stash items are
        shown in Gear.
      </p>
      <p v-else>
        Credits pay for the Raider's autonomous repairs and supplies. Signals never
        buy a specific item.
      </p>
      <button type="button" class="text-button" @click="help = null">Close</button>
    </aside>
  </div>
</template>
