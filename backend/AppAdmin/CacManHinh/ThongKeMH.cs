namespace AppAdmin.CacManHinh;

// Yeu cau 3 + 5a-5e: moi bao cao chay duoc theo 2 cach cua ThongKeBLL
//   TAI_SU_DUNG : dung lai danh sach hoa don / chi tiet / khoan chi da tai (gom nhom bang LINQ), lan sau 0 cau SQL
//   TRUY_VAN_MOI: gui 1 cau GROUP BY moi xuong SQL Server
// Nut "So sanh 2 cach" chay ca hai, doi chieu ket qua va hien thoi gian + so cau SQL.
public sealed class ThongKeMH : ManHinh
{
    private sealed record LoaiBaoCao(string Ma, string Ten, string MoTa);

    private static readonly LoaiBaoCao[] CacBaoCao =
    {
        new("5a", "5a. Tổng tiền từ ngày A đến ngày B", "Số hóa đơn đã thanh toán và tổng tiền trong khoảng ngày"),
        new("5b", "5b. Thu - chi - lợi nhuận", "Thu = hóa đơn đã thanh toán; chi = phiếu nhập + tiền hoàn trả hàng"),
        new("5c", "5c. Theo nhân viên × năm", "Doanh thu từng nhân viên lập hóa đơn, mỗi năm 1 cột"),
        new("5d", "5d. Theo khách hàng × quý / năm", "Chọn 1 năm: cột là 4 quý. Tất cả năm: cột là các năm"),
        new("5e", "5e. Theo sản phẩm × quý (giám đốc)", "Doanh thu từng SKU theo 4 quý của 1 năm. Chỉ tài khoản có chức vụ Giám đốc được xem"),
    };

    // 5e chi danh cho giam doc: tai khoan ADMIN co chuc vu chua "Giám đốc" (BLL.NhomQuyen.BaoCaoGiamDoc)
    private static bool DuocXem5e => Phien.Hien?.NhomQuyen.Contains(NhomQuyen.BaoCaoGiamDoc) == true;
    private bool BiChan => BaoCao.Ma == "5e" && !DuocXem5e;

    // Thanh chon o tren: loai bao cao + tham so + cach tinh (gop cot chon bao cao cu vao 1 hang ngang)
    private readonly ComboBox _ds = GiaoDien.Chon(300);
    private readonly DateTimePicker _tu = GiaoDien.Ngay();
    private readonly DateTimePicker _den = GiaoDien.Ngay();
    private readonly ComboBox _kieu = GiaoDien.Chon(120);
    private readonly ComboBox _nam = GiaoDien.Chon(150);
    private readonly RadioButton _taiSuDung = new() { Text = "Tái sử dụng (LINQ)", AutoSize = true, Checked = true, Margin = new Padding(8, 6, 0, 0) };
    private readonly RadioButton _truyVanMoi = new() { Text = "Truy vấn mới (GROUP BY)", AutoSize = true, Margin = new Padding(4, 6, 0, 0) };
    private readonly FlowLayoutPanel _thanhChon = GiaoDien.HangNgang();
    private readonly FlowLayoutPanel _thamSo = new() { AutoSize = true, WrapContents = false, Margin = new Padding(0) };
    private readonly ToolTip _goiY = new();

    private readonly Label _tieuDe = new() { Dock = DockStyle.Top, Height = 26, Font = GiaoDien.TieuDeNho, AutoEllipsis = true };
    private readonly Label _meta = new() { Dock = DockStyle.Top, Height = 20, ForeColor = GiaoDien.ChuPhu, Font = GiaoDien.ChuNho, AutoEllipsis = true };
    private readonly Luoi<DongThongKeDTO> _luoi = new() { InDam = d => d.Nhan == ThongKeBLL.TongCong };
    private readonly Luoi<DongSoSanh> _soSanh = new();
    private readonly Panel _khungSoSanh = new() { Dock = DockStyle.Top, Height = 0, Padding = new Padding(0, 4, 0, 4) };
    private readonly Label _ketLuan = new() { Dock = DockStyle.Bottom, Height = 26, Font = GiaoDien.ChuDam };
    private readonly BieuDoCot _bieuDo = new() { Dock = DockStyle.Fill };
    // 5e: bieu do thu 2 (tong ca nam tung san pham), nam duoi bieu do 4 quy
    private readonly BieuDoCot _bieuDoTong = new() { Dock = DockStyle.Bottom, Visible = false };
    private readonly Button _xemTatCa;
    private BangThongKeDTO? _bang;
    private List<int> _cacNam = new();
    private bool _tatCa;

    // Mac dinh chi hien 10 dong (doi tuong doanh thu cao nhat) + dong Tong cong; 5b hien 12 ky gan nhat (12 thang / 12 quy = 3 nam)
    private const int SoDongGon = 10;
    private int SoGon => BaoCao.Ma == "5b" ? 12 : SoDongGon;
    // 5b: muc chon "3 nam gan nhat" (mac dinh)
    private const string BaNamGanNhat = "3NAM";

    private sealed record DongSoSanh(string Cach, long ThoiGianMs, int SoCau, int SoDong, string GhiChu);

    public ThongKeMH() : base("Báo cáo thống kê", "Chọn loại báo cáo ở thanh trên. Mặc định hiện top 10, bấm \"Xem tất cả\" để hiện đủ. Kết quả 2 cách tính phải giống nhau.")
    {
        Nut("Xem báo cáo", Keys.F5, LamMoi, chinh: true);
        Phim("Xem báo cáo", Keys.Return, LamMoi);
        _xemTatCa = Nut("Xem tất cả", Keys.Control | Keys.T, DoiXemTatCa);
        Nut("So sánh 2 cách", Keys.Control | Keys.M, SoSanh);
        Nut("Đổi cách tính", Keys.F3, () => (_taiSuDung.Checked ? _truyVanMoi : _taiSuDung).Checked = true);
        Nut("Làm mới dữ liệu đã tải", Keys.Control | Keys.Shift | Keys.R, () =>
        {
            ThongKeBLL.XoaBoNhoDem();
            CapNhatLucTai();
            HopThoai.ThongBao("Đã xóa danh sách tái sử dụng. Lần xem kế tiếp theo cách tái sử dụng sẽ tải lại từ CSDL.");
        });
        KhoangCach();
        Nut("Xuất Excel", Keys.Control | Keys.E, XuatExcel);
        Nut("Xuất PDF", Keys.Control | Keys.P, XuatPdf);
        for (var i = 0; i < CacBaoCao.Length; i++)
        {
            var chiSo = i;
            Phim($"Chọn báo cáo {CacBaoCao[i].Ma}", Keys.Alt | (Keys.D1 + i), () => _ds.SelectedIndex = chiSo);
        }

        // ---- thanh chon o tren
        _ds.Items.AddRange(CacBaoCao);
        _ds.DropDownWidth = 360;
        _ds.FormattingEnabled = true;
        _ds.Format += (_, e) => { if (e.ListItem is LoaiBaoCao b) e.Value = b.Ten; };
        _ds.SelectedIndexChanged += (_, _) => DoiBaoCao();
        Muc.Nap(_kieu, new[] { new Muc("THANG", "Theo tháng"), new Muc("QUY", "Theo quý"), new Muc("NAM", "Theo năm") });
        _tu.Value = new DateTime(DateTime.Today.Year, 1, 1);
        _den.Value = DateTime.Today;
        _taiSuDung.CheckedChanged += (_, _) => { if (_taiSuDung.Checked) LamMoi(); };
        _truyVanMoi.CheckedChanged += (_, _) => { if (_truyVanMoi.Checked) LamMoi(); };
        _kieu.SelectedIndexChanged += (_, _) => { if (IsHandleCreated && _thamSo.Contains(_kieu)) LamMoi(); };
        _nam.SelectedIndexChanged += (_, _) => { if (IsHandleCreated && _thamSo.Contains(_nam) && _nam.Focused) LamMoi(); };
        _thanhChon.Controls.AddRange(new Control[]
        {
            GiaoDien.Nhan("Loại thống kê", GiaoDien.ChuDam), _ds, _thamSo, GiaoDien.Nhan("Cách tính"), _taiSuDung, _truyVanMoi
        });

        // ---- duoi: bang (trai) + bieu do cot (phai)
        _soSanh.Them("Cách tính", d => d.Cach, 230).So("Thời gian (ms)", d => d.ThoiGianMs, 120).So("Số câu SQL", d => d.SoCau, 100)
            .So("Số dòng", d => d.SoDong, 80).Them("Ghi chú", d => d.GhiChu, 300, fill: true);
        _khungSoSanh.Controls.Add(BoCuc.KhungBang(_soSanh.Grid, "So sánh 2 cách tính", _ketLuan));
        var bang = GiaoDien.Khung(dem: 8);
        bang.Controls.Add(_luoi.Grid);
        bang.Controls.Add(_meta);
        bang.Controls.Add(_tieuDe);
        var bieuDo = GiaoDien.Khung(dem: 6);
        bieuDo.Controls.Add(_bieuDo);
        bieuDo.Controls.Add(_bieuDoTong);
        bieuDo.Resize += (_, _) => _bieuDoTong.Height = bieuDo.ClientSize.Height * 45 / 100;

        NoiDung.Controls.Add(BoCuc.ChiaDoi(bang, bieuDo, 60));
        NoiDung.Controls.Add(_khungSoSanh);
        NoiDung.Controls.Add(_thanhChon);
    }

    // Danh sach tai su dung chi dung lai trong luc dang xem bao cao o man hinh nay, roi man hinh la xoa
    protected override void BoDuLieuTaiSuDung() => ThongKeBLL.XoaBoNhoDem();

    private LoaiBaoCao BaoCao => (LoaiBaoCao)(_ds.SelectedItem ?? CacBaoCao[0]);

    private void DoiBaoCao()
    {
        _goiY.SetToolTip(_ds, BaoCao.MoTa);
        _thamSo.SuspendLayout();
        _thamSo.Controls.Clear();
        void Dong(string nhan, Control c)
        {
            _thamSo.Controls.Add(GiaoDien.Nhan(nhan));
            _thamSo.Controls.Add(c);
        }
        var chonNam = Muc.Lay(_nam);
        switch (BaoCao.Ma)
        {
            case "5a":
                Dong("Từ ngày", _tu);
                Dong("Đến ngày", _den);
                break;
            case "5b":
                Dong("Kỳ", _kieu);
                Muc.Nap(_nam, new[] { new Muc(BaNamGanNhat, $"{ThongKeBLL.SoNamGanNhat} năm gần nhất"), new Muc(null, "Tất cả các năm") }
                    .Concat(_cacNam.Select(n => new Muc(n.ToString(), n.ToString()))), chonNam ?? BaNamGanNhat);
                Dong("Năm", _nam);
                break;
            case "5d":
                Muc.Nap(_nam, new[] { new Muc(null, "Tất cả (cột = năm)") }.Concat(_cacNam.Select(n => new Muc(n.ToString(), $"{n} (cột = quý)"))), chonNam);
                Dong("Năm", _nam);
                break;
            case "5e":
                Muc.Nap(_nam, _cacNam.Select(n => new Muc(n.ToString(), n.ToString())),
                    int.TryParse(chonNam, out _) ? chonNam : _cacNam.LastOrDefault().ToString());
                Dong("Năm", _nam);
                break;
            default:
                break;
        }
        _thamSo.ResumeLayout();
        _khungSoSanh.Height = 0;
        _tatCa = false;
        if (IsHandleCreated) LamMoi();
    }

    public override void LamMoi()
    {
        if (_cacNam.Count == 0)
        {
            if (!ThaoTac.Chay("Các năm có dữ liệu", () => new ThongKeBLL().CacNamCoDuLieu(), out var nams)) return;
            _cacNam = nams.Count > 0 ? nams : new List<int> { DateTime.Today.Year };
            if (_ds.SelectedIndex < 0) _ds.SelectedIndex = 0;      // goi DoiBaoCao -> LamMoi
            else DoiBaoCao();
            return;
        }
        if (BiChan)
        {
            HienBiChan();
            return;
        }
        var cach = _taiSuDung.Checked ? ThongKeBLL.TaiSuDung : ThongKeBLL.TruyVanMoi;
        if (!ThaoTac.Chay($"Báo cáo {BaoCao.Ma} ({(cach == ThongKeBLL.TaiSuDung ? "tái sử dụng" : "truy vấn mới")})", () => Tinh(cach), out var bang)) return;
        Hien(bang);
    }

    // Khong chay truy van nao: xoa bang + bieu do, bao ly do ngay tren man hinh
    private void HienBiChan()
    {
        _bang = null;
        _khungSoSanh.Height = 0;
        _tieuDe.Text = "5e. Theo sản phẩm × quý: chỉ dành cho giám đốc";
        _meta.Text = $"Tài khoản {Phien.HoTen} ({Phien.Hien?.ChucVu ?? "không có chức vụ"}) không có quyền xem báo cáo này. Đăng nhập tài khoản Giám đốc (vd giamdoc) để xem.";
        _luoi.XoaCot();
        _luoi.Them("Đối tượng", d => d.Nhan, 260, fill: true);
        _luoi.ChuKhiTrong = "Báo cáo theo sản phẩm chỉ dành cho giám đốc";
        _luoi.Nap(new List<DongThongKeDTO>());
        _bieuDo.TieuDe = _tieuDe.Text;
        _bieuDo.ChuKhiTrong = "Chỉ dành cho giám đốc";
        _bieuDo.Xoa();
        _bieuDoTong.Visible = false;
    }

    private BangThongKeDTO Tinh(string cach)
    {
        if (BiChan) throw new LoiNghiepVu("Báo cáo 5e (theo sản phẩm × quý) chỉ dành cho giám đốc.");
        var bll = new ThongKeBLL();
        var nam = int.TryParse(Muc.Lay(_nam), out var n) ? n : (int?)null;
        return BaoCao.Ma switch
        {
            "5a" => bll.TongTienKhoang(_tu.Value.Date, _den.Value.Date, cach),
            "5b" => bll.ThuChiLoiNhuan(Muc.Lay(_kieu) ?? "THANG", nam, cach, Muc.Lay(_nam) == BaNamGanNhat ? ThongKeBLL.TuNamGanNhat : null),
            "5c" => bll.TheoNhanVienNam(cach),
            "5d" => bll.TheoKhachHang(nam, cach),
            _ => bll.TheoSanPhamQuy(nam ?? DateTime.Today.Year, cach)
        };
    }

    private void DoiXemTatCa()
    {
        _tatCa = !_tatCa;
        if (_bang != null) Hien(_bang);
    }

    // Dong hien thi: du lieu (khong tinh dong Tong cong). Gon: 10 dong doanh thu cao nhat (bang xoay da sap xep giam)
    // hoac 10 ky gan nhat (5b). Dong Tong cong luon la tong cua TAT CA dong, giu o cuoi.
    private List<DongThongKeDTO> DongHien(BangThongKeDTO bang, out int soDuLieu)
    {
        var duLieu = bang.Dongs.Where(d => d.Nhan != ThongKeBLL.TongCong).ToList();
        soDuLieu = duLieu.Count;
        if (!_tatCa && duLieu.Count > SoGon)
            duLieu = BaoCao.Ma == "5b" ? duLieu.TakeLast(SoGon).ToList() : duLieu.Take(SoGon).ToList();
        return duLieu.Concat(bang.Dongs.Where(d => d.Nhan == ThongKeBLL.TongCong)).ToList();
    }

    private void Hien(BangThongKeDTO bang)
    {
        _bang = bang;
        var dongs = DongHien(bang, out var soDuLieu);
        var gon = soDuLieu > SoGon && !_tatCa;
        // Nut luon bam duoc (ke ca khi <= 10 dong, luc do 2 che do hien giong nhau)
        _xemTatCa.Enabled = true;
        _xemTatCa.Text = _tatCa ? (BaoCao.Ma == "5b" ? $"Thu gọn {SoGon} kỳ  (Ctrl+T)" : $"Thu gọn top {SoGon}  (Ctrl+T)") : $"Xem tất cả  (Ctrl+T)";
        _tieuDe.Text = bang.TieuDe + (gon ? (BaoCao.Ma == "5b" ? $" · {SoGon} kỳ gần nhất" : $" · top {SoGon}") : "");
        _meta.Text = $"{(bang.CachTinh == ThongKeBLL.TaiSuDung ? "Tái sử dụng (LINQ)" : "Truy vấn mới (GROUP BY)")}"
                     + $"  ·  {bang.ThoiGianMs} ms  ·  {bang.SoCauTruyVan} câu SQL  ·  hiện {dongs.Count(d => d.Nhan != ThongKeBLL.TongCong)}/{soDuLieu} dòng"
                     + (gon ? "  ·  Tổng cộng tính trên tất cả" : "");
        _luoi.XoaCot();
        _luoi.Them(bang.Cots.Count > 0 && BaoCao.Ma == "5b" ? "Kỳ" : "Đối tượng", d => d.Nhan, 260, fill: BaoCao.Ma is "5a" or "5b");
        for (var i = 0; i < bang.Cots.Count; i++)
        {
            var c = i;
            _luoi.Them(bang.Cots[c], d => c < d.GiaTris.Count ? d.GiaTris[c] : null, bang.Cots[c] == "Số hóa đơn" ? 100 : 130, "N0", canPhai: true,
                mau: d => c < d.GiaTris.Count && d.GiaTris[c] < 0 ? GiaoDien.Do : null);
        }
        VuaManHinh();
        _luoi.ChuKhiTrong = "Không có dữ liệu trong kỳ đã chọn";
        _luoi.Nap(dongs);
        VeBieuDo(bang, dongs.Where(d => d.Nhan != ThongKeBLL.TongCong).ToList());
        CapNhatLucTai();
    }

    // Cac cot (Q1..Q4 + Tong, hoac cac nam) co gian theo be rong bang -> vua 1 man hinh, khong phai keo thanh cuon ngang.
    // Cot ten rong gap ~2 cot so; chu qua dai thi rut gon "..." (re chuot vao o van thay du).
    private void VuaManHinh()
    {
        foreach (DataGridViewColumn c in _luoi.Grid.Columns)
        {
            c.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            c.FillWeight = c.Index == 0 ? 190 : 100;
            c.MinimumWidth = c.Index == 0 ? 110 : 72;
        }
    }

    // Bieu do cot ben phai ve dung cac dong dang hien o bang
    private void VeBieuDo(BangThongKeDTO bang, List<DongThongKeDTO> dongs)
    {
        _bieuDo.TieuDe = _tieuDe.Text;
        _bieuDoTong.Visible = BaoCao.Ma is "5c" or "5d" or "5e" && dongs.Count > 0;
        if (dongs.Count == 0)
        {
            _bieuDo.ChuKhiTrong = "Không có dữ liệu";
            _bieuDo.Xoa();
            return;
        }
        if (BaoCao.Ma == "5a")
        {
            _bieuDo.Dat(dongs.Select(d => d.Nhan).ToList(),
                new List<BieuDoCot.Chuoi> { new("Tổng tiền", GiaoDien.Do, dongs.Select(d => d.GiaTris[1]).ToList()) });
            return;
        }
        if (BaoCao.Ma == "5b")
        {
            _bieuDo.Dat(dongs.Select(d => d.Nhan).ToList(), new List<BieuDoCot.Chuoi>
            {
                new("Tổng thu", GiaoDien.CotXanhLa, dongs.Select(d => d.GiaTris[0]).ToList()),
                new("Tổng chi", GiaoDien.CotVang, dongs.Select(d => d.GiaTris[1]).ToList()),
                new("Lợi nhuận", GiaoDien.Do, dongs.Select(d => d.GiaTris[2]).ToList()),
            });
            return;
        }
        // bang xoay (5c nhan vien x nam, 5d khach hang x quy / nam, 5e san pham x quy). Bang da sap giam theo tong.
        var nam = Muc.Lay(_nam) is { } n && BaoCao.Ma is "5d" or "5e" ? n : null;
        var (doiTuong, ky, tong) = BaoCao.Ma switch
        {
            "5c" => ("nhân viên", "theo năm", "tổng các năm"),
            "5d" => ("khách hàng", nam != null ? $"năm {nam} · theo quý" : "theo năm", nam != null ? $"tổng cả năm {nam}" : "tổng các năm"),
            _ => ("sản phẩm", $"năm {nam} · theo quý", $"tổng cả năm {nam}")
        };
        VeBieuDoXoay(bang, dongs.Take(SoDoiTuongBieuDo).ToList(), doiTuong, ky, tong);
    }

    // Bang xoay: bang ben trai van top 10; 2 bieu do ve TOP 5 doi tuong, moi doi tuong 1 mau co dinh
    // (xanh la, vang, do, xanh duong, tim):
    //   tren: truc ngang la cac ky (Quy 1..4 hoac cac nam), moi ky 5 cot (5 doi tuong)
    //   duoi: tong cong, moi doi tuong 1 cot cung mau voi bieu do tren
    private const int SoDoiTuongBieuDo = 5;

    private void VeBieuDoXoay(BangThongKeDTO bang, List<DongThongKeDTO> top, string doiTuong, string ky, string tong)
    {
        var soKy = bang.Cots.Count - 1;   // cot cuoi la Tong cong
        var mau = top.Select((_, i) => GiaoDien.BangMau[i % GiaoDien.BangMau.Length]).ToList();
        _bieuDo.TieuDe = $"Top {top.Count} {doiTuong} doanh thu cao nhất · {ky}";
        _bieuDo.Dat(bang.Cots.Take(soKy).ToList(),
            top.Select((d, i) => new BieuDoCot.Chuoi(d.Nhan, mau[i], d.GiaTris.Take(soKy).ToList())).ToList());
        _bieuDoTong.TieuDe = $"Top {top.Count} {doiTuong} · {tong}";
        _bieuDoTong.MauTheoNhom = mau;
        _bieuDoTong.Dat(top.Select(d => d.Nhan).ToList(),
            new List<BieuDoCot.Chuoi> { new("Tổng cộng", GiaoDien.CotXanhLa, top.Select(d => d.GiaTris[soKy]).ToList()) });
    }

    private void CapNhatLucTai()
    {
        var luc = new ThongKeBLL().LucTaiDuLieuTaiSuDung;
        _goiY.SetToolTip(_taiSuDung, luc == null
            ? "Chưa tải danh sách tái sử dụng (lần đầu sẽ chạy 3 câu SQL: hóa đơn, chi tiết, khoản chi)"
            : $"Danh sách tái sử dụng tải lúc {luc:HH:mm:ss}, chỉ dùng lại trong lúc đang xem báo cáo ở màn hình này "
              + $"(rời màn hình, quá {ThongKeBLL.ThoiHanBoNhoDem.TotalMinutes:0} phút hoặc có hóa đơn / phiếu nhập mới thì tải lại)");
    }

    // Chay ca 2 cach, doi chieu tung o
    private void SoSanh()
    {
        if (!ThaoTac.Chay($"So sánh 2 cách báo cáo {BaoCao.Ma}", () => (Tinh(ThongKeBLL.TaiSuDung), Tinh(ThongKeBLL.TruyVanMoi)), out var kq)) return;
        var (a, b) = kq;
        var giong = a.Cots.SequenceEqual(b.Cots) && a.Dongs.Count == b.Dongs.Count
                    && a.Dongs.Zip(b.Dongs).All(p => p.First.Nhan == p.Second.Nhan && p.First.GiaTris.SequenceEqual(p.Second.GiaTris));
        _soSanh.Nap(new[]
        {
            new DongSoSanh("Tái sử dụng (LINQ trên danh sách)", a.ThoiGianMs, a.SoCauTruyVan, a.Dongs.Count,
                a.SoCauTruyVan == 0 ? "Dùng lại danh sách đã tải, không truy vấn" : "Lần đầu: tải danh sách hóa đơn / chi tiết / khoản chi"),
            new DongSoSanh("Truy vấn mới (GROUP BY)", b.ThoiGianMs, b.SoCauTruyVan, b.Dongs.Count, "SQL Server tổng hợp, chỉ trả kết quả"),
        });
        _ketLuan.Text = giong ? "✓ Kết quả 2 cách giống nhau từng ô" : "✗ Kết quả 2 cách KHÁC nhau, kiểm tra lại dữ liệu";
        _ketLuan.ForeColor = giong ? GiaoDien.XanhLa : GiaoDien.Do;
        _khungSoSanh.Height = 150;
        Hien(_taiSuDung.Checked ? a : b);
    }

    private void XuatExcel()
    {
        if (_bang is not { } b) return;
        if (ThaoTac.Chay("Xuất Excel báo cáo", () => new ExcelBLL().XuatBangThongKe(b), out var f)) XuatFile.LuuExcel(FindForm(), f, $"ThongKe_{BaoCao.Ma}");
    }

    private void XuatPdf()
    {
        if (_bang is not { } b) return;
        ThaoTac.Chay("Xuất PDF báo cáo", () => XuatFile.MoPdf(new PdfBLL().BaoCao(b), $"ThongKe_{BaoCao.Ma}_{DateTime.Now:yyyyMMdd_HHmm}"));
    }
}
