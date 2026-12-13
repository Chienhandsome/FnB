# Spec: Style V8 (đổi kiểu UI theo Kazuko Billiard V8)

- Trạng thái: **ĐÃ DUYỆT 13/12/2026** (Chiến: duyệt V8-1…V8-4; đầu cột lưới cam cả app; ô bắt buộc tô vàng, bỏ `*`; Segoe UI Semibold).
- Base: `origin/main` @ `a840b47`.
- Loại: nhẹ về nghiệp vụ (không đụng tiền/kho/công nợ, không đổi DB), nặng về số file chịu ảnh hưởng (108 hộp `ThemedDialog`, mọi `CatalogView`).
- Nguồn: 2 ảnh mẫu Chiến gửi 13/12 (màn chính + Danh mục khách hàng, hộp Phiếu thu của Kazuko Billiard V8); đọc `Dialogs/ThemedDialog.cs`, `Controls/FlatButton.cs`, `ThemeApplier.cs`, `Theme/ThemeTokens.cs`, `Theme/BuiltInThemes.cs`, `CatalogView.cs`, `Shell/IconCatalog.cs`.

## Bối cảnh

Spec [`style-chung.md`](../style-chung.md) (ST1–ST4) đã làm xong: nút cam 3D, ô nhập bo góc viền cam, hộp thông báo theo theme. Chiến muốn đi tiếp tới kiểu của bản V8: hộp thoại có thanh tiêu đề tự vẽ, nút có icon và màu theo việc, ô bắt buộc nổi bật, lưới có đầu cột đậm.

## Mục tiêu

Màn danh mục và hộp nhập liệu trông gần ảnh mẫu V8, vẫn đổi bảng màu lúc chạy, không đổi nghiệp vụ hay phím tắt đang có.

## Quyết định

| # | Quyết định | Trạng thái |
|---|---|---|
| V8-1 | Nút thanh công cụ ở màn danh sách mang **màu theo việc** (Thêm, Sửa, Xóa, Excel, In, khác). Màu lấy từ token theme, không hard-code. **Thay S1** của style-chung cho các nút này; nút chân hộp thoại vẫn cam. | Chiến duyệt 13/12 |
| V8-2 | Nút đóng hộp vẫn ghi **"Đóng"** (giữ quyết định 12/12), chỉ đổi sang nền xám như nút "Thoát" của V8. | Chiến duyệt 13/12 |
| V8-3 | Thanh công cụ phụ của V8 (Phím tắt▾, Trước F10, Sau F11, Sao chép) là **tính năng mới**, không làm trong spec này. | Chiến duyệt 13/12 |
| V8-4 | **Giữ** các nút đang có ở chân hộp (Lưu & In, Lưu & Xem in…), chỉ đổi kiểu. | Chiến duyệt 13/12 |
| V8-5 | Màn danh mục **không** thêm dải tiêu đề cam cho từng khung ("Nhóm khách hàng", "Khách hàng"). | Chiến chốt 13/12 |
| V8-6 | **Giữ bộ icon hiện tại** (`Assets/icons`, `IconCatalog`), không thêm bộ icon mới. | Chiến chốt 13/12 |
| V8-7 | Thêm vào phạm vi: chữ đậm hơn, khung bo góc kiểu thẻ, cây nhóm, thân hộp nền trắng, dải tab trên (mục 1, 2, 3, 4, 7 Claude nêu 13/12); gộp chỉnh nhỏ: viền ô đang nhập, dòng tiêu đề phụ hộp, khung "Thông tin" (mục 5, 6, 8). Thanh cuộn tự vẽ (mục 9) để sau. | Chiến "Ok" 13/12 |
| V8-8 | Chữ đậm dùng **Segoe UI Semibold** có sẵn trên Windows, không nhúng font. | Chiến duyệt 13/12 |

## Phạm vi

Làm:
- Khung hộp thoại chung (`ThemedDialog`): thanh tiêu đề tự vẽ, dòng phím tắt ở chân, nút chân có icon.
- Nút: hỗ trợ icon, thêm vai trò màu.
- Ô nhập: nền riêng cho ô bắt buộc, ô khóa.
- Màn danh mục (`CatalogView`): thanh nút màu có icon và phím tắt trong chữ, đầu cột lưới đậm, STT 2 chữ số, ô tìm có nhãn "Lọc".
- Chữ, khung thẻ, cây nhóm, dải tab trên, khung "Thông tin" (V8-7).
- Màn chính: chỉ soát lệch nhỏ so với ảnh mẫu (đã có `AppBar`, `IconToolbar`, `DocumentTabs` có Ghim/Đóng tất cả, `AppStatusBar`).

Không làm: tính năng ở V8-3; đổi bộ icon; đổi nghiệp vụ, phím tắt, DB; POS cảm ứng (`Touch/`, `TouchPalette`); thêm bảng màu mới.

## Các file của spec

| File | Nội dung |
|---|---|
| [giao-dien.md](giao-dien.md) | Chi tiết từng phần: hộp thoại, nút, ô nhập, danh mục, màn chính; token mới |
| [giao-dien-them.md](giao-dien-them.md) | Phần thêm theo V8-7: chữ, khung thẻ, cây nhóm, dải tab, khung "Thông tin" |
| [nghiem-thu.md](nghiem-thu.md) | Tiêu chí nghiệm thu, đợt làm, file chạm tới, rủi ro và câu hỏi mở |

Không có `nghiep-vu.md`: spec này không đổi nghiệp vụ.
