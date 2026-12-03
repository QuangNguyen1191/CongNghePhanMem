using System.Drawing.Drawing2D;

namespace AppAdmin.HaTang;

// Bieu do cot nhom ve bang GDI+ (khong them thu vien). Ho tro so am (loi nhuan lo), chu thich, re chuot xem gia tri.
public sealed class BieuDoCot : Control
{
    public sealed record Chuoi(string Ten, Color Mau, List<decimal> GiaTris);

    private List<string> _nhans = new();
    private List<Chuoi> _chuois = new();
    private readonly ToolTip _goiY = new() { InitialDelay = 100, ReshowDelay = 50 };
    private readonly List<(RectangleF Vung, string Chu)> _cacCot = new();
    private string? _goiYCuoi;

    public string TieuDe { get; set; } = "";
    public string ChuKhiTrong { get; set; } = "Chưa có dữ liệu để vẽ biểu đồ";
    // Chi 1 chuoi: moi nhom (cot) 1 mau rieng, vd tong ca nam cua tung SP cung mau voi bieu do theo quy. Khi do an chu thich.
    public List<Color>? MauTheoNhom { get; set; }

    public BieuDoCot()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw
                 | ControlStyles.UserPaint, true);
        BackColor = Color.White;
        Font = GiaoDien.ChuNho;
    }

    public void Dat(List<string> nhans, List<Chuoi> chuois)
    {
        _nhans = nhans;
        _chuois = chuois;
        Invalidate();
    }

    public void Xoa() => Dat(new List<string>(), new List<Chuoi>());

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(BackColor);
        _cacCot.Clear();

        var tren = 12f;
        if (TieuDe.Length > 0)
        {
            TextRenderer.DrawText(g, TieuDe, GiaoDien.TieuDeNho, new Point(10, 8), GiaoDien.ChuChinh);
            tren = 38;
        }
        if (_nhans.Count == 0 || _chuois.Count == 0)
        {
            TextRenderer.DrawText(g, ChuKhiTrong, GiaoDien.Chu, ClientRectangle, GiaoDien.ChuPhu,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            return;
        }

        // chu thich: o mau to + chu dam, de nhin ra chuoi nao mau nao. Het cho thi xuong dong;
        // ten dai (vd ten san pham) rut gon "...", re chuot vao chu thich xem ten day du.
        var moiMauMotNhom = MauTheoNhom != null && _chuois.Count == 1;
        if (!moiMauMotNhom)
        {
            var x0 = 10f;
            var chuToiDa = Math.Max(90, Math.Min(260, (Width - 20) / Math.Min(_chuois.Count, 3) - 40));
            foreach (var c in _chuois)
            {
                var rongChu = Math.Min(chuToiDa, TextRenderer.MeasureText(c.Ten, GiaoDien.ChuDam).Width);
                if (x0 > 10 && x0 + 21 + rongChu > Width - 10)
                {
                    x0 = 10;
                    tren += 22;
                }
                using var co = new SolidBrush(c.Mau);
                g.FillRectangle(co, x0, tren + 2, 16, 14);
                var vungChu = new Rectangle((int)x0 + 21, (int)tren, rongChu, 20);
                TextRenderer.DrawText(g, c.Ten, GiaoDien.ChuDam, vungChu, GiaoDien.ChuChinh,
                    TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
                _cacCot.Add((new RectangleF(x0, tren, 21 + rongChu, 20), c.Ten));
                x0 += 34 + rongChu;
            }
            tren += 28;
        }
        tren += 16;   // chua cho cho so ghi tren dau cot cao nhat

        var tatCa = _chuois.SelectMany(c => c.GiaTris).ToList();
        var lon = Math.Max(0, tatCa.Max());
        var nho = Math.Min(0, tatCa.Min());
        if (lon == nho) lon = nho + 1;
        var buoc = BuocDep((lon - nho) / 5);
        lon = Math.Ceiling(lon / buoc) * buoc;
        nho = Math.Floor(nho / buoc) * buoc;

        var trai = 64f;
        var phai = Width - 12f;
        // Nhan truc ngang LUON nam ngang, ke ca khi thu nho man hinh (khong xoay nghieng):
        //  - Nhan thoi gian "01/2026", "Quý 1/2026": 2 tang. Tren = ky ("Tháng 1" / "Quý 1", hep thi "T1" / "Q1"),
        //    duoi = nam, chi ghi o ky dau moi nam, co vach doc nhat ngan cach cac nam.
        //  - "KH001 - Nguyen Van A": dong 1 ma (dam), dong 2.. ten (nhat, rut gon "..."). Hep thi chi ma.
        //  - Van khong vua thi ghi nhan cach quang (moi 2, 3... nhom ghi 1 nhan). Re chuot vao nhan xem day du.
        var rongNhom = (phai - trai) / _nhans.Count;
        var rongNhan = (int)rongNhom - 4;
        var thoiGian = _nhans.Select(TachThoiGian).ToList();
        var laThoiGian = thoiGian.All(t => t != null);
        var nhans = _nhans.Select(TachNhan).ToList();
        var coMa = !laThoiGian && nhans.Any(n => n.Ma != null);
        var kyDai = true;
        int buocNhan, soDongTen;
        if (laThoiGian)
        {
            kyDai = thoiGian.Max(t => TextRenderer.MeasureText(t!.Value.Dai, ChuMa).Width) <= rongNhan;
            var rongKy = thoiGian.Max(t => TextRenderer.MeasureText(kyDai ? t!.Value.Dai : t!.Value.Ngan, ChuMa).Width);
            buocNhan = Math.Max(1, (int)Math.Ceiling((rongKy + 8) / rongNhom));
            soDongTen = 1;   // dong nam
        }
        else
        {
            var rongDau = nhans.Max(n => TextRenderer.MeasureText(n.Ma ?? n.Ten.Split(' ')[0], ChuMa).Width);
            buocNhan = Math.Max(1, (int)Math.Ceiling((rongDau + 6) / rongNhom));
            soDongTen = !coMa ? (buocNhan > 1 ? 1 : 2) : buocNhan > 1 ? 0 : rongNhan >= 80 ? 2 : rongNhan >= 44 ? 1 : 0;
        }
        // Ma / ten khong vua 1 nhom nhung vua 2 nhom: xep so le 2 hang (nhom chan hang tren, nhom le hang duoi) de KHONG mat nhan nao
        var soLe = !laThoiGian && buocNhan == 2;
        if (soLe) buocNhan = 1;
        var soDongNhan = soLe ? 2 : (coMa || laThoiGian ? 1 : 0) + soDongTen;
        var duoi = Height - (8f + soDongNhan * Font.Height + 4);
        if (duoi - tren < 40 || phai - trai < 60) return;

        float Y(decimal v) => duoi - (float)((v - nho) / (lon - nho)) * (duoi - tren);

        // nen xam rat nhat cho nhom thu 2, 4, ... giup mat bam theo tung nhom (ve truoc luoi de khong che luoi)
        using (var nen = new SolidBrush(Color.FromArgb(0xF6, 0xF6, 0xF6)))
            for (var i = 1; i < _nhans.Count; i += 2)
                g.FillRectangle(nen, trai + i * (phai - trai) / _nhans.Count, tren - 16, (phai - trai) / _nhans.Count, duoi - tren + 16);

        // luoi ngang (net dut, nhat de khong lan voi cot) + nhan truc
        using (var but = new Pen(Color.FromArgb(0xE6, 0xE6, 0xE6)) { DashStyle = DashStyle.Dash })
        {
            for (var v = nho; v <= lon + buoc / 2; v += buoc)
            {
                var y = Y(v);
                g.DrawLine(but, trai, y, phai, y);
                var chu = GiaoDien.TienGon(v);
                var sz = TextRenderer.MeasureText(chu, Font);
                TextRenderer.DrawText(g, chu, Font, new Point((int)trai - sz.Width - 4, (int)y - sz.Height / 2), GiaoDien.ChuPhu);
            }
        }
        using (var butKhong = new Pen(GiaoDien.ChuPhu))
            g.DrawLine(butKhong, trai, Y(0), phai, Y(0));

        // cot (co khe 2px giua cac cot trong nhom; nhom cach nhau 25% be rong)
        var rongCot = Math.Max(2f, Math.Min(56f, rongNhom * 0.75f / _chuois.Count));
        var khe = rongCot >= 8 ? 2f : 0.5f;
        // so tren dau cot: hien o TAT CA cot hoac KHONG cot nao (tranh cho co cho khong, nhin lon xon)
        var hienSo = tatCa.Where(v => v != 0).All(v => TextRenderer.MeasureText(GiaoDien.TienGon(v), Font).Width - 6 <= rongCot);
        for (var i = 0; i < _nhans.Count; i++)
        {
            var batDau = trai + i * rongNhom + (rongNhom - rongCot * _chuois.Count) / 2;
            for (var j = 0; j < _chuois.Count; j++)
            {
                var v = i < _chuois[j].GiaTris.Count ? _chuois[j].GiaTris[i] : 0;
                var y1 = Y(Math.Max(v, 0));
                var y2 = Y(Math.Min(v, 0));
                var vung = new RectangleF(batDau + j * rongCot, y1, rongCot - khe, Math.Max(1, y2 - y1));
                using var co = new SolidBrush(moiMauMotNhom && i < MauTheoNhom!.Count ? MauTheoNhom[i] : _chuois[j].Mau);
                g.FillRectangle(co, vung);
                _cacCot.Add((vung, $"{_nhans[i]}\n{_chuois[j].Ten}: {v.ToString("N0", GiaoDien.Vn)} đ"));
                // so ghi tren dau cot (duoi chan cot neu am)
                if (v != 0 && hienSo)
                {
                    var chuSo = GiaoDien.TienGon(v);
                    var sz = TextRenderer.MeasureText(chuSo, Font);
                    var ySo = v > 0 ? vung.Top - sz.Height : vung.Bottom + 1;
                    var vungSo = new Rectangle((int)(vung.Left + vung.Width / 2 - sz.Width / 2f), (int)ySo, sz.Width, sz.Height);
                    TextRenderer.DrawText(g, chuSo, Font, vungSo, GiaoDien.ChuChinh, TextFormatFlags.HorizontalCenter);
                }
            }
            // nhan truc ngang (luon nam ngang)
            var xNhom = (int)(trai + i * rongNhom);
            var vungNhan = new Rectangle(xNhom, (int)duoi + 2, (int)rongNhom, Height - (int)duoi - 2);
            _cacCot.Add((vungNhan, _nhans[i]));   // re chuot vao nhan: hien nhan day du
            var y = (int)duoi + 5;
            // nhan ghi cach quang thi duoc rong bang buocNhan nhom, canh giua nhom cua no
            var rongGhi = (int)(rongNhom * (soLe ? 2 : buocNhan));
            var xGhi = (int)(xNhom + rongNhom / 2 - rongGhi / 2f);
            if (soLe)
            {
                var (maSl, tenSl) = nhans[i];
                TextRenderer.DrawText(g, maSl ?? tenSl, ChuMa, new Rectangle(xGhi, y + i % 2 * (Font.Height + 1), rongGhi, Font.Height + 2),
                    GiaoDien.ChuChinh, TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis);
                continue;
            }
            if (laThoiGian)
            {
                var t = thoiGian[i]!.Value;
                var namMoi = i == 0 || thoiGian[i - 1]!.Value.Nam != t.Nam;
                if (namMoi && i > 0)
                    using (var vach = new Pen(Color.FromArgb(0xC8, 0xC8, 0xC8)))
                        g.DrawLine(vach, xNhom, tren - 16, xNhom, duoi + 2 * Font.Height + 6);
                if (i % buocNhan == 0)
                    TextRenderer.DrawText(g, kyDai ? t.Dai : t.Ngan, ChuMa, new Rectangle(xGhi, y, rongGhi, Font.Height + 2),
                        GiaoDien.ChuChinh, TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPadding);
                // ghi nam o ky dau moi nam; nam chi co vai ky (khong du cho) thi bo, tru nam cuoi cung
                var soKyCuaNam = thoiGian.Skip(i).TakeWhile(x => x!.Value.Nam == t.Nam).Count();
                var duCho = soKyCuaNam * rongNhom >= TextRenderer.MeasureText(t.Nam, Font).Width + 6 || i + soKyCuaNam == _nhans.Count;
                if (namMoi && duCho)
                    TextRenderer.DrawText(g, t.Nam, Font, new Point(xNhom + 3, y + Font.Height + 2), GiaoDien.ChuPhu);
                continue;
            }
            if (i % buocNhan != 0) continue;
            var (ma, ten) = nhans[i];
            if (ma != null)
            {
                TextRenderer.DrawText(g, ma, ChuMa, new Rectangle(xGhi, y, rongGhi, Font.Height + 2), GiaoDien.ChuChinh,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPadding);
                y += Font.Height + 1;
            }
            // ten: co ma thi chu nhat (phu) o duoi ma; khong co ma (vd "2026", "Khach vang lai") thi chu dam, dung ca cho cua dong ma
            var soDong = ma != null ? soDongTen : soDongTen + (coMa ? 1 : 0);
            if (soDong > 0)
            {
                var vungTen = new Rectangle(xGhi + 2, y, rongGhi - 4, soDong * Font.Height + 1);
                var co = TextFormatFlags.HorizontalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.TextBoxControl
                         | (soDong > 1 ? TextFormatFlags.WordBreak : TextFormatFlags.SingleLine);
                TextRenderer.DrawText(g, ten, ma != null ? Font : ChuMa, vungTen, ma != null ? GiaoDien.ChuPhu : GiaoDien.ChuChinh, co);
            }
        }
    }

    // "01/2026" -> ("Tháng 1", "T1", "2026"); "Quý 3/2025" -> ("Quý 3", "Q3", "2025"); nhan khac -> null
    private static (string Dai, string Ngan, string Nam)? TachThoiGian(string nhan)
    {
        var m = System.Text.RegularExpressions.Regex.Match(nhan, @"^(\d{1,2})/(\d{4})$");
        if (m.Success) return ($"Tháng {int.Parse(m.Groups[1].Value)}", $"T{int.Parse(m.Groups[1].Value)}", m.Groups[2].Value);
        m = System.Text.RegularExpressions.Regex.Match(nhan, @"^Quý (\d)/(\d{4})$");
        return m.Success ? ($"Quý {m.Groups[1].Value}", $"Q{m.Groups[1].Value}", m.Groups[2].Value) : null;
    }

    private static readonly Font ChuMa = new(GiaoDien.TenFont, 8.5f, FontStyle.Bold);

    // "KH001 - Nguyen Van A" -> ("KH001", "Nguyen Van A"); "SP068 - Ao khoac - Den - L" -> ("SP068", "Ao khoac - Den - L"); "Quy 1/2026" -> (null, "Quy 1/2026")
    private static (string? Ma, string Ten) TachNhan(string nhan)
    {
        var m = System.Text.RegularExpressions.Regex.Match(nhan, @"^([A-Z]{2,4}\d{2,})\s*-\s*(.+)$");
        return m.Success ? (m.Groups[1].Value, m.Groups[2].Value) : (null, nhan);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var trung = _cacCot.FirstOrDefault(c => c.Vung.Contains(e.Location)).Chu;
        if (trung == _goiYCuoi) return;
        _goiYCuoi = trung;
        if (trung == null) _goiY.Hide(this);
        else _goiY.Show(trung, this, e.X + 12, e.Y + 12, 4000);
    }

    // 1, 2, 5 x 10^n
    private static decimal BuocDep(decimal tho)
    {
        if (tho <= 0) return 1;
        var mu = (decimal)Math.Pow(10, Math.Floor(Math.Log10((double)tho)));
        var ti = tho / mu;
        return (ti <= 1 ? 1 : ti <= 2 ? 2 : ti <= 5 ? 5 : 10) * mu;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _goiY.Dispose();
        base.Dispose(disposing);
    }
}
