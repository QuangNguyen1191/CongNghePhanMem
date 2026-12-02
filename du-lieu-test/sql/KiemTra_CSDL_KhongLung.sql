/* =====================================================================
   KIEM TRA CSDL "KHONG LUNG" (yeu cau 1) - CHI DOC, KHONG SUA GI
   Chay:  sqlcmd -S . -E -d QL_BanThoiTrang -I -f 65001 -i du-lieu-test\sql\KiemTra_CSDL_KhongLung.sql
   Moi dong ket qua phai co "So loi" = 0. Dong nao > 0 thi chay phan "Chi tiet" ben duoi de xem ma bi lung.
   ===================================================================== */
SET NOCOUNT ON;

SELECT kiem_tra AS [Kiểm tra], so_loi AS [Số lỗi], CASE WHEN so_loi = 0 THEN N'ĐẠT (OK)' ELSE N'LỦNG (LOI)' END AS [Kết quả]
FROM (
    SELECT 1 AS tt, N'Khách hàng không có hóa đơn nào' AS kiem_tra,
           (SELECT COUNT(*) FROM KHACH_HANG k WHERE NOT EXISTS (SELECT 1 FROM HOA_DON h WHERE h.ma_kh = k.ma_kh)) AS so_loi
    UNION ALL SELECT 2, N'Nhà cung cấp không có phiếu nhập nào',
           (SELECT COUNT(*) FROM NHA_CUNG_CAP n WHERE NOT EXISTS (SELECT 1 FROM PHIEU_NHAP p WHERE p.ma_ncc = n.ma_ncc))
    UNION ALL SELECT 3, N'Sản phẩm chưa từng nhập kho',
           (SELECT COUNT(*) FROM SAN_PHAM s WHERE NOT EXISTS (SELECT 1 FROM CHI_TIET_PHIEU_NHAP c WHERE c.ma_sp = s.ma_sp))
    UNION ALL SELECT 4, N'Sản phẩm chưa từng bán',
           (SELECT COUNT(*) FROM SAN_PHAM s WHERE NOT EXISTS (SELECT 1 FROM CHI_TIET_HOA_DON c WHERE c.ma_sp = s.ma_sp))
    UNION ALL SELECT 5, N'Hóa đơn không có dòng chi tiết',
           (SELECT COUNT(*) FROM HOA_DON h WHERE NOT EXISTS (SELECT 1 FROM CHI_TIET_HOA_DON c WHERE c.ma_hoa_don = h.ma_hoa_don))
    UNION ALL SELECT 6, N'Đơn đặt hàng không có dòng chi tiết',
           (SELECT COUNT(*) FROM DON_DAT_HANG d WHERE NOT EXISTS (SELECT 1 FROM CHI_TIET_DON_DAT_HANG c WHERE c.ma_don = d.ma_don))
    UNION ALL SELECT 7, N'Phiếu nhập không có dòng chi tiết',
           (SELECT COUNT(*) FROM PHIEU_NHAP p WHERE NOT EXISTS (SELECT 1 FROM CHI_TIET_PHIEU_NHAP c WHERE c.ma_phieu_nhap = p.ma_phieu_nhap))
    UNION ALL SELECT 8, N'Hóa đơn: tổng tiền ≠ tổng thành tiền - tiền giảm',
           (SELECT COUNT(*) FROM HOA_DON h
            WHERE h.tong_tien <> (SELECT SUM(c.thanh_tien) FROM CHI_TIET_HOA_DON c WHERE c.ma_hoa_don = h.ma_hoa_don) - h.tien_giam)
    UNION ALL SELECT 9, N'Phiếu nhập: tổng tiền ≠ tổng thành tiền',
           (SELECT COUNT(*) FROM PHIEU_NHAP p
            WHERE p.tong_tien <> (SELECT SUM(c.thanh_tien) FROM CHI_TIET_PHIEU_NHAP c WHERE c.ma_phieu_nhap = p.ma_phieu_nhap))
    UNION ALL SELECT 10, N'Dòng chi tiết: thành tiền ≠ số lượng × đơn giá',
           (SELECT COUNT(*) FROM CHI_TIET_HOA_DON WHERE thanh_tien <> so_luong * don_gia_ban)
         + (SELECT COUNT(*) FROM CHI_TIET_PHIEU_NHAP WHERE thanh_tien <> so_luong * don_gia_nhap)
    UNION ALL SELECT 11, N'Tồn kho âm',
           (SELECT COUNT(*) FROM SAN_PHAM WHERE so_luong < 0)
    UNION ALL SELECT 12, N'Khóa ngoại bị tắt / không được tin cậy',
           (SELECT COUNT(*) FROM sys.foreign_keys WHERE is_disabled = 1 OR is_not_trusted = 1)
) x
ORDER BY tt;

PRINT N'--- Chi tiết (chỉ hiện khi có lỗi) ---';
SELECT N'KH không có HĐ' AS loai, ma_kh AS ma, ho_ten AS ten FROM KHACH_HANG k
WHERE NOT EXISTS (SELECT 1 FROM HOA_DON h WHERE h.ma_kh = k.ma_kh)
UNION ALL
SELECT N'NCC không có PN', ma_ncc, ten_ncc FROM NHA_CUNG_CAP n
WHERE NOT EXISTS (SELECT 1 FROM PHIEU_NHAP p WHERE p.ma_ncc = n.ma_ncc)
UNION ALL
SELECT N'SP chưa bán', ma_sp, ten_sp FROM SAN_PHAM s
WHERE NOT EXISTS (SELECT 1 FROM CHI_TIET_HOA_DON c WHERE c.ma_sp = s.ma_sp);
