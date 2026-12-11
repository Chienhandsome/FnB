# Spec: Xóa dữ liệu (Quản trị)

- Trạng thái: **ĐÃ DUYỆT** 10/12/2026 (Chiến: "Duyệt, code đi"), theo §7.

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

## 6. Thử app gốc 10/12 (sau gia hạn) và đề xuất bảng bị xóa

**Thử được:** hộp đúng 19 ô; bấm "Thực hiện" khi để trống ô mật khẩu thì báo "Mời bạn nhập mật khẩu xóa dữ liệu!". Chưa biết đó là mật khẩu đăng nhập hay mật khẩu riêng. Cấu hình toàn hệ thống (tab Quản trị, Tùy chọn khác) không thấy chỗ đặt mật khẩu này. Đổi mật khẩu Admin đòi mật khẩu cũ, Chiến không biết mật khẩu, nên **chưa chạy được lệnh xóa**.

**Chạy thử khi có mật khẩu:** bản chép `D:\Working\fnb-agy-work\_tmp\pos-tap-xoa` đã chèn sẵn dữ liệu thử (6 mốc ngày A–F quanh 01/06/2026) và trigger ghi mọi dòng bị xóa/sửa vào bảng `ZLOG`. Chọn ngày 01/06/2026, tích đủ 19 ô, chạy một lần rồi đọc `ZLOG`. Cách có thể dùng nếu không ai nhớ mật khẩu: tự tạo một tài khoản mới có đủ quyền trên bản chép, đăng nhập bằng nó (chưa kiểm là hộp chấp nhận).

**Đề xuất (CHƯA kiểm với app gốc, CHƯA duyệt, chưa được code).** Suy từ tên bảng, cột và loại phiếu trong các spec đã làm. Mốc: xóa dòng có `NGAY` nhỏ hơn ngày chọn.

| Ô tích | Bảng đề xuất xóa |
|---|---|
| Tăng giảm điểm | `TTANGGIAMDIEM` |
| Báo giá | `TBAOGIA`, `TBAOGIACHITIET` |
| Hóa đơn nhà hàng | `TDONHANG` `LOAI = 0` và `TDONHANGCHITIET`, `TDONHANGGIO`, `TCHITIETTHANHTOAN`, `TINCHEBIEN` của chúng |
| Phiếu nhập / xuất / chuyển / kiểm kê | `TDONHANG` `LOAI = 1` / `2` / `3` / `4` và chi tiết |
| Đặt hàng | `TDATHANG`, `TDATHANGCHITIET` |
| Lưu vết / Lưu tạm / Sửa chữa | `TLUUVET` / `TLUUTAM`, `TLUUTAMCHITIET` / `TSUACHUA` |
| Phiếu thu / chi / thu công nợ | `TTHUCHI` `LOAI = 0` / `LOAI = 1` / `LAPHIEUTHUCONGNO = 30` |
| Số in chế biến / Thưởng phạt | `TSOINCHEBIEN` / `TTHUONGPHAT` |
| Bảng lương | `TBANGLUONG`, `TBANGLUONGCHITIET`, `TBANGLUONGTONGHOP`, `TVAORA` có `TBANGLUONGID` |
| Đơn hàng hủy / Số hóa đơn | `TDONHANGHUY`, `TDONHANGHUYCHITIET` / `TSOHOADON` |

Chỗ không suy được, phải thử mới biết: nợ đầu (`LOAI = 98, 99`) và tồn đầu (`LOAI = 97`) có bị xóa không; phiếu thu gắn với hóa đơn bị xóa; đơn đang mở; mốc tính theo `NGAY` hay giờ tạo, có gồm ngày chọn không.

## 7. Luật cho bản mới (chờ duyệt)

**Chiến chốt 10/12:** không thử app gốc nữa; hộp giữ 19 ô, ngày và "Tất cả"; **không xóa danh mục**; số đầu kỳ **bị xóa theo**. Thay mục "theo đúng app gốc" ở §5 (không còn app gốc để đối chiếu).

**Luật (đề xuất, khác app gốc ở chỗ chưa kiểm được):**
1. Chỉ admin; hỏi mật khẩu người đang đăng nhập; sao lưu trước, sao lưu lỗi thì không xóa; cả lần xóa trong một giao dịch.
2. Trước khi xóa hiện số bản ghi từng mục và cảnh báo tồn kho, quỹ, công nợ sẽ đổi.
3. Mốc: xóa dòng có `NGAY` **nhỏ hơn** ngày chọn (không gồm ngày chọn). "Tất cả" bỏ qua ngày.
4. Hóa đơn chưa thanh toán (`DATHANHTOAN <> 30`) **không bao giờ xóa**.
5. Bảng theo từng ô: như §6. Bổ sung: tồn kho ban đầu (`LOAI = 97`) và nợ đầu nhà cung cấp (`98`) theo ô "Phiếu nhập kho"; nợ đầu khách (`99`) theo ô "Hóa đơn nhà hàng".
6. Phiếu thu, chi gắn hóa đơn bị xóa (cọc, trả cọc, tạm ứng, chi lương) chỉ theo ô phiếu thu/chi, không tự xóa theo hóa đơn. Dòng `TCHITIETTHANHTOAN` xóa cùng hóa đơn hoặc phiếu thu của nó. "Phiếu thu" không gồm phiếu thu công nợ.
7. Ghi một dòng lưu vết sau khi xóa (ai, lúc nào, mục nào, trước ngày nào, số bản ghi).
8. Không đụng danh mục, tài khoản, cấu hình, mẫu in và các tệp phụ (AppFood, HĐĐT, TV).

**Nghiệm thu (trên bản sao CSDL):** mỗi ô chỉ xóa đúng bảng của nó; dòng đúng ngày chọn còn nguyên; bàn đang có khách còn nguyên; sai mật khẩu hoặc sao lưu lỗi thì không đổi dòng nào; danh mục không đổi số bản ghi.

## 8. Đối chiếu app gốc 11/12 (Chiến chốt: sửa giống gốc)

Chạy hộp gốc trên bản chép (19 ô, trước 01/06/2026): **hóa đơn chưa thanh toán trước mốc cũng bị xóa**. Thay luật 4 ở §7: ô "Hóa đơn nhà hàng" xóa mọi `LOAI = 0` trước mốc; câu nghiệm thu "bàn đang có khách còn nguyên" chỉ còn đúng với đơn từ ngày mốc trở đi.

Lúc thoát, app gốc còn tự xóa `TSOINCHEBIEN`, `TSOHOADON` cũ hơn 30 ngày và `TLUUVET` theo số ngày cấu hình. Việc này không thuộc hộp Xóa dữ liệu.

**Chiến chốt thêm 10/12 (bảng lương):** bản mới tạo TBANGLUONG không có NGAY. Bảng lương không có NGAY thì xét theo THANG, NAM: xóa khi cả tháng đó nằm trước ngày chọn (chọn 15/06: tháng 5 trở về trước bị xóa, tháng 6 giữ). Có NGAY thì vẫn theo NGAY.
