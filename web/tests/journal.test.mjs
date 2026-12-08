import assert from 'node:assert/strict'
import test from 'node:test'
import { readFileSync } from 'node:fs'
import { diaryPresentation, enrichmentExplanation, enrichmentHeaderLabel, journalCategories, loadJournalCursor, matchesJournalFilter, mergeJournal, narrationLabel, newestJournalEntries, saveJournalCursor, serverTickProgressPercent } from '../src/journal.ts'

test('narration badges distinguish authored content from accepted AI without treating unrequested entries as failures', () => {
  assert.equal(narrationLabel(), 'Authored')
  assert.equal(narrationLabel('CanonFallback'), 'Authored')
  assert.equal(narrationLabel('ArchivalLog'), 'Authored')
  assert.equal(narrationLabel('Generated'), 'AI-enhanced')
  assert.equal(narrationLabel('FutureSource'), 'FutureSource')
  assert.match(enrichmentExplanation(), /not requested.*not a generation failure/)
  assert.match(enrichmentExplanation('Pending'), /queued or running/)
  assert.match(enrichmentExplanation('Ready'), /accepted AI aside/)
  assert.match(enrichmentExplanation('Fallback'), /rejection, timeout or queue saturation/)
  assert.match(enrichmentExplanation('Expired'), /became stale/)
  assert.match(enrichmentExplanation('FutureStatus'), /Unrecognized.*FutureStatus/)
  assert.match(enrichmentExplanation('NotRequested', 'LiveBudgetBusy'), /avoid an inference backlog/)
  assert.match(enrichmentExplanation('NotRequested', 'ModelUnavailable'), /Live AI enrichment is unavailable.*restart the backend/)
})

test('enrichment status is hidden outside Development and never calls unavailability offline', () => {
  const unavailable = {
    generator: 'Phi-3.5 Mini',
    available: false,
    mode: 'Offline (Template Fallback)',
  }
  assert.equal(enrichmentHeaderLabel('PRODUCTION', unavailable), null)
  assert.equal(enrichmentHeaderLabel('LIVETESTING', unavailable), null)
  assert.equal(
    enrichmentHeaderLabel('Development', unavailable),
    'AI enrichment: Phi-3.5 Mini / unavailable (Template Fallback)',
  )
  assert.doesNotMatch(enrichmentHeaderLabel('Development', unavailable), /\boffline\b/i)
  assert.equal(
    enrichmentHeaderLabel('DEVELOPMENT', {
      generator: 'Phi-3.5 Mini',
      available: true,
      mode: 'Local model',
    }),
    'AI enrichment: Phi-3.5 Mini / Local model',
  )
})

test('diary badges coexist with hub and actual encounter categories and drive the same filters', () => {
  const cases = [
    [{ channel: 'Diary', kind: 'AreaActivityStarted' }, ['Diary']],
    [{ channel: 'Hub', kind: 'ReturnedHome' }, ['Diary', 'Hub']],
    [{ channel: 'Diary', kind: 'CrossedPaths' }, ['Diary', 'Encounter']],
    [{ channel: 'Diary', kind: 'EncounterResolved' }, ['Diary', 'Encounter']],
    [{ channel: 'Diary', kind: 'RobotRound' }, ['Diary', 'Encounter', 'Combat']],
    [{ channel: 'Combat', kind: 'Damage' }, ['Diary', 'Combat', 'Encounter']],
    [{ channel: 'Support', kind: 'HandlerSupportAction' }, ['Diary', 'Support']],
    [{ channel: 'FutureChannel', kind: 'FutureEvent' }, ['Diary', 'FutureChannel']],
    [{ channel: 'Diary', kind: 'Search' }, ['Diary']],
  ]
  for (const [event, categories] of cases) {
    assert.deepEqual(journalCategories(event), categories)
    assert.equal(matchesJournalFilter(event, 'all'), true)
    assert.equal(matchesJournalFilter(event, 'diary'), true)
    assert.equal(matchesJournalFilter(event, 'hub'), categories.includes('Hub'))
    assert.equal(matchesJournalFilter(event, 'encounters'), categories.includes('Encounter'))
  }
})

test('enrichment replaces an existing source without duplicate entries or losing older raids', () => {
  const existing = [
    { sourceEventId: 'raid:old:1', sequence: 1, text: 'old facts' },
    { sourceEventId: 'raid:current:1', sequence: 2, text: 'original facts', enrichmentStatus: 'Pending' },
  ]
  const incoming = [
    { sourceEventId: 'raid:current:1', sequence: 2, text: 'original facts', flavor: 'I feel quietly hopeful about my dignity.', narrativeSource: 'Generated', enrichmentStatus: 'Ready', enrichmentReason: null },
    { sourceEventId: 'raid:current:2', sequence: 3, text: 'next facts' },
  ]
  const merged = mergeJournal(existing, incoming)
  assert.equal(merged.length, 3)
  assert.equal(merged[0].text, 'old facts')
  assert.equal(merged[1].text, 'original facts')
  assert.equal(merged[1].flavor, incoming[0].flavor)
  assert.equal(merged[1].enrichmentStatus, 'Ready')
  assert.equal(merged[1].enrichmentReason, null)
  assert.deepEqual(mergeJournal(merged, incoming), merged)
})

test('the Handler Channel displays newest journal entries first without mutating chronological storage', () => {
  const entries = [
    { sequence: 1, sourceEventId: 'one', channel: 'Diary', kind: 'Travel' },
    { sequence: 2, sourceEventId: 'two', channel: 'Hub', kind: 'ReturnedHome' },
    { sequence: 3, sourceEventId: 'three', channel: 'Diary', kind: 'RobotRound' },
  ]

  assert.deepEqual(newestJournalEntries(entries, 'all').map(entry => entry.sequence), [3, 2, 1])
  assert.deepEqual(newestJournalEntries(entries, 'diary').map(entry => entry.sequence), [3, 2, 1])
  assert.deepEqual(newestJournalEntries(entries, 'hub').map(entry => entry.sequence), [2])
  assert.deepEqual(newestJournalEntries(entries, 'encounters').map(entry => entry.sequence), [3])
  assert.deepEqual(entries.map(entry => entry.sequence), [1, 2, 3])
})

test('the Handler Channel tracks scroll position and unread jumps from the newest-first top edge', () => {
  const app = readFileSync(new URL('../src/App.vue', import.meta.url), 'utf8')
  const component = readFileSync(
    new URL('../src/components/HandlerCommsPanel.vue', import.meta.url),
    'utf8',
  )
  assert.match(app, /<HandlerCommsPanel/)
  assert.match(component, /const nearTop = element\.scrollTop < 40/)
  assert.match(component, /element\.scrollTop = 0/)
  assert.match(component, /@click="scrollToTop"/)
  assert.match(component, /↑ New transmission received/)
})

test('failure reason updates survive source-id merging without changing facts', () => {
  const before = { sourceEventId: 'event:1', sequence: 1, text: 'facts', enrichmentStatus: 'Pending' }
  const after = { ...before, enrichmentStatus: 'Fallback', enrichmentReason: 'InferenceDeadlineExceeded' }
  assert.deepEqual(mergeJournal([before], [after]), [after])
})

test('private journal cursors persist per account and reject corrupt values', () => {
  const values = new Map()
  const storage = {
    getItem(key) { return values.get(key) ?? null },
    setItem(key, value) { values.set(key, value) },
  }
  assert.equal(loadJournalCursor(storage, 'account:one'), null)
  saveJournalCursor(storage, 'account:one', 42)
  saveJournalCursor(storage, 'account:two', 7)
  assert.equal(loadJournalCursor(storage, 'account:one'), 42)
  assert.equal(loadJournalCursor(storage, 'account:two'), 7)
  values.set('afk-raiders-journal-cursor:account:one', '-1')
  assert.equal(loadJournalCursor(storage, 'account:one'), null)
})

test('SignalR carries only a snapshot invalidation and reconnect uses durable journal reads', () => {
  const app = readFileSync(new URL('../src/App.vue', import.meta.url), 'utf8')
  assert.match(app, /live\.on\('SnapshotChanged'/)
  assert.doesNotMatch(app, /live\.on\('RaidChanged'/)
  assert.match(app, /\/api\/dev\/handler\/comms/)
  assert.match(app, /page\.snapshotReset/)
})

test('personality deltas leave the sentence but every committed number stays in the detail record', () => {
  const text = 'Staying deeper: Greed 9 -> 10; Mood -1 -> 2; resilience 3.\nRaider: My concerns remain provisional.'
  const event = { kind: 'PersonalityChanged', text }
  assert.deepEqual(diaryPresentation(event), {
    main: 'Staying deeper.\nRaider: My concerns remain provisional.', record: text, changed: true,
  })
  assert.equal(event.text, text)
  assert.equal(diaryPresentation({ kind: 'PersonalityChanged', text: 'Future format: 123' }).main, 'Future format: 123')
})

test('area diary hides only exact recurring boilerplate and retains actual co-presence in details', () => {
  const text = 'Raider One checking straps at Market. Raider Two is also actually present here. No loot, damage or new actor created.\nRaider: My socks object.'
  const result = diaryPresentation({ kind: 'AreaDiary', text })
  assert.equal(result.main, 'Raider One checking straps at Market.\nRaider: My socks object.')
  assert.equal(result.record, text)
  const otherKind = { kind: 'Unknown', text }
  assert.equal(diaryPresentation(otherKind).main, text)
  assert.equal(diaryPresentation({ kind: 'AreaDiary', text: 'Lost 4 HP. No loot recovered.' }).main, 'Lost 4 HP. No loot recovered.')
})

test('exit decisions, travel and activity duration keep their numbers available without altering outcomes', () => {
  for (const [kind, text, main] of [
    ['ExtractionDecision', 'Greed Check: 12 % exit chance; staying for now. Greed 39.', 'Greed Check: staying for now.'],
    ['ExtractionDecision', 'Deadline urgency: 100% exit chance; heading for extraction. Greed 99.', 'Deadline urgency: heading for extraction.'],
    ['Travel', 'One leaves Market for Salvage Yard. ETA 12s. Navigation by questionable instinct.', 'One leaves Market for Salvage Yard. Navigation by questionable instinct.'],
    ['AreaActivityStarted', 'One begins surveying at Market (65s). Reconnaissance only; no new loot opportunity.', 'One begins surveying at Market. Reconnaissance only; no new loot opportunity.'],
  ]) {
    assert.deepEqual(diaryPresentation({ kind, text }), { main, record: text, changed: true })
  }
  for (const kind of ['ShieldAbsorbed', 'UnmitigatedDamage', 'RobotRound', 'HandlerAction']) {
    const text = 'Shield lost 4 charge, 3 HP got through.'
    assert.deepEqual(diaryPresentation({ kind, text }), { main: text, record: text, changed: false })
  }
})

test('the diary uses native expandable records and wraps long populated content', () => {
  const component = readFileSync(new URL('../src/components/DiaryEntryText.vue', import.meta.url), 'utf8')
  const app = readFileSync(new URL('../src/App.vue', import.meta.url), 'utf8')
  const comms = readFileSync(new URL('../src/components/HandlerCommsPanel.vue', import.meta.url), 'utf8')
  const css = readFileSync(new URL('../src/style.css', import.meta.url), 'utf8')
  assert.match(component, /<details v-if="presentation.changed"/)
  assert.match(component, /<summary>Event details<\/summary>/)
  assert.match(component, /\{\{ presentation.record \}\}/)
  assert.match(app, /<HandlerCommsPanel/)
  assert.match(comms, /<DiaryEntryText :event="event"\s*\/>/)
  assert.match(css, /\.diary-entry-text\s*\{[^}]*min-width:\s*0[^}]*overflow-wrap:\s*anywhere/)
})

test('server ticks, not a client clock, drive paced activity progress', () => {
  const thread = { totalSeconds: 180, progressTicks: 1, totalTicks: 3 }
  assert.equal(serverTickProgressPercent(thread), 33)
  thread.progressTicks = 2
  assert.equal(serverTickProgressPercent(thread), 67)
  assert.equal(serverTickProgressPercent({ totalSeconds: 180 }), null)
})
