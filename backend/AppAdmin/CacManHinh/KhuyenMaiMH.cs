using AppAdmin.CacHopThoai;

namespace AppAdmin.CacManHinh;

// Khuyen mai chia 4 tab rieng biet: THEO SAN PHAM / THEO HOA DON / VOUCHER / KET HOP (1 chuong trinh ap dung ca 3 loai).
// Moi tab la 1 main-sub rieng: danh sach chuong trinh cua hinh thuc do (main) + bang chi tiet dung kieu cua hinh thuc do
// (sub, chon 1 dong chi chay 1 lan lay chi tiet):
//   San pham : tung SKU duoc giam, gia goc -> gia sau giam
//   Hoa don  : cac muc tong tien + % giam (kem uu dai thanh vien moi: giam cho N don dau, cung tinh tren tong hoa don)
//   Voucher  : tung ma voucher + % giam
public sealed class KhuyenMaiMH : ManHinh
{
    private sealed record DongSp(string MaSp, string TenSp, string? Mau, string? Size, decimal? GiaGoc, decimal PhanTram, decimal? GiaSauGiam);
    private sealed record DongMuc(string ApDung, string DieuKien, decimal PhanTram, decimal? ToiDa);
    private sealed record DongVoucher(string MaVoucher, decimal PhanTram, string ChuongTrinh);
    private sealed record DongKetHop(string Loai, string Ma, decimal PhanTram, string ChiTiet);

    // Phan chung cua 1 tab (khong phu thuoc kieu dong chi tiet)
    private interface ITab
    {
        string Ten { get; }
        string[] HinhThucs { get; }
        Luoi<KhuyenMaiDTO> Luoi { get; }
        KhungChiTiet ChiTiet { get; }
        TabPage Trang { get; }
        void NapChiTiet(KhuyenMaiDTO? km);
    }

    private sealed class Tab<TCt> : ITab where TCt : class
    {
        private readonly Func<KhuyenMaiDTO, IEnumerable<TCt>> _tach;
        public string Ten { get; }
        public string[] HinhThucs { get; }
        public Luoi<KhuyenMaiDTO> Luoi { get; } = new() { Khoa = k => k.MaKm };
        public Luoi<TCt> Ct { get; } = new();
        public KhungChiTiet ChiTiet { get; }
        public TabPage Trang { get; }

        public Tab(string ten, string[] hinhThucs, string tieuDeCt, Func<KhuyenMaiDTO, IEnumerable<TCt>> tach)
        {
            Ten = ten;
            HinhThucs = hinhThucs;
            _tach = tach;
            ChiTiet = new KhungChiTiet($"Chi tiết khuyến mãi {ten.ToLower()}", Ct.Grid, tieuDeCt);
            Trang = new TabPage(ten) { BackColor = GiaoDien.Nen, Padding = new Padding(0, 8, 0, 0) };
        }

        public void NapChiTiet(KhuyenMaiDTO? km) => Ct.Nap(km == null ? Array.Empty<TCt>() : _tach(km).ToList());
    }

    private readonly ComboBox _tinhTrang = GiaoDien.Chon(150);
    private readonly TabControl _tabs = new() { Dock = DockStyle.Fill, Font = GiaoDien.ChuDam, Padding = new Point(18, 6) };
    private readonly List<ITab> _cacTab = new();
    private readonly HenGio _hen = new();
    private readonly Button _ketThuc;
    private List<KhuyenMaiDTO> _tatCa = new();
    private List<SanPhamDTO>? _sanPhams;
    private KhuyenMaiDTO? _dangXem;
    private bool _dangNap;

    public KhuyenMaiMH() : base("Khuyến mãi",
        "4 tab: theo sản phẩm, theo hóa đơn, voucher, kết hợp cả 3 (Alt+1..4). Không cộng dồn trên tổng hóa đơn: hệ thống chọn mức có lợi nhất cho khách.")
    {
        Nut("Thêm chương trình", Keys.Control | Keys.N, Them, chinh: true);
        Nut("Sửa", Keys.F2, Sua);
        Phim("Sửa", Keys.Return, Sua);
        _ketThuc = Nut("Kết thúc ngay", Keys.Delete, KetThuc, nguyHiem: true);
        KhoangCach();
        Nut("Làm mới", Keys.F5, LamMoi);

        Muc.Nap(_tinhTrang, new[] { new Muc(null, "Tất cả"), new Muc("DANG_CHAY", "Đang chạy"), new Muc("SAP_TOI", "Sắp diễn ra"), new Muc("DA_KET_THUC", "Đã kết thúc") });
        var loc = GiaoDien.HangNgang();
        loc.Controls.AddRange(new Control[] { GiaoDien.Nhan("Tình trạng"), _tinhTrang });
        _tinhTrang.SelectedIndexChanged += (_, _) => { if (!_dangNap) Loc(); };

        // ---- tab 1: theo san pham
        ThemTab(new Tab<DongSp>("Theo sản phẩm", new[] { "SAN_PHAM" }, "Sản phẩm được giảm", TachSanPham), coHinhThuc: false, t => t.Ct
            .Them("Mã SP", d => d.MaSp, 62).Tien("Giá gốc", d => d.GiaGoc, 82).Them("% giảm", d => d.PhanTram, 60, "0.##", canPhai: true)
            .Tien("Giá sau giảm", d => d.GiaSauGiam, 95).Them("Sản phẩm", d => d.TenSp, 150, fill: true).Them("Màu", d => d.Mau, 70).Them("Size", d => d.Size, 45));
        // ---- tab 2: theo hoa don (kem thanh vien moi)
        ThemTab(new Tab<DongMuc>("Theo hóa đơn", new[] { "HOA_DON", "THANH_VIEN_MOI" }, "Các mức giảm trên tổng hóa đơn", TachHoaDon), coHinhThuc: true, t => t.Ct
            .Them("% giảm", d => d.PhanTram, 70, "0.##", canPhai: true).Tien("Giảm tối đa", d => d.ToiDa, 110)
            .Them("Áp dụng", d => d.ApDung, 120).Them("Điều kiện", d => d.DieuKien, 200, fill: true));
        // ---- tab 3: voucher
        ThemTab(new Tab<DongVoucher>("Voucher", new[] { "VOUCHER" }, "Các mã voucher", km => km.Vouchers
                .Select(v => new DongVoucher(v.MaVoucher, v.PhanTramGiamGia, km.TenKm))), coHinhThuc: false, t => t.Ct
            .Them("Mã voucher", d => d.MaVoucher, 150).Them("% giảm", d => d.PhanTram, 70, "0.##", canPhai: true)
            .Them("Thuộc chương trình", d => d.ChuongTrinh, 200, fill: true));
        // ---- tab 4: ket hop (1 chuong trinh ap dung ca 3 loai: SP giam gia + muc hoa don + voucher)
        ThemTab(new Tab<DongKetHop>("Kết hợp", new[] { "KET_HOP" }, "Áp dụng: sản phẩm, mức hóa đơn và voucher", TachKetHop), coHinhThuc: false, t => t.Ct
            .Them("Áp dụng", d => d.Loai, 95).Them("Mã / mức", d => d.Ma, 130).Them("% giảm", d => d.PhanTram, 75, "0.##", canPhai: true)
            .Them("Chi tiết", d => d.ChiTiet, 200, fill: true));

        for (var i = 0; i < _cacTab.Count; i++)
        {
            var chiSo = i;
            Phim($"Tab {_cacTab[i].Ten}", Keys.Alt | (Keys.D1 + i), () => _tabs.SelectedIndex = chiSo);
        }
        _tabs.SelectedIndexChanged += (_, _) => HienChiTiet(TabHien.Luoi.Chon);

        NoiDung.Controls.Add(_tabs);
        NoiDung.Controls.Add(loc);
    }

    private ITab TabHien => _cacTab[Math.Max(0, _tabs.SelectedIndex)];

    private void ThemTab<TCt>(Tab<TCt> t, bool coHinhThuc, Action<Tab<TCt>> cotChiTiet) where TCt : class
    {
        var l = t.Luoi;
        l.Them("Mã KM", k => k.MaKm, 70).Them("Tên chương trình", k => k.TenKm, 220, fill: true);
        if (coHinhThuc) l.Them("Hình thức", k => Nhan.Ten(Nhan.HinhThucKm, k.HinhThuc), 160);
        l.Them("% giảm", k => k.PhanTramGiamGia, 70, "0.##", canPhai: true).Ngay("Bắt đầu", k => k.NgayBd).Ngay("Kết thúc", k => k.NgayKt)
            .Them("Tình trạng", k => TenTinhTrang(k), 105, mau: k => TinhTrang(k) switch
            {
                "DANG_CHAY" => GiaoDien.XanhLa, "SAP_TOI" => GiaoDien.XanhDuong, _ => GiaoDien.Xam
            });
        l.ChuKhiTrong = $"Chưa có chương trình {t.Ten.ToLower()}";
        l.MoDong += _ => Sua();
        l.ChonThayDoi += k => { if (TabHien == t) HienChiTiet(k); };
        cotChiTiet(t);
        t.Trang.Controls.Add(BoCuc.ChiaDoi(BoCuc.KhungBang(l.Grid), t.ChiTiet, 48));
        _tabs.TabPages.Add(t.Trang);
        _cacTab.Add(t);
    }

    private static string TinhTrang(KhuyenMaiDTO k) =>
        DateTime.Today < k.NgayBd.Date ? "SAP_TOI" : DateTime.Today > k.NgayKt.Date ? "DA_KET_THUC" : "DANG_CHAY";

    private static string TenTinhTrang(KhuyenMaiDTO k) => TinhTrang(k) switch
    {
        "SAP_TOI" => "Sắp diễn ra", "DA_KET_THUC" => "Đã kết thúc", _ => "Đang chạy"
    };

    protected override void NhanThamSo(string thamSo)
    {
        _dangNap = true;
        Muc.Nap(_tinhTrang, _tinhTrang.Items.Cast<Muc>().ToList(), thamSo);
        _dangNap = false;
    }

    protected override void BoDuLieuTaiSuDung()
    {
        _tatCa = new();
        _sanPhams = null;
    }

    public override void LamMoi()
    {
        _sanPhams = null;
        if (!ThaoTac.Chay("Tải khuyến mãi", () => new KhuyenMaiBLL().LayTatCa(), out var ds)) return;
        _tatCa = ds;
        Loc();
    }

    private void Loc()
    {
        var tt = Muc.Lay(_tinhTrang);
        foreach (var t in _cacTab)
        {
            var ds = _tatCa.Where(k => t.HinhThucs.Contains(k.HinhThuc) && (tt == null || TinhTrang(k) == tt)).ToList();
            t.Luoi.Nap(ds);
            t.Trang.Text = $"{t.Ten} ({ds.Count})";
        }
    }

    private List<SanPhamDTO>? SanPhams()
    {
        if (_sanPhams == null && ThaoTac.Chay("Tải sản phẩm", () => new SanPhamBLL().LayTatCa(), out var ds)) _sanPhams = ds;
        return _sanPhams;
    }

    private IEnumerable<DongSp> TachSanPham(KhuyenMaiDTO km)
    {
        var sp = SanPhams()?.ToDictionary(s => s.MaSp) ?? new Dictionary<string, SanPhamDTO>();
        return km.SanPhams.Select(c => sp.TryGetValue(c.MaSp, out var s)
            ? new DongSp(c.MaSp, s.TenSp, s.MauSac, s.KichCo, s.DonGia, c.PhanTramGiamGia, Math.Round(s.DonGia * (100 - c.PhanTramGiamGia) / 100))
            : new DongSp(c.MaSp, "(không tìm thấy sản phẩm)", null, null, null, c.PhanTramGiamGia, null));
    }

    private static IEnumerable<DongMuc> TachHoaDon(KhuyenMaiDTO km)
    {
        var ds = km.MucHoaDons.OrderBy(m => m.MucApDungHoaDon)
            .Select(m => new DongMuc("Tổng hóa đơn", $"Tạm tính từ {GiaoDien.Tien(m.MucApDungHoaDon)}", m.PhanTramGiamGia, null)).ToList();
        if (km.ThanhVienMoi is { } tv)
            ds.Add(new DongMuc("Thành viên mới", $"{tv.SoDonDau} đơn đầu đặt bằng tài khoản", tv.PhanTramGiamGia, tv.GiamToiDa));
        return ds;
    }

    // Tab ket hop: gop 3 loai dong (san pham, muc hoa don, voucher) vao 1 bang
    private IEnumerable<DongKetHop> TachKetHop(KhuyenMaiDTO km)
    {
        var ds = TachSanPham(km).Select(s => new DongKetHop("Sản phẩm", s.MaSp, s.PhanTram,
            $"{s.TenSp} {s.Mau} {s.Size}".Trim() + (s.GiaSauGiam is { } g ? $" · {GiaoDien.Tien(s.GiaGoc)} → {GiaoDien.Tien(g)}" : ""))).ToList();
        ds.AddRange(km.MucHoaDons.OrderBy(m => m.MucApDungHoaDon).Select(m =>
            new DongKetHop("Hóa đơn", $"Từ {GiaoDien.Tien(m.MucApDungHoaDon)}", m.PhanTramGiamGia, "Giảm trên tổng hóa đơn đạt mức")));
        ds.AddRange(km.Vouchers.Select(v => new DongKetHop("Voucher", v.MaVoucher, v.PhanTramGiamGia, "Khách nhập mã khi thanh toán")));
        return ds;
    }

    private void HienChiTiet(KhuyenMaiDTO? k)
    {
        var tab = TabHien;
        _dangXem = null;
        _ketThuc.Enabled = k != null && TinhTrang(k) != "DA_KET_THUC";
        if (k == null)
        {
            tab.ChiTiet.ThongTin.Xoa();
            tab.NapChiTiet(null);
            return;
        }
        tab.ChiTiet.TieuDe.Text = $"{k.MaKm} · {k.TenKm}";
        tab.ChiTiet.ThongTin.Dat(("Hình thức", Nhan.Ten(Nhan.HinhThucKm, k.HinhThuc), null),
            ("Thời gian", $"{k.NgayBd:dd/MM/yyyy} - {k.NgayKt:dd/MM/yyyy}", null),
            ("Tình trạng", TenTinhTrang(k), TinhTrang(k) == "DANG_CHAY" ? GiaoDien.XanhLa : GiaoDien.ChuPhu));
        var ma = k.MaKm;
        _hen.Hen(() =>
        {
            if (TabHien != tab || tab.Luoi.Chon?.MaKm != ma || !ThaoTac.Chay("Chi tiết khuyến mãi", () => new KhuyenMaiBLL().LayTheoMa(ma), out var km)) return;
            _dangXem = km;
            tab.NapChiTiet(km);
        });
    }

    private void Them()
    {
        if (SanPhams() is not { } sps) return;
        using var f = new FormKhuyenMai(null, sps, TabHien.HinhThucs[0]);
        if (f.ShowDialog(FindForm()) == DialogResult.OK) LamMoi();
    }

    private void Sua()
    {
        if (TabHien.Luoi.Chon is not { } k) return;
        var km = _dangXem?.MaKm == k.MaKm ? _dangXem : null;
        if (km == null && !ThaoTac.Chay("Chi tiết khuyến mãi", () => new KhuyenMaiBLL().LayTheoMa(k.MaKm), out km)) return;
        if (SanPhams() is not { } sps) return;
        using var f = new FormKhuyenMai(km, sps);
        if (f.ShowDialog(FindForm()) == DialogResult.OK) LamMoi();
    }

    private void KetThuc()
    {
        if (TabHien.Luoi.Chon is not { } k) return;
        if (!HopThoai.Hoi($"Kết thúc \"{k.TenKm}\" ngay?\nKhuyến mãi không còn áp dụng từ hôm nay (đơn / hóa đơn cũ giữ nguyên mức giảm).")) return;
        if (ThaoTac.Chay("Kết thúc khuyến mãi", () => new KhuyenMaiBLL().KetThuc(k.MaKm))) LamMoi();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _hen.Dispose();
        base.Dispose(disposing);
    }
}
