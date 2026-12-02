import { defineConfig } from '@playwright/test';

// Test API backend QL_BanThoiTrang. Chay bang CHAY_TEST.bat o thu muc goc: tao CSDL test rieng + WebApi test cong 5213.
// Mac dinh tro cong 5213; globalSetup chan chay vao WebApi demo 5212 (CSDL QL_BanThoiTrang) de khong lam ban du lieu demo.
export default defineConfig({
  testDir: './tests',
  globalSetup: './chan-moi-truong-demo.ts',
  fullyParallel: false,
  workers: 1,                      // cac test co ghi du lieu (ton kho, hoa don...) nen chay tuan tu
  timeout: 60_000,
  reporter: [['list'], ['html', { open: 'never', outputFolder: 'playwright-report' }]],
  use: {
    baseURL: process.env.API_URL ?? 'http://localhost:5213',
    extraHTTPHeaders: { Accept: 'application/json' },
  },
});
