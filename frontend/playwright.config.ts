import { defineConfig, devices } from '@playwright/test'
import { existsSync } from 'node:fs'

// Uses the pre-installed Chromium when available (CI / sandbox), otherwise Playwright's own browser.
const executablePath = process.env.PW_CHROMIUM_PATH ?? (existsSync('/opt/pw-browsers/chromium') ? '/opt/pw-browsers/chromium' : undefined)

export default defineConfig({
  testDir: './e2e',
  timeout: 15 * 60 * 1000,
  expect: { timeout: 15000 },
  fullyParallel: false,
  workers: 1,
  reporter: [['list']],
  use: {
    baseURL: process.env.E2E_BASE_URL ?? 'http://localhost:5173',
    viewport: { width: 1440, height: 900 },
    deviceScaleFactor: 2,
    trace: 'off',
    launchOptions: executablePath ? { executablePath } : {},
    actionTimeout: 20000,
    navigationTimeout: 30000,
  },
  projects: [{ name: 'chromium', use: { ...devices['Desktop Chrome'], viewport: { width: 1440, height: 900 }, deviceScaleFactor: 2, launchOptions: executablePath ? { executablePath } : {} } }],
})
