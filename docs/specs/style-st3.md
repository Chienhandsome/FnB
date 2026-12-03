# Spec: ST3, hộp thông báo tự vẽ theo theme

- Trạng thái: **ĐÃ DUYỆT** (Claude tự duyệt 04/12/2026, chế độ vắng mặt; Chiến yêu cầu làm ST3 trong đêm 03/12; quyết định gốc S5 ở `style-chung.md`)
- Loại: nhẹ (chỉ giao diện). Không đổi nghiệp vụ, không đổi DB.

## 1. Hộp mới

- `Controls/ThemedMessageDialog` (hoặc trong `Dialogs/`), dùng khung hộp thoại và nút sẵn có (`ThemedDialog`, `FlatButton`), màu và cỡ chữ lấy từ theme.
- Tiêu đề giữ chữ cũ ("Cảnh báo", "Thông báo", "Lỗi", "Xác nhận" hoặc tiêu đề riêng của nơi gọi), có biểu tượng theo loại.
- Nút: `OK`; `Có`, `Không`; `Có`, `Không`, `Hủy bỏ`.
- Giữ đúng hành vi hộp Windows đang dùng: nút mặc định (nhận Enter và có tiêu điểm lúc mở) như nơi gọi đang đặt; `OK`: Esc hay nút đóng cửa sổ trả OK; `Có/Không`: Esc và nút đóng **không** đóng được hộp; `Có/Không/Hủy bỏ`: Esc và nút đóng trả Cancel. Ctrl+C chép nội dung.
- Chữ dài tự xuống dòng; hộp giãn theo nội dung tới giới hạn theo màn hình, quá thì cuộn dọc, nút luôn nhìn thấy. Giữ xuống dòng `\n` trong nội dung. Đúng ở DPI 100% và 125%.
- Không có chủ (owner null hoặc đã đóng): hiện giữa màn hình, không ném lỗi.
- Nút đủ to để chạm cảm ứng.

## 2. `Msg`

- `Msg.Warning/Info/Error/YesNoCancel/Confirm` dùng hộp mới, chữ ký và giá trị trả về giữ nguyên.
- Thêm một hàm `Msg` cho trường hợp tự chọn tiêu đề, nút, biểu tượng, nút mặc định.
- `SilentForTest`, `CallsForTest`, `LastTextForTest` áp cho mọi hàm; khi im lặng: hộp OK trả OK, Confirm trả Không, YesNoCancel trả Cancel; hàm tổng quát trả Cancel nếu có nút Hủy, Không nếu là Có/Không.

## 3. Thay nơi gọi thẳng

- Mọi `MessageBox.Show` trong `Kazuko_FnB.UI` (trừ `Diagnostics/`) đổi sang `Msg`. Giữ nguyên nội dung, tiêu đề, bộ nút, nút mặc định, và các cờ/delegate thử nghiệm đang đứng trước lời gọi (`SuppressPopup`, `ConfirmPromptForTest`...).

## Nghiệm thu

- ST3-1: không còn `MessageBox.Show` trong `Kazuko_FnB.UI` ngoài `Diagnostics/`.
- ST3-2: mở hộp thật (ngoài màn hình) cho ba bộ nút: tiêu đề, số nút, chữ nút, nút mặc định đúng; bấm từng nút trả đúng giá trị; Esc đúng mục 1.
- ST3-3: `Msg.Confirm` mặc định Không; khi im lặng không mở cửa sổ nào và trả đúng mục 2.
- ST3-4: nội dung rất dài: hộp không cao quá vùng làm việc của màn hình, nút vẫn trong vùng nhìn thấy.
- ST3-5: nút của hộp lấy màu theo theme đang chọn (đổi bảng màu thì đổi theo).
