# Spec: HĐĐT tự động xuất sau thanh toán (hàng đợi nền)

- Trạng thái: **ĐÃ DUYỆT 09/12/2026** (Chiến: "Duyệt cả 3"; các mục [mặc định Claude] và câu hỏi mở Q1–Q3 theo đề xuất: không hỏi MST lúc thanh toán, chặn Tự động với MobiFone, lịch thử lại cố định)
- Base: `origin/main` @ `ce76652`
- Loại: **nặng** (phát hành hóa đơn thật gửi cơ quan thuế; không đổi tiền của bill).
- Nguồn: đối chiếu KZPOS 09/12/2026 (`D:\DownLoad\doi-chieu-kzpos-flow-09-12.md` §1). Chiến chốt 09/12: "làm luôn" chế độ Tự động.
- Là **sửa đổi 4** của [`../hoa-don-dien-tu/index.md`](../hoa-don-dien-tu/index.md): bỏ dòng "Tự xuất khi thanh toán" khỏi mục Không làm của spec đó. Mọi luật tiền, thuế, chống trùng, trạng thái giữ nguyên theo spec đó; file này chỉ thêm phần tự động.

## Bối cảnh

Hiện thu ngân phải bấm Xuất HĐĐT từng bill (Danh sách HĐĐT hoặc Quản lý bán hàng). KZPOS cho chọn chế độ phát hành **Thủ công / Tự động**: Tự động thì bill thanh toán xong tự tạo và ký hóa đơn. Quán đông bàn dễ quên xuất; Nghị định 70 (hóa đơn từ máy tính tiền) yêu cầu lập hóa đơn cho từng lần bán.

FnB đã có sẵn phần khó: khóa chống trùng `TDONHANG.ID` + số lần, `Chưa rõ` cấm gửi lại, Kiểm tra lại theo khóa ([`../hoa-don-dien-tu/nghiep-vu.md`](../hoa-don-dien-tu/nghiep-vu.md) §3). Phần mới là **hàng đợi nền** tự gọi các bước đó và tự thử lại khi mạng chập chờn.

## Mục tiêu

1. Mỗi cửa hàng chọn chế độ phát hành: **Thủ công** (mặc định, như hiện nay) hoặc **Tự động sau thanh toán**.
2. Chế độ Tự động: bill thanh toán xong (ở máy quầy hoặc từ điện thoại) tự được xuất HĐĐT, không cần ai bấm.
3. Mất mạng, nhà cung cấp chậm: tự thử lại an toàn, **không bao giờ** xuất trùng.
4. Bill tự động không xuất được: hiện rõ "Cần xuất tay" kèm lý do để thu ngân xử lý.

## Phạm vi

- **Làm:** ô chọn chế độ trong Cấu hình kết nối; bảng hàng đợi trong file HĐĐT; luồng nền xử lý hàng đợi; tự Gửi tiếp, tự Kiểm tra lại, tự xuất lại khi chắc chắn chưa tạo; báo "Cần xuất tay" ở menu và Danh sách HĐĐT; nhật ký.
- **Không làm:**
  - Tự lập hóa đơn **thay thế** khi bill bị sửa sau khi xuất (vẫn bấm tay như sửa đổi 1).
  - Tự xuất cho bill thanh toán **trước** lúc bật Tự động (xuất tay như cũ).
  - Hỏi thông tin người mua lúc thanh toán (dùng người mua mặc định của bill, §3 nghiệp vụ).
  - Gửi email cho khách; đổi luồng thanh toán; đổi `DATA.FDB`.
  - Đổi nhãn "Lấy danh sách" dải ký hiệu, ô chọn chế độ ký Bkav (hai gợi ý khác của bản đối chiếu, để việc riêng).

## Các file phần

| File | Nội dung |
|---|---|
| [`nghiep-vu.md`](nghiep-vu.md) | Chế độ, mốc bật, điều kiện vào hàng đợi, người mua, luồng nền, bảng thử lại, Cần xuất tay |
| [`giao-dien.md`](giao-dien.md) | Ô chế độ ở Cấu hình kết nối, cột/lọc ở Danh sách HĐĐT, báo trên menu |
| [`nghiem-thu.md`](nghiem-thu.md) | Acceptance criteria, kế hoạch implement, rủi ro, câu hỏi mở |
