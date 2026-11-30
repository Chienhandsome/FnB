# Spec: Đơn giản hóa hộp "Tính lại giá vốn" và "Xuất lại định lượng"

- Trạng thái: **ĐÃ DUYỆT** (Chiến duyệt 30/11/2026, Q1 đến Q7 theo đề xuất). Loại **nặng** (giá vốn và kho).
- Ngày: 2026-11-29, chốt 2026-11-30. Base: `origin/main` `d0f8e1b`. Nguồn yêu cầu: ghi chú Chiến 29/11 mục 3, 4.
- Là **bản sửa** của [`tinh-lai-gia-von.md`](tinh-lai-gia-von.md) và [`xuat-lai-dinh-luong.md`](xuat-lai-dinh-luong.md) (đã duyệt 27/11, đã code: #49 `3f5c6ce`, #57 `bf9dd5a`). **Thuật toán tính và phạm vi phiếu không đổi**; chỉ đổi giao diện, luồng bấm và cách xác nhận.

## 1. Chiến muốn gì

Mỗi chức năng chỉ hiện một hộp: bấm **Thực hiện** → chạy → báo "đã tính toán xong". Giống app gốc.

## 2. Hiện trạng bản mới (so với yêu cầu)

| | App gốc | Bản mới (`origin/main`) | Chiến muốn |
|---|---|---|---|
| Tính lại giá vốn | hộp nhỏ: mô tả, Thực hiện, Thoát | `CostRecalcView` (172 dòng): tiêu đề, mô tả, nút "Tính lại", tiến độ, đồng hồ, dòng trạng thái | hộp gốc |
| Xuất lại định lượng | hộp: mô tả, Từ/Đến, Mật khẩu, Thực hiện, Hủy bỏ | `MaterialRegenView` (489 dòng) + `ConfirmMaterialRegenDialog` (149) + `MaterialRegenPreviewForm` (34): thêm ô Cửa hàng, nút Xem trước, vùng kết quả, hộp gõ XACNHAN, **không có ô Mật khẩu** | hộp gốc |

## 3. Bằng chứng từ app gốc

Mã: `POS_TAP_SRC_EXPORT/SFORM/<tên>/code.cs`, `layout.xml`.

**Tính lại giá vốn** (`Tính lại giá vốn__12ab9341`)
- Tiêu đề "TÍNH LẠI GIÁ VỐN"; mô tả "Chức năng này sử dụng để đánh giá lại hàng giá trị tồn kho của bạn và cho bạn biết một cách tương đối thực tế nhất lợi nhuận của mình." (`layout.xml:12,90`); nút Thực hiện, Thoát (`:115,128`); dòng "Phương pháp tính: BÌNH QUÂN CUỐI KỲ THEO THÁNG" (`:164`, ẩn lúc đầu).
- Bấm Thực hiện: khóa cả hai nút, hiện thanh tiến độ (chính và phụ), nhãn trạng thái, tên mặt hàng, đồng hồ "Thời gian: N phút M giây", chạy nền `BackgroundWorker` (`code.cs:38-64`, `:22-29`). Không kiểm mật khẩu, không kiểm quyền trong form.
- Xong: hiện "Chương trình đã thực hiện tính toán xong" rồi **tự đóng hộp** (`code.cs:66-80`). **Lỗi vẫn báo "xong"**: `bw_DoWork` bắt lỗi và chỉ cảnh báo (`:84-91`), sau đó `RunWorkerCompleted` vẫn hiện "xong" (`:78`). Bản mới không bắt chước chỗ này (xem §5).
- Thuật toán: `code.cs:100-255` (khoảng ngày `MIN`/`MAX` của `TDONHANG` toàn bảng, `:108-109`; từng tháng, `:225-247`), nguyên liệu `:365-469`, món định lượng `:289-358`. Đã đối chiếu và ghi ở spec 27/11; không đổi.
- Nơi khác gọi: Phiếu nhập kho gọi ngầm khi `TuDongTinhGiaVon == 30` (`Phiếu nhập kho__24399cd6/code.cs:401-409`); Xuất lại gọi sau khi sinh lại (`Xuất lại vật tư__fca03f03/code.cs:93`). Cả hai đã có ở bản mới (`PurchaseService.cs:258,318`, `MaterialRegenService.cs:197`), **giữ nguyên**.

**Xuất lại định lượng** (`Xuất lại vật tư__fca03f03`)
- Tiêu đề "XUẤT LẠI ĐỊNH LƯỢNG"; mô tả "Chức năng xuất lại định lượng sử dụng khi bạn thiết lập định lượng sau và muốn xuất lại định lượng của các phiếu cũ theo cấu hình định lượng mới." (`layout.xml:12,79`); "Mật khẩu:" ô ẩn ký tự `*` (`:57,65`); nút Thực hiện, Hủy bỏ (`:91,103`).
- **Mật khẩu = mật khẩu tài khoản admin + "6666"** (`code.cs:22-29`: `SELECT "PASSWORD" FROM SUSER WHERE ISADMIN = 1` rồi cộng chuỗi `6666`; sai thì báo "Mật khẩu không đúng, mời bạn nhập lại"). Truy vấn trên bản chép `POS TAP/Database/DATA.fdb`: có **1** tài khoản `ISADMIN = 1`, `CHAR_LENGTH("PASSWORD") = 0` (mật khẩu rỗng) nên mật khẩu hiệu lực của DB mẫu là `6666`. Nếu có nhiều admin thì `GetFirstFieldString` lấy dòng đầu (không xác định thứ tự).
- Xóa: nếu cả Từ và Đến để trống thì `DELETE ... WHERE XUATVATTU = 30` **toàn bộ** (`:63-64`); có ngày thì chỉ trong khoảng (`:67-70`). Nhưng bước sinh lại lọc `NGAY BETWEEN @FromDate AND @ToDate` (`:73-76`): trống thì không sinh gì → xóa sạch lịch sử (đã ghi là lỗi B2 ở spec 27/11).
- Sinh lại: duyệt `TDONHANG` có bàn (`INNER JOIN DBAN`/`DKHUVUC`) trong khoảng ngày, không lọc `LOAI`, `STATUS`, `DATHANHTOAN` (`:73`), gọi `TDONHANG0Ae.XuatVatTu` (`:83`). Rồi tính lại giá vốn (`:93`).
- Xong: "Đã sinh lại phiếu xuất định lượng" (`:57`), hộp **không đóng**. Lỗi: "Có lỗi xảy ra trong quá trình xuất lại định lượng" + nội dung (`:53`).
- Bảng bị ghi: `TDONHANGCHITIET` (xóa và chèn dòng `XUATVATTU = 30`; `GIAVON` đổi bởi tính lại), `DMATHANG.GIAVON`. Giá vốn món cập nhật khác theo `TuDongCapNhatGiaVonCuaMatHangDinhLuong` (`STABLEDESC/DMATHANG__a4a16216/code.cs:265,355`) thuộc màn Mặt hàng, ngoài phạm vi.

**DB bản chép** (`isql` trên bản chép trong thư mục tạm, 29/11)
- `SMENU`: "Tính lại giá vốn" `STATUS = 30`, `HIDEINMENU = 0`; "Xuất lại định lượng" `STATUS = 30`, `MENUCODE` bắt đầu `XuatLaiDinhL…`.
- `SCONFIG.TuDongTinhGiaVon` `INTVALUE = 30` (bật); `TuDongCapNhatGiaVonCuaMatHangDinhLuong = 30`.
- `TDONHANG` **0 dòng**, `TDONHANGCHITIET` có `XUATVATTU = 30`: 0 dòng; `DDINHLUONG` 8 dòng. DB mẫu rỗng nên **không đối chiếu số được** (xem §7).

## 4. Quyết định của Chiến (30/11/2026: "làm như bạn đề xuất" cho cả 7 câu)

| Câu | Chiến chốt 30/11/2026 |
|---|---|
| Q1 Mật khẩu | **B**: ô Mật khẩu = mật khẩu của **chính tài khoản đang đăng nhập**; tài khoản đó phải có quyền Sửa chức năng "Xuất lại định lượng" (admin luôn được). Sai: "Mật khẩu không đúng, mời bạn nhập lại". Không dùng `6666`, không dùng mật khẩu admin. |
| Q2 Xác nhận | **A**: bỏ XACNHAN và Xem trước; bấm Thực hiện → hộp Có/Không một câu nêu khoảng ngày, mặc định **Không**. |
| Q3 Ngày trống | Bắt buộc nhập cả Từ và Đến; trống thì chặn, không xóa dòng nào. |
| Q4 Tồn âm | Có thêm một dòng cảnh báo tồn âm trong hộp "đã xong". |
| Q5 Hình thức | Hộp thoại **modal** nhỏ (mở bằng `ScreenFactory.TryOpen`, như Phiếu thu), không còn là thẻ. |
| Q6 Quyền | Giữ quyền Sửa cho Tính lại giá vốn; chỉ Xem thì thấy hộp nhưng nút Thực hiện bị khóa. |
| Q7 Tiến độ | Giữ thanh tiến độ và đồng hồ nhỏ của Tính lại giá vốn. |

## 5. Thiết kế sau khi chốt

### 5.1 Hộp "Tính lại giá vốn" (`CostRecalcDialog`)
- Tiêu đề "TÍNH LẠI GIÁ VỐN"; mô tả đúng chữ gốc (§3); nút **Thực hiện** (chính), **Thoát**. Thanh tiến độ theo tháng và đồng hồ "Thời gian: N phút M giây" (ẩn đến khi bấm Thực hiện), dòng "Phương pháp tính: BÌNH QUÂN CUỐI KỲ THEO THÁNG" như gốc.
- Bấm Thực hiện: khóa Thực hiện và Thoát, chạy nền (`BackgroundWorker`) qua `CostRecalcService.Run` (giữ nguyên: một transaction, lưu vết, quyền). Xong **thành công**: hộp thông báo "Chương trình đã thực hiện tính toán xong", rồi đóng hộp (như gốc `code.cs:78-79`). **Lỗi**: hộp cảnh báo một câu có nội dung lỗi, dữ liệu không đổi, hộp **không** đóng, mở lại nút.
- Không có quyền Sửa: nút Thực hiện khóa, hiện một dòng "Bạn chỉ có quyền xem." Không có quyền Xem: menu ẩn như hiện nay (giữ cách ẩn menu đang có).
- Bỏ: nhãn kết quả và dòng trạng thái dài của `CostRecalcView`.

### 5.2 Hộp "Xuất lại định lượng" (`MaterialRegenDialog`)
- Tiêu đề "XUẤT LẠI ĐỊNH LƯỢNG"; mô tả đúng chữ gốc; **Từ ngày**, **Đến ngày** (mặc định tháng hiện tại như hiện nay), **Mật khẩu** (ô ẩn ký tự), nút **Thực hiện**, **Hủy bỏ**; thanh tiến độ theo hóa đơn và đồng hồ nhỏ khi chạy (giữ như bản hiện có).
- Thứ tự khi bấm Thực hiện (dừng ở bước đầu tiên không đạt, mọi bước chưa ghi gì):
  1. Không có quyền Sửa (admin luôn được) → nút đã khóa; nếu vẫn gọi service thì trả `NoPermission`.
  2. Ngày: thiếu Từ hoặc Đến, hoặc Từ sau Đến → cảnh báo, không chạy (Q3; giữ `MaterialRegenRules`).
  3. Mật khẩu: so **đúng** với mật khẩu hiện tại của tài khoản đang đăng nhập; sai → "Mật khẩu không đúng, mời bạn nhập lại", xóa ô, đưa con trỏ vào ô. (Q1)
  4. Hộp Có/Không: "Sẽ xóa và sinh lại dòng xuất vật tư của hóa đơn từ dd/MM/yyyy đến dd/MM/yyyy. Thao tác này thay đổi tồn kho và giá vốn, không hoàn tác được. Tiếp tục?" Mặc định Không; Không/Esc → không chạy. (Q2)
  5. Chạy nền `MaterialRegenService.Run`; xong hiện "Đã sinh lại phiếu xuất định lượng" + (nếu có) "Có N mặt hàng tồn âm, hãy kiểm tra kho." (Q4) + (nếu có) cảnh báo giá vốn "Đã xuất lại định lượng nhưng chưa tính lại được giá vốn, hãy chạy Tính lại giá vốn". Hộp không tự đóng (như gốc `code.cs:57`).
- Lỗi: "Có lỗi xảy ra trong quá trình xuất lại định lượng" + nội dung; rollback (giữ spec 27/11).
- **Bỏ:** ô Cửa hàng (phạm vi cửa hàng mặc định như spec 27/11 §2: mọi hóa đơn thuộc cửa hàng người dùng được xem, admin tất cả; `StoreId` để rỗng), nút Xem trước, vùng kết quả, `MaterialRegenPreviewForm`, `ConfirmMaterialRegenDialog` (hộp XACNHAN), `ConfirmText`/`ConfirmWord` và `IsConfirmWordValid`. `MaterialRegenService.Preview` có thể giữ làm hàm nội bộ nếu hộp Có/Không muốn nêu số hóa đơn, nhưng **không hiện nút**; mặc định: không dùng.
- Luật phạm vi, transaction, sinh lại bằng `ComputeMaterialExportsIn`, tính lại giá vốn sau, lưu vết: **không đổi**.

### 5.3 Cách kiểm mật khẩu (đã kiểm ở bản mới, base `d0f8e1b`)
- Mật khẩu `SUSER.PASSWORD` lưu **chữ thường, không băm**; đăng nhập so `string.Equals(..., StringComparison.Ordinal)` (`Services/LoginService.cs:23-26`); đổi mật khẩu cũng so Ordinal qua `PasswordPolicy.Check` (`Services/PasswordPolicy.cs:12-16`, dùng ở `UI/Dialogs/ChangePasswordDialog.cs:60`); lấy mật khẩu hiện tại bằng `UserAdminRepository.GetPassword(userId)` (`Data/UserAdminRepository.cs:175-179`).
- **Cách làm:** thêm một hàm nhỏ ở Services (ví dụ `MaterialRegenService.CheckPassword(string input)`) gọi `UserAdminRepository.GetPassword(_session.UserId)` rồi so `StringComparison.Ordinal` với ô nhập (null coi như chuỗi rỗng), đúng cách của đăng nhập và đổi mật khẩu. **Không tự viết băm, không đọc lại người khác.** Việc kiểm mật khẩu nằm ở Services (không ở View) để selftest gọi được.
- Tài khoản mật khẩu rỗng (như admin DB mẫu): ô để trống là đúng, khớp luật đăng nhập hiện có (đăng nhập cũng chấp nhận mật khẩu rỗng). Ghi vào lưu vết là mật khẩu **không** được ghi.
- Quyền: `AppSession.Can(session, MaterialRegenConstants.FunctionName, RoleModes.Edit)` (admin luôn được), như `MaterialRegenService.CanRun` (`:40-42`). Giữ.
- Đã kiểm trên bản chép DB: `SUSER` có 1 admin, mật khẩu rỗng (`CHAR_LENGTH = 0`); với DB này gõ ô trống là đúng. Chưa kiểm tài khoản không-admin có quyền Sửa thật (xem §9).

## 6. Nghiệm thu (selftest trên bản sao DB, tự tạo và dọn dữ liệu)

**Tính lại giá vốn**
1. Hộp mở từ menu qua `TryOpen` thành cửa sổ modal, có Thực hiện và Thoát, tiêu đề và mô tả đúng chữ gốc (giữ ca "menu" cũ, đổi kiểu mở).
2. Bấm Thực hiện (qua `PerformClick`, sự kiện thật, hộp đã `Show()`): chạy nền, tiến độ báo, xong báo đúng một thông báo "đã thực hiện tính toán xong" và đóng hộp; kết quả giá vốn đúng như ca cũ (10.000 rồi 12.500...).
3. Lỗi giữa chừng (hook): không đổi dòng nào, thông báo lỗi, **không** có thông báo "xong", hộp không đóng, nút mở lại.
4. Chỉ Xem: nút Thực hiện khóa, bấm không chạy; không quyền Xem: menu ẩn.
5. Các ca thuật toán `Giá vốn §5 #1-#9` và tự động sau phiếu nhập **giữ nguyên tên và kết quả**.

**Xuất lại định lượng**
6. Hộp có đúng: Từ, Đến, Mật khẩu (ô ẩn ký tự), Thực hiện, Hủy bỏ; **không** có Cửa hàng, Xem trước, vùng kết quả.
7. Để trống Từ hoặc Đến, hoặc Từ sau Đến: chặn, không xóa dòng nào, không hỏi mật khẩu trước khi báo ngày sai (thứ tự §5.2).
8. Mật khẩu sai (kể cả người đăng nhập là thu ngân, gõ mật khẩu admin): "Mật khẩu không đúng, mời bạn nhập lại", ô được xóa, không dòng nào đổi. Gõ đúng mật khẩu của chính người đăng nhập: qua bước này. Chạy với một tài khoản **không** phải admin có quyền Sửa và mật khẩu khác rỗng (ví dụ `abc`); gõ `abc6666` bị từ chối (chứng minh không còn đuôi `6666`).
9. Hộp Có/Không: mặc định Không; trả lời Không hoặc Esc thì không chạy, không đổi dòng nào; trả lời Có thì chạy.
10. Sau Có: đúng kết quả ca cũ (món X đổi 2→3 × A bán 3 phần ra A = 9; 2 tầng ra A = 8, B = 1,5; ngoài khoảng/chưa thanh toán/đã hủy/không bàn không đổi; rollback khi lỗi; chạy hai lần cùng kết quả).
11. Hộp "đã xong" có dòng tồn âm đúng số mặt hàng khi có tồn âm, và không có dòng đó khi không âm; lỗi tính lại giá vốn chỉ cảnh báo, kết quả xuất lại còn nguyên; lưu vết đúng một dòng, không chứa mật khẩu.
12. Chỉ Xem: nút Thực hiện khóa; gọi service trực tiếp cũng bị `NoPermission`.
13. Không đổi cấu trúc CSDL; ca selftest không liên quan giữ tên và đạt; selftest chạy trên bản chép `POS TAP/Database/DATA.fdb` phải **0 lỗi**.

## 7. Kế hoạch implement (cho agy; không đổi thuật toán)

| File | Việc |
|---|---|
| `UI/CostRecalcView.cs` (172 dòng) | Thay bằng `UI/Dialogs/CostRecalcDialog.cs` (kế thừa `ThemedDialog`), hoặc đổi tên giữ phần chạy nền và tiến độ. Xóa `CostRecalcView` nếu không còn ai dùng (kiểm `ScreenFactory`, selftest). |
| `UI/MaterialRegenView.cs` (489 dòng) | Thay bằng `UI/Dialogs/MaterialRegenDialog.cs` (ThemedDialog), tối đa 500 dòng. Bỏ Cửa hàng, Xem trước, vùng kết quả, `RunPreview`, `LastPreviewForTest`; thêm ô Mật khẩu; giữ chạy nền và tiến độ. Xóa file cũ. |
| `UI/Dialogs/ConfirmMaterialRegenDialog.cs` (149), `UI/Dialogs/MaterialRegenPreviewForm.cs` (34) | Xóa. Hộp Có/Không dùng `Msg.Confirm(owner, text)` có sẵn: đã kiểm `UI/Msg.cs:28-32` là `YesNo` với `MessageBoxDefaultButton.Button2` (mặc định Không), đúng yêu cầu. |
| `UI/Dialogs/ScreenFactory.cs` | Dòng 60: bỏ `"preview.materialregen"` (hoặc trỏ sang dialog mới nếu selftest cần ảnh). Dòng 132-136: bỏ nhánh tạo `CostRecalcView`/`MaterialRegenView` trong `Create`. Trong `TryOpen` (`:449-486`), thêm trước `Create(node.Id, ...)`: nếu `IsCostRecalcMenu(node)` thì `using (var dlg = new CostRecalcDialog(session)) dlg.ShowDialog(owner); return true;`, tương tự `IsMaterialRegenMenu(node)` với `MaterialRegenDialog`. Giữ hai hàm `IsCostRecalcMenu`/`IsMaterialRegenMenu` (`:298-315`) và cách ẩn menu theo quyền. |
| `Services/MaterialRegenService.cs` | Thêm `CheckPassword`; bỏ kiểm `ConfirmText` (`:122-123`); `Preview` không còn dùng ở UI. `Run` giữ nguyên còn lại. |
| `Services/MaterialRegenRules.cs`, `Domain/MaterialRegenModels.cs` | Bỏ `IsConfirmWordValid`, `ConfirmText`; thêm trường mật khẩu vào request nếu để service kiểm (mặc định: UI gọi `CheckPassword` rồi gọi `Run` không mang mật khẩu). `StoreId` giữ trong model, UI luôn để rỗng. |
| `Services/CostRecalcService.cs`, `Engine`, `Data/*Repository` | **Không đổi.** |
| Selftest | Xem bảng dưới. |

**Selftest phải sửa hoặc xóa**

| Ca (file) | Xử lý | Vì sao |
|---|---|---|
| `SelfTest.MaterialRegen.Ui.cs`: "Xuất lại UI (§2, §4 #4-#6, §5)…XACNHAN…" | **Viết lại** theo §6 #6-#10 | Dùng Xem trước, XACNHAN, ô Cửa hàng |
| `SelfTest.MaterialRegen.Ui.cs`: "Xuất lại UI hộp xác nhận…gõ đúng XACNHAN" | **Xóa**, thay bằng ca hộp Có/Không | Hộp XACNHAN bị bỏ |
| `SelfTest.MaterialRegen.Ui.cs`: "§4 #7 (chỉ Xem): nút Xem trước mở…" | **Sửa**: chỉ nút Thực hiện khóa | Không còn nút Xem trước |
| `SelfTest.MaterialRegen.Ui.cs`: "§4 #7 (menu)…preview.materialregen" | **Sửa**: menu mở dialog modal qua `TryOpen` | Đổi kiểu mở |
| `SelfTest.MaterialRegen.cs`: "§4 #5: Xem trước đếm đúng…xác nhận sai" (`:249`) | **Sửa**: bỏ phần Xem trước và XACNHAN; thêm ca mật khẩu sai (§6 #8) | Preview và XACNHAN bị bỏ |
| `SelfTest.MaterialRegen.cs`: "luật thuần" (`:62`), "trống Từ/Đến" (`:234`) | Sửa chỗ nào gọi `IsConfirmWordValid`/`ConfirmText`; giữ kiểm ngày | Hàm bị bỏ |
| `SelfTest.MaterialRegen.cs`: ca `:267, :295, :314, :325, :340, :350, :371, :383, :397` | **Giữ**; chỉ bỏ `ConfirmText` khỏi request; ca quyền chỉ Xem (`:397`) bỏ phần "xem trước được" | Thuật toán không đổi |
| `SelfTest.CostRecalc.cs`: ca UI/menu "Giá vốn…" | **Sửa** cho dialog; bổ sung ca bấm thật và ca lỗi không báo "xong" (§6 #2-#3) | Đổi kiểu mở |
| `SelfTest.CostRecalc.cs`: ca `§5 #1-#9`, DB | **Giữ nguyên** | Thuật toán không đổi |
| `SelfTest.OpeningStock.Cost.cs`, `SelfTest.cs` | Đã kiểm: chỉ gọi `CostRecalcEngine`/`CostRecalcService`/`CostRecalcTests`/`MaterialRegenTests`, không tham chiếu View. **Không đổi** (agy `grep` lại `CostRecalcView`/`MaterialRegenView` toàn solution trước khi xóa) | Tên lớp View bị xóa |

Chuyển tên ca giữ nguyên với ca không đổi (để `Test-AgyBuild.ps1` không báo "mất ca"); ca bị xóa phải được liệt kê rõ ở issue theo mục "Bỏ ca selftest đã đạt" trong `kinh-nghiem.md` (Chiến đã đồng ý ở đây: các ca XACNHAN, Xem trước, hộp xác nhận).

## 8. Bẫy cho agy

- Kiểm tên cột thật trong schema trước khi viết SQL. Lần này **không cần sửa SQL**; chỉ đổi UI và một hàm kiểm mật khẩu.
- Method Data/Services mà UI gọi qua assembly phải `public`; thiếu thì lỗi chỉ lộ khi Claude build.
- Control chung ở `Kazuko_FnB.UI.Controls` (`FlatButton`...) và `ThemedDialog`; không hard-code màu, dùng `ThemeManager`.
- Chuỗi ghi vào cột `VARCHAR(255)` (lưu vết) phải cắt cho vừa.
- Không viết bản sao thứ hai của hàm sinh vật tư; không đụng `CostRecalcEngine`, `CostRecalcRepository`, `MaterialRegenRepository`.
- Không chạy lệnh `git`, không chạy shell; dùng công cụ đọc/ghi file. Chi tiết ca selftest không có xuống dòng. `-Message` không chứa dấu ngoặc kép.
- Ca selftest gõ phím thật chập chờn khi cửa sổ khác giành tiêu điểm: chạy lại tối đa 2 lần. Test giao diện phải đi qua sự kiện thật (`PerformClick`, gán `Text`) trên form đã `Show()` ngoài màn hình; **không** gọi thẳng hàm tải lại.
- Hộp thoại 150% DPI ở 1366×768: làm gọn từ đầu (hai ô ngày một hàng, mật khẩu một hàng, nút một hàng); không dựa vào `Control.Visible` để quyết bố cục.
- Ô mật khẩu: `UseSystemPasswordChar = true`; không ghi mật khẩu vào lưu vết, log, `Tag`, tên ca selftest.
- Hộp Có/Không dùng `Msg.Confirm` (mặc định Không); ca test không bấm được `MessageBox` thật nên tách hàm dựng câu hỏi/quyết định ra để test, và kiểm riêng rằng `Msg.Confirm` không bị đổi mặc định.
- Lỗi chỉ được hiện "đã xong" khi thật sự thành công (khác gốc).
- Mỗi file `.cs` mới tối đa 500 dòng; dùng `CRLF`.
- Mẫu bám: `ChangePasswordDialog` (ô mật khẩu, `Msg.Warning`), `PhieuThuDialog` (mở bằng `TryOpen`, modal), `ThemedDialog`.

## 9. Chưa kiểm

- Chưa mở app gốc để chụp hộp và thử bấm (chưa báo Chiến; theo `kinh-nghiem.md` phải báo trước). Hình dáng hộp gốc suy từ `layout.xml`, chưa xem ảnh.
- DB bản chép không có hóa đơn nên chưa đối chiếu số giữa app gốc và bản mới; selftest (ca cũ giữ) là nguồn kiểm duy nhất.
- Hiệu năng trên DB lớn chưa đo.
- Chưa kiểm tài khoản không-admin có quyền Sửa "Xuất lại định lượng" trên DB thật (`SGROUPROLE`); ca selftest §6 #8 tự tạo dữ liệu này.
- Chưa kiểm `Create(...)` có còn ai gọi `preview.materialregen` ngoài selftest (agy `grep` trước khi xóa).
- Truy vấn `isql` chạy trên bản chép DB và bản chép `Firebird_2_5` trong thư mục tạm; không đụng thư mục chính.
