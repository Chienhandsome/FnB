# Nghiệp vụ

Cách nói: **ly** là một dòng món có thể chọn size, đường, đá, topping. **Món gốc** là ô hiện ở màn bán, ví dụ "Trà sữa truyền thống", gom các mặt hàng size M, L.

## 1. Dữ liệu
Tệp phụ `<CSDL>_TRASUA.FDB`, cùng chỗ với CSDL chính (theo `DataLocation`, như `_TRAM`), gồm:
- Món gốc: tên, ảnh, thứ tự.
- Size: món gốc, mặt hàng (`DMATHANG`), tên size, thứ tự, size mặc định.
- Nhóm lựa chọn (Đường, Đá): các mức, mức mặc định, bắt buộc hay không.
- Topping: mặt hàng, số phần tối đa mỗi ly. Mặc định 3.
- Món gốc nào dùng nhóm lựa chọn và topping nào.

Sao lưu, phục hồi, xuất dữ liệu phải kèm tệp này. Một mặt hàng chỉ thuộc một món gốc. Mặt hàng bị xóa hoặc ngừng bán thì size, topping đó tự ẩn. Món không khai báo gì thì bán như cũ, không hiện hộp.

## 2. Giá
- Giá ly = giá của size (theo khu vực, đúng quy tắc hiện có) + tổng (giá topping × số phần).
- Đường và đá không tính tiền.
- Giảm giá, khuyến mại, thuế, phí tính trên **giá ly đã gồm topping**, theo thuế suất của nhóm mặt hàng ly.
- Topping lấy giá bán lúc chọn. Sau đó đổi giá trong danh mục thì ly đã gọi không đổi.

Ví dụ: Trà sữa L 38,000 + trân châu 5,000 × 2 phần = 48,000 một ly. Gọi 3 ly = 144,000. Giảm 10% bill = 14,400, còn 129,600.

## 3. Cách ghi hóa đơn
Dùng cách ghi combo đang có trong `TDONHANGCHITIET`:
- **Dòng ly:** mặt hàng là size đã chọn, `DONGIA` là giá ly ở §2. `NOTE` ghi lựa chọn, ví dụ `50% đường, Ít đá, + Trân châu x2`.
- **Dòng topping:** là dòng con của ly (`COMBOPARENTID`), giá 0, `COMBOSL` = số phần mỗi ly, số lượng = số phần × số ly.

Nhờ vậy tổng tiền, thuế, hóa đơn điện tử, báo cáo doanh thu không cộng trùng topping. Doanh thu topping nằm trong doanh thu của ly.

Ghi dòng ly và mọi dòng topping trong **một giao dịch**. `NOTE` tối đa 255 ký tự: dài hơn thì báo và không cho thêm, không tự cắt.

## 4. Sửa và gộp
- Hai ly gộp thành một dòng khi cùng size, cùng lựa chọn, **cùng bộ topping**, cùng giá, cùng ghi chú và thỏa các điều kiện gộp hiện có. Khác một thứ là thành dòng riêng.
- Tăng, giảm số ly thì topping tăng, giảm theo. Xóa ly thì xóa cả topping. Không sửa riêng dòng topping.
- Kiểm tồn khi thêm hoặc tăng phải tính cả ly lẫn topping.
- Sửa ly mở lại hộp với lựa chọn cũ. Ly đã gửi bếp hoặc đã in tem: theo đúng quyền giảm món sau khi in bếp hiện có; được sửa thì bếp nhận dòng hủy và dòng mới.
- Kiểm "đã gửi bếp" của ly phải so cả **tên và lựa chọn**. Hiện app chỉ so tên món: ly M 50% đường đã gửi sẽ chặn nhầm việc giảm ly M 100% đường chưa gửi.
- Phím Ghi chú (F2) trên dòng ly mở hộp chọn ly, không mở hộp ghi chú cũ, để chữ topping không lệch với topping bị trừ kho.
- Chuyển món, tách bàn, gộp bàn, trả món, điều chỉnh hóa đơn: topping luôn đi cùng ly. Bản cảm ứng đang chặn chuyển dòng combo; ly có topping thì **cho chuyển**.
- Đổi giá tay trên dòng ly: đổi giá cả ly, không tách topping.

## 5. Kho và giá vốn
- Ly và topping trừ kho theo định lượng của chính nó lúc thanh toán, bằng đường tính hiện có. Topping không có định lượng nhưng có theo dõi tồn thì trừ thẳng.
- Giá vốn dòng ly = giá vốn size + tổng (giá vốn topping × số phần). Lý do: báo cáo kết quả kinh doanh bỏ qua dòng con, không cộng vào ly thì lãi bị cao hơn thực tế.
- "Tính lại giá vốn" hiện ghi đè giá vốn từng dòng theo mặt hàng. Phải cộng lại phần topping cho dòng ly, nếu không số ở trên sẽ mất. Dòng combo thường giữ cách tính cũ.

Ví dụ: vốn size L 12,000, trân châu 1,500 mỗi phần × 2: vốn một ly 15,000, bán 48,000, lãi gộp 33,000.

## 6. Bếp và tem
- Phiếu chế biến và màn hình bếp hiện **một dòng ly** kèm lựa chọn và topping. Không hiện topping thành món riêng (hiện nay dòng con vẫn in riêng, phải loại dòng topping ra). Combo thường giữ như cũ.
- Mỗi trạm chọn cách ra: phiếu, tem, hoặc cả hai. Màn hình bếp giữ cài đặt riêng như nay.
- Tem in cùng lúc với gửi bếp, chỉ in ly **chưa in**. Gọi 2 ly ra 2 tem.
- Số `i/N`: thứ tự ly trong lần gửi đó, N là tổng số ly của lần gửi.
- Giảm hoặc hủy ly: không ra tem, chỉ báo như phiếu hủy hiện nay.
- Số lượng lẻ (ví dụ 1.5): làm tròn lên số tem.
- Tem lỗi máy in: ly đó vẫn là chưa in, theo quy tắc in lỗi hiện có của phiếu chế biến.
- In lại tem: chọn dòng rồi in lại, có lưu vết, không gửi lại bếp.

## 7. Đơn tại quầy
Hóa đơn hiện bắt buộc gắn với bàn, và khóa bàn khi nhiều máy cùng bán cũng dựa vào bàn. Vì vậy không tạo hóa đơn "không bàn" mà dùng khu vực "Tại quầy" có sẵn 30 chỗ, app tự chọn:
- "Đơn mới" lấy chỗ trống đầu tiên. Hai máy cùng lấy một chỗ thì máy sau tự lấy chỗ kế tiếp, không báo lỗi. Hết chỗ thì báo "Đang có 30 đơn chờ, hãy thanh toán bớt".
- Chưa chọn món thì **chưa tạo hóa đơn**, tránh sinh số hóa đơn trống. Món đầu tiên mới mở đơn.
- Đơn chưa thanh toán nằm ở "Đơn đang chờ", mở lại được.
- Thanh toán xong tự về đơn mới. Ly chưa gửi bếp thì gửi bếp và in tem ngay trước khi thanh toán.
- Tên gọi khách là **số đơn**: 3 số cuối của số hóa đơn, in to trên tem và hóa đơn.
- Quán có bàn vẫn dùng sơ đồ bàn như cũ. Khu vực "Tại quầy" không hiện ở sơ đồ bàn.

## 8. Hóa đơn in và màn hình phụ
- Dưới tên ly in dòng lựa chọn và topping. Hai ly khác lựa chọn không được gom thành một dòng, kể cả khi cùng giá.
- Màn hình phụ hiện giống hóa đơn in.

## 9. Báo cáo topping
Màn "Topping đã bán": từ ngày, đến ngày, tên topping, số phần, số ly có topping. Chỉ đếm hóa đơn đã thanh toán. **Không có cột doanh thu**, vì giá topping đã gộp vào ly và không lưu riêng.
