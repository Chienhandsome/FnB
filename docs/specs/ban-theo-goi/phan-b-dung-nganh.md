# Phần B: Soát nghiệp vụ ngành

Đọc mã, **chưa mở app và chưa có ảnh**. "Đạt" nghĩa là mã cho thấy đúng, vẫn cần bấm thử.

## B1. Mười lỗi hay gặp
| # | Lỗi | FnB | Bằng chứng, việc cần làm |
|---|---|---|---|
| 1 | Ô tỉnh mở dài, gõ không dấu không ra | **Có lỗi** | Màn khai báo (`RegisterForm.Declare.cs:61`): mở 12 dòng, không gõ tìm được. Hồ sơ khách (`LookupCombo`): gợi ý theo chữ đầu và phải đúng dấu, gõ "da nang" không ra. Làm một ô tìm không dấu, tối đa 8 dòng, dùng chung |
| 2 | Bấm Thêm không lấy nhóm đang đứng | Đạt với mặt hàng và khách | `CatalogView.cs:1763`, `CatalogView.Customer.cs:326`. Đứng ở "Tất cả" thì mặt hàng hỏi nhóm. Danh mục khác chưa kiểm |
| 3 | Bắt khai trường không dùng | Đạt phần bắt buộc | Mặt hàng chỉ bắt tên, đơn vị bán, nhóm. Trường thừa cho quán nhỏ: tên tiếng Anh, giá 2–4, khối lượng theo cân. Đề xuất giữ, vì là chức năng app gốc |
| 4 | Ảnh món dưới 60 KB | **Có lỗi** | `ProductEditDialog.PickImage` lưu nguyên tệp; dán ảnh thì lưu PNG cỡ gốc. Điện thoại nhận nguyên ảnh qua `/api/img`. Ảnh 5 MB sẽ nằm trong CSDL và tải về từng máy. Thu nhỏ khi lưu; ảnh cũ thu nhỏ khi gửi điện thoại, không sửa CSDL |
| 5 | Trừ nguyên liệu, trả kho, giá vốn | Đạt theo mã | Trừ lúc thanh toán, hủy thì xóa đúng dòng đã trừ. Định lượng lồng nhau tính thêm một tầng. Trường hợp đổi gói xem [phan-a-cach-lam.md](phan-a-cach-lam.md) §4 |
| 6 | Tự gõ đơn vị và số lẻ | **Có lỗi** | Xem B2 |
| 7 | Mã tự sinh theo nhóm + số thứ tự | **Khác GV, đã chốt** | App sinh tiền tố nhóm + số **ngẫu nhiên** (Chiến chốt 21/11). Đề xuất giữ. Khách hàng thì đã theo số thứ tự |
| 8 | Nút lõm khi mở hộp thoại | Đạt theo mã | `FlatButton` và `KivaroButton` nhả trạng thái trước khi mở hộp. `KivaroButton` có viền dày khi đang được chọn: cần nhìn thử |
| 9 | Điện thoại 320/375/414, ô ngày giờ iPhone | **Chưa kiểm** | Trang gọi món không có ô ngày giờ nào. Bố cục chỉ đổi ở 768; cần thử 320 |
| 10 | Thanh mở nhanh theo ngành | Lệch | Xem B3 |

## B2. Định lượng dễ nhập
Hiện trạng: lưới định lượng nhận thẳng số theo đơn vị lẻ. CSDL giữ **4 số lẻ** (`DDINHLUONG.SOLUONG`, `SLXUAT`), đủ cho 0.05.

Đề xuất trong tab Định lượng, mỗi dòng có ba cách nhập, cùng ghi về một cột cũ:
- "1 [chai] làm được [20] [ly]" → 0.05.
- "Mỗi [ly] dùng [30] [ml]" → 30, hoặc quy đổi nếu nguyên liệu tính theo lít hay chai.
- Gõ số trực tiếp như cũ.

Luật số:
- Tính bằng `decimal`, làm tròn 4 số lẻ và hiện kết quả ngay cạnh ô nhập.
- Chia không hết thì có sai số: 1 chai làm 3 ly → 0.3333, bán 3,000 ly lệch 0.1 chai. Gợi ý đổi nguyên liệu sang ml khi kết quả bị làm tròn.
- Không đổi công thức đã lưu.

Đơn vị trong `TEMPLATE.FDB` có: ly, kg, đĩa, quả, suất, cái, chai, gói, hộp, ml, g, giờ. Thiếu so với GV: **lít, lon, bịch, túi, thùng, két, phần**. "gam" đã có là "g", không thêm trùng. Thêm vào tệp mẫu cho quán mới; quán cũ có nút "Thêm đơn vị thường dùng", chỉ thêm cái thiếu.

## B3. Thanh mở nhanh
GV đề nghị: Trang chủ, Sơ đồ bàn, Bếp, Thực đơn, Khách hàng, Nhân viên, Hóa đơn, Nhập kho, Tồn kho, Phiếu thu, Phiếu chi, Báo cáo.

- App đang lấy nút đánh dấu trong CSDL, rồi thêm AppFood, Từ xa, HĐĐT, Công nợ khách, Công nợ nhà cung cấp, và khối cố định Ghi chú, Báo cáo, Thoát, Tùy chỉnh.
- Đề xuất: đổi bộ **mặc định** theo GV, lọc theo gói. Khách đã tự chỉnh thì giữ nguyên.
- "Bếp" chưa có mục menu trên PC; màn hình bếp chạy trên trình duyệt. Đề xuất bỏ nút này.
- "Trang chủ" là tab luôn có, không cần nút.
- Vừa một hàng ở 1366×768: chưa kiểm.

## B4. Chuyển bàn, gộp, tách, trả món đã báo bếp
| Việc | Tiền | Kho | Bếp |
|---|---|---|---|
| Chuyển bàn | Giữ hóa đơn | Không đổi (kho chỉ trừ khi thanh toán) | Đổi tên bàn trên màn hình bếp sau khi ghi xong |
| Gộp bàn | Cộng dòng, tính lại | Không đổi | Chuyển cả số đã báo bếp, đổi tên bàn |
| Tách hóa đơn, chuyển món | Tính lại hai bên | Không đổi | Bù số đã báo bếp hai chiều, chuyển món trên màn hình bếp |
| Hủy bàn | Xóa hóa đơn | Không đổi | Báo hủy trên màn hình bếp |
| **Trả món** | Thêm dòng âm, tính lại | Khi thanh toán, dòng âm trừ bớt nguyên liệu | **Hở** |

- **Trả món chưa báo bếp ngay.** `TableService.ReturnItems` không gọi phần bếp. Bếp chỉ biết khi có người bấm gửi bếp lần sau; thanh toán luôn thì màn hình bếp có thể còn món đã trả. Chưa chạy thử. Đề xuất: trả món đã gửi bếp thì tự gửi phiếu hủy.
- **Trả món đã pha:** app coi như chưa dùng nguyên liệu. Khách trả ly cà phê đã pha thì tồn sữa cao hơn thực tế 30 ml. App gốc cũng dùng dòng âm; đề xuất giữ, ai cần thì lập phiếu xuất khác.
- Gửi màn hình bếp chạy sau khi ghi hóa đơn và nuốt lỗi: hóa đơn luôn đúng, nhưng lỗi thì bếp không được cập nhật.

## Nghiệm thu
- [ ] N1. Gõ "da nang" ra Đà Nẵng ở màn khai báo và hồ sơ khách; danh sách mở tối đa 8 dòng.
- [ ] N2. Chọn ảnh 5 MB: lưu dưới 60 KB, nhìn rõ trên PC, cảm ứng, điện thoại.
- [ ] N3. Nhập "1 chai làm được 20 ly" ra 0.05; bán 20 ly trừ đúng 1 chai; hủy trả đúng 1 chai.
- [ ] N4. Thêm đơn vị thường dùng hai lần: không trùng.
- [ ] N5. Trả món đã gửi bếp rồi thanh toán ngay: bếp nhận báo hủy.
- [ ] N6. Trang gọi món ở 320, 375, 414: không tràn ngang.
- [ ] N7. Thanh mặc định một hàng ở 1366×768; người đã chỉnh thanh không bị đổi.
