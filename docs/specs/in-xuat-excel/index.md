# Spec: In, xuất Excel và FastReport cho mọi chỗ còn thiếu

- Trạng thái: **ĐÃ DUYỆT** (Chiến duyệt 26/11/2026 trong phiên: "Ok duyệt theo đề xuất"; Q1, Q9 chốt riêng, Q2 và Q4–Q8 theo đề xuất). Code được ngay P0, P1; P3, P4 còn phải đối chiếu thêm với app gốc trước khi code; P5 tách spec riêng; P6 chưa làm. **09/12:** P3b đã làm qua `../in-danh-sach.md`; mã app gốc dựng bảng đã đọc, 3 câu P3b-1..3 Chiến duyệt theo đề xuất 09/12 (`nghiep-vu.md` mục cuối), chưa code.
- Ngày: 2026-11-26. Base: `origin/main` @ `9e7c6f1`.
- Nguồn quyết định: Chiến yêu cầu 26/11: viết spec cho **tất cả chỗ thiếu**, **dùng các DLL FastReport** của dự án.
- Loại: **nặng** (mẫu in có số tiền).

## Bối cảnh

`Kazuko_FnB` đã tham chiếu FastReport nhưng chưa có dòng code nào dùng. Mọi nút In, Xuất Excel đang báo "chưa hỗ trợ". App gốc in bằng mẫu `.frx` lưu trong CSDL.

## Mục tiêu

Các nút đang báo "chưa hỗ trợ" in và xuất được như app gốc, dùng đúng mẫu trong CSDL, không đổi cấu trúc CSDL.

## Phạm vi

| Nhóm | Chỗ thiếu | Nguồn mẫu |
|---|---|---|
| A. Báo cáo | In báo cáo: Thống kê doanh thu, Thống kê mặt hàng bán | `STEMPLATE` của form (4 và 3 mẫu) |
| A. Báo cáo | In báo cáo: Chi tiết hoạt động ngày, Tổng hợp kết quả kinh doanh | `SREPORTTEMPLATE` (2 và 1 mẫu) |
| B. Phiếu | Nút "Lưu & In", "Lưu & Xem in" ở Báo giá và Khách đặt hàng (bản mới chưa có); nút In ở danh sách | `STEMPLATE` (2 mẫu "Báo giá", 5 mẫu "Mẫu đặt hàng") |
| C. Lưới | "In danh sách", nút In và Excel của danh sách (Báo giá, Đặt hàng, Danh mục, lưới chi tiết), Xuất excel trong hộp sửa, xuất định lượng | "In": 3 mẫu lưới; Excel: không dùng mẫu (đã xem ở Danh mục) |
| D. Mã vạch | In mã vạch ở Danh mục | `STEMPLATE` có `BARCODE = 30` (6 mẫu) |
| E. Nhập Excel | Thêm nhanh, cập nhật nhanh, nhập Excel ở Danh mục; nhập Excel ở Đặt hàng | không dùng FastReport (câu Q6) |
| F. Ctrl+P | Hộp sửa mặt hàng, bàn, khu vực | chưa xác minh app gốc in gì (câu Q7) |

**Không làm:** trình thiết kế hay sửa mẫu in; in hóa đơn bán hàng, in bếp, chuyển bàn, phiếu thu chi và phiếu kho (màn tương ứng chưa có hoặc chưa có nút in trong app mới; làm cùng spec của màn đó); đổi cấu trúc CSDL.

Danh sách chỗ thiếu rà bằng tìm chữ trong code ngày 26/11. Đã đối chiếu app gốc: 4 màn báo cáo, Khách đặt hàng, Báo giá, Danh mục mặt hàng (xem `giao-dien.md`). **Chưa xem:** lưới chi tiết, hộp sửa bàn và khu vực, Ctrl+P, xuất định lượng, nhập Excel.

## Các file

| File | Nội dung |
|---|---|
| [`nghiep-vu.md`](nghiep-vu.md) | Điều đã kiểm về engine in và cách đổ dữ liệu |
| [`giao-dien.md`](giao-dien.md) | Màn hình và luồng người dùng |
| [`nghiem-thu.md`](nghiem-thu.md) | Tiêu chí, chia patch, rủi ro, câu hỏi |
