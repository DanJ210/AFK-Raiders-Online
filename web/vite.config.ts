import vue from '@vitejs/plugin-vue'
import { readFileSync } from 'node:fs'
import { defineConfig, loadEnv } from 'vite'

// https://vite.dev/config/
export default defineConfig(({ mode }) => {
  const env = loadEnv(mode, process.cwd(), '')
  const cert = env.VITE_HTTPS_CERT
  const key = env.VITE_HTTPS_KEY
  if (Boolean(cert) !== Boolean(key)) throw new Error('Both VITE_HTTPS_CERT and VITE_HTTPS_KEY are required.')
  const apiTarget = env.VITE_API_PROXY_TARGET || (cert ? 'https://localhost:7027' : 'http://127.0.0.1:5029')
  const target = new URL(apiTarget)
  const allowLocalCertificate = env.VITE_ALLOW_UNTRUSTED_LOCAL_PROXY === 'true'
  if (allowLocalCertificate && (target.protocol !== 'https:' || !['localhost', '127.0.0.1', '[::1]'].includes(target.hostname)))
    throw new Error('VITE_ALLOW_UNTRUSTED_LOCAL_PROXY requires an HTTPS loopback target.')
  const proxy = {
    target: apiTarget,
    changeOrigin: true,
    secure: !allowLocalCertificate,
    headers: { 'X-Forwarded-Proto': 'https' },
  }
  return {
    plugins: [vue()],
    server: {
      https: cert && key ? { cert: readFileSync(cert), key: readFileSync(key) } : undefined,
      proxy: {
        '/health': proxy,
        '/api': proxy,
        '/signin-microsoft': proxy,
        '/signin-google': proxy,
        '/hubs': {
          ...proxy,
          ws: true,
        },
      },
    },
  }
})
