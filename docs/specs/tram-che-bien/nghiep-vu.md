# Nghiệp vụ: trạm chế biến, thuế theo nhóm, ảnh nhóm

Quyết định Q1–Q14 ở [index.md](index.md). Mục đánh dấu **[mặc định Claude]** là Claude tự chọn, Chiến xem lại khi duyệt.

## 1. Lưu trữ (file phụ, Q14)

- File `DATA_TRAM.FDB` cạnh CSDL chính (`DATA.fdb` → `DATA_TRAM.FDB`), tự tạo khi cần, theo mẫu `AppFoodStore` /
  `EInvoiceStore` (bảng phiên bản schema). Không đổi `DATA.FDB`; app gốc vẫn mở được CSDL.
- Bảng:
  - `TR_TRAM`: `ID`, `TEN`, `MAYIN` (tên máy in Windows), `SOLIEN` (1–5), `DANGDUNG` (0/1), `THUTU`.
  - `TR_NHOM`: `DNHOMMATHANGID` (khóa), `TRAMID` (rỗng = không đưa vào trạm), `THUESUAT` (rỗng = theo thuế chung).
- Nhóm bị xóa ở `DATA.FDB` thì dòng `TR_NHOM` mồ côi bị bỏ qua khi đọc.
- Sao lưu / phục hồi CSDL (tay và tự động) kèm file này, theo mẫu `AppFoodBackupCompanion` / `EInvoiceBackupCompanion`.
- File phụ không mở được: F10 báo lỗi rõ và không in; tính thuế coi như mọi nhóm chưa đặt thuế suất (như hiện nay)
  và hiện cảnh báo một lần **[mặc định Claude]**.

## 2. Trạm (Q1, Q3, Q13)

- Tên bắt buộc, không trùng (không phân biệt hoa thường, bỏ khoảng trắng đầu/cuối).
- Máy in chọn từ danh sách máy in Windows của máy đang cấu hình; lưu **tên** máy in. Máy order khác phải có máy in
  cùng tên (máy in mạng/chia sẻ đặt cùng tên). Trên máy không có máy in tên đó: F10 báo lỗi trạm đó.
- Số liên: 1–5, mặc định = số liên in chế biến hiện có trong Cấu hình.
- "Đang dùng" tắt: nhóm gán trạm đó không in (như chưa gán); hộp sửa nhóm không cho chọn trạm ngừng dùng.
- Xóa trạm còn nhóm gán: chặn, báo số nhóm đang gán **[mặc định Claude]**.

## 3. Gán nhóm (Q5, Q9, Q11)

- Hộp sửa nhóm mặt hàng thêm: **Trạm chế biến** (combo: "Không đưa vào trạm" + trạm đang dùng) và
  **Thuế suất riêng** (bật/tắt + ô %, 0–100, 2 số lẻ). Tắt = theo thuế chung của bill.
- Nhóm con chưa gán trạm / chưa đặt thuế suất thì **kế thừa nhóm cha gần nhất** có đặt **[mặc định Claude]**.
- Ô Loại đồ giữ nguyên (báo cáo doanh thu theo loại đồ, ẩn nhóm nguyên liệu khỏi chọn món).

## 4. In chế biến F10 theo trạm (Q2, Q4, Q6)

- Giữ nguyên cách tính phần cần in: so dòng bill với `TINCHEBIEN` (gọi thêm = dương, giảm/hủy = âm), các cờ Cấu hình
  đang dùng: bật in chế biến, in đơn giá, mỗi món một phiếu, in thêm liên tại quầy, ghi lưu vết.
- Mỗi dòng cần in → nhóm của mặt hàng (`DMATHANG.DNHOMMATHANGID`) → trạm (§3). Nhóm không có trạm, hoặc trạm ngừng dùng:
  bỏ qua dòng đó, **không** ghi `TINCHEBIEN` cho dòng đó.
- Gom theo trạm: mỗi trạm một phiếu (hoặc mỗi món một phiếu nếu bật cờ đó), in `SOLIEN` liên ra máy của trạm.
  Phiếu ghi thêm tên trạm ở đầu.
- Không còn dùng cho phiếu chế biến: các cờ In đồ ăn / In đồ uống / In đồ khác / In dịch vụ, In riêng đồ ăn đồ uống,
  In pha chế theo khu vực, và máy in gán theo loại đồ trong `kitchen-printers.dat` (file cũ để nguyên, không đọc nữa).
- Một trạm in lỗi (máy in không có, lỗi in): báo tên trạm; các trạm khác vẫn in; chỉ ghi `TINCHEBIEN` cho trạm in
  thành công (để lần F10 sau in lại phần lỗi) **[mặc định Claude]**.
- Chưa có trạm nào, hoặc không dòng nào thuộc trạm: báo "Chưa có món nào thuộc trạm chế biến" kèm hướng dẫn vào
  Cấu hình ▸ Trạm chế biến.
- Chuyển/gộp bàn, thanh toán: giữ cách ghi/xóa `TINCHEBIEN` như hiện nay.

## 5. Thuế theo nhóm (Q9, Q10, Q11) — chỉ bill bán hàng (`OrderCalculator`)

Ký hiệu cho một bill:
- `a_i`: tiền dòng i sau chiết khấu dòng (như `CalcLineAmount` hiện nay; dòng con combo và dòng xuất vật tư bỏ qua
  như hiện nay). `A = Σ a_i`; `TienHang` làm tròn như hiện nay.
- `r_i`: thuế suất nhóm của mặt hàng dòng i (§3); chưa đặt thì `r_i = TileThue` của bill.
- `B = TienHang − TienGiam + Phi` (như hiện nay: sau giảm giá bill, cộng phí dịch vụ).

Công thức: `TienThue = LamTron(B × Σ(a_i × r_i) / A / 100)`; `A = 0` thì `TienThue = 0`.
Không dòng nào thuộc nhóm có thuế suất riêng thì dùng đúng công thức cũ `LamTron(B × TileThue / 100)` (kể cả khi
`A = 0`), để bill cũ không lệch một đồng. Tính `B × Σ(a_i r_i) / A` theo đúng thứ tự đó, không làm tròn thuế suất
bình quân.
Tức là phân bổ `B` cho từng dòng theo tỉ lệ `a_i / A` rồi nhân thuế suất của dòng. `TongCong = LamTron(B + TienThue)`
như hiện nay.

- Mọi `r_i` bằng nhau (quán không đặt thuế suất riêng) ⇒ `TienThue = LamTron(B × TileThue / 100)`: **y hệt hiện nay**.
- Ví dụ: trà sữa 100.000 (8%) + mì 100.000 (10%), giảm bill 10%, không phí: `B = 180.000`,
  `Σ a r = 1.800.000`, `TienThue = 180.000 × 1.800.000 / 200.000 / 100 = 16.200`.
- Ô Thuế % trên bill: vẫn là `TILETHUE` chung, sửa được, chỉ ảnh hưởng dòng thuộc nhóm chưa đặt thuế suất.
  Ô Tiền thuế hiện `TienThue` theo công thức trên. Ghi `TDONHANG.TILETHUE`, `TIENTHUE` như hiện nay.
- Bill có dòng thuộc nhóm có thuế suất riêng thì vẫn tính thuế dù Cấu hình tắt "Có thuế suất" **[mặc định Claude]**
  (tắt chỉ ẩn/khóa ô Thuế % chung = 0).
- Thuế suất lấy tại thời điểm tính lại tổng. Bill đã thanh toán không tự tính lại; chỉ tính lại khi được sửa
  (Điều chỉnh hóa đơn), theo thuế suất hiện tại.
- Bill **đang mở** tính từ trước khi đổi thuế suất nhóm: khi Thanh toán / In tạm, nếu chỉ lệch ở tiền thuế (tiền hàng,
  giảm giá, phí khớp) thì tự tính lại thuế theo thuế suất hiện tại và lưu rồi mới kiểm; lệch chỗ khác vẫn chặn như cũ
  (Chiến chốt 08/12/2026).

## 6. Hóa đơn điện tử

- Mỗi dòng HĐĐT mang thuế suất của dòng (§5) thay vì một thuế suất chung **[mặc định Claude]**.
- Bill không có dòng nào thuộc nhóm có thuế suất riêng: HĐĐT y như hiện nay.
- Chi tiết (nhóm thuế, tách phí dịch vụ và chiết khấu theo thuế suất, chia tiền thuế, mã thuế chung):
  [hddt-nhieu-thue-suat.md](hddt-nhieu-thue-suat.md).

## 7. Ảnh nhóm ở cây chọn món (Q12)

- Cây nhóm trong khung chọn món (Sử dụng dịch vụ, Quản lý bán hàng / Điều chỉnh hóa đơn) hiện ảnh nhỏ cạnh tên nhóm,
  lấy theo `SIMAGEID` (Thư viện ảnh). Nhóm không có ảnh: không có hình, chữ vẫn thẳng hàng.
- Ảnh nạp cùng lúc nạp cây; nạp lại cây (F5, đổi danh mục) thì nạp lại ảnh. Ảnh lỗi/không đọc được: coi như không có.
