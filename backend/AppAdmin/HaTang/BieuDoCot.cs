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

        // chu thich: o mau to + chu dam, de nhin ra chuoi nao mau nao
        var x0 = 10f;
        foreach (var c in _chuois)
        {
            using var co = new SolidBrush(c.Mau);
            g.FillRectangle(co, x0, tren + 2, 16, 14);
            TextRenderer.DrawText(g, c.Ten, GiaoDien.ChuDam, new Point((int)x0 + 21, (int)tren), GiaoDien.ChuChinh);
            x0 += 34 + TextRenderer.MeasureText(c.Ten, GiaoDien.ChuDam).Width;
        }
        tren += 28 + 16;   // chua cho cho so ghi tren dau cot cao nhat

        var tatCa = _chuois.SelectMany(c => c.GiaTris).ToList();
        var lon = Math.Max(0, tatCa.Max());
        var nho = Math.Min(0, tatCa.Min());
        if (lon == nho) lon = nho + 1;
        var buoc = BuocDep((lon - nho) / 5);
        lon = Math.Ceiling(lon / buoc) * buoc;
        nho = Math.Floor(nho / buoc) * buoc;

        var trai = 64f;
        var phai = Width - 12f;
        // Nhan truc ngang KHONG xoay nghieng: "KH001 - Nguyen Van A" tach thanh 2 phan
        //   dong 1: ma (dam, ngan, luon doc duoc)   dong 2..: ten (nhat, rut gon "..." vua be rong nhom)
        // Nhom qua hep thi chi hien ma; ma cung khong vua moi xoay nghieng ma. Re chuot vao nhan xem ten day du.
        var rongNhan = (int)((phai - trai) / _nhans.Count) - 4;
        var nhans = _nhans.Select(TachNhan).ToList();
        var coMa = nhans.Any(n => n.Ma != null);
        var xoay = nhans.Any(n => TextRenderer.MeasureText(n.Ma ?? n.Ten.Split(' ')[0], ChuMa).Width > rongNhan + 2);
        var soDongTen = xoay ? 0 : !coMa ? 2 : rongNhan >= 110 ? 2 : rongNhan >= 44 ? 1 : 0;
        var duoi = Height - (xoay ? 56f : 8f + ((coMa ? 1 : 0) + soDongTen) * Font.Height + 2);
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
        var rongNhom = (phai - trai) / _nhans.Count;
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
                using var co = new SolidBrush(_chuois[j].Mau);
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
            // nhan truc ngang
            var (ma, ten) = nhans[i];
            var xNhom = (int)(trai + i * rongNhom);
            var vungNhan = new Rectangle(xNhom, (int)duoi + 2, (int)rongNhom, Height - (int)duoi - 2);
            _cacCot.Add((vungNhan, _nhans[i]));   // re chuot vao nhan: hien ten day du
            if (xoay)
            {
                var trangThai = g.Save();
                g.TranslateTransform(xNhom + rongNhom / 2 - 4, duoi + 6);
                g.RotateTransform(35);
                using var co = new SolidBrush(GiaoDien.ChuChinh);
                g.DrawString(ma ?? (ten.Length > 14 ? ten[..13] + "…" : ten), ChuMa, co, 0, 0);
                g.Restore(trangThai);
                continue;
            }
            var y = (int)duoi + 5;
            if (ma != null)
            {
                TextRenderer.DrawText(g, ma, ChuMa, new Rectangle(xNhom, y, (int)rongNhom, Font.Height + 2), GiaoDien.ChuChinh,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPadding);
                y += Font.Height + 1;
            }
            // ten: co ma thi chu nhat (phu) o duoi ma; khong co ma (vd "Quy 1/2026", "Khach vang lai") thi chu dam, dung ca cho cua dong ma
            var soDong = ma != null ? soDongTen : soDongTen + (coMa ? 1 : 0);
            if (soDong > 0)
            {
                var vungTen = new Rectangle(xNhom + 2, y, (int)rongNhom - 4, soDong * Font.Height + 1);
                var co = TextFormatFlags.HorizontalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding
                         | (soDong > 1 ? TextFormatFlags.WordBreak : TextFormatFlags.SingleLine);
                TextRenderer.DrawText(g, ten, ma != null ? Font : ChuMa, vungTen, ma != null ? GiaoDien.ChuPhu : GiaoDien.ChuChinh, co);
            }
        }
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
