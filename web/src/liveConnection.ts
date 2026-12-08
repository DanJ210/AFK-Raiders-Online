export const liveClosedMessage = 'Live connection closed. Snapshot polling continues; your Raider still runs on the server.'

export type LiveTransportState =
  | 'Disconnected'
  | 'At home - polling'
  | 'Connecting'
  | 'Connected live'
  | 'Reconnecting - polling'
  | 'Disconnected - polling'

export function liveConnectionLabel(state: LiveTransportState): string {
  switch (state) {
    case 'Connecting': return 'Connecting…'
    case 'Connected live': return 'Connected live'
    case 'Reconnecting - polling': return 'Reconnecting…'
    case 'Disconnected - polling': return 'Offline'
    case 'At home - polling': return 'Polling'
    case 'Disconnected': return 'Offline'
  }
}

export function liveConnectionTone(state: LiveTransportState): 'connected' | 'connecting' | 'reconnecting' | 'offline' | 'polling' {
  switch (state) {
    case 'Connected live': return 'connected'
    case 'Connecting': return 'connecting'
    case 'Reconnecting - polling': return 'reconnecting'
    case 'Disconnected':
    case 'Disconnected - polling': return 'offline'
    case 'At home - polling': return 'polling'
  }
}

export function clearLiveWarning(message: string): string {
  return message === liveClosedMessage ? '' : message
}

export async function stopOwnedConnection<T extends { stop(): Promise<void> }>(
  current: T | null,
  release: () => void,
): Promise<void> {
  release()
  if (current) await current.stop()
}
