# Sửa: In danh sách bị gãy số tiền (A4 thẳng đứng, Mẫu 80)

- Trạng thái: **ĐÃ DUYỆT** (Claude tự duyệt 04/12/2026, chế độ vắng mặt theo yêu cầu của Chiến đêm 03/12)

Quyết định của Chiến 03/12: cột số luôn đủ rộng, cột chữ co lại; Mẫu 80 vẫn bẻ chữ như gốc.

## Hiện trạng

`ListPrintTemplateInjector` chia bề rộng bằng `ListPrintBuilder.ComputeProportionalWidths` theo tỉ lệ bề rộng trên lưới, nên bảng nhiều cột in trên giấy hẹp làm cột tiền hẹp hơn số, số bị xuống dòng giữa chữ số.

## Làm

1. Cột số là cột căn phải (`HorzAlign = Right`) và cột "STT". Bề rộng tối thiểu của cột số = bề rộng đo được của giá trị dài nhất trong dữ liệu sẽ in (đo bằng đúng phông ô dữ liệu, cộng lề ô của FastReport và một khoảng dư nhỏ). Tiêu đề cột được phép xuống dòng theo từ.
2. Chia bề rộng: trước tiên chia theo tỉ lệ như cũ; cột số nào dưới tối thiểu thì nâng lên tối thiểu, phần thiếu trừ vào các cột chữ theo tỉ lệ. Cột số đã đủ rộng giữ nguyên tỉ lệ. Tổng vẫn đúng bằng bề rộng bảng.
3. Cột chữ có sàn nhỏ (đủ vài ký tự) và bẻ dòng như hiện nay.
4. Nếu tổng tối thiểu của cột số cộng sàn cột chữ vượt bề rộng bảng: giảm cỡ chữ ô dữ liệu từng bậc 0,5pt tới tối thiểu 6pt rồi tính lại. Vẫn không đủ thì co đều theo tỉ lệ và hộp cấu hình in cảnh báo "Quá nhiều cột số cho khổ giấy này, hãy bỏ bớt cột hoặc chọn A4 nằm ngang." trước khi in (người dùng vẫn in được).
5. Không đổi dữ liệu in, không ghi mẫu vào CSDL.

## Nghiệm thu

- C1: danh sách có 6 cột số tới hàng tỷ (ví dụ 12.345.678.901) trên A4 thẳng đứng và Mẫu 80 (3 cột số): sau khi dựng bản in, mọi ô số nằm trên một dòng (kiểm bằng bề rộng đo được so với bề rộng ô của trang đã dựng, không chỉ kiểm XML).
- C2: tổng bề rộng cột bằng bề rộng bảng; A4 nằm ngang với danh sách vốn không gãy thì bề rộng như cũ.
- C3: trường hợp quá nhiều cột số: có cảnh báo, vẫn dựng được bản in.
