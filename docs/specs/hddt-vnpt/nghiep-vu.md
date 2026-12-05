# Nghiệp vụ — VNPT

Quay lại [`index.md`](index.md). Tiền theo [nghiep-vu §5 phần chung](../hoa-don-dien-tu/nghiep-vu.md); lớp này chỉ đổi định dạng, **không tính lại tiền**.

## 1. Gọi chung
- Đăng nhập: `POST /admin-api/api/v1/saas/auth` body `{username, password}` → `data.access_token`, `data.ext` (giây). Giữ token theo [§5.3 chung](../hoa-don-dien-tu/nha-cung-cap.md).
- Mọi lệnh sau gửi header `Authorization: <access_token>` (không có chữ Bearer) và `Client-Id: <clientId>`.
- Phản hồi dạng `{err_code, message, data}`; `err_code = "0"` là đạt.
- Mã lỗi: `401` sai tài khoản/token hết hạn (đăng nhập lại 1 lần); `404` không tìm thấy; `5020` Fkey trùng trong một lần gửi; `5021` Fkey đã dùng → Lookup; `20`–`29` lỗi chứng thư → Lỗi chắc chắn "Chứng thư số: <message>"; `999` lỗi hệ thống → Không rõ. Mã khác → Lỗi chắc chắn kèm `message`.

## 2. Ánh xạ hàm
| Hàm | API |
|---|---|
| `TestConnection` | Đăng nhập, rồi `GET /admin-api/api/v1/saas/ca-config/findAll?page=0&size=50`: kiểm `certSerial` có trong danh sách; không có thì báo kèm các serial đang có |
| `GetSymbols` | `POST /pos-api/api/v1/saas/symbol/gets?page=0&size=50` body `{"active": true}` → `data.datas[]`: ký hiệu, mẫu số. Chỉ giữ ký hiệu máy tính tiền (ký tự thứ 4 = `M`) |
| `Issue` | `POST /pos-api/api/v1/saas/posinvoice/create-and-publish` (§3) |
| `SendPending` | `POST /pos-api/api/v1/saas/posinvoice/publish` body `{type_cert, serial_number, fkeyList:[khóa]}` |
| `Lookup` | `POST /pos-api/api/v1/saas/portal/get-pos-cqt-by-fkeys` body `{lstFkey:[khóa]}` (§4) |
| `DownloadPdf` | `POST /pos-api/api/v1/saas/portal/download-by-fkeys` body `{typeDownload: 3, lstFkey:[khóa]}` → `data` base64 |
| `Replace` | `POST /pos-api/api/v1/saas/invoice-adjustment/save-and-publish` (§5) |

## 3. Dựng hóa đơn (`Issue`)
Body: `{type_cert, serial_number, KHMSHDon: <mẫu số, số>, KHHDon: <ký hiệu>, HDons: [một hóa đơn]}`.

| Trường VNPT | Lấy từ |
|---|---|
| `Fkey` | khóa chống trùng (`TDONHANG.ID-n`) |
| `NLap` | ngày lập `dd/MM/yyyy` |
| `NMua.HVTNMHang` | tên người mua; khách lẻ: "Khách lẻ" |
| `NMua.Ten`, `MST`, `DChi`, `DCTDTu`, `SDThoai`, `CCCDan`, `MDVQHNSach` | §4.2 phần chung; rỗng thì gửi `""` |
| `NMua.MKHang` | mã khách (`DKHACHHANG` nếu có) |
| `NMua.HTTToan` | Tiền mặt → `TM`; Chuyển khoản → `CK`; còn lại → `TM/CK` |
| `NMua.DVTTe`, `TGia` | `VND`, `1` |
| `HHDVu[]` | mỗi dòng: `STT`, `TChat` (`1` hàng, `3` chiết khấu thương mại), `MHHDVu` (mã hàng), `THHDVu`, `DVTinh`, `SLuong`, `DGia`, `ThTien` (trước thuế), `TSuat`, `TThue`, `TLCKhau = 0`, `STCKhau = 0` |
| `TToan.TgTCThue`, `TgTThue`, `TgTTTBSo` | tổng trước thuế, tổng thuế, tổng thanh toán (= `TONGCONG`) |
| `TToan.TTCKTMai` | tổng tiền dòng chiết khấu (số dương) |
| `TToan.TgTTTBChu` | tiền bằng chữ (§5.6 chung) |
| `TToan.TSuat`, `THTTLTSuat[]` | thuế suất; một phần tử mỗi thuế suất `{TSuat, ThTien, TThue}` |

- `TSuat`: `"0"`, `"5"`, `"8"`, `"10"`, `"KCT"`, `"KKKNT"` (xác minh trên máy thử, câu hỏi mở 3).
- Dòng chiết khấu: `TChat = 3`, `ThTien`/`TThue` ghi số dương; VNPT tự trừ.
- Kết quả `data[0]`: `id`, `fkey`, `khhdon`, `khmshdon`, `shdon`, `mccqt`, `status`.
  - `status = 1` (phát hành đạt): có `mccqt` → `Thành công`; chưa có → `Đã tạo` (chờ cơ quan thuế cấp mã, Kiểm tra lại sau).
  - `status = 2` (phát hành lỗi) hoặc `0` → `Đã tạo`; bấm Gửi tiếp gọi `publish`.

## 4. Tra cứu (`Lookup`)
`get-pos-cqt-by-fkeys` trả mỗi khóa: `tthaiHDon`, `tthaiCQT`, `mtloi`, số, ký hiệu, mã cơ quan thuế.
| `tthaiCQT` | Trạng thái chung |
|---|---|
| 2 (cấp mã đạt) | `Thành công` |
| 1 (chờ) hoặc rỗng | `Đã tạo` |
| 3 (lỗi) | `Bị từ chối`, `Message = mtloi` |
- `tthaiHDon = 5` (bị thay thế) → giữ trạng thái chung do phần chung quyết (§6.1), chỉ lưu trạng thái gốc.
- Không có khóa trong kết quả (danh sách rỗng hoặc `404`) → `NotFound`.
- Trạng thái gốc lưu dạng `HD=<tthaiHDon>;CQT=<tthaiCQT>`.

## 5. Thay thế (`Replace`)
Body: `{type_cert, serial_number, TCHDon: 1, Fkey: <khóa của hóa đơn bị thay thế>, KHMSHDon, KHHDon, HDon: {…như §3, Fkey = khóa mới, kèm lý do}}`.
- Lý do: đưa vào trường lý do của `HDon` (tên trường chốt trên máy thử, câu hỏi mở 4).
- Kết quả đọc như `Issue`. Trùng khóa mới (`5021`) → Lookup bằng khóa mới.

## 6. Ghi chú
- Gửi cơ quan thuế: `create-and-publish` đã phát hành; lệnh `send-tax/send-by-fkeys` **không** gọi tự động (câu hỏi mở 2). Nếu máy thử cho thấy cần thì `SendPending` gọi thêm lệnh này sau `publish`.
- PDF: `typeDownload = 3` là PDF; nếu `data` rỗng → báo "VNPT chưa trả bản PDF, thử lại sau".
