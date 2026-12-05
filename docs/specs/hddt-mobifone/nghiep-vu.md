# Nghiệp vụ — MobiFone

Quay lại [`index.md`](index.md). Tiền theo [nghiep-vu §5 phần chung](../hoa-don-dien-tu/nghiep-vu.md); lớp này không tính lại tiền.

## 1. Gọi chung
- Đăng nhập: `POST api/Account/Login` body `{username, password, tax_code}` → `token`, `ma_dvcs`. Lệnh sau gửi header `Authorization: Bear <token>;<ma_dvcs>` (đúng chữ `Bear`, theo tài liệu).
- Mọi POST có `tax_code` trong body; GET thêm `?tax_code=`.
- Lỗi: `{"Message": "Authorization has been denied…"}` → token hết hạn, đăng nhập lại 1 lần. `{"error": "<nội dung>"}` → Lỗi chắc chắn kèm nội dung. 5xx, hết 90 giây → Không rõ.

## 2. Ánh xạ hàm
| Hàm | API | Ghi chú |
|---|---|---|
| `TestConnection` | Login, rồi `GET api/Invoice68/GetListCertificatesFile68` | Có `certSerial` thì kiểm có trong danh sách |
| `GetSymbols` | `GET api/System/GetDataReferencesByRefId?refId=RF00059` | Mỗi dải: `qlkhsdung_id` (ID), `khhdon` (ký hiệu), `lhdon`. Chỉ giữ ký hiệu máy tính tiền |
| `Issue` | `POST api/Invoice68/SaveAndSignHoadon78` | §3 |
| `SendPending` | `POST api/Invoice68/SendInvoiceToCQT68` body `{invs:[hdon_id], type_cmd: "206"}` | Cho hóa đơn đã ký chưa gửi |
| `Lookup` | `POST api/Invoice68/GetHoadonFkey` theo ngày (§4); có `hdon_id` thì `GET api/Invoice68/GetById?id=` | |
| `DownloadPdf` | `GET api/Invoice68/inHoadon?id=<hdon_id>&type=PDF&inchuyendoi=false` | Trả byte PDF trực tiếp |
| `Replace` | `SaveAndSignHoadon78` với trường thay thế (§5) | |

## 3. Dựng hóa đơn (`Issue`)
Body: `{editmode: 1, cer_serial, type_cmd: "206", guiCQT: "", is_api: "1", tax_code, data: [một hóa đơn]}`.
- `cer_serial` = ô `certSerial` (trống thì không gửi = HSM MobiFone). `guiCQT` rỗng = ký xong gửi cơ quan thuế luôn.

| Trường | Lấy từ |
|---|---|
| `cctbao_id` | ID dải ký hiệu đã chọn (`qlkhsdung_id`) |
| `nlap` | ngày lập `yyyy-MM-dd` |
| `sdhang` | **khóa chống trùng** (§4) |
| `dvtte`, `tgia` | `VND`, `1` |
| `htttoan` | "Tiền mặt", "Chuyển khoản", "Tiền mặt/Chuyển khoản" |
| `tnmua`, `ten`, `mst`, `dchi`, `email`, `sdtnmua`, `mnmua` | §4.2 phần chung; khách lẻ: `tnmua` "Khách lẻ" |
| `tgtcthue`, `tgtthue`, `ttcktmai`, `tgtttbso`, `tgtttbchu` | tổng trước thuế, thuế, chiết khấu (dương), tổng thanh toán (= `TONGCONG`), bằng chữ |
| `is_hdcma` | `1` (có mã) |
| `details[0].data[]` | mỗi dòng: `stt`, `ma`, `ten`, `mdvtinh`, `sluong`, `dgia`, `thtien` (trước thuế), `tsuat`, `tthue`, `tgtien` (sau thuế), `kmai` (`1` hàng, `3` chiết khấu thương mại) |

- `tsuat`: `0`, `5`, `8`, `10`; KCT → `-1`; KKKNT → `-2` (đối chiếu mẫu tài liệu khi làm).
- Kết quả đạt: `{"tthai": "Đã ký", "ok": true, "lst_hdon_id_success": [hdon_id]}` → lưu `hdon_id` làm ID nhà cung cấp, gọi ngay `GetById` để lấy `shdon`, `khieu`, `mccqthue`, `tthdon`, rồi ánh xạ theo §4.
- `ok = false` hoặc `error` → Lỗi chắc chắn.

## 4. Chống trùng và tra cứu
- Khóa chống trùng (`TDONHANG.ID-n`) gửi trong `sdhang`. MobiFone **không** báo trùng theo `sdhang` (chưa thấy trong tài liệu).
- `Lookup` khi chưa có `hdon_id` (trường hợp `Chưa rõ`): gọi `GetHoadonFkey` với `tu_ngay` = `den_ngay` = ngày lập, lọc dòng có `sdhang` = khóa. Thấy → lưu `hdon_id`, đọc trạng thái; không thấy → `NotFound`.
- Có `hdon_id`: `GetById`.

| MobiFone | Trạng thái chung |
|---|---|
| `tthai` "Đã ký"/"Đã gửi" + có `mccqthue` hoặc trạng thái "Đã cấp mã"/"CQT đã nhận" | `Thành công` |
| "Chờ ký", "Chờ cấp mã", "Chờ phản hồi", "Đã gửi" chưa có mã | `Đã tạo` |
| "CQT Không cấp mã", "CQT không tiếp nhận HĐ", "TBSS sai định dạng" | `Bị từ chối` |
| `tthdon` 17 (bị thay thế) | giữ trạng thái do phần chung quyết, chỉ lưu gốc |
- Trạng thái gốc lưu `TT=<tthai>;HD=<tthdon>`.

## 5. Thay thế (`Replace`)
Như §3, thêm vào hóa đơn: `tthdon = 2` (thay thế), `hdon_id_old` = `hdon_id` của hóa đơn bị thay thế, `lhdclquan = 1` (NĐ 78/123), `khmshdclquan` (mẫu số gốc), `khhdclquan` (ký hiệu gốc), `shdclquan` (số gốc), `nlhdclquan` (ngày lập gốc `yyyy-MM-dd`), lý do vào `gchu` (tên trường lý do chốt khi làm). `sdhang` = khóa mới.
