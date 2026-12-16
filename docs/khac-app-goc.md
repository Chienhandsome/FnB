# Chỗ bản viết lại khác app gốc

Gom từ mục "Chỗ khác app gốc" của các spec trong `docs/specs/` (13/12/2026). Chi tiết và lý do: xem spec ghi ở cột Nguồn.
- **Chốt**: Chiến đã quyết. **Đề xuất**: spec ghi là đề xuất, nằm trong spec đã duyệt.
- **Code**: Có = tìm thấy trong code (13/12); Chưa = chưa thấy; ? = chưa kiểm được. Chưa bấm thử trên app.
- Không liệt kê: gom ghi vào một giao dịch, SQL tham số, sửa lỗi chính tả (áp chung mọi màn).
- Spec có thêm chỗ khác gốc thì bổ sung dòng vào đây.

## Bán hàng tại bàn, thanh toán (`su-dung-dich-vu.md`)
| Điểm | Gốc | Bản mới | Loại | Code |
|---|---|---|---|---|
| Hủy bill có tạm ứng | cho hủy | chặn, bảo lập phiếu chi trả lại trước | Chốt (Q20) | Có |
| Gộp bàn khi bàn nguồn có tạm ứng | cho gộp | chặn | Chốt (Q19) | Có |
| Âm kho | theo kho | cấu hình toàn hệ thống, mặc định chặn | Chốt 26/11 | Có |
| Ghi nợ | mọi khách | chỉ khách có hồ sơ | Chốt 26/11 | Có |
| Tiền USD 2 số lẻ | có | bỏ, chỉ VNĐ | Chốt (Q1) | Có |
| Ô Tài khoản ở hộp thanh toán | hiện theo cờ chuyển khoản | hiện khi có ô thẻ hoặc chuyển khoản | Đề xuất | ? |
| Bàn đang sửa chữa | mở bill không báo | hỏi xác nhận trước khi mở | Đề xuất P7 | Có |
| Giữ bàn | hết hạn 120 giây | tự gia hạn khi đang mở, nhả khi đóng tab | Đề xuất P4 | Có (chưa kiểm chu kỳ) |
| Sơ đồ bàn | tải lại cả lưới | tự làm tươi nền 20 giây | Đề xuất P8 | Có |
| Menu chọn món | Chuyển thùng rác + Xóa khỏi hệ thống | như gốc (Xóa khỏi hệ thống chỉ quản trị); đảo chốt 21/11 | Chốt 15/12 | Có (nhóm 5) |

## Khuyến mại (`danh-muc-khuyen-mai.md`)
| Điểm | Gốc | Bản mới | Loại | Code |
|---|---|---|---|---|
| Tính khuyến mại | lúc thanh toán | mỗi lần sửa bill; đợt ngừng không tính; dòng KM không in bếp | Chốt 27/11 | Có |

## Quản lý bán hàng, Điều chỉnh hóa đơn (`quan-ly-ban-hang-dieu-chinh-hoa-don.md`)
| Điểm | Gốc | Bản mới | Loại | Code |
|---|---|---|---|---|
| Đổi bill/đóng màn khi còn sửa dở | im lặng bỏ | hỏi "Bạn có thay đổi chưa cập nhật, bỏ qua?" | Đề xuất P3 | Có |
| Bill thuộc nhóm thanh toán chung | sửa/hủy được | chặn sửa, trả đồ, hủy; chỉ xem và in lại | Đề xuất P6 (làm chặt hơn) | Có |
| Sửa thanh toán cũ | tính lại điểm tích lũy im lặng | không tính lại | Đề xuất P7 | ? |
| Điều chỉnh hóa đơn ngày khác | khóa ngày giao dịch | giữ khóa như gốc | — | — |

## Nhập liệu chung
| Điểm | Gốc | Bản mới | Loại | Code |
|---|---|---|---|---|
| Đọc số (`nhap-so`) | theo cài đặt Windows | lúc gõ ở ô số: phẩy là thập phân, chấm chỉ là dấu nghìn (tự chèn khi gõ, phím chấm ra phẩy); dán chuỗi hoặc lưới: chấm hay phẩy đều là thập phân | Chốt 26/11, đổi 14/12 (`fb1412-sua-nho.md` S5) | Có |
| Số lượng 0/âm trên lưới (Khách đặt hàng, Báo giá) | nhận | chặn, "Mời bạn nhập số lượng" | Chốt 26/11 | Có |
| Báo giá: cùng hàng + cùng ĐVT | tùy nhánh | luôn gộp dòng | Đề xuất P2 | ? |
| Nhập Excel báo giá có dòng lỗi | nhập phần đúng | không nhập dòng nào | Chốt 26/11 | Có |
| Nhập Excel mặt hàng (`nhap-excel`) | — | một giao dịch; ô số sai báo lỗi dòng; bắt buộc loại mặt hàng | Chốt 02/12 | ? (spec ghi chưa code) |
| Cập nhật nhanh (`cap-nhat-nhanh-va-dinh-luong`) | tích sẵn mọi thuộc tính chung; ô trống ghi NULL | mặc định không tích; ô trống giữ giá trị cũ | Đề xuất (tạm) | ? |
| Hết số phiếu (`so-phieu`) | sinh số tràn | báo "Đã hết số của mẫu…" | Chốt 29/11 | Có |

## Danh mục
| Điểm | Gốc | Bản mới | Loại | Code |
|---|---|---|---|---|
| Thùng rác (mọi danh mục) | có, cả nhóm và khu vực (menu cây "Thùng rác") | có lại (Chiến 14/12); danh mục có màn riêng dùng nút "Thùng rác" cuối cây kể cả Kho, Lý do thu chi (gốc là hộp nhỏ có nút Thùng rác) cho đồng bộ; nhóm và khu vực: mục "Thùng rác" trên menu cây như gốc (`thung-rac-nhom.md`); xóa vĩnh viễn (Shift+Delete) tạm chỉ quản trị | Chốt 15/12 | Có (nhóm 1–6, chưa thử tay) |
| Đơn vị tính | hộp danh mục có thư mục, phân cách | danh sách phẳng (Tên, Ảnh, Ghi chú, giá trị mặc định, thùng rác), không thư mục/phân cách | Chốt 15/12 | Có |
| Sao chép mặt hàng | có | bỏ | Chốt 21/11 | Có |
| Sinh mã mặt hàng | MAX theo chuỗi | tiền tố nhóm + số ngẫu nhiên | Chốt 21/11 | Có |
| Xóa mặt hàng | kiểm thiếu bảng | kiểm cả hàng tặng, vật tư định lượng | Đề xuất | ? |
| Loại "Khác" để trống | cho lưu | bắt chọn loại | Đề xuất (chờ Chiến) | ? |
| Ô Tỉ lệ giảm giá của khách | ẩn/hiện theo cấu hình | luôn hiện | Chốt | ? |
| Thêm nhanh bàn Từ số = Đến số | không sinh, không báo | sinh đúng 1 bàn | Đề xuất 5.1 | Có |
| Tỉnh thành | cây thư mục | danh sách phẳng | Chốt 11/12 | Có |
| Danh mục loại phòng | chỉ hiện ở bản HOTEL; quyền trống; xóa không kiểm | không có trong menu (như gốc), chỉ mở qua nút "Danh mục" ở ô loại phòng; quyền Danh mục bàn khu vực; chặn xóa khi bàn/phiếu sửa chữa còn dùng | Chốt 14/12, bỏ khỏi menu 15/12 | Có |
| Theo dõi đặt phòng | — | giữ y hệt gốc, kể cả nhãn T4/T5 bị đảo | Chốt 23/11 | Có |
| Đặt hàng: Giờ ra < Giờ vào | so chỉ ngày | so cả giờ, "Giờ ra phải sau giờ vào" | Đề xuất | Có |
| Điều chỉnh hóa đơn: bộ chọn mặt hàng, nút "+", giờ ra, nút Bắt đầu | hiện nhưng không dùng được | không có | Chốt 15/12 (dieu-chinh-hoa-don-bo-cuc.md) | Có |

## Báo cáo (số có thể lệch gốc đúng theo các luật này)
- Ngày cuối tính trọn ngày (gốc bỏ bill có giờ lẻ ngày cuối): Thống kê doanh thu, KQKD, báo cáo tự sinh.
- Lọc thu/chi khác theo cửa hàng và cửa hàng của user khi để trống (Q13a): Thống kê doanh thu, KQKD, Chi tiết hoạt động ngày.
- KQKD: sửa Tăng/giảm lãi lỗ (C1); kỳ trước khi Đến ngày là cuối tháng (C2); hai kỳ trùng ngày tính cả hai (C3).
- Báo cáo tự sinh: gom theo ngày, chỉ bill STATUS = 30 (D1–D3).
- Chi tiết hoạt động ngày: phiếu nhập trả chuyển khoản không trừ vào tiền mặt (Q12); "Còn nợ" không âm (P1).
- Mặt hàng bán: tổng giảm giá/thuế/phí theo cùng bộ lọc lưới (P1).
- Mốc "Tuần này": luôn Chủ nhật → Thứ Bảy.
- Lưu vết: cột Phân loại hiện tên thay số.

## In
- Tiền bằng chữ chỉ một lần "đồng chẵn" (Q3). Cột đúng/sai in "x" (C1).

## Hệ thống
- Phục hồi CSDL: chặn đích trùng CSDL đang mở; hỏi trước khi ghi đè tệp đã có (Q8, có code).
- Giá vốn định lượng: chỉ báo "đã xong" khi thành công thật.

## POS cảm ứng
- Đợt 4: chưa đối chiếu app gốc.
- Hộp trừ điểm: bỏ tên người sót; form khách chưa có Trước, Sau, Tạo mới, Sao chép, Xóa, Lưu & Mới.
- Ghi chú món: đọc được ghi chú định dạng của bản desktop (gốc chỉ chữ thô).

## Danh mục kho hàng (16/12)
- Không thư mục, thư mục con, phân cách; dòng app gốc đã tạo bị bỏ qua.
- Chưa làm Sắp xếp theo, Sao chép, Đổi tên tại chỗ, Biểu tượng, Thuộc tính.
