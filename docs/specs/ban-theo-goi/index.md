# Spec: Bán theo gói và soát nghiệp vụ ngành

- Trạng thái: **ĐÃ DUYỆT** (Chiến duyệt 24/12/2026: "Duyệt theo đề xuất"). Chưa viết mã. Loại **nặng** (chạm tiền, kho, công nợ).
- Base: `origin/main` @ `bd45d4a`.
- Nguồn: `GOI_VA_NGHIEP_VU_NGANH.md` (gọi là **GV**), `DONG_BO_KIVARO.md` bản mới (gọi là **KV**), cả hai ở `E:\Documents\GOI_VA_NGHIEP_VU_KIVARO\`.
- Cách kiểm: đọc mã và truy vấn bản chép CSDL. **Chưa build, chưa mở app, chưa chụp ảnh.** Chỗ nào cần chạy thật đều ghi "chưa kiểm".

## Các phần
| Tệp | Nội dung |
|---|---|
| [phan-a-khao-sat.md](phan-a-khao-sat.md) | Màn, báo cáo, việc chạy nền, công tắc, lệnh điện thoại thuộc phần nào |
| [phan-a-cach-lam.md](phan-a-cach-lam.md) | Cách chặn, luật tiền/kho/nợ khi đổi gói, nghiệm thu |
| [phan-b-dung-nganh.md](phan-b-dung-nganh.md) | Rà B1–B4 |
| [dong-bo-moi.md](dong-bo-moi.md) | App còn thiếu gì so với KV mới; link Internet; mục 12 |
| [thu-tu-lam.md](thu-tu-lam.md) | Thứ tự làm, tránh đụng phiên máy chủ và máy con |
| [dot-1.md](dot-1.md) | Kế hoạch đợt 1 |
| [dot-3.md](dot-3.md) | Kế hoạch đợt 3 (đã duyệt) |

## Mục tiêu
1. Khách mua gói nào chỉ thấy và chỉ chạy được phần của gói đó, như nhau trên PC, cảm ứng và điện thoại.
2. Đổi gói không làm sai tiền, kho, công nợ và không mất dữ liệu.
3. Bán hàng, thu tiền, hủy hóa đơn, xem hóa đơn cũ, xuất dữ liệu không bao giờ bị khóa theo gói.

KHÔNG làm: đổi cấu trúc `DATA.FDB`, sửa trang quản lý hay máy chủ cấp key, chốt giá bán.

## Gói (theo GV; giá còn tạm)
| Gói | Dòng `features` |
|---|---|
| Cơ bản | `GOI` |
| Chuyên nghiệp | `GOI,KHO,CONGNO,NHANSU,HDDT,BEP` |
| Cao cấp | thêm `KHUYENMAI,THETRATRUOC,MANPHU,TV,TICHDIEM,APPFOOD` |

Dùng thử 7 ngày và key không có chữ `GOI`: dùng đủ.

## Phát hiện chính
1. **Chưa có gì để bán theo gói.** App chưa đọc dòng `features`; key hợp lệ nào cũng mở hết.
2. **Ẩn menu là chưa đủ.** Lớp thanh toán không tự kiểm công tắc voucher, thẻ, điểm; chỉ giao diện ẩn ô nhập. Tắt công tắc khuyến mại cũng không dừng được khuyến mại.
3. **Sáu chỗ sai tiền, kho hoặc mất món khi đổi gói**, xem [phan-a-cach-lam.md](phan-a-cach-lam.md) §4. Hủy hóa đơn thì đúng sẵn; **sửa** hóa đơn cũ mới là chỗ sai.
4. **Trạm bếp "chỉ màn hình":** mất phần BEP thì món không ra giấy cũng không lên màn hình.
5. **KV mới có phần lớn chưa làm:** link Internet cho điện thoại.

## Đã chốt
Chiến chốt 24/12/2026, tất cả theo đề xuất. Các phần khác gọi là "chốt n".

1. **Nợ cũ khi gói không có Công nợ:** chỉ thu tiền bill mới; nợ cũ giữ nguyên trong dữ liệu. Khách nợ 200,000, bill 50,000 thì thu 50,000.
2. **Sửa hóa đơn đã thanh toán sau khi đổi gói:** hóa đơn đã trừ nguyên liệu thì tính tiếp, chưa trừ thì vẫn không trừ, bất kể gói đang dùng.
3. **Gói không có Kho:** không kiểm tồn. Nâng gói thì nhắc kiểm kê.
4. **Voucher, thẻ còn tiền khi xuống gói:** cho dùng nốt cái đã phát; không phát mới, không nạp thêm.
5. **Có Kho, không có Công nợ:** phiếu nhập mới phải trả đủ. Phiếu cũ giữ nguyên. Gặp thật khi khách gói Cơ bản mua lẻ Kho.
6. **Tích điểm, khách thân thiết:** mã mới `TICHDIEM`, gói Cao cấp.
7. **AppFood:** mã mới `APPFOOD`, gói Cao cấp, bán lẻ được.
8. **Báo cáo lãi, Kết quả kinh doanh:** thuộc `KHO`.
9. **Báo cáo hoa hồng:** thuộc `NHANSU`. Danh mục nhân viên ở Cơ bản.
10. **Cây hiển thị giá:** thuộc `MANPHU`.
11. **Trạm bếp chỉ màn hình, không có `BEP`:** tự chuyển sang in giấy; trạm chưa có máy in thì in ra máy in quầy và báo một lần.
12. **Nhiều cửa hàng, kiểm soát order, đặt hàng, báo giá:** Cơ bản.
13. **Link Internet cho điện thoại:** Cơ bản. Không kèm `cloudflared.exe` trong bộ cài, chỉ tải khi khách bật.
14. **Mã `TICHDIEM`, `APPFOOD` và `clients=N`:** gửi Khôi khai trên trang quản lý một lần. **Chưa gửi.**

## Việc ngoài phần mềm
- Bảng báo giá (`bao-gia/bao-gia-kivaro.html`) chưa có Tích điểm và AppFood, và ghi "Hồ sơ nhân viên" thuộc Nhân sự trong khi chốt 9 để ở Cơ bản. Cần sửa cho khớp trước khi gửi khách.
