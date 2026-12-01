import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

// https://vite.dev/config/
export default defineConfig({
  devtools: {
    // Remove this `apply` property to enable devtools for build as well
    apply: 'serve',
  },
  plugins: [react()],
  server: {
    port: 5173,
    strictPort: true, // the API only allows this origin, so fail loudly instead of moving to 5174
    // The browser only ever talks to localhost:5173. Vite forwards /api to the API, so the page and the API
    // share ONE origin. That is what lets the HttpOnly SameSite=Strict cookie work with no CORS at all.
    proxy: {
      '/api': 'http://localhost:8080',
    },
  },
})