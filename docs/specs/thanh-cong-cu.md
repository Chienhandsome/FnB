# Spec: Thanh công cụ tùy chỉnh

- Trạng thái: **ĐÃ DUYỆT 03/12/2026**, đã làm
- Base: `origin/main` @ `0fd525f`
- Loại: nhẹ (chỉ UI và cấu hình trên máy; không đụng DB, tiền, kho).

## Quyết định của Chiến (03/12/2026)

| # | Quyết định |
|---|---|
| T1 | ~~Bỏ nút "Báo cáo" khỏi thanh.~~ **Đảo ngày 08/12/2026** ([tab-bao-cao](tab-bao-cao/index.md) Q1): nút "Báo cáo" cố định như app gốc, giữa Ghi chú và Thoát. Menu "Báo cáo" giữ nguyên. |
| T2 | Các nút khác đổi được; "Ghi chú" và "Thoát" cố định. Thêm nút "Tùy chỉnh" ở cuối thanh. |
| T3 | Lưu riêng theo tài khoản đăng nhập, trong file cấu hình trên máy. |
| T4 | Chọn được mọi mục cuối của thanh menu, kể cả từng báo cáo. |
| T5 | Thêm/bỏ được vạch ngăn; có giới hạn số nút. |
| T6 | Biểu tượng gán cứng theo chức năng, không cho tự chọn. Không viết selftest cho việc này. |

## Bố cục thanh

Ghi chú, Thoát, Tùy chỉnh nằm sát mép phải (Chiến dặn 03/12).

`[nút người dùng chọn, có vạch ngăn] | Ghi chú · Báo cáo · Thoát · Tùy chỉnh` (Báo cáo thêm lại 08/12, cố định)

Bộ mặc định (Chiến chốt 11/12/2026): Dịch vụ, Quản lý, Doanh thu, Mặt hàng, Hoạt động, KQKD, Tồn kho, AppFood, Từ xa, HĐĐT, Nợ KH, Nợ NCC; không có vạch ngăn giữa các nút này.

## Hộp thoại "Tùy chỉnh thanh công cụ"

- Trái: cây chức năng theo thanh menu. Phải: danh sách nút và vạch ngăn đang có.
- Nút: **Thêm**, **Bỏ**, **Lên**, **Xuống**, **Thêm vạch ngăn**, **Khôi phục mặc định**, **Lưu**, **Thoát**. Bấm đúp ở cây = Thêm.
- Tối đa **12 nút** (không tính vạch ngăn, Ghi chú, Thoát, Tùy chỉnh). Đủ 12 thì Thêm bị khóa và có dòng nhắc.
- Một chức năng chỉ thêm một lần (mục đã có thì khóa Thêm).
- Cây chỉ có mục người dùng thấy được trong menu (đúng quyền, đúng cấu hình, không bị ẩn). Không có "Thoát" và "Ghi chú".
- Lưu xong thanh đổi ngay, không cần đăng nhập lại. Thoát khi chưa lưu thì bỏ thay đổi.
- "Khôi phục mặc định" chỉ đổi danh sách đang sửa; bấm Lưu mới ghi.
- Vừa màn 1366×768, không cuộn dọc cả hộp (chỉ cây và danh sách cuộn); nút đủ lớn cho cảm ứng; màu theo theme.

## Lưu cấu hình

- File trong `%APPDATA%\KazukoFnB\`, khóa theo đường dẫn CSDL và ID tài khoản đăng nhập.
- Ghi ID mục menu (báo cáo: ID báo cáo) và vạch ngăn, đúng thứ tự.
- Chưa có file hoặc file hỏng: dùng bộ mặc định.
- Mục đã lưu mà nay không còn quyền hoặc không còn tồn tại: không hiện, nhưng không xóa khỏi file khi chưa bấm Lưu.
- Vạch ngăn thừa (đầu, cuối, liền nhau) không hiện.

## Nhãn và biểu tượng

Mọi nút (mặc định và nút thêm qua Tùy chỉnh) dùng nhãn rút gọn theo bảng `Shell/ToolbarShortTitles.cs` (Chiến yêu cầu 08/12); mục không có trong bảng dùng tên đầy đủ, dài quá thì cắt "…". Nhãn khác tên đầy đủ thì tooltip hiện tên đầy đủ. Nút cao 84 px, rộng tối đa 112 px (× DPI; 08/12, trước là 92 và 128). Biểu tượng lấy theo `IconCatalog`; bổ sung ánh xạ cứng cho mục đang rơi về biểu tượng mặc định nếu có hình phù hợp trong `Assets`.

## Nghiệm thu

1. Cuối thanh là Ghi chú, Báo cáo, Thoát, Tùy chỉnh (sửa 08/12 theo [tab-bao-cao](tab-bao-cao/nghiem-thu.md) mục 1).
2. Thêm "Danh mục khách hàng", đổi lên đầu, Lưu: thanh đổi ngay và bấm mở đúng màn.
3. Tắt app, mở lại cùng tài khoản: giữ nguyên. Tài khoản khác: vẫn mặc định.
4. Bỏ hết nút rồi Lưu: chỉ còn Ghi chú, Báo cáo, Thoát, Tùy chỉnh.
5. Không thêm được nút thứ 13.
6. Chọn một báo cáo: bấm nút mở đúng báo cáo đó.
7. Tài khoản thiếu quyền không thấy chức năng đó trong cây và trên thanh.
8. Build đạt; kiểm bằng ảnh dựng thanh và hộp thoại.

## Ngoài phạm vi

Tự chọn biểu tượng, đổi tên nút, đồng bộ cấu hình giữa các máy, đổi thẻ "Truy cập nhanh".
