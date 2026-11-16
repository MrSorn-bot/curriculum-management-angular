import { fileURLToPath, URL } from 'node:url'

import { defineConfig, loadEnv } from 'vite'
import vue from '@vitejs/plugin-vue'
import tailwindcss from '@tailwindcss/vite'
import vueDevTools from 'vite-plugin-vue-devtools'

// https://vite.dev/config/
const serverBasePath = '/cs67/vue/s16/vueproject/'

/** Ensures the base path has exactly one leading and one trailing slash. */
const normalizeBasePath = (value: string) => {
  const trimmed = value.trim().replace(/^\/+|\/+$/g, '')
  return trimmed ? `/${trimmed}/` : '/'
}

export default defineConfig(({ command, mode }) => {
  const env = loadEnv(mode, process.cwd(), '')
  const backendTarget = env.VITE_PROXY_TARGET || 'http://127.0.0.1:5100'
  // `npm run dev` runs at the root; `npm run build` targets the server sub-path.
  // Override with VITE_BASE_PATH, or `vite build --base=/` for a root build.
  const appBasePath = normalizeBasePath(
    env.VITE_BASE_PATH?.trim() || (command === 'build' ? serverBasePath : '/'),
  )
  // Keep proxying the server-style prefix so prefixed API URLs also work in dev.
  const appBasePrefix = serverBasePath.replace(/\/+$/, '')

  return {
    base: appBasePath,
    plugins: [
      vue(),
      tailwindcss(),
      vueDevTools(),
    ],
    resolve: {
      alias: {
        '@': fileURLToPath(new URL('./src', import.meta.url)),
      },
    },
    server: {
      host: '0.0.0.0',
      port: 5173,
      proxy: {
        [`${appBasePrefix}/api`]: {
          target: backendTarget,
          changeOrigin: true,
        },
        [`${appBasePrefix}/uploads`]: {
          target: backendTarget,
          changeOrigin: true,
        },
        '/api': {
          target: backendTarget,
          changeOrigin: true,
        },
        '/uploads': {
          target: backendTarget,
          changeOrigin: true,
        },
      },
    },
  }
})
