<script setup lang="ts">
import type { CombatReceiptView } from '../ux3'

defineProps<{
  receipt: CombatReceiptView
  attackFlashToken?: number
}>()
</script>

<template>
  <article class="combat-receipt-card" aria-label="Committed fight receipt"
    :data-ui-surface="'combat-receipt'">
    <span class="eyebrow">Fight receipt</span>
    <h4>{{ receipt.robotName }}</h4>
    <dl class="combat-receipt-facts">
      <div>
        <dt>Attacks used</dt>
        <dd :key="attackFlashToken"
          class="combat-receipt-attacks"
          :class="{ 'is-attack-flash': attackFlashToken }">
          {{ receipt.attackNames.length ? receipt.attackNames.join(', ') : 'No attack landed.' }}
        </dd>
      </div>
      <div>
        <dt>Rounds</dt>
        <dd>{{ receipt.rounds }}</dd>
      </div>
      <div>
        <dt>Robot Condition</dt>
        <dd>{{ receipt.robotHealthStart }} &rarr; {{ receipt.robotHealthEnd }}</dd>
      </div>
      <div>
        <dt>My Condition</dt>
        <dd>{{ receipt.conditionStart }} &rarr; {{ receipt.conditionEnd }}</dd>
      </div>
      <div>
        <dt>My shield</dt>
        <dd>{{ receipt.shieldStart }} &rarr; {{ receipt.shieldEnd }}</dd>
      </div>
      <div>
        <dt>Outcome</dt>
        <dd>{{ receipt.outcome }}</dd>
      </div>
    </dl>
    <section v-if="receipt.otherParticipants.length" class="combat-receipt-participants"
      :data-ui-surface="'combat-receipt-shared'">
      <span class="eyebrow">Others in the fight</span>
      <ul>
        <li v-for="participant in receipt.otherParticipants" :key="participant.displayName">
          <strong>{{ participant.displayName }}</strong> {{ participant.contribution }}.
        </li>
      </ul>
    </section>
    <p class="combat-receipt-loot">{{ receipt.lootDropped }}</p>
  </article>
</template>
