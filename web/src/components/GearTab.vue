<script setup lang="ts">
import { computed } from 'vue'
import { conditionWord, formatPercent, type LoadoutView } from '../ux3'

type Weapon = {
  instanceId: string
  name: string
  currentDurability: number
  maxDurability: number
  flavor: string
}
type Item = { instanceId: string; name: string; value: number; flavor: string }
type StashGroup = { catalogId: string; name: string; quantity: number; unitValue: number; flavor: string }

const props = defineProps<{
  raidActive: boolean
  loadout?: LoadoutView | null
  equippedWeapon?: Weapon | null
  ownedWeapons: Weapon[]
  shieldName?: string | null
  shieldCondition?: number | null
  supplyNames: string
  backpack: Item[]
  stashGroups: StashGroup[]
  stashCount: number
  stashCapacity: number
  stashValue: number
  credits: number
  hiddenPocketInstanceId?: string | null
  pocketPending?: boolean
  pocketFeedback?: string
}>()

const emit = defineEmits<{ designatePocket: [itemInstanceId: string | null] }>()

const homeWeaponPermille = computed(() => props.equippedWeapon
  ? props.equippedWeapon.currentDurability * 1000 /
      Math.max(1, props.equippedWeapon.maxDurability)
  : 0)
</script>

<template>
  <section id="equipped-gear" class="tab-screen gear-screen"
    aria-labelledby="gear-heading" data-ui-surface="gear-inventory">
    <header class="screen-heading">
      <div>
        <span class="eyebrow">Raider-owned · economy read only</span>
        <h2 id="gear-heading">Gear</h2>
        <p>What is carried, protected or waiting at home?</p>
      </div>
    </header>

    <article class="console-card equipped-card" data-ui-surface="gear-equipped">
      <span class="eyebrow">Equipped now</span>
      <template v-if="loadout">
        <div class="gear-slot">
          <div><strong>{{ loadout.weaponName }}</strong><span>Weapon</span></div>
          <div class="gear-condition">
            <span>{{ conditionWord(loadout.weaponConditionPermille) }} · {{ formatPercent(loadout.weaponConditionPermille) }}%</span>
            <span class="condition-bar"><i :style="{ width: `${formatPercent(loadout.weaponConditionPermille)}%` }" /></span>
          </div>
        </div>
        <div class="gear-slot">
          <div>
            <strong>{{ loadout.shieldName ?? 'No shield' }}</strong>
            <span>Shield</span>
          </div>
          <div v-if="loadout.shieldName" class="gear-condition">
            <span>Charge {{ formatPercent(loadout.chargePermille) }}%</span>
            <span class="condition-bar"><i :style="{ width: `${formatPercent(loadout.chargePermille)}%` }" /></span>
            <span>{{ conditionWord(loadout.shieldConditionPermille ?? 0) }} · {{ formatPercent(loadout.shieldConditionPermille) }}%</span>
          </div>
          <span v-else class="subtle">Every hit counts.</span>
        </div>
      </template>
      <template v-else-if="equippedWeapon">
        <div class="gear-slot">
          <div><strong>{{ equippedWeapon.name }}</strong><span>Weapon</span></div>
          <div class="gear-condition">
            <span>{{ conditionWord(homeWeaponPermille) }} · {{ formatPercent(homeWeaponPermille) }}%</span>
            <span class="condition-bar"><i :style="{ width: `${formatPercent(homeWeaponPermille)}%` }" /></span>
          </div>
        </div>
        <div class="gear-slot">
          <div><strong>{{ shieldName ?? 'No shield' }}</strong><span>Shield</span></div>
          <div v-if="shieldName" class="gear-condition">
            <span>{{ conditionWord((shieldCondition ?? 0) * 10) }} · {{ Math.round(shieldCondition ?? 0) }}%</span>
          </div>
        </div>
      </template>
      <p v-else class="empty">No committed equipped weapon is projected.</p>
      <div class="gear-slot">
        <div><strong>Supplies</strong><span>Used automatically</span></div>
        <span>{{ supplyNames || 'No supplies' }}</span>
      </div>
    </article>

    <article v-if="raidActive" class="console-card" data-ui-surface="gear-backpack">
      <span class="eyebrow">Backpack · current raid</span>
      <h3>{{ backpack.length }} {{ backpack.length === 1 ? 'item' : 'items' }}</h3>
      <div class="pocket-status">
        <div>
          <strong>Hidden Pocket</strong>
          <span v-if="hiddenPocketInstanceId">
            {{ backpack.find(item => item.instanceId === hiddenPocketInstanceId)?.name ?? 'Protected item' }} is protected.
          </span>
          <span v-else>No item is protected.</span>
        </div>
        <button v-if="hiddenPocketInstanceId" type="button"
          class="secondary pocket-action"
          :disabled="pocketPending"
          @click="emit('designatePocket', null)">
          Clear Pocket
        </button>
      </div>
      <div v-for="item in backpack" :key="item.instanceId" class="inventory-row">
        <div><strong>{{ item.name }}</strong><p>{{ item.flavor }}</p></div>
        <div class="inventory-actions">
          <span>{{ item.value }} cr</span>
          <button type="button" class="secondary pocket-action"
            :disabled="pocketPending || item.instanceId === hiddenPocketInstanceId"
            @click="emit('designatePocket', item.instanceId)">
            {{ item.instanceId === hiddenPocketInstanceId ? 'Protected' : 'Pocket' }}
          </button>
        </div>
      </div>
      <p v-if="pocketFeedback" class="pocket-feedback" role="status">{{ pocketFeedback }}</p>
      <p v-if="!backpack.length" class="empty">Nothing yet. The Raider is handling that.</p>
    </article>

    <article v-else class="console-card" data-ui-surface="gear-stash">
      <span class="eyebrow">Stash at Desperanza</span>
      <h3>{{ stashCount }} / {{ stashCapacity }} items</h3>
      <p>{{ stashValue.toLocaleString() }} cr stored value · {{ credits.toLocaleString() }} cr available</p>
      <div class="condition-bar stash-bar">
        <i :style="{ width: `${Math.min(100, stashCount / Math.max(1, stashCapacity) * 100)}%` }" />
      </div>
      <div v-for="group in stashGroups" :key="group.catalogId" class="inventory-row">
        <div><strong>{{ group.name }}</strong><p>{{ group.flavor }}</p></div>
        <span>{{ group.quantity }} × {{ group.unitValue }} cr</span>
      </div>
      <p v-if="!stashGroups.length" class="empty">The Stash is empty for now.</p>
    </article>

    <article class="console-card" data-ui-surface="gear-owned-weapons">
      <span class="eyebrow">Owned weapons</span>
      <div v-for="weapon in ownedWeapons" :key="weapon.instanceId" class="inventory-row">
        <div><strong>{{ weapon.name }}</strong><p>{{ weapon.flavor }}</p></div>
        <span>{{ conditionWord(weapon.currentDurability * 1000 / Math.max(1, weapon.maxDurability)) }}</span>
      </div>
      <p v-if="!ownedWeapons.length" class="empty">No owned weapons are projected.</p>
    </article>
  </section>
</template>
