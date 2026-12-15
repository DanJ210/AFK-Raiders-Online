export type MotionItem = {
  instanceId: string
  value: number
}

export function shouldAnimateCommittedChange(
  enabled: boolean,
  previousRevision: number,
  nextRevision: number,
  previousValue: string,
  nextValue: string,
) {
  return enabled
    && nextRevision > previousRevision
    && nextValue !== previousValue
}

export function addedItemsByIdentity(previous: MotionItem[], next: MotionItem[]) {
  const previousIds = new Set(previous.map(item => item.instanceId))
  return next.filter(item => !previousIds.has(item.instanceId))
}

export function raidRailPosition(phase: string) {
  if (phase === 'Extracting' || phase.startsWith('Settled')) return 100
  if (
    phase === 'Deploying'
    || phase === 'Pod ride'
    || phase.startsWith('Gate')
    || phase === 'Hub'
  ) return 0
  return 50
}

export function extractionRemainingPercent(progressPermille: number) {
  return Math.max(0, Math.min(100, 100 - Math.round(progressPermille / 10)))
}

export function isRaidRailPhase(phase: string) {
  return ![
    'Hub',
    'Gate',
    'Gate delayed',
    'Returning',
    'Settled',
  ].includes(phase)
}
