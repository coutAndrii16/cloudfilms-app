import react from '@vitejs/plugin-react'
import { defineConfig } from 'vitest/config'
import tailwindcss from '@tailwindcss/vite'

// https://vite.dev/config/
export default defineConfig({
  plugins: [react(), tailwindcss()],
  test: {
    environment: 'jsdom',
    globals: true,
    setupFiles: './src/setupTests.ts',
    include: ['src/**/*.test.{ts,tsx}'],
  },
  server: {
    port: 5173,
    proxy: {
      '/graphql': 'http://localhost:8080',
      '/healthz': 'http://localhost:8080',
      '/auth': 'http://localhost:8080',
    },
  },
  resolve: {
    alias: {
      '@': '/src',
    },
  },
})
