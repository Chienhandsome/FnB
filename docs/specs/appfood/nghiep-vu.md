# AppFood: nghiệp vụ

## 1. File dữ liệu riêng

Giống HĐĐT ([`../hoa-don-dien-tu/nghiep-vu.md`](../hoa-don-dien-tu/nghiep-vu.md) §1): **file Firebird riêng** `<tên file CSDL>_APPFOOD.FDB` cùng thư mục CSDL đang mở. Không đổi cấu trúc `DATA.FDB`; app **đọc** `DATA.FDB` (mặt hàng, đơn vị tính, cửa hàng) và **ghi** vào file AppFood. Chưa có file thì tạo lúc mở màn lần đầu.

| Bảng | Nội dung bắt buộc |
|---|---|
| `AF_KETNOI` | Một dòng mỗi (nền tảng, `DCUAHANGID`): bật/tắt, chế độ (Thủ công / Tự động), mã cửa hàng trên hãng, URL, khóa/token (mã hóa, §7). P1 chỉ dùng bật/tắt và chế độ Thủ công |
| `AF_DONHANG` | Mã đơn nội bộ, nền tảng, mã đơn hãng (duy nhất theo nền tảng, chống trùng), mã ngắn hiển thị, giờ nhận, giờ hẹn lấy, trạng thái (§2), tên khách, điện thoại, địa chỉ, ghi chú khách, hình thức (giao / khách tự lấy), tổng tiền hàng, phí ship, giảm giá của hãng, hoa hồng, tổng hãng thu hộ, lý do hủy, nguồn nhập (Thủ công / Giả lập / Hãng), người nhập, dữ liệu gốc của hãng (nếu có) |
| `AF_DONCHITIET` | Dòng đơn: tên món theo hãng, mã món hãng, số lượng, đơn giá, ghi chú/topping, `DMATHANGID` đã ánh xạ (rỗng nếu chưa) |
| `AF_ANHXA` | (nền tảng, mã món hãng, tên món hãng, `DMATHANGID`, `DDONVITINHID`); duy nhất theo (nền tảng, mã món hãng) |
| `AF_NHATKY` | Giờ, nền tảng, mã đơn, hành động, kết quả, người thực hiện |

Tiền lưu `DECIMAL(18,2)`. Tên cột chốt khi implement; trên đây là nội dung bắt buộc.

## 2. Trạng thái đơn

| Trạng thái | Ý nghĩa | Chuyển sang | Ai chuyển |
|---|---|---|---|
| Mới | Đơn vừa nhận/nhập, quán chưa xác nhận | Đã nhận, Từ chối | Người dùng |
| Đã nhận | Quán xác nhận làm | Đang chuẩn bị, Hủy | Người dùng |
| Đang chuẩn bị | Bếp đang làm | Sẵn sàng, Hủy | Người dùng |
| Sẵn sàng | Chờ tài xế/khách lấy | Hoàn tất, Hủy | Người dùng |
| Hoàn tất | Đã giao/khách đã lấy | (cuối) | Người dùng |
| Từ chối | Quán không nhận (có lý do) | (cuối) | Người dùng |
| Hủy | Hủy sau khi nhận (quán, hãng hoặc khách; có lý do và bên hủy) | (cuối) | Người dùng hoặc hãng |

- Chỉ chuyển tiến theo bảng; không quay lại trạng thái trước. Trạng thái cuối khóa đơn (chỉ xem, xem nhật ký).
- Mỗi lớp nền tảng ánh xạ trạng thái gốc của hãng sang bảng này, giữ trạng thái gốc để đối chiếu (P2).
- Mọi lần chuyển ghi `AF_NHATKY`. Đơn Mới quá `ThoiGianCanhBaoDonMoi` (mặc định 3 phút, cấu hình trong `AF_KETNOI`) hiện cảnh báo đỏ.

## 3. Nhập tay đơn

- Nút "Nhập đơn" chọn nền tảng, nhập mã đơn hãng (bắt buộc, chống trùng trong cùng nền tảng), khách, hình thức, ghi chú, thêm dòng bằng chọn mặt hàng POS (có tìm kiếm) hoặc tên tự do.
- Dòng chọn mặt hàng POS: tên và giá lấy từ mặt hàng, sửa được (giá hãng thường khác giá quán). Dòng tên tự do: chưa ánh xạ.
- Tổng hãng thu hộ = tổng hàng + phí ship - giảm giá hãng, **nhập tay** (hãng quyết định, không tự tính, không làm tròn theo `LamTronTien`).
- Lưu thành đơn Mới, nguồn "Thủ công".

## 4. Ánh xạ món

- Một món hãng ánh xạ tối đa một mặt hàng POS; một mặt hàng POS có thể có nhiều món hãng (mỗi hãng một mã khác nhau, hoặc nhiều kích cỡ).
- Khi nhập dòng tự do mà chọn mặt hàng POS ở bước sau, hỏi "Ghi nhớ ánh xạ cho lần sau?" (mặc định Có).
- Dòng chưa ánh xạ hiện cảnh báo vàng; **Đã nhận** vẫn cho làm, nhưng không in chế biến theo nhóm máy in của món (in vào mặc định, §5).

## 5. In phiếu chế biến

- Khi chuyển Đã nhận, in phiếu cho bếp bằng cơ chế in chế biến hiện có ([`../ghi-chu-dong-mon.md`](../ghi-chu-dong-mon.md), `KitchenPrintRules`), tiêu đề ghi nền tảng và mã ngắn thay cho tên bàn. Chi tiết máy in theo nhóm mặt hàng giữ như bán tại bàn; dòng chưa ánh xạ in vào máy in mặc định.
- In lại được bằng nút "In lại"; mỗi lần in ghi nhật ký.

## 6. Lớp giao tiếp chung

`IAppFoodProvider` (P1 chỉ thiết kế và có 2 lớp: `ManualProvider`, `SimulatedProvider`): `Id`, `GetNewOrders()`, `Confirm`, `Reject(lý do)`, `MarkReady`, `Complete`, `Cancel(lý do)`. Lớp thật của từng hãng thêm ở P2, không sửa lớp dùng chung.

- `SimulatedProvider` (chỉ để dev/test và demo): sinh đơn mẫu theo kịch bản, không gọi mạng. Nút chạy giả lập chỉ hiện khi bật cờ dev (dùng `DeveloperGate`).
- Polling: P2 quyết (Q1). App desktop không nhận được webhook trực tiếp nếu không có địa chỉ công khai.

## 7. Quyền, bảo mật, sao lưu

- Mọi tài khoản đăng nhập xem và xử lý đơn (như HĐĐT: `DATA.FDB` không có quyền cho mục này). **Cấu hình** (bật/tắt nền tảng, khóa) và **xóa ánh xạ** chỉ admin.
- Khóa/token mã hóa DPAPI phạm vi máy (`LocalMachine`) kèm entropy riêng, giống HĐĐT; không in ra nhật ký.
- Sao lưu tay và tự động chép kèm file `_APPFOOD.FDB` thành `<tên bản sao lưu>_APPFOOD.gbk`; phục hồi theo cùng quy tắc HĐĐT §8 (lỗi file AppFood không làm hỏng sao lưu CSDL chính, báo rõ phần nào lỗi).
