import { defineConfig, devices } from '@playwright/test';

// E2E runs against a real API + PostgreSQL (docker compose -f docker-compose.dev.yml up -d db api)
// and the Vite dev server, which proxies /api to localhost:5000. Only AI generation is mocked.
export default defineConfig({
  testDir: './e2e',
  fullyParallel: true,
  retries: process.env.CI ? 1 : 0,
  reporter: [['list']],
  use: {
    baseURL: 'http://localhost:5173',
    trace: 'retain-on-failure',
  },
  projects: [{ name: 'chromium', use: { ...devices['Desktop Chrome'] } }],
  webServer: {
    command: 'npm run dev',
    url: 'http://localhost:5173',
    reuseExistingServer: true,
  },
});
