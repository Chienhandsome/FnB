# Brief: 1 máy chủ, nhiều máy con

Spec `docs/specs/may-chu-may-con/` (ĐÃ DUYỆT 24/12). Đợt 0: `008f911`, đã lên main. Đợt 1: base `008f911`, commit cùng ngày trên main.

## Đã làm
- **Đợt 0:** công cụ `--multi-test` (chỉ bản Debug). Nhiều tiến trình cùng ghi vào một bản chép CSDL rồi đếm lại.
- **Đợt 1, phiếu và tiền:** `WriteLocks` khóa bàn rồi khóa chứng từ, khóa xong mới đọc số phiếu, tồn, số dư. Chờ khóa tối đa 10 giây. Số phiếu gợi ý bị máy khác lấy mất thì cấp số mới và báo; số tự gõ vẫn báo trùng. Phiếu đã bị máy khác sửa thì không cho lưu đè (`StaleEdit`).
- **Đợt 1, giữ bàn:** chỉ khi bật "Hệ thống chạy nhiều máy trạm". Người giữ là `tài khoản @ máy`; điện thoại order cũng giữ bàn. Mọi lệnh ghi bill kiểm lại quyền giữ. Mất bàn thì màn gọi món rời bill và báo.
- Sửa kèm: nháy đúp bàn đang bị giữ không còn mở nhầm bàn cũ.

## Đo (10 tiến trình, bản nhúng, cùng một PC)
| Ca | Trước đợt 1 | Sau đợt 1 |
|---|---|---|
| C1 mở 500 bill | 257 bill lưu được, có số trùng | đạt |
| C2 cùng mở một bàn, 100 vòng | 72 bàn bị hai bill trở lên | đạt |
| C3 cùng thanh toán một bill | đạt | đạt |
| C4 kho chặn âm | đạt | đạt |
| C5 thẻ 100.000, voucher, điểm | thẻ âm 200.000, voucher dùng 10 lần, điểm âm 170 | đạt |
| C6 lập 200 phiếu | 138 phiếu lưu được, 118 trùng số | đạt |
| C7 giữ bàn, C8 gửi bếp | chưa có ca thử | đạt |

- 1 tiến trình: C1–C6 đạt. 10 tiến trình: không ca nào treo.
- A2 so với 1.1.2, thời gian giữa: mở tab +3,5%, gọi món +1%, chọn bàn 0%, thanh toán +7,7% (13,0 → 14,0 ms). Đạt mức 10%. Bật nhiều máy trạm: chọn bàn thêm khoảng 6 ms.
- Dữ liệu 175 MB: thời gian ngang 1.1.2, nhưng mở tab 390 ms, thanh toán 265 ms (rủi ro R1). 10 máy **cùng lúc** thanh toán trên dữ liệu này: giữa 197 ms, 95% là **2,7 giây** (trước đợt 1: 0,6 giây), vì thanh toán phải xếp hàng. Có nguy cơ không đạt C9 (95% dưới 1 giây); muốn nhanh hơn thì cần thêm chỉ mục, tức là đổi cấu trúc CSDL, phải hỏi Chiến.
- Build Debug, Release 0 lỗi; Release không có lệnh `--multi-test`. `Test-Rules.ps1` ĐẠT. Issue đợt 0: Chienhandsome/FnB#148.

- **Selftest** (Chiến đồng ý 24/12), so với bản trước đợt 1: trước 2521 đạt, 42 lỗi; sau 2522 đạt, 41 lỗi có sẵn, **không có ca hỏng mới**. Chạy theo 4 nhóm song song; ca hiệu năng khách hàng hỏng vì máy bận (1171 ms), chạy riêng đạt (700 ms). Lượt đầu hỏng mới 9 ca: ca thử thiếu bước nhả bàn hoặc gợi ý số mới, đã thêm, không nới điều kiện. 41 lỗi có sẵn phần lớn do đổi kiểu số sang 12,000.

## Chưa kiểm
- Chưa bấm tay giao diện, chưa thử điện thoại order thật, chưa in bếp thật.
- **Chưa thử qua mạng hay PC thứ hai.** Máy con chưa nối được vào máy chủ: đó là đợt 2–4.
- Bản nhúng: nhiều tiến trình mở và đóng cùng một tệp có thể mở hỏng (isc 335544373), có sẵn từ 1.1.2; máy chủ thật không dùng kiểu này.

## Còn
- Đợt 2 cần Chiến cho phép: tải Firebird 2.5.9 32-bit, tạo dịch vụ thử cổng 3055, mở tường lửa. Đợt 5 cần chốt ai thêm `clients=N` vào key.

## Đợt 2 (base `b5de078`, code xong, đã thử dịch vụ thật)
- `DataLocation`: đường dẫn trên máy này, hoặc `máy/cổng:TÊN.FDB`. `ServedData`: CSDL trong thư mục đang phục vụ thì mở qua dịch vụ, chỗ khác vẫn mở nhúng. `ConnectionKeeper` giữ sẵn kết nối.
- `Services/ServerMode/`: bật, tắt máy chủ; phần quyền quản trị là `ServerInstaller`. Hộp `ServerModeDialog` ẩn ở bản Release trừ khi `MayChuMayCon=1`. Tệp Firebird 2.5.9 32-bit ở `Kazuko_FnB.UI/may-chu/` (9,8 MB).
- Thử thật trên bản chép, máy đang có Firebird 3050: bật 3,2 giây, tắt 0,7 giây; đúng tài khoản dịch vụ, tường lửa chỉ mạng nội bộ, `masterkey` bị từ chối, 3050 vẫn trả lời (B2 đạt). Tắt xong hết dịch vụ, luật tường lửa, tệp, quyền thư mục.
- C1–C7 qua dịch vụ đạt; C8 đạt 3/4 lượt, lượt còn lại không gặp tình huống cần thử (không sai dữ liệu).
- Lỗi chỉ lộ khi chạy thật, đã sửa: thư mục khóa riêng làm dịch vụ treo khi máy có Firebird 2.5 khác (phải dùng chung `ProgramData\firebird`); quyền thư mục không theo thứ tự chuẩn (dùng `icacls`); cài hỏng không tự gỡ hết; dịch vụ treo thì không gỡ được.
- Selftest (bản nhúng): 2526 đạt, 41 lỗi có sẵn, không lỗi mới.
- **R2 (đợt 4):** đứt mạng thì FirebirdClient treo quá 20 giây; cho kết nối đi qua cầu nối trong app rồi tự cắt thì thoát trong 16 ms.
- **Chưa kiểm:** cài đè lên 1.1.2 và gỡ app khi đang là máy chủ (A1, nửa sau B5), PC sạch (B1), hộp hỏi quyền thật (máy Chiến tự cấp quyền, chỉ giả lập từ chối), máy con là PC khác.
