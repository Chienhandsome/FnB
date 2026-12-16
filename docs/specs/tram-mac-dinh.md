# Trạm chế biến mặc định

- Trạng thái: **ĐÃ DUYỆT** 16/12/2026 (Chiến: "ok như bạn nói"). Bổ sung [`tram-che-bien/`](tram-che-bien/index.md); chỗ khác nhau thì file này thắng.

## 1. Trạm mặc định

- ID cố định `TRAM_MAC_DINH` trong `TR_TRAM` (không thêm cột, không đổi cấu trúc file nào). Tên ban đầu "Trạm chế biến mặc định".
- Chưa có thì tự tạo (tạo cả file `_TRAM.FDB` nếu cần) khi app lần đầu đọc danh sách trạm hoặc nạp cache trạm: in bếp, tab
  "Phiếu chế biến — theo trạm", KDS. Giá trị: giấy, 1 liên, đang dùng, máy in để trống, xếp cuối.
  Áp cả cho quán đã có trạm. Đã có thì không ghi đè. Hai máy tạo cùng lúc: máy sau bỏ qua lỗi trùng khóa.
- Tạo lỗi (file khóa, không ghi được): không văng, không chặn đọc trạm hiện có.
- Đổi tên, máy in, số liên, chế độ nhận món: được. **Xóa và tắt "Đang dùng": không được** (chặn ở service/repository; nút Xóa
  mờ khi đang chọn trạm này; ô "Đang dùng" khóa ở hộp sửa).

## 2. Định tuyến món

- Nhóm chưa gán trạm (sau khi đã kế thừa nhóm cha), gán trạm đang tắt hoặc không còn, hoặc món không rõ nhóm → **trạm mặc định**.
- Áp ở một chỗ (cache trạm) để mọi luồng như nhau: F10 máy bàn, cảm ứng, order từ xa, AppFood, KDS, tự in bếp.
- Hộp sửa nhóm mặt hàng vẫn hiện đúng cấu hình đã lưu; thuế suất theo nhóm không đổi.
- `TINCHEBIEN` giữ như cũ: in thành công mới ghi.

## 3. Máy in của trạm mặc định

- Để trống → dùng máy in mặc định của Windows trên máy đang in. Cột "Máy in" ở tab trạm và hộp sửa hiện "Mặc định của Windows".
- Đã chọn máy mà máy đó không có trên máy đang in → giữ cách báo thiếu máy in như hiện nay (không tự đổi sang máy khác).
- Windows không có máy in mặc định → báo thiếu máy in như hiện nay.
- Trạm khác: không đổi (để trống vẫn là chưa chọn máy).
- In thử trạm mặc định cũng theo luật này.

## 4. Cảnh báo không có trạm

- Còn xảy ra khi không tạo được trạm mặc định. Nội dung: "Chưa có trạm chế biến để in. Vui lòng tạo trạm in."
- Hộp theo theme, hai nút **Mở cấu hình** (mở Cấu hình máy in ngay tab theo trạm) và **Đóng**. Áp cho màn máy bàn và cảm ứng.
- Người không có quyền "Cấu hình toàn hệ thống" (admin luôn có): chỉ có **Đóng**.
- Đóng hộp cấu hình thì không tự in lại; người dùng bấm in lần nữa.
- Luồng chỉ trả chuỗi (AppFood, order từ xa): dùng câu mới, không hiện thêm hộp.

## 6. Check box "Trạm in" ở nhóm mặt hàng (bổ sung 16/12/2026, Chiến: "ok theo đề xuất")

Luật này thắng §2 với nhóm đã tắt "Trạm in".

- Hộp thông tin nhóm có check box **Trạm in**, mặc định bật. Tắt thì combobox trạm bị khóa và món của nhóm **không in phiếu chế
  biến** (cả giấy, màn hình bếp, phiếu báo hủy).
- Lưu bằng giá trị đặc biệt `KHONG_IN` ở `TR_NHOM.TRAMID` (không đổi cấu trúc file). Không phải một trạm: không hiện trong danh
  sách trạm, không chặn xóa trạm nào.
- Kế thừa: nhóm con chưa đặt gì thì theo cha, kể cả "không in", và hộp của nó hiện ô đang tắt. Lưu mà không đụng ô này và ô trạm
  thì vẫn để "chưa đặt" (tiếp tục theo cha). Bật lại ở nhóm con mà để trống trạm trong khi cha đang tắt → lưu trạm mặc định.
- Món không in: không tính vào số "món không thuộc trạm", không ghi `TINCHEBIEN`. Bill chỉ có món loại này: báo "Không có món để in",
  không hiện cảnh báo tạo trạm; tự in bếp thì im lặng. Bật lại sau đó thì món chưa in của bill đang mở được in ở lần sau.

## 5. Nghiệm thu

1. Xóa/không có `_TRAM.FDB`, mở tab trạm: có đúng một "Trạm chế biến mặc định"; mở lại không sinh thêm.
2. Không xóa, không tắt được trạm mặc định; đổi tên và máy in lưu được.
3. Bill có món nhóm đã gán Bếp và món nhóm chưa gán: hai phiếu, món chưa gán ở trạm mặc định.
4. Nhóm gán trạm đang tắt: món về trạm mặc định.
5. Trạm mặc định để trống máy in: lô in dùng máy in mặc định của Windows, không báo thiếu máy in.
6. Hộp cảnh báo: có quyền thấy "Mở cấu hình" + "Đóng"; không quyền chỉ "Đóng".
7. Build, `tools/check/Test-Rules.ps1` đạt; file `.cs` mới ≤ 500 dòng.
8. Tắt "Trạm in" ở một nhóm: combobox khóa; món của nhóm không có trong phiếu giấy và màn hình bếp, món nhóm khác vẫn in.
9. Nhóm con chưa đặt của nhóm đã tắt: cũng không in, hộp hiện ô tắt; bật lại và chọn trạm ở nhóm con thì in ở trạm đó.
