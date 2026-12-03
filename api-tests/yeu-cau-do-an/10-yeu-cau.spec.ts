import { test, expect, type Page, type APIRequestContext } from '@playwright/test';
import ExcelJS from 'exceljs';
import fs from 'node:fs';
import path from 'node:path';
import { admin, anDanh, giamDoc, loi, nhanVien, ok, taoSanPhamCoTon, thuKho } from '../tests/helpers';

// Moi test ung voi 1 yeu cau do an. Chay theo thu tu tren CSDL test VUA TAO (yeu cau 1 xet du lieu mau).
const STAFF = 'http://localhost:5176';
const WEB = 'http://localhost:5175';
const GOC = path.resolve(__dirname, '../..');
const XLSX = 'application/vnd.openxmlformats-officedocument.spreadsheetml.sheet';

const ton = async (api: APIRequestContext, maSp: string) => (await ok(await api.get(`/api/san-pham/${maSp}`))).soLuong as number;

async function vaoStaff(page: Page, ten: string, trang: string) {
  await page.goto(STAFF);
  await page.getByLabel('Tên đăng nhập').fill(ten);
  await page.getByLabel('Mật khẩu').fill('123456');
  await page.getByRole('button', { name: 'Đăng nhập' }).click();
  await expect(page.getByRole('button', { name: 'Tài khoản' })).toBeVisible();
  await page.goto(`${STAFF}${trang}`);
}
async function chup(page: Page, ten: string) {
  await test.info().attach(ten, { body: await page.screenshot(), contentType: 'image/png' });
}
function cacFile(thuMuc: string, duoi: string): string[] {
  return fs.readdirSync(thuMuc, { withFileTypes: true }).flatMap((f) => {
    if (['bin', 'obj', 'node_modules'].includes(f.name)) return [];
    const p = path.join(thuMuc, f.name);
    return f.isDirectory() ? cacFile(p, duoi) : p.endsWith(duoi) ? [p] : [];
  });
}

test('YC1. CSDL không lủng: khách nào cũng có hóa đơn, NCC nào cũng có phiếu nhập, hóa đơn nào cũng có chi tiết', async () => {
  const ad = await admin();
  const [khs, hds, nccs, pns] = await Promise.all(['khach-hang', 'hoa-don', 'nha-cung-cap', 'phieu-nhap'].map(async (u) => ok(await ad.get(`/api/${u}`))));
  expect(khs.length).toBeGreaterThan(0);
  const khCoHd = new Set(hds.map((h: any) => h.maKh));
  expect(khs.filter((k: any) => !khCoHd.has(k.maKh)).map((k: any) => k.maKh), 'khách không có hóa đơn').toEqual([]);
  const nccCoPn = new Set(pns.map((p: any) => p.maNcc));
  expect(nccs.filter((n: any) => !nccCoPn.has(n.maNcc)).map((n: any) => n.maNcc), 'NCC không có phiếu nhập').toEqual([]);
  for (const h of hds) {
    const ct = await ok(await ad.get(`/api/hoa-don/${h.maHoaDon}/chi-tiet`));
    expect(ct.length, `${h.maHoaDon} không có chi tiết`).toBeGreaterThan(0);
    expect(ct.reduce((s: number, c: any) => s + c.thanhTien, 0) - h.tienGiam, `${h.maHoaDon} lệch tổng tiền`).toBe(h.tongTien);
  }
});

test('YC2. Mô hình 3 lớp: giao diện chỉ gọi BLL, câu SQL chỉ chạy ở DAL', async () => {
  const thamChieu = (duAn: string) => [...fs.readFileSync(path.join(GOC, 'backend', duAn, `${duAn}.csproj`), 'utf8')
    .matchAll(/ProjectReference Include="\.\.\\(\w+)\\/g)].map((m) => m[1]).sort();
  expect(thamChieu('DTO')).toEqual([]);
  expect(thamChieu('DAL')).toEqual(['DTO']);
  expect(thamChieu('BLL')).toEqual(['DAL', 'DTO']);
  expect(thamChieu('AppAdmin')).toEqual(['BLL', 'DTO']);
  expect(thamChieu('WebApi')).toEqual(['BLL', 'DTO']);
  for (const lop of ['AppAdmin', 'WebApi'])
    for (const f of cacFile(path.join(GOC, 'backend', lop), '.cs'))
      expect(fs.readFileSync(f, 'utf8'), `${f} gọi thẳng CSDL`).not.toMatch(/using DAL;|new SqlConnection|using Dapper;/);
  const r = await (await anDanh()).get('/api/san-pham/SP001');
  expect(r.headers()['x-sql-vi-tri']).toMatch(/DAL.*\.cs:\d+/);   // luc chay that: SQL nam o DAL
});

test('YC3. Main-sub form: bấm hóa đơn là chi tiết hiện ngay bên phải', async ({ page }) => {
  await vaoStaff(page, 'thungan1', '/hoa-don');
  const dongs = page.getByRole('region', { name: 'Danh sách' }).locator('tbody tr.ant-table-row');
  const sub = page.getByRole('region', { name: 'Chi tiết' });
  await expect(dongs.nth(1)).toBeVisible();   // mo man hinh la co san danh sach
  for (const i of [1, 0]) {
    const ma = (await dongs.nth(i).locator('b').first().innerText()).trim();
    await dongs.nth(i).click();
    await expect(sub.locator('.ct-ma')).toContainText(ma);
    const ct = await ok(await (await nhanVien()).get(`/api/hoa-don/${ma}/chi-tiet`));
    await expect(sub.locator('tbody tr.ant-table-row')).toHaveCount(ct.length);
    await expect(sub.locator('.ant-table-tbody')).toContainText(ct[0].maSp);
  }
  await chup(page, 'main-sub hóa đơn');
});

test('YC4. Cập nhật số lượng: bán tại quầy trừ tồn, nhập hàng cộng tồn', async ({ page }) => {
  const ad = await admin();
  const sp = await taoSanPhamCoTon(ad, 10, 200000);
  await vaoStaff(page, 'thungan1', '/ban-hang');
  const o = page.getByLabel('Tìm sản phẩm');
  await o.fill(sp.maSp);
  await expect(page.locator('.pos-trai tbody tr.ant-table-row')).toHaveCount(1);
  await o.press('Enter');
  const dong = page.getByRole('list', { name: 'Giỏ hàng' }).getByRole('listitem');
  await expect(dong).toHaveCount(1);
  await dong.getByRole('button', { name: 'Tăng số lượng' }).click();
  await expect(page.locator('.tong-lon')).toContainText('400.000');
  await page.keyboard.press('F9');
  await page.getByRole('button', { name: 'Lập hóa đơn' }).click();
  await expect(page.getByText('Đã lập hóa đơn')).toBeVisible();
  await chup(page, 'bán 2 cái');
  expect(await ton(ad, sp.maSp), 'bán 2 thì tồn 10 -> 8').toBe(8);

  await ok(await (await thuKho()).post('/api/phieu-nhap', { data: { maNcc: 'NCC01', chiTiets: [{ maSp: sp.maSp, soLuong: 5, donGiaNhap: 100000 }] } }));
  expect(await ton(ad, sp.maSp), 'nhập 5 thì tồn 8 -> 13').toBe(13);
});

test('YC5. Tìm kiếm nâng cao: nhiều điều kiện, AND = giao, OR = hợp', async () => {
  const nv = await nhanVien();
  const tatCa = await ok(await nv.get('/api/hoa-don'));
  const tim = async (khopTatCa: boolean) => (await ok(await nv.post('/api/tim-kiem/hoa-don', { data: { khopTatCa, dieuKiens: [
    { truong: 'tong_tien', toanTu: '>=', giaTri: '1000000' }, { truong: 'phuong_thuc_tt', toanTu: 'IN', giaTri: 'COD, CHUYEN_KHOAN' }] } })))
    .map((h: any) => h.maHoaDon).sort();
  const a = (h: any) => h.tongTien >= 1000000;
  const b = (h: any) => ['COD', 'CHUYEN_KHOAN'].includes(h.phuongThucTt);
  const ma = (ds: any[]) => ds.map((h) => h.maHoaDon).sort();
  const giao = await tim(true);
  expect(giao.length).toBeGreaterThan(0);
  expect(giao).toEqual(ma(tatCa.filter((h: any) => a(h) && b(h))));
  expect(await tim(false)).toEqual(ma(tatCa.filter((h: any) => a(h) || b(h))));
});

test('YC6. Excel: xuất file; đọc file thì xem trước, hỏi xác nhận rồi mới ghi vào CSDL', async ({ page }) => {
  const ad = await admin();
  const sp = await taoSanPhamCoTon(ad, 3, 200000);
  const wb = new ExcelJS.Workbook();
  const ws = wb.addWorksheet('PN');
  ws.addRow(['Mã SP*', 'Số lượng*', 'Đơn giá nhập*']);
  ws.addRow([sp.maSp, 7, 90000]);
  ws.addRow(['SP999', 1, 1000]);
  await vaoStaff(page, 'thukho', '/nhap-hang');
  const [file] = await Promise.all([page.waitForEvent('download'), page.getByRole('button', { name: 'Xuất Excel' }).click()]);
  expect(file.suggestedFilename()).toMatch(/\.xlsx$/);
  expect(fs.readFileSync(await file.path()).subarray(0, 2).toString()).toBe('PK');

  await page.getByRole('button', { name: /Lập phiếu nhập/ }).click();
  const hop = page.getByRole('dialog', { name: 'Lập phiếu nhập hàng' });
  await hop.locator('input[type=file]').setInputFiles({ name: 'nhap.xlsx', mimeType: XLSX, buffer: Buffer.from(await wb.xlsx.writeBuffer()) });
  await expect(hop.getByText('1 dòng trong file bị bỏ qua')).toBeVisible();
  await expect(hop.getByText(/1 dòng hợp lệ/)).toBeVisible();
  expect(await ton(ad, sp.maSp), 'mới đọc file thì chưa ghi CSDL').toBe(3);
  await hop.getByRole('combobox', { name: 'Nhà cung cấp' }).click();
  await page.locator('.ant-select-dropdown:visible .ant-select-item-option').first().click();
  await hop.getByRole('button', { name: 'Lưu phiếu nhập' }).click();
  await expect(page.getByText(/Lưu phiếu nhập 630\.000/)).toBeVisible();
  await chup(page, 'hỏi trước khi nạp');
  await page.getByRole('button', { name: 'Quay lại' }).click();
  await expect(page.getByText(/Lưu phiếu nhập 630\.000/)).toBeHidden();
  expect(await ton(ad, sp.maSp), 'bấm Quay lại thì chưa ghi CSDL').toBe(3);
  await hop.getByRole('button', { name: 'Lưu phiếu nhập' }).click();
  await page.getByRole('button', { name: 'Lưu phiếu', exact: true }).click();
  await expect(page.getByText(/Đã lưu phiếu PN/)).toBeVisible();
  expect(await ton(ad, sp.maSp)).toBe(10);
});

test('YC7. Xuất PDF: hóa đơn, phiếu nhập, đơn hàng, báo cáo', async ({ page }) => {
  const ad = await admin();
  const dau = async (u: string) => (await ok(await ad.get(u)))[0];
  const urls = [
    `/api/hoa-don/${(await dau('/api/hoa-don')).maHoaDon}/pdf`,
    `/api/phieu-nhap/${(await dau('/api/phieu-nhap')).maPhieuNhap}/pdf`,
    `/api/don-hang/${(await dau('/api/don-hang')).maDon}/pdf`,
    '/api/thong-ke/thu-chi?kieu=QUY&nam=2025&dinhDang=pdf',
  ];
  for (const u of urls) {
    const r = await ad.get(u);
    expect(r.status(), u).toBe(200);
    expect((await r.body()).subarray(0, 4).toString(), u).toBe('%PDF');
  }
  await vaoStaff(page, 'thungan1', '/hoa-don');
  const [r] = await Promise.all([page.waitForResponse((x) => /\/api\/hoa-don\/\w+\/pdf/.test(x.url()) && x.request().method() === 'GET'),
    page.getByRole('button', { name: 'In hóa đơn' }).click()]);
  expect(r.status()).toBe(200);
});

test('YC8. Tiện dụng: thao tác bằng bàn phím, không cần chuột', async ({ page }) => {
  await vaoStaff(page, 'thungan1', '/hoa-don');
  const ma = page.getByRole('region', { name: 'Chi tiết' }).locator('.ct-ma');
  await expect(ma).toBeVisible();
  const truoc = await ma.innerText();
  await page.keyboard.press('ArrowDown');
  await expect(ma).not.toHaveText(truoc);
  await page.keyboard.press('?');
  await expect(page.getByRole('dialog', { name: 'Phím tắt bàn phím' })).toBeVisible();
  await chup(page, 'bảng phím tắt');
  await page.keyboard.press('Escape');
  await page.goto(`${STAFF}/ban-hang`);
  await expect(page.getByLabel('Tìm sản phẩm')).toBeFocused();   // mo man hinh la go duoc ngay
  await page.keyboard.press('F4');
  await expect(page.getByLabel('Số điện thoại khách')).toBeFocused();
});

test('YC9. Logic nghiệp vụ: phải chọn sản phẩm (và size) trước rồi mới đặt được', async ({ page }) => {
  const sp = (await ok(await (await anDanh()).get('/api/san-pham?chiDangBan=true'))).find((s: any) => s.soLuong >= 3 && s.kichCo && s.mauSac);
  await page.goto(`${WEB}/san-pham/${sp.maSp}`);
  await page.getByRole('button', { name: 'Thêm vào giỏ hàng' }).click();
  await expect(page.getByRole('alert').filter({ hasText: 'Vui lòng chọn kích cỡ.' })).toBeVisible();
  await page.getByRole('button', { name: 'Mua ngay' }).click();
  await expect(page).toHaveURL(/\/san-pham\//);                   // chua chon size thi khong sang thanh toan
  await chup(page, 'chưa chọn size');
  await page.locator('label', { has: page.locator('input[name="size"]') }).filter({ hasText: new RegExp(`^${sp.kichCo}`) }).click();
  await page.getByRole('button', { name: 'Thêm vào giỏ hàng' }).click();
  await expect(page.getByText(/Đã thêm vào giỏ/)).toBeVisible();

  const nv = await nhanVien();
  await loi(await nv.post('/api/hoa-don/ban-tai-quay', { data: { dongHangs: [] } }), 400);
  await loi(await (await thuKho()).post('/api/phieu-nhap', { data: { maNcc: 'NCC01', chiTiets: [] } }), 400, /chưa có sản phẩm/);
  await vaoStaff(page, 'thungan1', '/ban-hang');
  await expect(page.getByRole('button', { name: /^Thanh toán/ })).toBeDisabled();   // gio trong: khoa nut
});

test('YC10. Thống kê: thu, chi, thu trừ chi theo tháng / quý / năm (3 năm gần nhất) và top 10 sản phẩm theo quý', async () => {
  const gd = await giamDoc();
  const nay = new Date().getFullYear();
  const tong = (b: any) => b.dongs.at(-1).giaTris;
  for (const nam of [nay - 2, nay - 1, nay]) {
    const bang = await Promise.all(['THANG', 'QUY', 'NAM'].map(async (k) => ok(await gd.get(`/api/thong-ke/thu-chi?kieu=${k}&nam=${nam}`))));
    for (const b of bang) {
      expect(b.cots).toEqual(['Tổng thu', 'Tổng chi', 'Lợi nhuận']);
      for (const d of b.dongs) expect(d.giaTris[2], `${d.nhan}: lợi nhuận = thu - chi`).toBe(d.giaTris[0] - d.giaTris[1]);
      expect(tong(b)).toEqual(tong(bang[2]));                      // cong 12 thang = cong 4 quy = ca nam
    }
    const hds = await ok(await gd.get(`/api/hoa-don?tuNgay=${nam}-01-01&denNgay=${nam}-12-31&trangThai=DA_THANH_TOAN`));
    expect(hds.length, `năm ${nam} có hóa đơn`).toBeGreaterThan(0);
    expect(tong(bang[2])[0], `tổng thu ${nam} = tổng hóa đơn`).toBe(hds.reduce((s: number, h: any) => s + h.tongTien, 0));
  }

  // Top 10 san pham x 4 quy: tu cong lai tu tung dong hoa don roi doi chieu voi bao cao
  const nam = nay - 1;
  const gom = new Map<string, number[]>();
  for (const h of await ok(await gd.get(`/api/hoa-don?tuNgay=${nam}-01-01&denNgay=${nam}-12-31&trangThai=DA_THANH_TOAN`)))
    for (const c of await ok(await gd.get(`/api/hoa-don/${h.maHoaDon}/chi-tiet`))) {
      const q = gom.get(c.maSp) ?? [0, 0, 0, 0, 0];
      q[Math.floor((Number(h.ngayLap.slice(5, 7)) - 1) / 3)] += c.thanhTien;
      q[4] += c.thanhTien;
      gom.set(c.maSp, q);
    }
  const bc = await ok(await gd.get(`/api/thong-ke/san-pham?nam=${nam}`));
  expect(bc.cots).toEqual(['Quý 1', 'Quý 2', 'Quý 3', 'Quý 4', 'Tổng cộng']);
  const top = bc.dongs.slice(0, 10);
  expect(top).toHaveLength(10);
  for (const d of top) expect(d.giaTris, d.nhan).toEqual(gom.get(d.nhan.split(' - ')[0]));
  expect(top.map((d: any) => d.giaTris[4])).toEqual([...gom.values()].map((q) => q[4]).sort((x, y) => y - x).slice(0, 10));
});
