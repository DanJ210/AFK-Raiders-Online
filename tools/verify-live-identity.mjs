import { resolve } from 'node:path'
import { pathToFileURL } from 'node:url'
import { setTimeout } from 'node:timers/promises'

export async function verifyLiveIdentity(origin, fetchRequest = fetch) {
  const url = new URL(origin)
  if (url.protocol !== 'https:' || url.username || url.password
    || url.pathname !== '/' || url.search || url.hash) {
    throw new Error('Identity smoke requires an HTTPS origin.')
  }
  async function read(path) {
    const response = await fetchRequest(new URL(path, url), {
      redirect: 'error',
      signal: AbortSignal.timeout(15000),
    })
    if (response.status !== 200) throw new Error(`Identity smoke: ${path} must return HTTP 200.`)
    try {
      return await response.json()
    } catch {
      throw new Error(`Identity smoke: ${path} must return valid JSON.`)
    }
  }
  const health = await read('/health')
  if (health?.environment !== 'Production'
    || health?.gameplayEndpointsEnabled !== false
    || health?.statePersistence !== 'SqlServer')
    throw new Error('Identity smoke: expected Production with SQL durability and volatile gameplay disabled.')
  const providers = await read('/api/auth/providers')
  if (providers?.microsoft !== true || providers?.development !== false)
    throw new Error('Identity smoke: Microsoft must be enabled and fake sign-in disabled.')
}

if (process.argv[1] && pathToFileURL(resolve(process.argv[1])).href === import.meta.url) {
  let passed = false
  for (let attempt = 1; attempt <= 12; attempt++) {
    try {
      await verifyLiveIdentity(process.argv[2])
      passed = true
      break
    } catch {
      if (attempt < 12) await setTimeout(10000)
    }
  }
  if (!passed) {
    console.error('Production identity smoke failed: require HTTPS HTTP 200, Microsoft and SQL durability enabled, fake sign-in and volatile gameplay disabled. Response bodies are not logged.')
    process.exitCode = 1
  } else {
    console.log('Production identity HTTPS smoke passed.')
  }
}
