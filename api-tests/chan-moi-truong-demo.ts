// Chay truoc moi lan test API: CHAN chay vao WebApi demo (cong 5212, CSDL QL_BanThoiTrang).
// Test API them / sua / huy du lieu that; chay nham vao demo se lam web + App Admin hien san pham, don, khuyen mai rac.
// Cach dung dung: CHAY_TEST.bat (bat WebApi test cong 5213 tro vao CSDL rieng QL_BanThoiTrang_Test).
// Muon co tinh chay vao demo: dat bien moi truong QLBTT_CHO_PHEP_DEMO=1.
export const CONG_DEMO = ['5212'];

export function kiemTraKhongPhaiDemo(url: string, ten: string) {
  const cong = new URL(url).port;
  if (CONG_DEMO.includes(cong) && process.env.QLBTT_CHO_PHEP_DEMO !== '1') {
    throw new Error(
      `${ten} đang trỏ vào ${url} (WebApi demo, CSDL QL_BanThoiTrang). Test sẽ ghi dữ liệu rác vào web và App Admin.\n` +
      'Hãy chạy CHAY_TEST.bat ở thư mục gốc (tạo CSDL test riêng, WebApi test cổng 5213).',
    );
  }
}

export default async function globalSetup() {
  const api = process.env.API_URL ?? 'http://localhost:5213';
  kiemTraKhongPhaiDemo(api, 'API_URL');
  try {
    await fetch(`${api}/api/san-pham`, { signal: AbortSignal.timeout(5000) });
  } catch {
    throw new Error(`Chưa có WebApi test ở ${api}. Hãy chạy CHAY_TEST.bat ở thư mục gốc (tự bật WebApi test + CSDL riêng).`);
  }
}
