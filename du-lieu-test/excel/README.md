# File Excel có sẵn dữ liệu để nạp thử vào CSDL (yêu cầu 7)

App Admin **đọc Excel** ở 7 chỗ. Đây là những chỗ mà ngoài thực tế dữ liệu hay có sẵn trong file Excel (hoặc cần sửa hàng loạt), nhập tay từng dòng thì rất lâu:

| # | Chỗ trong App Admin | File để thử | Dùng khi nào | Ghi vào |
|---|---|---|---|---|
| 1 | **Sản phẩm & tồn kho** (`Ctrl+4`), nút **Nhập Excel** (`Ctrl+I`) | `1_SanPham_NapThu.xlsx` | Ra bộ sưu tập mới, có danh sách nhiều SKU (tên, loại, màu, size, giá) | Bảng `SAN_PHAM` (tồn = 0) |
| 2 | **Khách hàng**, nút **Nhập Excel** (`Ctrl+I`) | `2_KhachHang_NapThu.xlsx` | Chuyển danh sách khách cũ (sổ, phần mềm cũ, hội viên) vào hệ thống | Bảng `KHACH_HANG` |
| 3 | **Nhà cung cấp**, nút **Nhập Excel** (`Ctrl+I`) | `3_NhaCungCap_NapThu.xlsx` | Có danh bạ nhà cung cấp sẵn | Bảng `NHA_CUNG_CAP` |
| 4 | **Phiếu nhập**, lập phiếu (`Ctrl+N`), nút **Đọc từ Excel** (`Ctrl+I`) | `4_ChiTietPhieuNhap_NapThu.xlsx` | Nhà cung cấp gửi file danh sách hàng giao (mã SP, số lượng, giá nhập) | Thêm dòng vào phiếu đang lập; bấm **Lưu phiếu** mới ghi `PHIEU_NHAP` và cộng tồn |

3 chỗ sau thêm vào cho giống các app bán lẻ thật (KiotViet, Sapo, Shopify đều có):

| # | Chỗ trong App Admin | File để thử | Dùng khi nào | Ghi vào |
|---|---|---|---|---|
| 5 | **Sản phẩm & tồn kho**: **Tải bảng giá** (`Ctrl+Shift+G`) rồi **Cập nhật giá từ Excel** (`Ctrl+G`) | `5_CapNhatGia_NapThu.xlsx` | Đổi giá cả loạt SP (đổi mùa, tăng giá nhập). Tải bảng giá các SP đang lọc, chỉ điền cột **Đơn giá mới** ở dòng cần đổi | Cột `don_gia` bảng `SAN_PHAM` (1 giao dịch) |
| 6 | **Khuyến mãi** → Thêm/Sửa, hình thức *Theo sản phẩm* → **Đọc từ Excel** (`Ctrl+I`) | `6_KM_SanPham_NapThu.xlsx` | Chương trình xả hàng nhiều SP, mỗi SP 1 mức % | Bảng chi tiết của form; bấm **Lưu** mới ghi `CT_KM_SAN_PHAM` |
| 7 | **Khuyến mãi** → Thêm/Sửa, hình thức *Voucher* → **Đọc từ Excel** (`Ctrl+I`) | `7_Voucher_NapThu.xlsx` | Phát nhiều mã riêng cho KOL, đối tác, sinh viên | Bảng chi tiết của form; bấm **Lưu** mới ghi `CT_KM_VOUCHER` |

Cố ý **không** có đọc Excel cho:
- **Hóa đơn, đơn hàng, đổi trả**: là giao dịch phát sinh khi bán, phải đi qua nghiệp vụ trừ kho, tính khuyến mãi, tích điểm. Nạp thẳng từ file sẽ làm lệch tồn kho và doanh thu.
- **Nhân viên, tài khoản**: cần đặt mật khẩu, phân quyền từng người. Để file chứa mật khẩu đi lòng vòng là không an toàn.
- **Tồn kho trực tiếp**: tồn chỉ đổi qua phiếu nhập, bán hàng, đổi trả (có chứng từ). Muốn cộng tồn từ file thì dùng chỗ số 4 (phiếu nhập).

**Ghi Excel** (xuất) thì có ở: Sản phẩm, Khách hàng, Nhân viên, Nhà cung cấp, Hóa đơn, Phiếu nhập, kết quả Tìm kiếm, Báo cáo thống kê (`Ctrl+E`) và **Tải bảng giá**. Nút **File mẫu** / **Tải file mẫu** tải file trống đúng cột để tự điền.

## Luồng nạp: luôn hỏi trước khi ghi vào CSDL

1. Bấm **Nhập Excel**, chọn file.
2. App đọc file, kiểm tra từng dòng và mở màn **Xem trước**: bảng dòng hợp lệ, bảng dòng lỗi (số dòng trong file + lý do). Lúc này **chưa ghi gì vào CSDL**.
3. Bấm **Thêm N dòng hợp lệ** (hoặc `Ctrl+S`), app **hỏi xác nhận**: nạp bao nhiêu dòng, vào bảng nào, dòng lỗi bị bỏ qua, có hoàn tác được không. Nút mặc định là **No**.
4. Chọn **Yes** thì mới ghi vào CSDL, sau đó báo kết quả và tải lại danh sách. Chọn **No** thì quay lại màn xem trước, không ghi gì.

## Các dòng lỗi được để sẵn trong file (để thấy app bắt lỗi)

| File | Dòng lỗi | Lỗi |
|---|---|---|
| 1_SanPham | dòng 10, 11 | Mã loại `LSP99` không có; đơn giá âm |
| 2_KhachHang | dòng 12 | SĐT có chữ, bị bắt ở bước xem trước |
| 2_KhachHang | dòng 13 | Trùng SĐT với `khach01`, bị báo **lúc ghi**, các dòng khác vẫn vào |
| 4_ChiTietPhieuNhap | dòng 10 | `SP187` lặp lại, được **cộng dồn** vào dòng trên, không tạo dòng trùng |
| 4_ChiTietPhieuNhap | dòng 11, 12 | `SP999` không có; số lượng = 0 |
| 5_CapNhatGia | dòng 11, 12 | Giá mới âm; giá mới không phải số. SP009 giá mới = giá cũ nên **bỏ qua** (không tính lỗi), các dòng để trống giữ giá cũ. Kết quả: 8 SP áo thun giảm 293.000 → 249.000, 3 SP AIRism tăng 244.000 → 264.000 |
| 6_KM_SanPham | dòng 12–15 | SP012 đang ngừng bán; `SP999` không có; % giảm 150; SP001 lặp lại |
| 7_Voucher | dòng 9–12 | Mã có dấu cách; `WELCOME10` đã thuộc chương trình khác; mã lặp trong file; % giảm = 0. Mã chữ thường (`sinhvien2027`) tự viết hoa |

Nạp xong muốn đưa CSDL demo về như cũ thì chạy `demo\4_LAM_MOI_DU_LIEU.bat`.
