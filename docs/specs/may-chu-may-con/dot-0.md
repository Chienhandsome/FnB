# Đợt 0: công cụ thử nhiều tiến trình

Mục đích: chạy C1–C6 trên code **hiện tại** để có số mốc và xác nhận các lỗi mới đọc từ mã. Đợt này **không sửa** luật nghiệp vụ, không sửa `Services`, `Data`, `Domain`. Lỗi lộ ra ở mốc là kết quả mong đợi, không phải lỗi của công cụ.

Dữ liệu mở kiểu nhúng, nhiều tiến trình trên một máy. Chưa cần Firebird server, dịch vụ hay tường lửa (đợt 2).

## 1. Lệnh
- Chỉ có trong bản Debug (`#if DEBUG`), mã ở `Kazuko_FnB.UI/Diagnostics/MultiClient/`, không dính vào `SelfTest`.
- `Kazuko_FnB.UI.exe --multi-test <db> <C1|C2|C3|C4|C5|C6> <file kết quả> [workers] [rounds]`. Mặc định 10 tiến trình, số vòng theo bảng §3.
- Tiến trình điều phối tự mở tiến trình con bằng chính exe này: `--multi-test-worker <db> <file việc> <file kết quả con>`.
- Không mở giao diện, không hộp thoại, không nạp bản quyền, không in, không gọi mạng.

## 2. An toàn
- Chỉ chạy khi cạnh `<db>` có tệp đánh dấu `<db>.multitest`. Thiếu thì từ chối. Người chạy tự tạo tệp này cho bản chép.
- Từ chối nếu đường dẫn đầy đủ có thư mục `POS TAP`. Kiểm ở cả tiến trình điều phối và tiến trình con.
- Công cụ không tự chép, không tự xóa CSDL. Không cần dọn dữ liệu mẫu: bản chép dùng một lần cho một ca.
- Chỉ được tắt tiến trình con do chính nó mở, giữ bằng đối tượng `Process`, không tìm theo tên.

## 3. Các ca
Mọi thao tác nghiệp vụ gọi qua lớp `Services` như màn hình đang gọi. SQL trực tiếp chỉ để tạo dữ liệu mẫu và đếm kết quả. Các tiến trình cùng tài khoản cửa hàng, khác `UserId`.

| Ca | Dữ liệu mẫu | Mỗi tiến trình làm | Đếm trong CSDL sau khi xong |
|---|---|---|---|
| C1 | 500 bàn trống. Nửa đầu quay vòng theo ngày, nửa sau theo tháng; trước mỗi nửa làm cho kỳ hiện tại **chưa có** dòng `TSOHOADON` và chưa có bill | `OpenTable` trên bàn riêng của mình | Số bill, số `SOHD` khác nhau, số bị trùng, số dòng `TSOHOADON` của kỳ |
| C2 | 100 bàn trống, mỗi vòng một bàn | Cùng `OpenTable` bàn của vòng | Số bill chưa thanh toán trên từng bàn: 0, 1, hơn 1 |
| C3 | 100 bill, mỗi bill 1 món có định lượng | Cùng `ExecutePayment` bill của vòng | Số lần `Ok` mỗi bill, số phiếu xuất vật tư mỗi bill, lượng vật tư đã trừ, tiền đã ghi, `SOTT` trùng |
| C4 | Kho chặn âm còn 50, 100 bill mỗi bill 1 đơn vị | Mỗi tiến trình thanh toán 10 bill của mình | Số bill xong, số bị chặn, tồn cuối |
| C5 | Thẻ trả trước còn 100.000 và 10 bill trừ 30.000; voucher dùng một lần và 10 bill; khách còn 100 điểm và 10 bill mỗi bill dùng 30 điểm | Mỗi tiến trình một bill của từng phần | Số bill xong, số dư cuối của từng phần |
| C6 | 200 phiếu: 50 thu, 50 chi, 50 nhập, 50 xuất | Lấy số như màn hình rồi `Save` | Số phiếu lưu được, số trùng trong từng loại |

- **Bắt đầu cùng lúc:** các tiến trình con nạp xong cấu hình thì báo sẵn sàng, điều phối mới phát lệnh. C2, C3, C5 đồng bộ lại ở **mỗi vòng**. Dùng sự kiện hệ thống có tên ngẫu nhiên, không dùng `Sleep` để canh.
- **Kết luận dựa vào CSDL**, đọc bằng kết nối mới sau khi mọi tiến trình con đã thoát. Lời trả về của Services chỉ ghi kèm để so: lệch nhau thì phải ghi rõ.
- **Treo:** một vòng quá 30 giây thì ghi "treo", tắt tiến trình con chưa xong, sang vòng sau với tiến trình thay thế. Cả ca tối đa 5 phút, quá thì ghi phần đã đo và "CHƯA XONG".
- Tiến trình con lỗi hoặc thoát bất thường phải hiện trong kết quả, không được bỏ qua.

## 4. Kết quả
Tệp chữ UTF-8 gồm: ca, số tiến trình, số vòng, cỡ CSDL; bảng số mong đợi và số đo được; ĐẠT hoặc KHÔNG ĐẠT từng dòng; thời gian thao tác giữa, 95%, lâu nhất; số lần treo; mỗi loại câu lỗi kèm số lần. Mã thoát: 0 đạt, 1 không đạt, 2 công cụ hỏng hoặc chưa xong.

## 5. Tiêu chí của đợt
- [ ] T1. Thiếu tệp đánh dấu hoặc đường dẫn có `POS TAP`: từ chối, CSDL không đổi một byte.
- [ ] T2. Mỗi ca chạy với **1** tiến trình thì ĐẠT. Nếu không, dữ liệu mẫu hoặc cách đếm của công cụ sai.
- [ ] T3. Có số mốc C1–C6 với 10 tiến trình, mỗi ca trên một bản chép mới.
- [ ] T4. Đo thêm C4 trên bản chép có nhiều dữ liệu cũ (rủi ro R1). Dữ liệu này tạo ở bước chạy, không thuộc công cụ.
- [ ] T5. Bản Release không có lệnh `--multi-test`.
- [ ] T6. Build 0 lỗi, `Test-Rules.ps1` đạt.

## 6. Cách làm
1. agy viết công cụ (`gemini-4-neon-high`, 1 vòng, tối đa 2 vòng sửa), Claude đọc hết diff và build. Không chạy selftest (`-SkipSelfTest`).
2. Claude chạy T1, T2 rồi T3, T4. Các ca chạy lần lượt để máy không quá tải và số đo không lẫn nhau.
3. Ghi số mốc vào `docs/briefs/may-chu-may-con.md`, một dòng vào `docs/hieu-qua.md`.
