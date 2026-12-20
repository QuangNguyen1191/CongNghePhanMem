// Tao them du lieu test (~50 ban ghi moi chuc nang) cho CSDL QL_BanThoiTrang bang chinh cac ham BLL cua do an,
// nen du lieu luon dung quy tac: nhap hang cong ton, ban tru ton, hoa don tu tinh khuyen mai, doi tra dung han,
// huy don da tra tien tu sinh phieu hoan tien, diem khach tu tinh lai. Moi lan chay THEM 1 lo moi (khong xoa gi).
//
//   dotnet run --project du-lieu-test/TaoDuLieuTest -- [may_chu] [ten_csdl]
//   mac dinh: localhost  QL_BanThoiTrang
//   chi them khuyen mai (40 chuong trinh moi hinh thuc):  ... -- localhost QL_BanThoiTrang khuyen-mai [so_moi_loai]
//
// Thu tu: khuyen mai (5 hinh thuc, co KET_HOP) -> nha cung cap -> SKU moi (size moi cua mau co san, dung lai anh)
//   -> phieu nhap -> khach hang -> hoa don tai quay -> doi tra -> don online (du trang thai) -> huy don + hoan tien
//   -> nhan vien + tai khoan -> gio hang.
using System.Text;
using BLL;
using DAL;
using DTO;

Console.OutputEncoding = Encoding.UTF8;
var may = args.Length > 0 ? args[0] : "localhost";
var csdl = args.Length > 1 ? args[1] : "QL_BanThoiTrang";
KetNoi.ChuoiKetNoi = $"Server={may};Database={csdl};Trusted_Connection=True;TrustServerCertificate=True";
Console.WriteLine($"Tạo dữ liệu test vào {csdl} trên {may}");

var r = new Random(20261220);
T Chon<T>(IReadOnlyList<T> ds) => ds[r.Next(ds.Count)];
var ketQua = new List<(string Muc, int Dat, int Loi)>();
var loiMau = new List<string>();

// Chay n lan 1 viec; viec nao vi pham quy tac thi ghi loi, khong dung ca chuong trinh
int Lam(string muc, int n, Func<int, bool> viec)
{
    int dat = 0, loi = 0;
    for (var i = 0; i < n; i++)
    {
        try { if (viec(i)) dat++; }
        catch (LoiNghiepVu e) { loi++; if (loiMau.Count < 40) loiMau.Add($"{muc} #{i + 1}: {e.Message}"); }
    }
    ketQua.Add((muc, dat, loi));
    Console.WriteLine($"  {muc,-38} {dat,4} đạt {(loi > 0 ? $"· {loi} bị chặn" : "")}");
    return dat;
}

const string MaNv = "NV002";          // quan ly cua hang: lap phieu, xu ly don
var hoTenHo = new[] { "Nguyễn", "Trần", "Lê", "Phạm", "Hoàng", "Huỳnh", "Phan", "Vũ", "Võ", "Đặng", "Bùi", "Đỗ", "Hồ", "Ngô", "Dương", "Lý" };
var hoTenDem = new[] { "Văn", "Thị", "Minh", "Ngọc", "Thanh", "Hữu", "Quốc", "Thu", "Gia", "Bảo", "Đức", "Phương", "Kim", "Anh" };
var hoTenTen = new[] { "An", "Bình", "Châu", "Dũng", "Giang", "Hà", "Hải", "Hạnh", "Hiếu", "Hòa", "Huy", "Khang", "Khoa", "Lan", "Linh",
    "Long", "Mai", "Minh", "My", "Nam", "Nga", "Nhi", "Phát", "Phúc", "Quân", "Quỳnh", "Sơn", "Tâm", "Thảo", "Thịnh", "Trang", "Tú", "Vy", "Yến" };
var tinhs = new[] { "TP Hồ Chí Minh", "Hà Nội", "Đà Nẵng", "Cần Thơ", "Hải Phòng", "Bình Dương", "Đồng Nai", "Khánh Hòa", "Lâm Đồng", "Thừa Thiên Huế", "Bà Rịa - Vũng Tàu", "Long An" };
var duongs = new[] { "Lê Lợi", "Nguyễn Huệ", "Trần Hưng Đạo", "Hai Bà Trưng", "Lý Thường Kiệt", "Điện Biên Phủ", "Cách Mạng Tháng 8", "Võ Văn Tần", "Pasteur", "Nam Kỳ Khởi Nghĩa" };
string HoTen() => $"{Chon(hoTenHo)} {Chon(hoTenDem)} {Chon(hoTenTen)}";
string KhongDau(string s)
{
    var d = s.Normalize(NormalizationForm.FormD);
    var sb = new StringBuilder();
    foreach (var c in d) if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark) sb.Append(c);
    return sb.ToString().Replace('đ', 'd').Replace('Đ', 'D');
}
string DiaChi(string tinh) => $"{r.Next(1, 400)} {Chon(duongs)}, {tinh}";
var khDal = new KhachHangDAL();
var dauSo = new[] { "090", "091", "093", "094", "096", "097", "098", "032", "033", "035", "037", "038", "070", "077", "079", "081", "083", "085", "086", "088" };
string SdtMoi()
{
    while (true)
    {
        var s = Chon(dauSo) + r.Next(1_000_000, 9_999_999);
        if (khDal.LayTheoSdt(s) == null) return s;
    }
}
var lo = DateTime.Now.ToString("MMddHHmm");      // dau moi lo de ma voucher / ten dang nhap / email khong trung giua cac lan chay

// ===================================================================== 1. KHUYEN MAI (50, ca 5 hinh thuc)
Console.WriteLine("1. Khuyến mãi");
var spBan = new SanPhamBLL().LayTatCa(true).Where(s => s.SoLuong > 0).ToList();
var kmBll = new KhuyenMaiBLL();
var homNay = DateTime.Today;
var voucherDangChay = new List<string>();
var tenKm = new[] { "Xả hàng cuối mùa", "Ưu đãi cuối tuần", "Tri ân khách hàng", "Sinh nhật cửa hàng", "Black Friday", "Giáng sinh an lành",
    "Chào năm mới", "Tết sum vầy", "Back to school", "Ngày hội UNIQLO", "Flash sale giữa tháng", "Siêu sale 12.12" };
// ky: 0 = da ket thuc, 1 = dang chay, 2 = sap toi
(DateTime Bd, DateTime Kt) Ky(int ky) => ky switch
{
    0 => (homNay.AddDays(-r.Next(60, 400)), homNay.AddDays(-r.Next(1, 30))),
    1 => (homNay.AddDays(-r.Next(1, 20)), homNay.AddDays(r.Next(10, 60))),
    _ => (homNay.AddDays(r.Next(5, 40)), homNay.AddDays(r.Next(45, 90)))
};
List<CtKmSanPhamDTO> SpGiam(int n) => spBan.OrderBy(_ => r.Next()).Take(n).Select(s => new CtKmSanPhamDTO { MaSp = s.MaSp, PhanTramGiamGia = Chon(new[] { 5m, 10m, 15m, 20m }) }).ToList();
List<CtKmHoaDonDTO> MucHd() => new() { new() { MucApDungHoaDon = 500_000, PhanTramGiamGia = 3 }, new() { MucApDungHoaDon = 1_000_000 + r.Next(0, 5) * 500_000, PhanTramGiamGia = Chon(new[] { 5m, 7m, 8m }) } };
var soVoucher = 0;
List<CtKmVoucherDTO> Vouchers(int n) => Enumerable.Range(0, n).Select(_ => new CtKmVoucherDTO
{
    MaVoucher = $"{Chon(new[] { "XUAN", "HE", "THU", "DONG", "VIP", "SALE", "BAN", "MOI" })}{lo}{++soVoucher:00}",
    PhanTramGiamGia = Chon(new[] { 5m, 8m, 10m, 12m, 15m })
}).ToList();

// ---------------------------------------------------------------------------------------------------------------
// Che do CHI THEM KHUYEN MAI:  dotnet run --project du-lieu-test/TaoDuLieuTest -- localhost QL_BanThoiTrang khuyen-mai [so_moi_loai]
// Moi hinh thuc (SP, hoa don, voucher, ket hop, thanh vien moi) them so_moi_loai chuong trinh (mac dinh 40),
// chia deu dang chay / sap dien ra / da ket thuc. Chuong trinh dang chay uu tien giam cac SKU chua duoc giam (SKU moi nhat truoc),
// nen SKU vua them cung co gia khuyen mai tren web.
// Thanh vien moi chi co sap dien ra / da ket thuc: he thong chi ap 1 uu dai thanh vien moi dang chay (muc % cao nhat),
// them chuong trinh dang chay se thay uu dai dang dung tren web.
if (args.Length > 2 && args[2] == "khuyen-mai")
{
    var moiLoai = args.Length > 3 && int.TryParse(args[3], out var soNhap) ? soNhap : 40;
    var chuaGiam = new Queue<string>(DbHelper.Query<string>(@"SELECT s.ma_sp FROM SAN_PHAM s
        WHERE s.trang_thai = 'DANG_BAN' AND s.so_luong > 0
          AND NOT EXISTS (SELECT 1 FROM CT_KM_SAN_PHAM c JOIN KHUYEN_MAI k ON k.ma_km = c.ma_km
                          WHERE c.ma_sp = s.ma_sp AND @h BETWEEN k.ngay_bd AND k.ngay_kt)
        ORDER BY LEN(s.ma_sp) DESC, s.ma_sp DESC", new { h = homNay }));
    // n SP giam gia; chuong trinh dang chay lay truoc tu hang doi SKU chua giam, thieu thi chon ngau nhien
    List<CtKmSanPhamDTO> SpGiamUuTien(int n, bool dangChay)
    {
        var ma = new List<string>();
        while (dangChay && ma.Count < n && chuaGiam.Count > 0) ma.Add(chuaGiam.Dequeue());
        foreach (var s in spBan.OrderBy(_ => r.Next())) { if (ma.Count >= n) break; if (!ma.Contains(s.MaSp)) ma.Add(s.MaSp); }
        return ma.Select(m => new CtKmSanPhamDTO { MaSp = m, PhanTramGiamGia = Chon(new[] { 5m, 10m, 15m, 20m, 25m, 30m }) }).ToList();
    }
    var hinhThucs = new[] { "SAN_PHAM", "HOA_DON", "VOUCHER", "KET_HOP", "THANH_VIEN_MOI" };
    var tinhTrang = new[] { "đang chạy", "sắp diễn ra", "đã kết thúc" };
    Console.WriteLine($"Thêm {moiLoai} chương trình khuyến mãi cho mỗi hình thức");
    foreach (var hinhThuc in hinhThucs)
    {
        var dem = new int[3];
        Lam($"Khuyến mãi {hinhThuc}", moiLoai, i =>
        {
            // ky: 1 = dang chay, 2 = sap toi, 0 = da ket thuc (thanh vien moi: chi 2 hoac 0)
            var ky = hinhThuc == "THANH_VIEN_MOI" ? (i % 2 == 0 ? 2 : 0) : new[] { 1, 2, 0 }[i % 3];
            var (bd, kt) = Ky(ky);
            var dangChay = ky == 1;
            var k = new KhuyenMaiDTO { TenKm = $"{Chon(tenKm)} {bd:MM/yyyy}", HinhThuc = hinhThuc, NgayBd = bd, NgayKt = kt };
            switch (hinhThuc)
            {
                case "SAN_PHAM": k.SanPhams = SpGiamUuTien(r.Next(3, 7), dangChay); break;
                case "HOA_DON": k.MucHoaDons = MucHd(); break;
                case "VOUCHER": k.Vouchers = Vouchers(r.Next(1, 4)); break;
                case "KET_HOP":
                    // du 3 loai, hoac 2 trong 3 de thu ca truong hop thieu 1 loai
                    var bo = i % 4;
                    if (bo != 1) k.SanPhams = SpGiamUuTien(r.Next(2, 5), dangChay);
                    if (bo != 2) k.MucHoaDons = MucHd();
                    if (bo != 3) k.Vouchers = Vouchers(r.Next(1, 3));
                    break;
                default:
                    k.ThanhVienMoi = new CtKmThanhVienMoiDTO { SoDonDau = r.Next(1, 6), PhanTramGiamGia = Chon(new[] { 5m, 8m, 10m, 15m }), GiamToiDa = Chon(new[] { 50_000m, 100_000m, 150_000m }) };
                    break;
            }
            kmBll.Them(k);
            dem[ky == 1 ? 0 : ky == 2 ? 1 : 2]++;
            return true;
        });
        Console.WriteLine($"      {string.Join(", ", dem.Select((d, j) => $"{d} {tinhTrang[j]}").Where(s => !s.StartsWith("0 ")))}");
    }
    Console.WriteLine();
    Console.WriteLine($"Xong: {ketQua.Sum(k => k.Dat)} chương trình đạt, {ketQua.Sum(k => k.Loi)} bị quy tắc nghiệp vụ chặn.");
    foreach (var l in loiMau) Console.WriteLine("  - " + l);
    return;
}

Lam("Khuyến mãi (5 hình thức)", 50, i =>
{
    // 10 SP, 10 HD, 15 voucher, 10 ket hop, 5 thanh vien moi (da ket thuc: khong doi gia demo)
    var hinhThuc = i < 10 ? "SAN_PHAM" : i < 20 ? "HOA_DON" : i < 35 ? "VOUCHER" : i < 45 ? "KET_HOP" : "THANH_VIEN_MOI";
    // phan lon da ket thuc / sap toi, it chuong trinh dang chay de gia tren web demo khong bi giam lung tung
    var ky = hinhThuc == "THANH_VIEN_MOI" ? 0 : (hinhThuc is "VOUCHER" or "KET_HOP" && i % 5 == 0) ? 1 : i % 3 == 0 ? 2 : 0;
    var (bd, kt) = Ky(ky);
    var k = new KhuyenMaiDTO { TenKm = $"{Chon(tenKm)} {bd:MM/yyyy}", HinhThuc = hinhThuc, NgayBd = bd, NgayKt = kt };
    switch (hinhThuc)
    {
        case "SAN_PHAM": k.SanPhams = SpGiam(r.Next(3, 8)); break;
        case "HOA_DON": k.MucHoaDons = MucHd(); break;
        case "VOUCHER": k.Vouchers = Vouchers(r.Next(1, 4)); break;
        case "KET_HOP": k.SanPhams = SpGiam(r.Next(2, 5)); k.MucHoaDons = MucHd(); k.Vouchers = Vouchers(r.Next(1, 3)); break;
        default: k.ThanhVienMoi = new CtKmThanhVienMoiDTO { SoDonDau = r.Next(1, 4), PhanTramGiamGia = Chon(new[] { 5m, 10m }), GiamToiDa = 100_000 }; break;
    }
    kmBll.Them(k);
    if (ky == 1) voucherDangChay.AddRange(k.Vouchers.Select(v => v.MaVoucher));
    return true;
});

// ===================================================================== 2. NHA CUNG CAP (50)
Console.WriteLine("2. Nhà cung cấp, sản phẩm, nhập hàng");
var nccBll = new NhaCungCapBLL();
var loaiCty = new[] { "Công ty TNHH Dệt may", "Công ty CP May mặc", "Công ty TNHH Thời trang", "Xưởng may", "Công ty TNHH Sợi", "Công ty CP Vải" };
var tenCty = new[] { "Phương Nam", "Sài Gòn Xanh", "Thành Công", "Việt Tiến", "Hòa Bình", "Đông Á", "An Phước", "Nhà Bè", "Tân Thành", "Phong Phú", "Hưng Thịnh", "Minh Long", "Kim Ngân", "Bảo Châu" };
var nccMoi = new List<string>();
Lam("Nhà cung cấp", 50, i =>
{
    var ten = $"{Chon(loaiCty)} {Chon(tenCty)} {i + 1}";
    var n = nccBll.Them(new NhaCungCapDTO
    {
        TenNcc = ten, DiaChi = DiaChi(Chon(tinhs)), Sdt = "028" + r.Next(30_000_000, 39_999_999),
        Email = $"lienhe.{lo}{i:00}@{KhongDau(Chon(tenCty)).Replace(" ", "").ToLower()}.vn", MaSoThue = $"03{lo[2..]}{i:00}", TrangThai = "HOP_TAC"   // 10 so: 03 + ddHHmm cua lo + so thu tu
    });
    nccMoi.Add(n.MaNcc);
    return true;
});

// ===================================================================== 3. SKU MOI (50): size moi cua mau co san, dung lai anh cua mau do
var spBll = new SanPhamBLL();
var tatCaSp = spBll.LayTatCa();
string[] SizeMoi(string? co) => co switch
{
    null => Array.Empty<string>(),
    _ when co.EndsWith("cm") => new[] { "70cm", "88cm" },
    _ when int.TryParse(co, out _) => new[] { "33", "34" },
    _ => new[] { "XXL", "3XL" }
};
var skuMoi = new List<SanPhamDTO>();
foreach (var g in tatCaSp.Where(s => s.TrangThai == "DANG_BAN").GroupBy(s => (s.TenSp, s.MauSac)).OrderBy(_ => r.Next()))
{
    var mau = g.First();
    foreach (var co in SizeMoi(mau.KichCo))
        if (skuMoi.Count < 50 && tatCaSp.All(s => !(s.TenSp == mau.TenSp && s.MauSac == mau.MauSac && s.KichCo == co)))
            skuMoi.Add(new SanPhamDTO
            {
                TenSp = mau.TenSp, MaLoaiSp = mau.MaLoaiSp, ChatLieu = mau.ChatLieu, MoTa = mau.MoTa, DonGia = mau.DonGia,
                SoLuong = 0, TrangThai = "DANG_BAN", HinhAnh = mau.HinhAnh, KichCo = co, MauSac = mau.MauSac
            });
}
var daThemSku = skuMoi.Count == 0 ? new List<SanPhamDTO>() : spBll.ThemNhieu(skuMoi);   // them ca lo trong 1 giao dich
ketQua.Add(("Sản phẩm (SKU size mới)", daThemSku.Count, 0));
Console.WriteLine($"  {"Sản phẩm (SKU size mới)",-38} {daThemSku.Count,4} đạt ");

// ===================================================================== 4. PHIEU NHAP (50): moi NCC moi 1 phieu, SKU moi nhap nhieu de ban / doi
var pnBll = new PhieuNhapBLL();
var skuNhap = daThemSku.Concat(spBan.OrderBy(_ => r.Next()).Take(60)).ToList();
var soPn = Lam("Phiếu nhập", Math.Min(50, nccMoi.Count), i =>
{
    var dongs = new List<ChiTietPhieuNhapDTO>();
    var sku = i < daThemSku.Count ? daThemSku[i] : null;      // SKU moi nao cung duoc nhap it nhat 1 lan
    if (sku != null) dongs.Add(new() { MaSp = sku.MaSp, SoLuong = r.Next(30, 61), DonGiaNhap = Math.Round(sku.DonGia * 0.55m / 1000) * 1000 });
    foreach (var s in skuNhap.Where(s => s.MaSp != sku?.MaSp).OrderBy(_ => r.Next()).Take(r.Next(1, 4)))
        dongs.Add(new() { MaSp = s.MaSp, SoLuong = r.Next(10, 41), DonGiaNhap = Math.Round(s.DonGia * 0.55m / 1000) * 1000 });
    pnBll.Lap(nccMoi[i], MaNv, dongs);
    return true;
});

// ===================================================================== 5. KHACH HANG (50) tai quay
Console.WriteLine("3. Khách hàng, hóa đơn, đổi trả");
var khBll = new KhachHangBLL();
var khMoi = new List<KhachHangDTO>();
Lam("Khách hàng", 50, i =>
{
    var ten = HoTen();
    var tinh = Chon(tinhs);
    khMoi.Add(khBll.ThemTaiQuay(new KhachHangDTO
    {
        HoTen = ten, Sdt = SdtMoi(), Email = $"{KhongDau(ten).ToLower().Replace(" ", ".")}.{lo}{i:00}@gmail.com",
        NgaySinh = new DateTime(r.Next(1970, 2006), r.Next(1, 13), r.Next(1, 28)), DiaChi = DiaChi(tinh), TinhThanh = tinh
    }));
    return true;
});

// ===================================================================== 6. HOA DON TAI QUAY (50): moi khach moi 1 hoa don, SKU moi nao cung ban it nhat 1 cai
var hdBll = new HoaDonBLL();
var hdMoi = new List<HoaDonDTO>();
var conHang = () => new SanPhamBLL().LayTatCa(true).Where(s => s.SoLuong >= 5).ToList();
var khoBan = conHang();
var thanhToan = new[] { "TIEN_MAT", "TIEN_MAT", "CHUYEN_KHOAN" };   // ban tai quay chi nhan tien mat / chuyen khoan
Lam("Hóa đơn tại quầy", Math.Min(50, khMoi.Count), i =>
{
    var dongs = new List<DongHangDTO>();
    if (i < daThemSku.Count) dongs.Add(new() { MaSp = daThemSku[i].MaSp, SoLuong = r.Next(1, 3) });
    foreach (var s in khoBan.Where(s => dongs.All(d => d.MaSp != s.MaSp)).OrderBy(_ => r.Next()).Take(r.Next(1, 3)))
        dongs.Add(new() { MaSp = s.MaSp, SoLuong = r.Next(1, 3) });
    var voucher = voucherDangChay.Count > 0 && i % 4 == 0 ? Chon(voucherDangChay) : null;
    hdMoi.Add(hdBll.BanTaiQuay(new BanTaiQuayDTO { MaKh = khMoi[i].MaKh, PhuongThucTt = Chon(thanhToan), MaVoucher = voucher, DongHangs = dongs }, MaNv));
    return true;
});

// ===================================================================== 7. DOI TRA (50) tren hoa don vua lap: DOI sang size khac cung mau / TRA, du trang thai
var dtBll = new DoiTraBLL();
var tatCaSp2 = new SanPhamBLL().LayTatCa(true);
Lam("Đổi trả", Math.Min(50, hdMoi.Count), i =>
{
    var hd = hdBll.LayTheoMa(hdMoi[i].MaHoaDon);
    var dong = Chon(hd.ChiTiets);
    string? doiSang = null;
    if (i % 2 == 0)
        doiSang = tatCaSp2.Where(s => s.TenSp == dong.TenSp && s.MaSp != dong.MaSp && s.SoLuong > 2).Select(s => s.MaSp).FirstOrDefault();
    var loai = doiSang != null ? "DOI" : "TRA";
    var lyDo = loai == "DOI" ? Chon(new[] { "Size không vừa", "Muốn đổi size lớn hơn", "Mặc chật" }) : Chon(new[] { "Không vừa ý", "Sản phẩm lỗi đường may", "Mua nhầm màu" });
    var dt = dtBll.GuiYeuCau(hd.MaHoaDon, loai, lyDo, new() { new() { MaSp = dong.MaSp, SoLuong = 1, MaSpDoi = doiSang } }, null);
    switch (i % 5)
    {
        case 1: dtBll.Duyet(dt.MaDoiTra, MaNv); break;
        case 2: case 3: dtBll.HoanTat(dt.MaDoiTra, MaNv); break;
        case 4: dtBll.TuChoi(dt.MaDoiTra, MaNv); break;
    }
    return true;
});

// ===================================================================== 8. DON ONLINE (50) cua khach co tai khoan, du trang thai
Console.WriteLine("4. Đơn online, hoàn tiền");
var tkDal = new TaiKhoanDAL();
var khTaiKhoan = khBll.LayTatCa().Where(k => k.MaTk != null && tkDal.LayTheoMa(k.MaTk)?.TrangThai == "HOAT_DONG").ToList();
var gioBll = new GioHangBLL();
var donBll = new DonDatHangBLL();
DonDatHangDTO DatDon(KhachHangDTO kh, string pt)
{
    gioBll.XoaHet(kh.MaKh);
    foreach (var s in conHang().OrderBy(_ => r.Next()).Take(r.Next(1, 4))) gioBll.Them(kh.MaKh, s.MaSp, r.Next(1, 3));
    var voucher = voucherDangChay.Count > 0 && r.Next(4) == 0 ? Chon(voucherDangChay) : null;
    return donBll.DatHang(kh.MaKh, new DatHangDTO { DiaChiGiao = kh.DiaChi ?? DiaChi(Chon(tinhs)), SdtNhan = kh.Sdt ?? SdtMoi(), TenNguoiNhan = kh.HoTen, PhuongThucTt = pt, MaVoucher = voucher });
}
if (khTaiKhoan.Count > 0)
{
    Lam("Đơn online (đủ trạng thái)", 50, i =>
    {
        var kh = khTaiKhoan[i % khTaiKhoan.Count];
        var don = DatDon(kh, Chon(new[] { "COD", "COD", "CHUYEN_KHOAN", "ONLINE" }));
        // 0-11 cho xac nhan | 12-21 da xac nhan | 22-31 dang giao | 32-43 hoan tat | 44-46 tu choi | 47-49 khach huy
        if (i >= 44 && i <= 46) { donBll.TuChoi(don.MaDon, MaNv); return true; }
        if (i >= 47) { donBll.KhachHuy(kh.MaKh, don.MaDon, "Đổi ý, không mua nữa"); return true; }
        if (i >= 12) donBll.XacNhan(don.MaDon, MaNv);
        if (i >= 22) donBll.GiaoHang(don.MaDon, MaNv);
        if (i >= 32) donBll.HoanTat(don.MaDon, MaNv);
        return true;
    });

    // ===================================================================== 9. HOAN TIEN (50): don da tra truoc, khach xin huy, cua hang duyet -> phieu hoan tien
    Lam("Hoàn tiền (đơn trả trước bị hủy)", 50, i =>
    {
        var kh = khTaiKhoan[(i + 3) % khTaiKhoan.Count];
        var don = DatDon(kh, i % 2 == 0 ? "CHUYEN_KHOAN" : "ONLINE");
        donBll.XacNhan(don.MaDon, MaNv);
        donBll.YeuCauHuy(kh.MaKh, don.MaDon, Chon(new[] { "Đặt nhầm size", "Tìm được chỗ rẻ hơn", "Không cần nữa", "Giao lâu quá" }));
        donBll.DuyetHuy(don.MaDon, MaNv);
        return true;
    });
    var htBll = new HoanTienBLL();
    var choHoan = htBll.LayDanhSach("CHO_HOAN").OrderBy(h => h.MaHoanTien).ToList();
    Lam("  đánh dấu đã hoàn (một nửa)", Math.Min(25, choHoan.Count), i =>
    {
        htBll.DaHoan(choHoan[i].MaHoanTien, MaNv, $"Đã chuyển khoản hoàn, mã GD FT{lo}{i:00}");
        return true;
    });
}

// ===================================================================== 10. NHAN VIEN + TAI KHOAN (50)
Console.WriteLine("5. Nhân viên, giỏ hàng");
var nvBll = new NhanVienBLL();
var chucVus = new[] { ("Thu ngân", "thungan"), ("Nhân viên bán hàng online", "online"), ("Thủ kho", "kho"), ("Nhân viên bán hàng tại quầy", "quay") };
Lam("Nhân viên + tài khoản", 50, i =>
{
    var ten = HoTen();
    var (cv, tienTo) = chucVus[i % chucVus.Length];
    nvBll.Them(new NhanVienDTO
    {
        HoTen = ten, ChucVu = cv, NgayVaoLam = homNay.AddDays(-r.Next(30, 1500)), Luong = r.Next(7, 16) * 1_000_000m,
        Sdt = SdtMoi(), Email = $"{KhongDau(ten).ToLower().Replace(" ", ".")}.{lo}{i:00}@uniqlo-demo.vn"
    }, $"{tienTo}{lo}{i:00}", "123456", "NHAN_VIEN");
    return true;
});

// ===================================================================== 11. GIO HANG (~50 dong) cua khach co tai khoan
Lam("Dòng giỏ hàng", khTaiKhoan.Count == 0 ? 0 : 50, i =>
{
    var kh = khTaiKhoan[i % khTaiKhoan.Count];
    if (i < khTaiKhoan.Count) gioBll.XoaHet(kh.MaKh);
    gioBll.Them(kh.MaKh, Chon(khoBan).MaSp, r.Next(1, 3));
    return true;
});

Console.WriteLine();
Console.WriteLine($"Xong: {ketQua.Sum(k => k.Dat)} bản ghi đạt, {ketQua.Sum(k => k.Loi)} bị quy tắc nghiệp vụ chặn.");
if (loiMau.Count > 0)
{
    Console.WriteLine("Các trường hợp bị chặn (đúng quy tắc, không phải lỗi chương trình):");
    foreach (var l in loiMau) Console.WriteLine("  - " + l);
}
