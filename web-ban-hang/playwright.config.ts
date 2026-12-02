import { defineConfig, devices } from '@playwright/test';

// WEB_URL doi cong web khi chay bang CHAY_TEST.ps1 (5175, tro vao WebApi + CSDL test rieng), mac dinh 5173
const WEB = process.env.WEB_URL ?? 'http://localhost:5173';
const CONG = new URL(WEB).port || '5173';

// Test E2E web ban hang tren trinh duyet that, goi API that.
// Can chay truoc: SQL Server (CSDL vua nap QL_BanThoiTrang_DuLieuMau.sql) + API (dotnet run --project WebApi, cong 5212).
// Lan dau: npx playwright install chromium. Chay: npm run test:e2e
export default defineConfig({
  testDir: './e2e',
  fullyParallel: false,
  workers: 1, // cac test dung chung tai khoan khach01 va gio hang tren server
  timeout: 45_000,
  expect: { timeout: 10_000 },
  reporter: [['list'], ['html', { open: 'never', outputFolder: 'playwright-report' }]],
  use: {
    baseURL: WEB,
    locale: 'vi-VN',
    trace: 'retain-on-failure',
    screenshot: 'only-on-failure',
  },
  projects: [
    { name: 'desktop', use: { ...devices['Desktop Chrome'], viewport: { width: 1280, height: 900 } } },
    { name: 'mobile', use: { ...devices['Pixel 7'] }, testMatch: /responsive|cart/ },
  ],
  webServer: {
    command: `npm run dev -- --port ${CONG} --strictPort`,
    url: WEB,
    reuseExistingServer: true,
    timeout: 60_000,
  },
});
