# Spec: Xóa dữ liệu (Quản trị)

- Trạng thái: **CHƯA DUYỆT**, chỉ có spec và câu hỏi, chưa code (Chiến dặn đêm 03/12).

## 1. Hộp ở app gốc (đã mở xem 04/12, bấm Hủy bỏ, không thực hiện)

Tiêu đề "XÓA DỮ LIỆU", biểu tượng cảnh báo.

- "Xóa dữ liệu trước ngày:" ô ngày (để trống mặc định) và ô tích "Tất cả".
- "Sao lưu trước khi xóa": ô mờ, đang tích (không bỏ được).
- Các ô tích, mặc định không tích: Dữ liệu tăng giảm điểm; Dữ liệu báo giá; Danh sách hóa đơn nhà hàng; Danh sách phiếu nhập kho; Danh sách phiếu xuất kho; Danh sách phiếu chuyển kho; Danh sách phiếu kiểm kê; Dữ liệu đặt hàng; Dữ liệu lưu vết; Dữ liệu lưu tạm; Dữ liệu sửa chữa; Danh sách phiếu thu; Danh sách phiếu chi; Danh sách phiếu thu công nợ; Dữ liệu số in chế biến; Dữ liệu thưởng phạt; Dữ liệu bảng lương; Dữ liệu đơn hàng hủy; Dữ liệu số hóa đơn.
- "Mật khẩu:", nút "Thực hiện" (chữ đỏ), "Hủy bỏ".

Không có mã form này trong `POS_TAP_SRC_EXPORT/`, nên chưa biết gốc xóa bảng nào, theo cột ngày nào, xóa cứng hay mềm.

## 2. Đề xuất cho bản mới (chờ chốt)

- Hộp giống gốc, chỉ admin.
- Luôn sao lưu trước (dùng cách sao lưu tay); sao lưu lỗi thì không xóa gì.
- Toàn bộ lần xóa trong một giao dịch.
- Trước khi xóa hiện bảng đếm số bản ghi từng mục, hỏi xác nhận lần nữa.
- Ghi một dòng lưu vết (ai, lúc nào, mục nào, trước ngày nào, số bản ghi), ghi sau khi xóa nên không mất theo mục "Dữ liệu lưu vết".

## 3. Cách lấy hành vi gốc trước khi code

Trên bản chép app gốc: tạo dữ liệu mẫu cho từng mục (có bản ghi trước và sau mốc ngày), sao lưu, chạy từng ô tích một, so CSDL trước và sau. Cần mật khẩu của hộp (câu 1).

## 4. Câu hỏi cho Chiến

1. Ô "Mật khẩu" của gốc là mật khẩu gì (người đang đăng nhập, hay mật khẩu cố định)? Đề xuất bản mới: mật khẩu của admin đang đăng nhập.
2. Xóa phiếu kho và hóa đơn làm **tồn kho thay đổi**. Có chấp nhận như gốc, hay phải chốt tồn đầu kỳ tại mốc ngày trước khi xóa?
3. Xóa hóa đơn, phiếu thu, chi, thu công nợ làm **công nợ và quỹ thay đổi**. Cùng câu hỏi: chấp nhận, hay giữ lại hóa đơn còn nợ?
4. "Trước ngày": có tính chính ngày đó không? Phiếu theo ngày chứng từ hay ngày tạo? Đề xuất: nhỏ hơn 0 giờ của ngày chọn, theo ngày chứng từ.
5. Đơn đang mở (bàn đang có khách, phiếu tạm) có bị xóa khi rơi vào mốc không? Đề xuất: không bao giờ xóa.
6. "Dữ liệu số hóa đơn" là đặt lại bộ đếm số phiếu? Đặt lại khi còn phiếu cũ có thể trùng số.
7. Có cần làm đủ 19 mục ngay, hay chỉ vài mục an toàn trước (lưu vết, lưu tạm, số in chế biến, báo giá)?

## 5. Chiến chốt 10/12/2026 (hỏi trong phiên)

- Phạm vi: **đủ 19 mục như app gốc** (câu 7).
- Ô "Mật khẩu": **mật khẩu của người đang đăng nhập** (câu 1).
- Tồn kho, quỹ, công nợ đổi theo việc xóa: **như gốc, có cảnh báo**; trước khi xóa hiện số bản ghi và cảnh báo, bắt buộc sao lưu (câu 2, 3).
- Hóa đơn chưa thanh toán, đơn lưu tạm rơi vào mốc: **theo đúng app gốc** (câu 5).
- Còn lại (câu 4 mốc ngày, câu 6 số hóa đơn, bảng bị xóa từng ô): lấy bằng cách thử trên bản chép app gốc (§3).
- 10/12: mở bản chép app gốc để thử thì **hết hạn dùng thử** (hộp báo ngay lúc đăng nhập). Chờ Chiến xin gia hạn. Dịch ngược `No1Lib.Sys.DLL` không thấy nhãn các ô của hộp. Bản chép dùng để thử: `D:\Working\fnb-agy-work\_tmp\pos-tap-xoa` (cần gia hạn trên chính máy này hoặc chép lại sau khi gia hạn).
