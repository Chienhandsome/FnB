# Phần A: Khảo sát

Nguồn: bảng `SMENU`, `SREPORT`, `SCONFIG` của bản chép `DATA.fdb`, đối chiếu mã. "Chốt n" là mục số n ở phần Đã chốt trong [index.md](index.md).

## 1. Menu và màn hình
| Nhóm menu | Mục | Phần |
|---|---|---|
| Hoạt động | Danh mục mặt hàng, Danh mục bàn khu vực, Khách đặt hàng, Theo dõi đặt phòng, Sử dụng dịch vụ, Điều chỉnh hóa đơn, Quản lý bán hàng, Lưu vết hoạt động, Thống kê doanh thu, Thống kê mặt hàng bán, Danh mục hóa đơn hủy, Chi tiết hoạt động ngày, mật khẩu wifi, Thông báo sửa chữa | Cơ bản |
| | Danh mục cửa hàng, Kiểm soát order | Cơ bản (chốt 12) |
| | Tổng hợp kết quả kinh doanh | `KHO` (chốt 8) |
| | Danh mục bảng giá, Danh mục loại phòng, Dịch vụ MTB | Đang ẩn sẵn, giữ nguyên |
| Khách hàng | Danh mục khách hàng | Cơ bản |
| | Đợt khuyến mại, Voucher | `KHUYENMAI` |
| | Thẻ trả trước | `THETRATRUOC` |
| | Khách hàng thân thiết | `TICHDIEM` |
| Kho hàng | Danh mục kho, Nhà cung cấp, Nhập kho, Xuất khác, Chuyển kho, Kiểm kê, Tính lại giá vốn, Xuất lại định lượng, Tồn kho, Tồn nhiều kho | `KHO` |
| Công nợ | Công nợ khách hàng | `CONGNO` |
| | Công nợ nhà cung cấp | `CONGNO` **và** `KHO` (nhà cung cấp chỉ có ở Kho) |
| Quỹ | Lý do thu chi, Tài khoản ngân hàng, Tạo và danh mục phiếu thu/chi, Tồn quỹ | Cơ bản |
| Nhân sự | Danh mục nhân viên | Cơ bản (chốt 9) |
| | Ca, Chấm công, Tạm ứng, Thưởng phạt, Lương | `NHANSU` |
| Quản trị | Nhập dữ liệu hệ thống cũ, Thư viện ảnh, Xóa dữ liệu, Người dùng và phân quyền, Cấu hình máy in, Giao diện, Cấu hình hệ thống | Cơ bản |
| | Công nợ khách hàng ban đầu | `CONGNO` |
| | Công nợ nhà cung cấp ban đầu | `CONGNO` và `KHO` |
| | Tồn kho ban đầu | `KHO` |
| | TV quảng cáo (`admin.tv`) | `TV` |
| Hệ thống, Trợ giúp | Tạo, sao lưu, phục hồi CSDL; đổi mật khẩu; đăng xuất; Đăng ký; Thông tin | Cơ bản |
| Ngoài CSDL | Danh sách hóa đơn điện tử, cấu hình HĐĐT | `HDDT` |
| | AppFood | `APPFOOD` |
| | Order từ xa | Cơ bản; nút màn hình bếp theo `BEP`, màn phụ web theo `MANPHU` |
| | Ghi chú, Báo cáo | Cơ bản |

Mục Cơ bản có phần con phải ẩn riêng:

| Màn | Ẩn gì |
|---|---|
| Mặt hàng | Tab Định lượng, tồn tối thiểu, giá nhập, giá vốn, lịch sử nhập theo `KHO` |
| Khách hàng | Nợ theo `CONGNO`; thẻ theo `THETRATRUOC`; điểm theo `TICHDIEM` |
| Phiếu thu, phiếu chi | Trả nợ theo `CONGNO`; nạp thẻ theo `THETRATRUOC`; chi lương, tạm ứng theo `NHANSU`. Phiếu cũ vẫn hiện trong danh sách và vẫn tính vào tồn quỹ |
| Thanh toán (PC và cảm ứng) | Voucher, thẻ, điểm, ghi nợ, nợ cũ, ô xuất HĐĐT |
| Cấu hình máy in | Chế độ "Màn hình" của trạm theo `BEP` |
| Trang chủ | Ô "Tồn kho sắp hết" theo `KHO`, "Công nợ phải thu" theo `CONGNO`: ẩn cả ô và không chạy truy vấn |
| Cảm ứng | Nút "Tồn kho" (`DoOpenInventory`) tự mở màn, không qua menu: phải chặn riêng |

Danh mục nhân viên, khách hàng, xuất dữ liệu: luôn mở; xuất dữ liệu vẫn đủ cả kho và nợ ở mọi gói.

## 2. Báo cáo (`SREPORT`, khoảng 100 báo cáo)
| Nhóm | Phần |
|---|---|
| Quỹ (7), Đặt hàng (6), Biểu đồ (4) | Cơ bản |
| Danh mục: khách, mặt hàng, sinh nhật, cấu hình bàn, phân quyền | Cơ bản |
| Danh mục: nhà cung cấp theo nhóm, công thức định lượng | `KHO` |
| Danh mục: đợt khuyến mại / thẻ trả trước | `KHUYENMAI` / `THETRATRUOC` |
| Bán hàng: theo ngày, tháng, nhân viên, thu ngân, khách, khu vực, bàn, chi tiết hóa đơn | Cơ bản |
| Bán hàng: chi tiết hàng khuyến mại | `KHUYENMAI` |
| Bán hàng: tổng hợp hoa hồng | `NHANSU` (chốt 9) |
| Kho hàng: nhập, xuất, chuyển, kiểm kê, tồn, nhập xuất tồn, thẻ kho, hạn dùng | `KHO` |
| Công nợ (6) | `CONGNO`; báo cáo nhà cung cấp cần thêm `KHO` |
| Quản trị: 4 báo cáo lãi, Kết quả kinh doanh | `KHO` (chốt 8) |
| Quản trị: hoạt động ngày, 20 mặt hàng bán chạy, phân tích bán hàng, bán theo giờ, món xóa/giảm/trả | Cơ bản |

Màn Báo cáo dựng từ cùng cây với menu, nên lọc tại `ReportMenuTreeBuilder` là cả hai nơi mất. Gán phần theo **mã báo cáo**, không theo tên, vì khách sửa được tên. Báo cáo Cơ bản còn cột giá vốn, lãi, nợ thì **chưa kiểm từng mẫu**.

## 3. Việc chạy nền
| Việc | Phần | Cần làm |
|---|---|---|
| Máy chủ web (gọi món) | Cơ bản | Luôn chạy |
| Dọn dữ liệu màn hình bếp mỗi giờ | – | Để nguyên, chỉ dọn |
| Màn hình phụ (`CustomerDisplayScreenManager`), cả PC và cảm ứng | `MANPHU` | Không mở; đang mở thì đóng khi hạ gói |
| Cây hiển thị giá (`PoleDisplayWriter`) | `MANPHU` (chốt 10) | Không ghi ra cổng |
| Xuất HĐĐT tự động (`EInvoiceAutoQueue`) | `HDDT` | Dừng nhận việc mới; giữ hàng chờ |
| Kéo đơn AppFood (`AppFoodPoller`) | `APPFOOD` | Dừng kéo |
| TV | `TV` | Chặn ở máy chủ web |
| Tự sao lưu | Cơ bản | Luôn chạy |
| Khóa đăng nhập theo ca | – | Tìm trong lớp dịch vụ không thấy chức năng này |

## 4. Công tắc cấu hình
"Ép tắt": không có phần đó thì hàm đọc trả tắt dù CSDL ghi bật. "Ẩn": chỉ không hiện ở Cấu hình hệ thống.

| Phần | Ép tắt | Chỉ ẩn |
|---|---|---|
| `KHO` | `TuDongTinhGiaVon`, `TuDongCapNhatGiaNhapCuaMatHangDinhLuong`, `TuDongCapNhatGiaVonCuaMatHangDinhLuong` | `ThongBaoHangDuoiMuocAnToan` (mã chưa dùng tới), `SuDungNhieuKho`, `BatBuocChonNhanVienTrongNhapKho`, `BatBuocChonNhaCungCapTrongNhapKho`, `NhapKhoBangDauDocMaVach`, `GiaSuDungKhiChuyenXuatKho`, hạn dùng |
| `CONGNO` | `ChoPhepKhachNo` | |
| `KHUYENMAI` | `KichHoatKhuyenMaiTuDong` | `CoThanhToanVoucher`, `LuaChonVoucherTuDanhSach`, `CanhBaoChuongTrinhKhuyenMai` (mã chưa dùng tới) |
| `THETRATRUOC` | | `SuDungTheTraTruoc` |
| `MANPHU` | `CoManHinhPhu`, `CoCayHienThiGia` | Các mục đi kèm |
| `NHANSU` | `TinhLuongSuDungMayChamCong` | `IpMayChamCong` |
| `TICHDIEM` | `SuDungDiemTichLuyDeThanhToan`, `TuDongNangCapThanhVienKhiDatHanMuc`, `HienThiDiemCuaKhachHangTrenHoaDon` | Quy đổi điểm |
| `HDDT`, `BEP`, `TV` | Không có công tắc ở `SCONFIG`; cấu hình nằm ở tệp riêng, chặn tại dịch vụ | |

Voucher và thẻ (chốt 4): `CoThanhToanVoucher`, `SuDungTheTraTruoc` **không ép tắt** vì còn cho dùng nốt. Không có phần thì ô voucher, thẻ trong hộp thanh toán chỉ hiện khi quán đang có voucher hoặc thẻ còn dùng được, và voucher phải chọn từ danh sách đã phát, không gõ tay số tiền. Chặn ở việc phát hành và nạp.

**Không được ép tắt** vì phần bán hàng dùng chung:
- `NhapMotMatHangNhieuLanTrongPhieu`: tên là phiếu kho nhưng quyết định gộp dòng khi gọi món.
- `SuDung2DonViTinh`: dùng ở mặt hàng và đặt hàng.
- `LogoManHinhPhu`: TV cũng lấy làm logo.
- `SuDungChucNangInXuongBep` và các mục in bếp: là in giấy, thuộc Cơ bản, không phải `BEP`.

### Chỗ đọc thẳng, không qua `SystemConfig`
| Chỗ | Đọc gì | Xử lý |
|---|---|---|
| `Data/MenuRepository.cs:147` | Công tắc ẩn hiện menu | Lọc theo phần sau khi đọc |
| `UI/Shell/MainMenuBuilder.cs:39` | `SuDungTheTraTruoc` | Đổi sang hàm chung |
| `Data/PrintTemplateRepository.cs:342` | Cột nợ, điểm trên mẫu in | Nhận danh sách công tắc đã lọc từ lớp dịch vụ |
| `Services/EmployeeService.cs:45`, `ShiftService.cs:45` | `TinhLuongSuDungMayChamCong` (đường dự phòng) | Đổi sang hàm chung |
| `Data/ActivityLogRepository.cs:41` | `KichHoatLuuVetHoatDong` | Cơ bản, để nguyên |
| `Data/ItemSalesRepository.cs:43` | Sắp xếp, mã hàng | Cơ bản, để nguyên |
| `Data/DailyActivityRepository.cs:103`; logo ở `TvRouter.Helpers.cs:193`, `CustomerDisplayThemeHelper.cs:70`, `ReportLogo.cs:40` | Thông tin quán, logo | Để nguyên |
| `Services/ConfigViewModel.cs` | Mọi mục, để sửa | Bỏ mục chưa mua khỏi danh sách. Màn này chỉ ghi mục đã đổi nên lựa chọn cũ không bị đè |

## 5. Lệnh điện thoại, màn hình bếp, màn phụ, TV
Tất cả đi qua một cửa `RemoteOrderRouter.Handle`, nơi đang chặn khi khóa bản quyền (dòng 73).

| Nhóm lệnh | Phần |
|---|---|
| `/`, `/ping`, `/theme.css`, `/app/*`, `/api/login`, `logout`, `me`, `areas`, `tables` | Để mở |
| `/api/menu`, `img`, `notes`, `bill`, `bill/guests`, `kitchen/send` | Để mở |
| `/api/table/*` (chọn, mở, giữ, rời, chuyển, gộp), `/api/line/*` | Để mở |
| `/api/pay/prepare`, `execute`, `vietqr`, `vietqr.png`; `/api/transfer/confirm` | Để mở |
| `/kds`, `/kds/*` | Chặn theo `BEP` |
| `/cd`, `/cd/*` | Chặn theo `MANPHU` |
| `/tv`, `/tv/*` | Chặn theo `TV` |

- Điện thoại FnB **không có** lệnh kho, công nợ, nhân sự, voucher, thẻ, điểm hay cấu hình, nên không phải chặn thêm.
- `/api/kitchen/send` để mở vì còn in giấy; phần gửi lên màn hình bị bỏ ở dịch vụ.
- Thiếu tiền, điện thoại báo "Ghi nợ chỉ làm tại quầy". Không có `CONGNO` thì đổi thành "Khách phải trả đủ".
- Màn phụ lúc rảnh có thể chiếu danh sách ảnh của TV. Có `MANPHU` mà không có `TV`: hiện màn chào thường.
- Lệnh bị chặn trả mã 403 kèm câu báo chung; trang `/kds`, `/cd`, `/tv` hiện câu đó thay vì trang trắng.
