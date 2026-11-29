import { defineConfig } from '@playwright/test';

export default defineConfig({
  testDir: 'e2e',
  use: {
    baseURL: 'http://127.0.0.1:4178',
    channel: process.env.WIREVANTA_EDGE === '1' ? 'msedge' : undefined,
  },
  webServer: {
    command: 'npm run dev -- --port 4178',
    url: 'http://127.0.0.1:4178',
    reuseExistingServer: false,
  },
});
