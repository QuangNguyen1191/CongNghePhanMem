import { defineConfig, devices } from '@playwright/test';

// Kiem tra 10 yeu cau do an bang trinh duyet that + API that. Chay: CHAY_TEST.ps1 -ChiDoAn (tu tao CSDL test rieng).
// Web ban hang test cong 5175, web staff test cong 5176, ca hai tro vao WebApi test 5213 (khong dung cong demo).
const API = process.env.API_URL ?? 'http://localhost:5213';
const web = (thuMuc: string, cong: number) => ({
  command: `npm run dev -- --port ${cong} --strictPort`,
  cwd: `../${thuMuc}`,
  url: `http://localhost:${cong}`,
  env: { VITE_API_URL: API },
  reuseExistingServer: false,
  timeout: 90_000,
});

export default defineConfig({
  testDir: './yeu-cau-do-an',
  globalSetup: './chan-moi-truong-demo.ts',
  fullyParallel: false,
  workers: 1,
  timeout: 90_000,
  expect: { timeout: 15_000 },
  reporter: [['list'], ['html', { open: 'never' }]],
  use: { ...devices['Desktop Chrome'], viewport: { width: 1440, height: 900 }, baseURL: API, locale: 'vi-VN', screenshot: 'only-on-failure' },
  webServer: [web('web-ban-hang', 5175), web('web-staff', 5176)],
});
