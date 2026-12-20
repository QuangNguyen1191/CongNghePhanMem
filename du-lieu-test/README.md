# Dữ liệu test

Mọi file dữ liệu dùng để test đồ án nằm trong thư mục này, để không lẫn với code và dữ liệu demo.

| Thư mục / file | Là gì | Dùng thế nào |
|---|---|---|
| `excel/` | 7 file Excel **có sẵn dữ liệu** để nạp thử (sản phẩm, khách hàng, nhà cung cấp, chi tiết phiếu nhập, cập nhật giá, SP khuyến mãi, voucher). Mỗi file có vài dòng hợp lệ và vài dòng lỗi để sẵn | Xem `excel/README.md`: file nào nạp ở màn nào, phím tắt, dòng lỗi nào sẽ bị bắt |
| `TAO_DU_LIEU_TEST.bat` + `TaoDuLieuTest/` | Công cụ **thêm khoảng 50 bản ghi cho mỗi chức năng** vào CSDL demo: 50 khuyến mãi đủ 5 hình thức (có 10 chương trình kết hợp), 50 nhà cung cấp, 50 SKU (size mới của mẫu có sẵn, dùng lại ảnh nên web không bị ô trống), 50 phiếu nhập, 50 khách hàng, 50 hóa đơn tại quầy, 50 phiếu đổi trả, 50 đơn online đủ trạng thái, 50 phiếu hoàn tiền (một nửa đã hoàn), 50 nhân viên kèm tài khoản (mật khẩu `123456`), 50 dòng giỏ hàng. Dữ liệu tạo qua chính các hàm BLL nên đúng quy tắc nghiệp vụ, chạy xong CSDL vẫn đạt 12/12 phép không lủng | Bấm đúp `TAO_DU_LIEU_TEST.bat`, gõ `C` để xác nhận. Mỗi lần chạy thêm 1 lô mới, không xóa gì; muốn về dữ liệu mẫu sạch thì chạy `demo\4_LAM_MOI_DU_LIEU.bat` |
| `TAO_KHUYEN_MAI_TEST.bat` | Chỉ thêm khuyến mãi: **40 chương trình cho mỗi hình thức** (theo sản phẩm, theo hóa đơn, voucher, kết hợp, thành viên mới), chia đều đang chạy / sắp diễn ra / đã kết thúc. Chương trình đang chạy ưu tiên giảm giá các SKU chưa được giảm, SKU mới nhất trước. Ưu đãi thành viên mới chỉ có sắp diễn ra và đã kết thúc, vì hệ thống chỉ áp 1 ưu đãi thành viên mới đang chạy | Bấm đúp, gõ `C`. Muốn số khác: `TAO_KHUYEN_MAI_TEST.bat localhost QL_BanThoiTrang 20` |
| `sql/KiemTra_CSDL_KhongLung.sql` | 12 phép kiểm tra CSDL **không lủng** (yêu cầu 1): khách hàng nào cũng có hóa đơn, nhà cung cấp nào cũng có phiếu nhập, sản phẩm nào cũng đã nhập và đã bán, chứng từ nào cũng có chi tiết, tổng tiền khớp, tồn không âm, khóa ngoại bật. **Chỉ đọc, không sửa gì** | `sqlcmd -S . -E -d QL_BanThoiTrang -I -f 65001 -i du-lieu-test\sql\KiemTra_CSDL_KhongLung.sql`. Mọi dòng phải là `ĐẠT (OK)` |

Các bộ test tự động (không cần mở file nào ở đây):

| Bộ test | Ở đâu | Số ca |
|---|---|---|
| Kiểm thử CSDL (ràng buộc, khóa, CHECK) | `database/KiemThu_QL_BanThoiTrang.sql` | 56 |
| CSDL không lủng | `du-lieu-test/sql/KiemTra_CSDL_KhongLung.sql` | 12 |
| xUnit (BLL, DAL, thống kê 2 cách, Excel, PDF; có ca **đọc đúng 7 file trong `excel/`**) | `backend/Tests` | xem kết quả `CHAY_TEST` |
| Test API | `api-tests` | 122 |
| Test E2E web bán hàng | `web-ban-hang/e2e` | 34 |

## Chạy toàn bộ test

Bấm đúp `CHAY_TEST.bat` ở thư mục gốc. Script tạo mới CSDL riêng `QL_BanThoiTrang_Test` từ dữ liệu mẫu rồi chạy lần lượt: SQL → CSDL không lủng → xUnit → API → E2E. **Không đụng tới CSDL demo `QL_BanThoiTrang`.**

Nạp thử file Excel bằng tay trong App Admin thì có ghi vào CSDL demo. Thử xong muốn đưa về dữ liệu mẫu sạch thì chạy `demo\4_LAM_MOI_DU_LIEU.bat` (gõ `LAMMOI` để xác nhận).
