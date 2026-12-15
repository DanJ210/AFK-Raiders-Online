<script setup lang="ts">
import { computed, ref, watch } from 'vue'
import { shouldAnimateCommittedChange } from '../motion'
import { rarityName } from '../rarity'
import {
  conditionWord,
  formatPercent,
  preparationThought,
  shieldMitigationWord,
  type LoadoutView,
  weaponDamageWord,
} from '../ux3'

type Weapon = {
  instanceId: string
  catalogId: string
  name: string
  currentDurability: number
  maxDurability: number
  rarity: number
  flavor: string
}
type WeaponDefinition = {
  id: string
  damageMin: number
  damageMax: number
}
type SupplyDefinition = { id: string; name: string; category: string }
type ShopCatalog = { weapons: WeaponDefinition[]; supplies: SupplyDefinition[] }
type Shield = {
  tier: string
  name: string | null
  durability: number
  maxDurability: number
  maxCharge: number
  mitigationPercent: number
}
type SupplyStock = {
  catalogId: string
  name: string
  category: string
  quantity: number
  flavor: string
}
type StagedSupply = {
  catalogId: string
  name: string
  category: string
  quantity: number
}
type TraderStock = {
  cycleIndex: number
  items: {
    catalogId: string
    name: string
    category: string
    quantity: number | null
    unitPrice: number
  }[]
}
type PreparationDecision = { at: string; kind: string; text: string }
type Item = {
  instanceId: string
  catalogId: string
  name: string
  value: number
  flavor: string
}
type StashGroup = {
  catalogId: string
  name: string
  quantity: number
  unitValue: number
  flavor: string
}
type Appraisal = {
  itemName: string
  appraisal: string
}

const props = defineProps<{
  raidActive: boolean
  loadout?: LoadoutView | null
  equippedWeapon?: Weapon | null
  ownedWeapons: Weapon[]
  shopCatalog?: ShopCatalog | null
  traderStock?: TraderStock | null
  supplyStock: SupplyStock[]
  stagedSupplies: StagedSupply[]
  preparationDecisions: PreparationDecision[]
  shieldName?: string | null
  shieldCondition?: number | null
  shield?: Shield | null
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
  appraisalPending?: boolean
  appraisalItemId?: string | null
  appraisalResult?: Appraisal | null
  appraisalError?: string
  motionRevision: number
  motionEnabled: boolean
}>()

const emit = defineEmits<{
  designatePocket: [itemInstanceId: string | null]
  appraiseItem: [catalogId: string]
  clearAppraisal: []
}>()

const homeWeaponPermille = computed(() => props.equippedWeapon
  ? props.equippedWeapon.currentDurability * 1000 /
      Math.max(1, props.equippedWeapon.maxDurability)
  : 0)
const weaponDefinitions = computed(() => props.shopCatalog?.weapons ?? [])
const preparationLines = computed(() => props.preparationDecisions
  .slice(-4)
  .map(preparationThought)
  .filter(line => line.trim().length > 0))
const activeWeapon = computed(() => props.equippedWeapon ?? props.ownedWeapons[0] ?? null)
const activeDefinition = computed(() => weaponDefinitions.value.find(
  weapon => weapon.id === activeWeapon.value?.catalogId,
))
const shieldName = computed(() => props.shield?.name ?? props.shieldName ?? null)
const shieldDurabilityPercent = computed(() => {
  if (props.raidActive && props.loadout)
    return formatPercent(props.loadout.shieldConditionPermille)
  if (!props.shield) return 0
  return Math.round(props.shield.durability * 100 / Math.max(1, props.shield.maxDurability))
})
const shieldHitCue = ref(0)
const weaponWearCue = ref(0)

watch(() => props.motionEnabled, enabled => {
  if (enabled) return
  shieldHitCue.value = 0
  weaponWearCue.value = 0
})

watch(() => props.raidActive, () => {
  shieldHitCue.value = 0
  weaponWearCue.value = 0
})
const supplyCategories = [
  { key: 'Medical', label: 'Medical', limit: 'medical' as const },
  { key: 'ShieldRecharger', label: 'Shield rechargers', limit: 'shieldRecharger' as const },
]

watch(
  () => [
    props.raidActive ? props.loadout?.chargePermille ?? 0 : null,
    props.raidActive ? props.loadout?.shieldConditionPermille ?? 0 : null,
    props.motionRevision,
  ] as const,
  ([nextCharge, nextCondition, nextRevision],
    [previousCharge, previousCondition, previousRevision]) => {
    if (nextCharge === null || nextCondition === null
      || previousCharge === null || previousCondition === null) return
    if (
      shouldAnimateCommittedChange(
        props.motionEnabled,
        previousRevision,
        nextRevision,
        `${previousCharge}:${previousCondition}`,
        `${nextCharge}:${nextCondition}`,
      )
      && (nextCharge < previousCharge || nextCondition < previousCondition)
    ) shieldHitCue.value++
  },
)

watch(
  () => [
    props.raidActive ? props.loadout?.weaponConditionPermille ?? null : null,
    props.motionRevision,
  ] as const,
  ([nextCondition, nextRevision], [previousCondition, previousRevision]) => {
    if (nextCondition === null || previousCondition === null) return
    if (
      shouldAnimateCommittedChange(
        props.motionEnabled,
        previousRevision,
        nextRevision,
        String(previousCondition),
        String(nextCondition),
      )
      && nextCondition < previousCondition
    ) weaponWearCue.value++
  },
)

function definitionFor(weapon: Weapon) {
  return weaponDefinitions.value.find(definition => definition.id === weapon.catalogId)
}

function damageCopy(definition?: WeaponDefinition) {
  if (!definition) return 'Damage detail unavailable'
  return `${weaponDamageWord(definition.damageMin, definition.damageMax)} · ${definition.damageMin}-${definition.damageMax} base damage`
}

function supplyRows(category: string) {
  return props.supplyStock.filter(item => item.category === category)
}

function stagedCount(category: string) {
  return props.stagedSupplies
    .filter(item => item.category === category)
    .reduce((total, item) => total + item.quantity, 0)
}

function stagedLimit(category: 'medical' | 'shieldRecharger') {
  return category === 'medical' ? 4 : 2
}

function stockText(quantity: number | null) {
  if (quantity === null) return 'In stock'
  if (quantity <= 0) return 'Out of stock'
  return `${quantity} in stock`
}

</script>

<template>
  <section id="equipped-gear" class="tab-screen gear-screen"
    :data-motion-enabled="motionEnabled"
    aria-labelledby="gear-heading" data-ui-surface="gear-inventory">
    <header class="screen-heading">
      <div>
        <span class="eyebrow">Raider-owned · economy read only</span>
        <h2 id="gear-heading">Gear</h2>
        <p>What is carried, protected or waiting at home?</p>
      </div>
    </header>

    <article v-if="appraisalResult || appraisalError" class="console-card appraisal-result"
      data-ui-surface="gear-appraise-result"
      :class="{ 'is-error': appraisalError }"
      :role="appraisalError ? 'alert' : 'status'">
      <div class="gear-section-heading">
        <div>
          <span class="eyebrow">{{ appraisalError ? 'Appraisal unavailable' : 'Appraisal' }}</span>
          <h3 v-if="appraisalResult">{{ appraisalResult.itemName }}</h3>
        </div>
        <button type="button" class="text-button" @click="emit('clearAppraisal')">Close</button>
      </div>
      <p v-if="appraisalResult">{{ appraisalResult.appraisal }}</p>
      <p v-else>{{ appraisalError }}</p>
    </article>

    <article class="console-card equipped-card" data-ui-surface="gear-equipped">
      <span class="eyebrow">{{ raidActive ? 'Equipped in the raid' : 'Equipped now' }}</span>
      <section class="gear-detail" data-ui-surface="gear-weapon-detail">
        <div class="gear-slot">
          <div>
            <strong>{{ loadout?.weaponName ?? activeWeapon?.name ?? 'No equipped weapon' }}</strong>
            <span v-if="activeWeapon">{{ rarityName(activeWeapon.rarity) }} weapon</span>
          </div>
          <span v-if="activeDefinition">{{ damageCopy(activeDefinition) }}</span>
        </div>
        <div v-if="activeWeapon" class="gear-condition">
          <span v-if="raidActive && loadout">
            {{ conditionWord(loadout.weaponConditionPermille) }} · {{ formatPercent(loadout.weaponConditionPermille) }}%
          </span>
          <span v-else>
            {{ conditionWord(homeWeaponPermille) }} · {{ activeWeapon.currentDurability }} / {{ activeWeapon.maxDurability }}
          </span>
          <span :key="weaponWearCue" class="condition-bar weapon-motion-bar"
            :class="{ 'is-weapon-wear': weaponWearCue }">
            <i :style="{ width: `${raidActive && loadout
              ? formatPercent(loadout.weaponConditionPermille)
              : formatPercent(homeWeaponPermille)}%` }" />
            <b v-if="raidActive && weaponWearCue" class="weapon-wear-tick"
              :style="{ left: `${formatPercent(loadout?.weaponConditionPermille ?? 0)}%` }" />
          </span>
        </div>
      </section>

      <section class="gear-detail" data-ui-surface="gear-shield-detail">
        <div class="gear-slot">
          <div>
            <strong>{{ shieldName ?? 'No shield' }}</strong>
            <span v-if="shield">{{ shield.tier }} shield</span>
          </div>
          <span v-if="shield">{{ shieldMitigationWord(shield.mitigationPercent) }}</span>
        </div>
        <div v-if="shieldName" class="gear-condition">
          <template v-if="raidActive && loadout">
            <span>Charge {{ formatPercent(loadout.chargePermille) }}%</span>
            <span :key="`charge-${shieldHitCue}`" class="condition-bar shield-motion-bar"
              :class="{ 'is-shield-hit': shieldHitCue }">
              <i :style="{ width: `${formatPercent(loadout.chargePermille)}%` }" />
              <b v-if="shieldHitCue" class="shield-crack" />
            </span>
          </template>
          <span v-else class="subtle">Charge refills when the Raider is admitted.</span>
          <span>{{ conditionWord((shieldDurabilityPercent) * 10) }} · {{ shieldDurabilityPercent }}%</span>
          <span :key="`shield-${shieldHitCue}`" class="condition-bar shield-motion-bar"
            :class="{ 'is-shield-hit': raidActive && shieldHitCue }">
            <i :style="{ width: `${shieldDurabilityPercent}%` }" />
            <b v-if="raidActive && shieldHitCue" class="shield-crack" />
          </span>
        </div>
        <span v-else class="subtle">Every hit counts.</span>
      </section>
    </article>

    <article class="console-card" data-ui-surface="gear-supplies">
      <span class="eyebrow">Supplies</span>
      <h3>Owned and staged</h3>
      <div class="supply-category-grid">
        <section v-for="category in supplyCategories" :key="category.key" class="supply-category">
          <strong>{{ category.label }}</strong>
          <ul v-if="supplyRows(category.key).length">
            <li v-for="item in supplyRows(category.key)" :key="item.catalogId">
              <span>{{ item.name }}</span><b>{{ item.quantity }}</b>
            </li>
          </ul>
          <p v-else class="empty">None owned.</p>
          <div class="supply-staged">
            <small>Taking into the next raid</small>
            <span>
              {{ stagedCount(category.key) }}
              <template v-if="stagedLimit(category.limit) !== null">
                / {{ stagedLimit(category.limit) }} limit
              </template>
              <template v-else>staged</template>
            </span>
          </div>
        </section>
      </div>
      <p v-if="raidActive || supplyNames" class="subtle">
        {{ raidActive ? 'Currently carried' : 'Taking into the next raid' }}: {{ supplyNames || 'No supplies' }}
      </p>
    </article>

    <article v-if="!raidActive && traderStock" class="console-card trader-card"
      data-ui-surface="gear-trader">
      <div class="gear-section-heading">
        <div>
          <span class="eyebrow">Temptrest · read only</span>
          <h3>Current trader stock</h3>
        </div>
        <span class="trader-cycle">Cycle {{ traderStock.cycleIndex }}</span>
      </div>
      <p>The Raider buys on its own. No purchase control is available here.</p>
      <ul class="trader-stock">
        <li v-for="item in traderStock.items" :key="item.catalogId">
          <div><strong>{{ item.name }}</strong><span>{{ item.category }}</span></div>
          <div><strong>{{ item.unitPrice }} cr</strong><span>{{ stockText(item.quantity) }}</span></div>
        </li>
      </ul>
      <p v-if="!traderStock.items.length" class="empty">Temptrest has nothing listed in this cycle.</p>
    </article>

    <article v-if="!raidActive && preparationLines.length" class="console-card"
      data-ui-surface="gear-preparation">
      <span class="eyebrow">Committed choices</span>
      <h3>What I was thinking</h3>
      <ul class="preparation-thoughts">
        <li v-for="line in preparationLines" :key="line">{{ line }}</li>
      </ul>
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
            :disabled="appraisalPending"
            @click="emit('appraiseItem', item.catalogId)">
            {{ appraisalPending && appraisalItemId === item.catalogId ? 'Appraising…' : 'Appraise' }}
          </button>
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
        <div class="inventory-actions">
          <span>{{ group.quantity }} × {{ group.unitValue }} cr</span>
          <button type="button" class="secondary pocket-action"
            :disabled="appraisalPending"
            @click="emit('appraiseItem', group.catalogId)">
            {{ appraisalPending && appraisalItemId === group.catalogId ? 'Appraising…' : 'Appraise' }}
          </button>
        </div>
      </div>
      <p v-if="!stashGroups.length" class="empty">The Stash is empty for now.</p>
    </article>

    <article class="console-card" data-ui-surface="gear-owned-weapons">
      <span class="eyebrow">Owned weapons</span>
      <div v-for="weapon in ownedWeapons" :key="weapon.instanceId" class="inventory-row owned-weapon-row">
        <div>
          <strong>{{ weapon.name }}</strong>
          <span>{{ rarityName(weapon.rarity) }} · {{ damageCopy(definitionFor(weapon)) }}</span>
          <p>{{ weapon.flavor }}</p>
        </div>
        <div class="gear-condition">
          <span>{{ weapon.currentDurability }} / {{ weapon.maxDurability }}</span>
          <span class="condition-bar">
            <i :style="{ width: `${formatPercent(
              weapon.currentDurability * 1000 / Math.max(1, weapon.maxDurability),
            )}%` }" />
          </span>
        </div>
      </div>
      <p v-if="!ownedWeapons.length" class="empty">No owned weapons are projected.</p>
    </article>
  </section>
</template>
