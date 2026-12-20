using BLL;
using DTO;

namespace Tests;

// 12/2026: 4 cot tien cua hoa don (thanh tien truoc giam, da giam, phai tra, con chua tra)
// va khuyen mai KET_HOP (1 chuong trinh ap dung ca SP giam gia + muc hoa don + voucher)
public class HoaDonCotTienTest : TestCoSo
{
    [Theory]
    [InlineData("DA_THANH_TOAN", 360_000, 40_000, 400_000, 0)]
    [InlineData("CHO_THANH_TOAN", 360_000, 40_000, 400_000, 360_000)]
    [InlineData("DA_HUY", 360_000, 40_000, 400_000, 0)]
    public void TinhSan_ThanhTienGoc_ConChuaTra(string trangThai, decimal tong, decimal giam, decimal thanhTien, decimal chuaTra)
    {
        var hd = new HoaDonDTO { TrangThai = trangThai, TongTien = tong, TienGiam = giam };
        Assert.Equal(thanhTien, hd.ThanhTienGoc);
        Assert.Equal(chuaTra, hd.ConChuaTra);
    }

    [Fact]
    public void DonCod_XacNhan_ConChuaTra_HoanTat_VeKhong()
    {
        var kh = DangNhap("khach01", NoiDangNhap.WebBanHang);
        var nv = DangNhap("banhangonline", NoiDangNhap.WebStaff);
        new GioHangBLL().XoaHet(kh.MaKh!);
        new GioHangBLL().Them(kh.MaKh!, SanPhamConHang().MaSp, 1);
        var don = new DonDatHangBLL().DatHang(kh.MaKh!, new DatHangDTO { DiaChiGiao = "12 Lê Lợi, Quận 1", SdtNhan = "0901234567", PhuongThucTt = "COD" });

        var hd = new DonDatHangBLL().XacNhan(don.MaDon, nv.MaNv!);
        Assert.Equal("CHO_THANH_TOAN", hd.TrangThai);
        Assert.Equal(hd.TongTien, hd.ConChuaTra);                         // COD chua giao: con phai thu du
        Assert.Equal(hd.ChiTiets.Sum(c => c.ThanhTien), hd.ThanhTienGoc); // tien hang truoc giam = tong dong hang
        Assert.Equal(hd.ThanhTienGoc - hd.TienGiam, hd.TongTien);

        new DonDatHangBLL().GiaoHang(don.MaDon, nv.MaNv!);
        new DonDatHangBLL().HoanTat(don.MaDon, nv.MaNv!);
        var sau = new HoaDonBLL().LayTheoMa(hd.MaHoaDon);
        Assert.Equal("DA_THANH_TOAN", sau.TrangThai);
        Assert.Equal(0, sau.ConChuaTra);
    }
}

public class KhuyenMaiKetHopTest : TestCoSo
{
    [Fact]
    public void KetHop_LuuDuCa3Loai_TinhTienApGiamSanPhamVaVoucher()
    {
        var sp = SanPhamConHang(5, 3);
        var ma = "KH" + Guid.NewGuid().ToString("N")[..8].ToUpper();
        var km = new KhuyenMaiBLL().Them(new KhuyenMaiDTO
        {
            TenKm = "Test kết hợp", HinhThuc = "KET_HOP", NgayBd = DateTime.Today, NgayKt = DateTime.Today.AddDays(3),
            SanPhams = { new CtKmSanPhamDTO { MaSp = sp.MaSp, PhanTramGiamGia = 20 } },
            MucHoaDons = { new CtKmHoaDonDTO { MucApDungHoaDon = 50_000_000, PhanTramGiamGia = 1 } },
            Vouchers = { new CtKmVoucherDTO { MaVoucher = ma, PhanTramGiamGia = 30 } }
        });
        try
        {
            var doc = new KhuyenMaiBLL().LayTheoMa(km.MaKm);
            Assert.Equal("KET_HOP", doc.HinhThuc);
            Assert.Single(doc.SanPhams);
            Assert.Single(doc.MucHoaDons);
            Assert.Single(doc.Vouchers);

            // gia dong = gia goc - 20% (KM san pham cua chuong trinh), roi voucher 30% (lon hon moi muc hoa don) tren tam tinh
            var bang = new KhuyenMaiBLL().TinhTien(new() { new DongHangDTO { MaSp = sp.MaSp, SoLuong = 1 } }, DateTime.Today, ma.ToLower());
            Assert.True(bang.Dongs[0].DonGiaBan <= Math.Round(sp.DonGia * 0.8m, 0));
            Assert.Equal("VOUCHER", bang.LoaiGiam);
            Assert.Equal(Math.Round(bang.TamTinh * 0.3m, 0), bang.TienGiam);
            Assert.Equal(bang.TamTinh - bang.TienGiam, bang.TongTien);
        }
        finally { new KhuyenMaiBLL().KetThuc(km.MaKm); }   // khong de KM test anh huong cac test sau
    }

    [Fact]
    public void KetHop_ChiCo1Loai_BiChan()
    {
        var e = Assert.Throws<LoiNghiepVu>(() => new KhuyenMaiBLL().Them(new KhuyenMaiDTO
        {
            TenKm = "Thiếu loại", HinhThuc = "KET_HOP", NgayBd = DateTime.Today, NgayKt = DateTime.Today.AddDays(1),
            Vouchers = { new CtKmVoucherDTO { MaVoucher = "KH" + Guid.NewGuid().ToString("N")[..8], PhanTramGiamGia = 10 } }
        }));
        Assert.Contains("ít nhất 2", e.Message);
    }
}

// 12/2026: sinh ma vuot qua so chu so toi thieu (KM99 -> KM100 -> KM101). Truoc day chi doc ma dung do dai
// nen sau KM100 lai sinh KM100 -> trung khoa chinh, khong them duoc khuyen mai thu 101.
public class SinhMaTest : TestCoSo
{
    private sealed class HuyGiaoDich : Exception { }

    [Fact]
    public void SinhMa_VuotQuaSoChuSo_KhongTrung()
    {
        string? ma99 = null, ma101 = null;
        try
        {
            DAL.DbHelper.GiaoDich(tx =>
            {
                // chen tam LSP99 roi LSP100 (rollback cuoi test, khong de lai du lieu)
                DAL.DbHelper.Execute("INSERT INTO LOAI_SP (ma_loai_sp, ten_loai_sp) VALUES ('LSP99', N'Thu sinh ma 99')", null, tx);
                ma99 = DAL.DbHelper.SinhMa("LOAI_SP", "ma_loai_sp", "LSP", 2, tx);
                DAL.DbHelper.Execute("INSERT INTO LOAI_SP (ma_loai_sp, ten_loai_sp) VALUES ('LSP100', N'Thu sinh ma 100')", null, tx);
                ma101 = DAL.DbHelper.SinhMa("LOAI_SP", "ma_loai_sp", "LSP", 2, tx);
                throw new HuyGiaoDich();
            });
        }
        catch (HuyGiaoDich) { }
        Assert.Equal("LSP100", ma99);
        Assert.Equal("LSP101", ma101);
    }
}
