import react from '@vitejs/plugin-react'
import { defineConfig, loadEnv } from 'vite'

// https://vite.dev/config/
export default defineConfig(({ mode }) => {
  // API_PROXY_TARGET can be overridden in .env.development.local (default: the API's http profile).
  const env = loadEnv(mode, process.cwd(), '')

  return {
    plugins: [react()],
    server: {
      port: 3000,
      // Locally the API runs on another port. The proxy makes the browser see one origin
      // (localhost:3000), so the SameSite=Strict refresh cookie works and CORS is not needed.
      // In production the same is done by the Render rewrite rule (render.yaml).
      proxy: {
        '/api': env.API_PROXY_TARGET || 'http://localhost:5073',
      },
    },
  }
})
