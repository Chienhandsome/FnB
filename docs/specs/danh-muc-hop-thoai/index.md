# Danh mục mở bằng hộp thoại: cùng giao diện như Kho hàng

- Trạng thái: **ĐÃ DUYỆT** (Chiến duyệt 16/12/2026, Q1–Q3 theo đề xuất). Bắt đầu đợt 1.
- Yêu cầu (Chiến 16/12): "xác định tất cả danh mục hộp thoại (...), rồi chuyển sang UI giống với kho hàng vừa làm".
- Mẫu: [`danh-muc-kho-hang/giao-dien.md`](../danh-muc-kho-hang/giao-dien.md), code `WarehouseCatalogView` (`c5df143`).

## 1. Cách xác định
Ở bản chép CSDL app gốc, `STABLEDESC.TABLETYPE = 0` mở bằng **hộp thoại**, `2` là tab lưới có cây nhóm, `3` là màn chứng từ.
Đã thấy hộp thoại trên app gốc: Kho hàng, Lý do thu chi, Tài khoản ngân hàng, Nhân viên, Ca làm việc (16/12, ảnh ở `../img/danh-muc-hop-thoai/`), Đơn vị tính (15/12). Các mục khác **suy theo `TABLETYPE = 0`, chưa mở trên app gốc** (nhiều mục chỉ mở được từ nút "Danh mục" trong hộp nhập liệu).

## 2. Danh sách và đợt làm

| Đợt | Danh mục (bảng) | Đường mở ở bản mới | Đang là | Bằng chứng gốc |
|---|---|---|---|---|
| xong | Kho hàng (`DKHOHANG`) | menu, nút | hộp mới | đã thấy |
| 1 | Lý do thu chi (`DLYDOTHUCHI`) | menu, nút | tab lưới; nút mở lưới | đã thấy |
| 1 | Tài khoản ngân hàng (`DTAIKHOANNGANHANG`) | menu, nút | tab lưới; nút mở lưới | đã thấy |
| 1 | Ca làm việc (`DCALAMVIEC`) | menu, nút | tab lưới; nút mở lưới | đã thấy |
| 2 | Nhân viên (`DNHANVIEN`) | menu, nút | tab cây + lưới nhiều cột | đã thấy |
| 2 | Cửa hàng (`DCUAHANG`) | menu (theo cấu hình), nút | tab lưới; nút mở lưới | suy |
| 3 | Đơn vị tính (`DDONVITINH`) | nút | hộp riêng, cỡ to | đã thấy |
| 3 | Loại mặt hàng (`DLOAIMATHANG`) | nút | hộp riêng, cỡ to, có cột cờ | suy |
| 3 | Tỉnh thành (`DTINHTHANH`) | nút | hộp riêng, cỡ to | suy |
| 3 | Loại phòng (`DLOAIPHONG`) | menu (theo cấu hình), nút | menu mở tab; nút mở hộp to | suy |
| 3 | Mục đích đặt (`DMUCDICHDAT`) | nút | hộp riêng, cỡ to | suy |
| 3 | Phương thức đặt (`DPHUONGTHUCDAT`) | nút | **sai:** nút mở cả màn Khách đặt hàng | suy |
| 4 | Khu vực (`DKHUVUC`) | nút | **sai:** nút mở Danh mục bàn | suy |
| 4 | Nhóm khách hàng, nhà cung cấp, mặt hàng, voucher, thẻ trả trước, wifi (`DNHOM...`) | nút | nút mở cả danh mục cha | suy |

**Không làm:** Bảng giá (`DBANGGIA`, tiền giờ, đã bỏ khỏi phạm vi). Nhóm hiển thị, Loại đồ, Nhà sản xuất, Đối tác ký gửi, Giá mặt hàng, Ghi chú pha chế, Lý do hủy, Lý do thưởng phạt, Nhóm chỉ tiêu doanh thu: bản mới chưa có màn danh mục nào, không phải việc đổi giao diện.
**Không phải hộp thoại (giữ nguyên):** Mặt hàng, Bàn khu vực, Khách hàng, Nhà cung cấp, Thẻ trả trước, Voucher, Đợt khuyến mại, Mật khẩu wifi, Chỉ tiêu doanh thu (lưới); Khách đặt hàng, Sửa chữa, Thưởng phạt (chứng từ).

## 3. Giao diện chung
- Như hộp Kho hàng: tiêu đề + dòng phụ; Thêm mới, Xóa, Chỉnh sửa, Làm mới, Thùng rác; "Giá trị mặc định" (`STABLEDESC.DEFAULTID`); danh sách ảnh + tên; nút "Đóng"; Insert, F4, Del, nhấp đôi, menu chuột phải; không cuộn dọc ở 1366×768.
- Menu và nút "Danh mục" mở cùng một hộp. Menu không còn mở tab.
- Tách khung dùng chung từ `WarehouseCatalogView` rồi mỗi danh mục chỉ khai phần riêng, không chép 10 bản. Hộp Kho hàng giữ nguyên hình.
- Bỏ lưới nhiều cột, cây nhóm giả, khung "Thông tin", "Xuất excel".
- **Giữ nguyên** hộp Thêm/Sửa, quyền, luật xóa (lý do hệ thống, đang được dùng...), thùng rác, lưu vết. Không đổi cách tự điền mặc định ở các hộp nhập liệu.
- Đợt 4 (nhóm có cấp cha con): cùng khung, danh sách hiện dạng cây có thụt cấp.

## 4. Câu hỏi đã chốt (Chiến duyệt 16/12, theo đề xuất)
| # | Câu hỏi | Đề xuất |
|---|---|---|
| Q1 | Nhân viên: giữ thư mục, thư mục con, phân cách (chốt 28/11) hay danh sách phẳng? | Phẳng như Kho (bạn đã ẩn pane thư mục 15/12); dòng thư mục cũ bị bỏ qua, nhân viên trong đó vẫn hiện |
| Q2 | Danh sách chỉ còn ảnh + tên: mất cột điện thoại, mã... của Nhân viên, cờ của Loại mặt hàng, màu của Loại phòng (xem trong hộp Sửa) | Đồng ý, như app gốc |
| Q3 | Có làm đợt 4 (Khu vực và 6 danh mục nhóm, chưa có màn riêng)? | Có, làm sau cùng |

## 5. Nghiệm thu (mỗi đợt)
- Menu và nút "Danh mục" của từng mục mở đúng hộp mới, đổi bảng màu theo.
- Đặt, xóa trống "Giá trị mặc định" ghi đúng `STABLEDESC.DEFAULTID`; xóa mục mặc định thì về trống.
- Luật xóa và quyền giữ như trước. Build và `Test-Rules.ps1` đạt; chụp mỗi hộp một ảnh có dữ liệu.

Giao `agy` theo `docs/workflow-agy.md`, mỗi đợt một vòng.
