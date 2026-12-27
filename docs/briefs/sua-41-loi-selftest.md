# Sửa 41 lỗi selftest có sẵn (26/12/2026)

Chiến bảo "Xem 41 lỗi selftest có sẵn" rồi "Sửa cả hai". Base `54b9c68`. Claude viết, không qua agy. Commit `b063f50`, đã lên main.

## Lỗi thật của app (2)
- Hộp Trừ tích lũy bản cảm ứng: phím `.` hiện `12,34`, nay hiện `12.34`. Số tiền trước đó vẫn đúng. `TouchRedeemPointsDialog.Actions.cs`.
- Công nợ KH/NCC: gõ ô "Tìm kiếm" hay tích "Chỉ hiện còn nợ" thì lưới không lọc cho tới khi bấm Lọc/F3. Commit `8a32bb6` (20/12) bỏ mất hai dòng nối sự kiện; đã khôi phục ở `DebtListView.cs`. Chỉ gặp khi đã thêm hai ô này trong hộp Thiết lập bộ lọc.

## Ca kiểm cũ
- 35 ca dạng số: kỳ vọng theo `12,000.5`; hàm đọc số trên bản in (`TryParseReportNumber`, `TryParseRenderedNumber`) đọc đúng khuôn đó.
- ST1-1: nút phẳng. Giá vốn: câu lỗi dễ hiểu, không lộ chi tiết kỹ thuật. Voucher: ô Đối tác có Thêm/Danh mục. Công nợ: mặc định không tích, thử thêm tích và bỏ tích.
- hddt-kzpos-a: chép `TEMPLATE.FDB` làm CSDL chính. Trước đó dừng ở ca đầu nên các ca sau không chạy từ 24/12.
- Đổi tên hai ca (so mốc cần lưu ý): ST1-1 và ComboFooterB1 (f).

## Đã kiểm
- Build 0 lỗi, 2 cảnh báo có sẵn. `Test-Rules.ps1` ĐẠT.
- Chương trình thử trên bản chép CSDL, so bản cũ với bản sửa: hai lỗi app hết; màn cấu hình HĐĐT mở được với tệp mẫu.
- Selftest (Chiến cho chạy, 724 giây): mốc 2614 đạt, 41 lỗi → 2664 đạt, 0 lỗi. Không mất ca; 10 ca hddt-kzpos-a chạy lại, đều đạt.

## Chưa kiểm
- Chưa bấm tay trên app; ô lọc Công nợ NCC chưa thử với dữ liệu có NCC.

## Bổ sung 27/12: ca thùng rác lỗi oan vì con trỏ bàn phím (base `e35d587`, commit `8151c8e`, đã lên main)
- Ca "Shift+Delete" trên cây (Nhóm 5 phiếu thu chi, Nhóm 6 các danh mục) lỗi khi cửa sổ khác giành con trỏ giữa lúc đặt con trỏ và lúc bấm phím. Nay dùng `PressKeyOnFocusedTree`, làm hai việc liền nhau. Chỉ sửa ca kiểm.
- Chạy lặp trên bản chép `TEMPLATE.FDB`, có cửa sổ giành con trỏ: Nhóm 5 từ 30 lỗi còn 0 (15 lượt); Nhóm 6 từ 20 lỗi (2 lượt) còn 0 (3 lượt). Build 0 lỗi, `Test-Rules.ps1` ĐẠT. Chưa chạy lại cả bộ selftest.
