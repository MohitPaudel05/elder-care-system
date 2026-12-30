import { defineConfig } from '@playwright/test'

const baseURL = 'http://127.0.0.1:5183'
export default defineConfig({
  testDir: './e2e',
  testMatch: '**/*.pw.ts',
  use: {
    baseURL,
    channel: process.env.PLAYWRIGHT_CHANNEL || (process.platform === 'win32' ? 'msedge' : undefined),
  },
  projects: [
    { name: 'desktop', use: { viewport: { width: 1440, height: 900 } } },
    { name: 'mobile', use: { viewport: { width: 375, height: 812 }, hasTouch: true } },
  ],
  webServer: {
    command: 'npm run dev -- --port 5183 --strictPort',
    url: baseURL,
    reuseExistingServer: false,
  },
})
