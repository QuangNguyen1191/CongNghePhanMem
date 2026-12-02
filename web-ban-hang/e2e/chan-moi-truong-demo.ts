// Chay truoc moi lan test E2E: CHAN chay vao moi truong demo.
// Test E2E dat hang, them gio, sua ho so... tren server that; neu web goi WebApi demo (5212, CSDL QL_BanThoiTrang)
// thi web + App Admin se hien don, gio hang, khach hang rac. Cach dung dung: CHAY_TEST.bat o thu muc goc.
// Muon co tinh chay vao demo: dat bien moi truong QLBTT_CHO_PHEP_DEMO=1.
export default async function globalSetup() {
  if (process.env.QLBTT_CHO_PHEP_DEMO === '1') return;
  const web = process.env.WEB_URL ?? 'http://localhost:5175';
  const api = process.env.VITE_API_URL ?? 'http://localhost:5212'; // web-ban-hang/src/api/apiClient.ts mac dinh 5212
  const loi: string[] = [];
  if (new URL(web).port === '5173') loi.push(`WEB_URL = ${web} là web demo`);
  const apiTest = process.env.API_URL ?? 'http://localhost:5213'; // e2e/helpers.ts goi thang API nay
  if (new URL(apiTest).port === '5212') loi.push(`API_URL = ${apiTest} là WebApi demo`);
  if (new URL(api).port === '5212') loi.push(`VITE_API_URL ${process.env.VITE_API_URL ? `= ${api}` : 'chưa đặt (web sẽ gọi 5212)'} là WebApi demo, CSDL QL_BanThoiTrang`);
  if (loi.length)
    throw new Error(
      `Không chạy E2E vào môi trường demo: ${loi.join('; ')}. Test sẽ ghi dữ liệu rác vào web và App Admin.\n` +
      'Hãy chạy CHAY_TEST.bat ở thư mục gốc (WebApi test cổng 5213 + CSDL riêng QL_BanThoiTrang_Test, web test cổng 5175).',
    );
}
