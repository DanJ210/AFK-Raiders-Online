import assert from 'node:assert/strict'
import { existsSync, readFileSync, readdirSync, statSync } from 'node:fs'
import { join, relative, resolve } from 'node:path'
import { fileURLToPath } from 'node:url'

const repositoryRoot = resolve(fileURLToPath(new URL('..', import.meta.url)))
const artifactRoot = resolve(process.argv[2] ?? join(repositoryRoot, 'artifacts', 'combined'))

function requireFile(...parts) {
  const path = join(artifactRoot, ...parts)
  assert.ok(existsSync(path), `Missing combined-artifact file: ${relative(artifactRoot, path)}`)
  return path
}

const indexPath = requireFile('wwwroot', 'index.html')
requireFile('AFKRaiders.Server.dll')
requireFile('AFKRaiders.Server.deps.json')
requireFile('appsettings.json')
requireFile('afk-migrate')

const index = readFileSync(indexPath, 'utf8')
assert.match(index, /<div[^>]+id=["']app["']/, 'The deployed root is not the Vue application')

const staticReferences = [...index.matchAll(/(?:src|href)=["']([^"']+)["']/g)]
  .map((match) => match[1])
  .filter((reference) => reference.startsWith('/assets/') || reference.startsWith('./assets/'))

assert.ok(staticReferences.length > 0, 'Vue index.html contains no built asset references')
for (const reference of staticReferences) {
  const normalized = reference.replace(/^\.?\//, '')
  requireFile('wwwroot', ...normalized.split('/'))
}

const rulesSource = readFileSync(
  join(repositoryRoot, 'server', 'AFKRaiders.Server', 'Domain', 'RaidSimulation.cs'),
  'utf8'
)
const appSource = readFileSync(join(repositoryRoot, 'web', 'src', 'App.vue'), 'utf8')
const readme = readFileSync(join(repositoryRoot, 'README.md'), 'utf8')
const serverRules = rulesSource.match(/RulesVersion\s*=\s*"([^"]+)"/)?.[1]
const clientRules = appSource.match(/expectedRulesVersion\s*=\s*'([^']+)'/)?.[1]

assert.ok(serverRules, 'Unable to read RaidSimulation.RulesVersion')
assert.equal(clientRules, serverRules, 'Vue and server rules versions differ')
assert.ok(
  readme.includes(`Current rules version: **\`${serverRules}\`**`),
  'README rules version does not match RaidSimulation.RulesVersion'
)

function walk(directory) {
  return readdirSync(directory).flatMap((name) => {
    const path = join(directory, name)
    return statSync(path).isDirectory() ? walk(path) : [path]
  })
}

const bundledModels = walk(artifactRoot).filter((path) => /\.(onnx|ort|gguf)$/i.test(path))
assert.deepEqual(bundledModels, [], 'The combined artifact must not bundle a local AI model')

console.log(JSON.stringify({
  artifactRoot,
  rulesVersion: serverRules,
  staticAssets: staticReferences.length,
  aiModelsBundled: 0
}, null, 2))
