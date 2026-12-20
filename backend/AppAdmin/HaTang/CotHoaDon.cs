namespace AppAdmin.HaTang;

// Bon cot tien dung chung cho moi bang hoa don (man Hoa don, Tim kiem, tab hoa don cua Khach hang / Nhan vien).
// Dat ngay sau cac cot ma cua hoa don, truoc Ma KH:
//   Thanh tien  = tien hang truoc giam      Da giam   = tien giam (khuyen mai / voucher)
//   Phai tra    = so tien sau giam          Chua tra  = con phai thu (hoa don cho thanh toan), 0 khi da tra / da huy
public static class CotHoaDon
{
    public static Luoi<HoaDonDTO> CotTien(this Luoi<HoaDonDTO> l) =>
        l.Them("Thành tiền", h => h.ThanhTienGoc, 105, "N0", canPhai: true)
            .Them("Đã giảm", h => h.TienGiam, 90, "N0", canPhai: true, mau: h => h.TienGiam > 0 ? GiaoDien.XanhLa : GiaoDien.ChuPhu)
            .Them("Phải trả", h => h.TongTien, 105, "N0", canPhai: true)
            .Them("Chưa trả", h => h.ConChuaTra, 95, "N0", canPhai: true, mau: h => h.ConChuaTra > 0 ? GiaoDien.Do : GiaoDien.ChuPhu);
}
