using BLL;
using DTO;

namespace Tests;

public class ThongKeTest : TestCoSo
{
    private readonly ThongKeBLL _bll = new();

    public ThongKeTest() => ThongKeBLL.XoaBoNhoDem();

    private static void GiongNhau(BangThongKeDTO a, BangThongKeDTO b)
    {
        Assert.Equal(a.Cots, b.Cots);
        Assert.Equal(a.Dongs.Select(d => d.Nhan), b.Dongs.Select(d => d.Nhan));
        for (var i = 0; i < a.Dongs.Count; i++) Assert.Equal(a.Dongs[i].GiaTris, b.Dongs[i].GiaTris);
    }

    private void HaiCachKhop(Func<string, BangThongKeDTO> tinh)
    {
        var moi = tinh(ThongKeBLL.TruyVanMoi);
        var taiSuDung = tinh(ThongKeBLL.TaiSuDung);
        Assert.NotEmpty(moi.Dongs);
        GiongNhau(moi, taiSuDung);
        Assert.True(moi.SoCauTruyVan >= 1);
        // lan 2 cach tai su dung khong chay them cau SQL nao
        Assert.Equal(0, tinh(ThongKeBLL.TaiSuDung).SoCauTruyVan);
    }

    [Fact] public void TongTienKhoang_5a() => HaiCachKhop(c => _bll.TongTienKhoang(new DateTime(2025, 1, 1), new DateTime(2025, 6, 30), c));
    [Fact] public void ThuChiTheoThang_5b() => HaiCachKhop(c => _bll.ThuChiLoiNhuan("THANG", 2025, c));
    [Fact] public void ThuChiTheoQuy_5b() => HaiCachKhop(c => _bll.ThuChiLoiNhuan("QUY", null, c));
    [Fact] public void ThuChiTheoNam_5b() => HaiCachKhop(c => _bll.ThuChiLoiNhuan("NAM", null, c));
    [Fact] public void ThuChi3NamGanNhat_5b() => HaiCachKhop(c => _bll.ThuChiLoiNhuan("THANG", null, c, ThongKeBLL.TuNamGanNhat));

    [Fact]
    public void ThuChi3NamGanNhat_ChiCoCacNamGanNhat_TongKhopTheoThang()
    {
        var tuNam = ThongKeBLL.TuNamGanNhat;
        var theoNam = _bll.ThuChiLoiNhuan("NAM", null, ThongKeBLL.TruyVanMoi, tuNam);
        var cacNam = theoNam.Dongs.Where(d => d.Nhan != ThongKeBLL.TongCong).Select(d => int.Parse(d.Nhan[^4..])).ToList();
        Assert.All(cacNam, n => Assert.InRange(n, tuNam, DateTime.Today.Year));
        Assert.True(cacNam.Count <= ThongKeBLL.SoNamGanNhat);
        // tong thu / chi 3 nam: tinh theo thang hay theo nam phai bang nhau
        var theoThang = _bll.ThuChiLoiNhuan("THANG", null, ThongKeBLL.TaiSuDung, tuNam);
        Assert.Equal(theoNam.Dongs.Last().GiaTris, theoThang.Dongs.Last().GiaTris);
    }
    [Fact] public void NhanVienNam_5c() => HaiCachKhop(_bll.TheoNhanVienNam);
    [Fact] public void KhachHangQuy_5d() => HaiCachKhop(c => _bll.TheoKhachHang(2025, c));
    [Fact] public void KhachHangNam_5d() => HaiCachKhop(c => _bll.TheoKhachHang(null, c));
    [Fact] public void SanPhamQuy_5e() => HaiCachKhop(c => _bll.TheoSanPhamQuy(2025, c));

    [Fact]
    public void DongTongCong_BangTongCacDong()
    {
        var b = _bll.TheoNhanVienNam(ThongKeBLL.TruyVanMoi);
        var tong = b.Dongs.Last();
        Assert.Equal(ThongKeBLL.TongCong, tong.Nhan);
        Assert.Equal(b.Dongs.SkipLast(1).Sum(d => d.GiaTris[^1]), tong.GiaTris[^1]);
        // tong ca bang = tong tat ca hoa don da thanh toan
        var tatCa = new HoaDonBLL().LayDanhSach(trangThai: "DA_THANH_TOAN").Sum(h => h.TongTien);
        Assert.Equal(tatCa, tong.GiaTris[^1]);
    }

    [Fact]
    public void ThuChi_LoiNhuanBangThuTruChi()
    {
        foreach (var d in _bll.ThuChiLoiNhuan("QUY", 2025, ThongKeBLL.TruyVanMoi).Dongs)
            Assert.Equal(d.GiaTris[0] - d.GiaTris[1], d.GiaTris[2]);
    }
}

public class TimKiemTest : TestCoSo
{
    private readonly TimKiemBLL _bll = new();

    private static TimKiemNangCaoDTO Dk(bool and, params (string, string, string)[] ds) => new()
    {
        KhopTatCa = and, DieuKiens = ds.Select(d => new DieuKienTimDTO { Truong = d.Item1, ToanTu = d.Item2, GiaTri = d.Item3 }).ToList()
    };

    [Fact]
    public void HoaDon_SoSanhLonNho_HaiCachGiongNhau()
    {
        var dk = Dk(true, ("tong_tien", ">=", "1000000"), ("ngay_lap", ">=", "01/01/2025"), ("ngay_lap", "<", "01/01/2026"));
        var moi = _bll.TimHoaDon(dk);
        var loc = _bll.LocHoaDon(new HoaDonBLL().LayDanhSach(), dk);
        Assert.NotEmpty(moi);
        Assert.All(moi, h => Assert.True(h.TongTien >= 1_000_000 && h.NgayLap.Year == 2025));
        Assert.Equal(moi.Select(h => h.MaHoaDon).OrderBy(x => x), loc.Select(h => h.MaHoaDon).OrderBy(x => x));
    }

    // % _ [ trong tu khoa la ky tu thuong o ca 2 che do (truoc day SQL coi la ky tu dai dien: "HD_00" ra 99 HD, loc ra 0)
    [Theory]
    [InlineData("HD_00")]
    [InlineData("%")]
    [InlineData("[")]
    [InlineData("HD000")]
    public void HoaDon_TuKhoaCoKyTuDacBiet_HaiCachGiongNhau(string tuKhoa)
    {
        var dk = Dk(true, ("ma_hoa_don", "LIKE", tuKhoa));
        var moi = _bll.TimHoaDon(dk).Select(h => h.MaHoaDon).OrderBy(x => x).ToList();
        var loc = _bll.LocHoaDon(new HoaDonBLL().LayDanhSach(), dk).Select(h => h.MaHoaDon).OrderBy(x => x).ToList();
        Assert.Equal(moi, loc);
        Assert.All(moi, ma => Assert.Contains(tuKhoa, ma));
    }

    [Theory]
    [InlineData("_")]
    [InlineData("%")]
    public void SanPham_TuKhoaCoKyTuDacBiet_KhongPhaiKyTuDaiDien(string tuKhoa) =>
        Assert.All(new SanPhamBLL().TimKiem(tuKhoa),
            s => Assert.True(s.TenSp.Contains(tuKhoa) || s.MaSp.Contains(tuKhoa) || (s.MauSac ?? "").Contains(tuKhoa)));

    [Fact]
    public void KhachHang_HcmHoacHn_Hop()
    {
        var hop = _bll.TimKhachHang(Dk(false, ("tinh_thanh", "=", "TP Hồ Chí Minh"), ("tinh_thanh", "=", "Hà Nội")));
        var union = new KhachHangBLL().TheoHaiTinhHop("TP Hồ Chí Minh", "Hà Nội");
        var inList = _bll.TimKhachHang(Dk(true, ("tinh_thanh", "IN", "TP Hồ Chí Minh, Hà Nội")));
        Assert.NotEmpty(hop);
        Assert.Equal(union.Select(k => k.MaKh), hop.Select(k => k.MaKh));
        Assert.Equal(union.Select(k => k.MaKh), inList.Select(k => k.MaKh));
    }

    [Fact]
    public void HoaDon_KhachHcm_VaTongTienLon_Giao()
    {
        var kq = _bll.TimHoaDon(Dk(true, ("tinh_thanh", "=", "TP Hồ Chí Minh"), ("tong_tien", ">", "500000")));
        Assert.All(kq, h => Assert.True(h.TinhThanhKhach == "TP Hồ Chí Minh" && h.TongTien > 500_000));
    }

    [Theory]
    [InlineData("tong_tien; DROP TABLE HOA_DON", "=", "1")]
    [InlineData("tong_tien", "= 1 OR 1", "1")]
    [InlineData("tong_tien", ">", "abc")]
    [InlineData("tong_tien", "LIKE", "1")]
    public void DieuKienKhongHopLe_BiChan(string truong, string toanTu, string giaTri) =>
        Assert.Throws<LoiNghiepVu>(() => _bll.TimHoaDon(Dk(true, (truong, toanTu, giaTri))));

    [Fact]
    public void GiaTriCoDauNhay_LaThamSo_KhongLoiSql() =>
        Assert.Empty(_bll.TimKhachHang(Dk(true, ("ho_ten", "LIKE", "x' OR '1'='1"))));
}

public class XuatFileTest : TestCoSo
{
    [Fact]
    public void Excel_FileMau_DocLaiDuoc()
    {
        var bll = new ExcelBLL();
        var kq = bll.DocSanPham(new MemoryStream(bll.MauSanPham()));
        Assert.Single(kq.HopLe);
        Assert.Empty(kq.Lois);
        Assert.Equal("LSP01", kq.HopLe[0].MaLoaiSp);
        Assert.Equal(249000, kq.HopLe[0].DonGia);

        var ct = bll.DocChiTietPhieuNhap(new MemoryStream(bll.MauChiTietPhieuNhap()));
        Assert.Single(ct.HopLe);
        Assert.Equal(20 * 120000, ct.HopLe[0].ThanhTien);

        var khach = bll.DocKhachHang(new MemoryStream(bll.MauKhachHang()));
        Assert.Equal(new DateTime(2000, 8, 15), khach.HopLe[0].NgaySinh);
    }

    [Fact]
    public void Excel_XuatDanhSach_DocLaiThayLoiThieuCot()
    {
        var bll = new ExcelBLL();
        var file = bll.XuatSanPham(new SanPhamBLL().LayTatCa());
        Assert.True(file.Length > 1000);
        // file xuat khong dung mau nhap -> bao thieu cot
        Assert.Throws<LoiNghiepVu>(() => bll.DocSanPham(new MemoryStream(file)));
        Assert.Throws<LoiNghiepVu>(() => bll.DocSanPham(new MemoryStream(new byte[] { 1, 2, 3 })));
        Assert.True(bll.XuatBangThongKe(new ThongKeBLL().TheoNhanVienNam(ThongKeBLL.TruyVanMoi)).Length > 1000);
    }

    // File Excel tu tao trong bo nho: dong 1 tieu de, cac dong sau du lieu
    private static MemoryStream TaoExcel(string[] tieuDe, params object[][] dongs)
    {
        using var wb = new ClosedXML.Excel.XLWorkbook();
        var ws = wb.Worksheets.Add("Data");
        for (var c = 0; c < tieuDe.Length; c++) ws.Cell(1, c + 1).Value = tieuDe[c];
        for (var r = 0; r < dongs.Length; r++)
            for (var c = 0; c < dongs[r].Length; c++)
                ws.Cell(r + 2, c + 1).Value = dongs[r][c] switch
                {
                    string s => s, int i => i, decimal m => m, _ => ClosedXML.Excel.Blank.Value
                };
        var ms = new MemoryStream();
        wb.SaveAs(ms);
        ms.Position = 0;
        return ms;
    }

    [Fact]
    public void Excel_CapNhatGia_TaiBangGia_DienGiaMoi_NapLai()
    {
        var bll = new ExcelBLL();
        var sps = new SanPhamBLL().LayTatCa(true).OrderBy(s => s.MaSp).Take(4).ToList();
        // file bang gia do app tao: doc lai ngay (chua dien gia moi) -> khong co dong nao can doi
        Assert.Equal(0, bll.DocCapNhatGia(new MemoryStream(bll.MauCapNhatGia(sps))).TongSoDong);

        var tieuDe = new[] { "Mã SP*", "Đơn giá mới*" };
        var kq = bll.DocCapNhatGia(TaoExcel(tieuDe,
            new object[] { sps[0].MaSp, sps[0].DonGia + 10000 },   // tang
            new object[] { sps[1].MaSp, sps[1].DonGia - 10000 },   // giam
            new object[] { sps[2].MaSp, sps[2].DonGia },           // bang gia cu -> bo qua
            new object[] { sps[3].MaSp, "" },                       // de trong -> bo qua
            new object[] { "SP999", 100000 },                       // loi
            new object[] { sps[0].MaSp, 1000 },                     // lap -> loi
            new object[] { sps[3].MaSp, -5 }));                     // am -> loi
        Assert.Equal(2, kq.HopLe.Count);
        Assert.Equal(3, kq.Lois.Count);
        Assert.Equal(10000, kq.HopLe[0].ChenhLech);

        try
        {
            Assert.Equal(2, bll.NhapCapNhatGia(kq.HopLe));
            Assert.Equal(sps[0].DonGia + 10000, new SanPhamBLL().LayTheoMa(sps[0].MaSp).DonGia);
            Assert.Equal(sps[1].DonGia - 10000, new SanPhamBLL().LayTheoMa(sps[1].MaSp).DonGia);
            Assert.Equal(sps[2].DonGia, new SanPhamBLL().LayTheoMa(sps[2].MaSp).DonGia);
        }
        finally
        {
            new SanPhamBLL().CapNhatGia(sps.Take(2).Select(s => new CapNhatGiaDTO { MaSp = s.MaSp, GiaMoi = s.DonGia }).ToList());
        }
    }

    [Fact]
    public void Excel_KhuyenMai_SanPham_Voucher_BatLoiTungDong()
    {
        var bll = new ExcelBLL();
        var ban = new SanPhamBLL().LayTatCa(true).OrderBy(s => s.MaSp).Take(2).ToList();
        var sp = bll.DocKmSanPham(TaoExcel(new[] { "Mã SP*", "% giảm*" },
            new object[] { ban[0].MaSp.ToLower(), 20 }, new object[] { ban[1].MaSp, 35 },
            new object[] { "SP999", 10 }, new object[] { ban[0].MaSp, 15 }, new object[] { ban[1].MaSp, 0 }));
        Assert.Equal(new[] { ban[0].MaSp, ban[1].MaSp }, sp.HopLe.Select(c => c.MaSp));
        Assert.Equal(3, sp.Lois.Count);
        Assert.Single(bll.DocKmSanPham(new MemoryStream(bll.MauKmSanPham())).HopLe);

        var vc = bll.DocVoucher(TaoExcel(new[] { "Mã voucher*", "% giảm*" },
            new object[] { "kol2027a", 15 }, new object[] { "KOL2027B", 10 },
            new object[] { "GIAM 20", 20 }, new object[] { "WELCOME10", 10 }, new object[] { "KOL2027A", 5 }), null);
        Assert.Equal(new[] { "KOL2027A", "KOL2027B" }, vc.HopLe.Select(v => v.MaVoucher));
        Assert.Equal(3, vc.Lois.Count);
        Assert.Contains(vc.Lois, l => l.ThongBao.Contains("WELCOME10"));
    }

    [Fact]
    public void Pdf_HoaDon_PhieuNhap_BaoCao()
    {
        var pdf = new PdfBLL();
        var hd = new HoaDonBLL().LayDanhSach(trangThai: "DA_THANH_TOAN").First();
        var a = pdf.HoaDon(new HoaDonBLL().LayTheoMa(hd.MaHoaDon));
        var b = pdf.PhieuNhap(new PhieuNhapBLL().LayTheoMa(new PhieuNhapBLL().LayDanhSach().First().MaPhieuNhap));
        var c = pdf.BaoCao(new ThongKeBLL().TheoSanPhamQuy(2025, ThongKeBLL.TruyVanMoi));
        foreach (var f in new[] { a, b, c })
            Assert.Equal("%PDF", System.Text.Encoding.ASCII.GetString(f, 0, 4));
        var thuMuc = Environment.GetEnvironmentVariable("QLBTT_LUU_PDF");
        if (thuMuc != null)
        {
            File.WriteAllBytes(Path.Combine(thuMuc, "HoaDon.pdf"), a);
            File.WriteAllBytes(Path.Combine(thuMuc, "PhieuNhap.pdf"), b);
            File.WriteAllBytes(Path.Combine(thuMuc, "BaoCao.pdf"), c);
        }
    }
}

public class NhatKySqlTest : TestCoSo
{
    [Fact]
    public void GhiDuocFileVaDongCode()
    {
        using var dem = HeThongBLL.BatDauDemSql();
        new HoaDonBLL().LayChiTiet("HD00001");
        Assert.Equal(1, dem.SoCau);
        var cau = HeThongBLL.NhatKySqlGanNhat(1).Single();
        Assert.Equal("HoaDonDAL.cs", cau.File);
        Assert.Equal("LayChiTiet", cau.HamGoi);
        Assert.True(cau.Dong > 0);
        Assert.Contains("CHI_TIET_HOA_DON", cau.CauSql);
    }
}

// Doc dung 7 file Excel mau trong du-lieu-test\excel (chi doc + kiem tra, khong ghi CSDL).
// So dong hop le / loi khop voi bang "dong loi de san" trong du-lieu-test\excel\README.md
public class FileExcelMauTest : TestCoSo
{
    private readonly ExcelBLL _excel = new();

    // Tim thu muc goc repo tu vi tri file .cs nay (test build ra thu muc tam nen khong dung duoc thu muc chay)
    private static string ThuMucExcel([System.Runtime.CompilerServices.CallerFilePath] string file = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(file)!, "..", "..", "du-lieu-test", "excel"));

    private KetQuaDocExcelDTO<T> Doc<T>(string ten, Func<Stream, KetQuaDocExcelDTO<T>> doc)
    {
        var duongDan = Path.Combine(ThuMucExcel(), ten);
        Assert.True(File.Exists(duongDan), $"Thiếu file mẫu {duongDan}");
        using var s = File.OpenRead(duongDan);
        return doc(s);
    }

    private static void Dem<T>(KetQuaDocExcelDTO<T> kq, int hopLe, int loi)
    {
        Assert.Equal(hopLe, kq.HopLe.Count);
        Assert.Equal(loi, kq.Lois.Count);
    }

    [Fact] public void SanPham() => Dem(Doc("1_SanPham_NapThu.xlsx", _excel.DocSanPham), 8, 2);
    [Fact] public void KhachHang() => Dem(Doc("2_KhachHang_NapThu.xlsx", _excel.DocKhachHang), 11, 1);
    [Fact] public void NhaCungCap() => Dem(Doc("3_NhaCungCap_NapThu.xlsx", _excel.DocNhaCungCap), 5, 0);

    [Fact]
    public void ChiTietPhieuNhap_DocDuDongHopLe()
    {
        var kq = Doc("4_ChiTietPhieuNhap_NapThu.xlsx", _excel.DocChiTietPhieuNhap);
        Dem(kq, 9, 2);   // loi: SP999 khong co, so luong = 0
        // ham doc giu nguyen tung dong; dong SP187 lap lai do form lap phieu nhap cong don vao dong tren (8 SP)
        Assert.Equal(2, kq.HopLe.Count(d => d.MaSp == "SP187"));
        Assert.Equal(8, kq.HopLe.Select(d => d.MaSp).Distinct().Count());
        Assert.Equal(40, kq.HopLe.Where(d => d.MaSp == "SP187").Sum(d => d.SoLuong));
    }

    [Fact]
    public void CapNhatGia_BoQuaDongTrongVaGiaKhongDoi()
    {
        var kq = Doc("5_CapNhatGia_NapThu.xlsx", _excel.DocCapNhatGia);
        Dem(kq, 11, 2);
        Assert.DoesNotContain(kq.HopLe, d => d.MaSp == "SP009");
        Assert.All(kq.HopLe.Where(d => string.Compare(d.MaSp, "SP008") <= 0), d => Assert.Equal(249000, d.GiaMoi));
    }

    [Fact] public void KhuyenMaiSanPham() => Dem(Doc("6_KM_SanPham_NapThu.xlsx", _excel.DocKmSanPham), 10, 4);

    [Fact]
    public void Voucher_VietHoaVaBatTrung()
    {
        var kq = Doc("7_Voucher_NapThu.xlsx", s => _excel.DocVoucher(s, null));
        Dem(kq, 7, 4);
        Assert.Contains(kq.HopLe, v => v.MaVoucher == "SINHVIEN2027");
        Assert.DoesNotContain(kq.HopLe, v => v.MaVoucher == "WELCOME10");
    }
}
