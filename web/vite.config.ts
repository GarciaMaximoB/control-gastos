import tailwindcss from '@tailwindcss/vite'
import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

export default defineConfig({
  plugins: [react(), tailwindcss()],
  server: {
    // In development the browser only talks to Vite, which forwards /api to the API:
    // one origin, no CORS. `npm run dev:lan` also listens on the local network.
    proxy: {
      '/api': 'http://localhost:5181',
    },
  },
})
