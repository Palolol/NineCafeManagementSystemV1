import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

export default defineConfig({
  plugins: [react()],
  server: {
    host: true,
    port: 5173,
    allowedHosts: ['.app.github.dev', 'localhost'],
    proxy: {
      '/api': {
        target: process.env.VITE_API_PROXY || 'http://localhost:5275',
        changeOrigin: true,
      },
    },
  },
})
