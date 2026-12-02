import { defineConfig, devices } from '@playwright/test';

// Chay bang CHAY_TEST.bat: web test cong 5175, VITE_API_URL tro WebApi test 5213 + CSDL rieng QL_BanThoiTrang_Test.
// Mac dinh web 5175 (khong dung web demo 5173). globalSetup chan chay khi API la WebApi demo 5212 / CSDL demo.
const WEB = process.env.WEB_URL ?? 'http://localhost:5175';
const CONG = new URL(WEB).port || '5175';

// Test E2E web ban hang tren trinh duyet that, goi API that.
// Can chay truoc: SQL Server (CSDL vua nap QL_BanThoiTrang_DuLieuMau.sql) + API (dotnet run --project WebApi, cong 5212).
// Lan dau: npx playwright install chromium. Chay: npm run test:e2e
export default defineConfig({
  testDir: './e2e',
  globalSetup: './e2e/chan-moi-truong-demo.ts',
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
    reuseExistingServer: false, // luon bat vite moi voi VITE_API_URL cua lan chay nay, khong dung lai web dang mo
    timeout: 60_000,
  },
});
