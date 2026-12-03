# In phiếu thu, phiếu chi và phiếu kho

- Trạng thái: **ĐÃ DUYỆT** (Chiến, 03/12/2026, theo đề xuất Q2, Q3). Giao `agy`, không chạy selftest.
- Ngày: 2026-12-03. Base: `origin/main` @ `0d4375d`.
- Loại: **nặng** (bản in có số tiền).

## Bối cảnh
`in-xuat-excel` để lại phiếu thu chi và phiếu kho ("làm cùng spec của màn đó"). Các màn đã có nhưng không có nút in nào.

## Mục tiêu
In được sáu loại phiếu bằng đúng mẫu trong CSDL, không đổi cấu trúc CSDL.

## Phạm vi
Làm: Phiếu thu, Phiếu chi, Nhập kho, Xuất kho, Chuyển kho, Kiểm kê.
Không làm: sửa mẫu in; phiếu thu công nợ, phiếu trả hàng nếu app gốc không có mẫu riêng (kiểm ở bước đối chiếu).

## Các file
| File | Nội dung |
|---|---|
| [`nghiep-vu.md`](nghiep-vu.md) | Mẫu, dữ liệu, quy tắc |
| [`giao-dien.md`](giao-dien.md) | Chỗ bấm in |
| [`nghiem-thu.md`](nghiem-thu.md) | Tiêu chí, kế hoạch, câu hỏi |
