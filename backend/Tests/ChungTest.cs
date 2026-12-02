using BLL;

[assembly: CollectionBehavior(DisableTestParallelization = true)]

namespace Tests;

// Test tich hop chay tren CSDL TEST rieng (QL_BanThoiTrang_Test), duoc CHAY_TEST.bat tao moi tu du lieu mau moi lan chay.
// Doi chuoi ket noi bang bien moi truong QLBTT_KET_NOI neu can.
// CHAN chay vao CSDL demo QL_BanThoiTrang: test them / sua / huy du lieu that, chay nham se lam web + App Admin
// hien san pham "SP test...", don rac... Muon co tinh chay vao CSDL demo thi dat QLBTT_CHO_PHEP_DEMO=1.
public static class MoiTruong
{
    public const string CsdlDemo = "QL_BanThoiTrang";

    public static readonly string ChuoiKetNoi = Environment.GetEnvironmentVariable("QLBTT_KET_NOI")
        ?? "Server=localhost;Database=QL_BanThoiTrang_Test;Trusted_Connection=True;TrustServerCertificate=True";

    private static bool _da;
    public static void KhoiTao()
    {
        if (_da) return;
        KhongChoChayVaoCsdlDemo(ChuoiKetNoi);
        HeThongBLL.CauHinh(ChuoiKetNoi);
        _da = true;
    }

    public static void KhongChoChayVaoCsdlDemo(string chuoi)
    {
        var csdl = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(chuoi).InitialCatalog;
        if (string.Equals(csdl, CsdlDemo, StringComparison.OrdinalIgnoreCase)
            && Environment.GetEnvironmentVariable("QLBTT_CHO_PHEP_DEMO") != "1")
            throw new InvalidOperationException(
                $"Không chạy test vào CSDL demo {CsdlDemo} (test sẽ ghi dữ liệu rác vào web và App Admin). "
                + "Hãy chạy CHAY_TEST.bat ở thư mục gốc: nó tạo CSDL riêng QL_BanThoiTrang_Test rồi mới chạy test.");
    }
}

public abstract class TestCoSo
{
    protected TestCoSo() => MoiTruong.KhoiTao();

    protected static DTO.SanPhamDTO SanPhamConHang(int toiThieu = 5, int boQua = 0) =>
        new SanPhamBLL().LayTatCa(true).Where(s => s.SoLuong >= toiThieu).OrderByDescending(s => s.SoLuong).Skip(boQua).First();

    protected static int Ton(string maSp) => new SanPhamBLL().LayTheoMa(maSp).SoLuong;

    protected static DTO.PhienDangNhapDTO DangNhap(string ten, DTO.NoiDangNhap noi) =>
        new TaiKhoanBLL().DangNhap(ten, "123456", noi);
}

public class ChanCsdlDemoTest
{
    [Fact]
    public void KhongChoChayTestVaoCsdlDemo()
    {
        if (Environment.GetEnvironmentVariable("QLBTT_CHO_PHEP_DEMO") == "1") return;
        Assert.Throws<InvalidOperationException>(() =>
            MoiTruong.KhongChoChayVaoCsdlDemo("Server=localhost;Database=QL_BanThoiTrang;Trusted_Connection=True"));
        MoiTruong.KhongChoChayVaoCsdlDemo("Server=localhost;Database=QL_BanThoiTrang_Test;Trusted_Connection=True");
    }
}
