# Spec: Tab dưới còn thiếu, cây bên trái và ô lọc của màn phiếu

- Trạng thái: **ĐÃ IMPLEMENT, chờ Chiến kiểm** (tiêu chí còn mở ở `nghiem-thu.md` §1). Duyệt: (Chiến, 03/12/2026, cùng các đề xuất Q1–Q6 ở `nghiem-thu.md` §4; Q1, Q4, Q6 kiểm lại trên app gốc ở P0)
- Ngày: 2026-12-03. Base: `7dce2fa` (`origin/main` lúc viết là `04317ab`, máy đang đi trước 1 commit).
- Loại: chỉ đọc dữ liệu, nhưng hiện số tiền, giá nhập, lương.

## Bối cảnh
Chiến so hai màn Danh mục nhà cung cấp và Nhập kho với app gốc: thiếu gần hết tab dưới, màn Nhập kho thiếu cả cây kho bên trái.

Bản mới có `DetailRepository` + `DetailTabsHost`, nhưng chỉ gắn cho Bàn và Đặt hàng, SQL và cột viết cứng cho vài bảng.

## Mục tiêu
Mọi màn dạng lưới (danh mục có cây, bốn màn phiếu kho, danh mục phiếu thu chi) có đủ tab dưới đúng tên, đúng dòng, đúng cột như app gốc; màn phiếu có cây bên trái và ô lọc như app gốc. Danh mục mở bằng hộp thoại cây ở app gốc không có tab.

## Phạm vi
Làm:
- Viết lại lớp tab dưới theo siêu dữ liệu của CSDL (một cơ chế cho mọi bảng).
- Gắn tab dưới cho các danh mục và các màn Nhập, Xuất, Chuyển, Kiểm kê.
- Cây bên trái cho các màn phiếu kho, phiếu thu, phiếu chi.
- Ô lọc còn thiếu của bốn màn phiếu kho; khoảng ngày mặc định của Nhập kho.

Không làm:
- Thêm, sửa, xóa ngay trong lưới tab dưới (app gốc cho; bản mới giữ chỉ xem).
- Nút "Thêm excel", "In", "Σ Tổng", "P.tích" trên thanh công cụ.
- "Thùng rác" trên cây (đã bỏ, Chiến 21/11).
- Nút đổi cột phân nhóm của cây (nút ▾ trên thanh cây app gốc).
- Quản lý hóa đơn bán hàng, Công nợ, Khách hàng thân thiết, Chi phí lương.
- Đổi cấu trúc CSDL.

## Các file
| File | Nội dung |
|---|---|
| [`nghiep-vu.md`](nghiep-vu.md) | Luật dựng tab, lọc dòng, chọn cột, quyền; luật cây và ô lọc |
| [`giao-dien.md`](giao-dien.md) | Từng màn: tab, cây, ô lọc |
| [`nghiem-thu.md`](nghiem-thu.md) | Tiêu chí nghiệm thu, kế hoạch, rủi ro, câu hỏi mở |

## Nguồn
- Ảnh app gốc Chiến gửi 03/12: Danh mục nhà cung cấp, Quản lý nhập kho.
- Dịch ngược `No1Lib.Sys.DLL` (`No1TreeGrid.LoadReferences` và phần nạp lưới tab). Mã bị làm rối, chỗ nào suy ra từ mã mà chưa thấy trên app thì ghi **[CHƯA XEM]**.
- Siêu dữ liệu trên bản chép `POS TAP/Database/DATA.fdb`: `SCOLUMN`, `STABLEDESC`, `SFORM` (`FILTERCONFIG`, `AELAYOUT`).
