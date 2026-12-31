import { fileURLToPath, URL } from 'node:url'
import { existsSync, readFileSync } from 'node:fs'
import { Agent } from 'node:https'
import { defineConfig, loadEnv } from 'vite'
import react from '@vitejs/plugin-react'
import tailwindcss from '@tailwindcss/vite'

export default defineConfig(({ mode }) => {
  const { WECARE_API_TARGET } = loadEnv(mode, process.cwd(), 'WECARE_')
  const target = WECARE_API_TARGET || 'https://localhost:7045'
  const certificate = new URL('./.certs/localhost.pem', import.meta.url)
  const upstream = {
    target,
    changeOrigin: true,
    agent: new URL(target).origin === 'https://localhost:7045' && existsSync(certificate)
      ? new Agent({ ca: readFileSync(certificate) })
      : undefined,
  }

  return {
    plugins: [react(), tailwindcss()],
    resolve: { alias: { '@': fileURLToPath(new URL('./src', import.meta.url)) } },
    server: {
      host: '127.0.0.1',
      port: 5173,
      proxy: { '^/api/': upstream, '^/health$': upstream },
    },
  }
})
