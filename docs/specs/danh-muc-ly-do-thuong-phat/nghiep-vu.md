# Nghiệp vụ

Nguồn: [DB] đọc bản chép `DATA.fdb` 20/12/2026; [APP] thao tác trên bản chép app gốc 20/12/2026 (CSDL gốc không đổi, đã so mã băm); [CODE] bản mới.

## Dữ liệu `DLYDOTHUONGPHAT` [DB]

Cấu trúc **y hệt** `DTINHTHANH`: `ID` (GUID chữ), `NAME`, `NOTE`, `STATUS`, `ITEMTYPE`, `PARENTID`, `PARENTDIR`, `SORTORDER`, `AUTOID`, `SIMAGEID`, `USERCREATEDID`, `TIMECREATED`, `USERMODIFIEDID`, `TIMEMODIFIED`. Không đổi cấu trúc.

| Cột | Bản mới |
|---|---|
| `STATUS` | 30 = đang dùng; 0 = thùng rác |
| `ITEMTYPE` | luôn 0; dòng khác 0 (thư mục app gốc) bị bỏ qua |
| `PARENTID`, `PARENTDIR`, `SIMAGEID` | luôn trống khi thêm; dòng sẵn có giữ nguyên khi sửa |
| `SORTORDER` | dòng đầu `ZZZZ`, dòng sau `ZZZa`... (cùng kiểu `DTINHTHANH`) |
| `AUTOID` | MAX + 1 |

Hai dòng hiện có: "Doanh số" (`ZZZZ`, 1), "Tính sai cho khách" (`ZZZa`, 2), cả hai `STATUS = 30`.

**Nơi tham chiếu:** chỉ `TTHUONGPHAT.DLYDOTHUONGPHATID` [DB]; `TTHUONGPHAT` hiện 0 dòng dùng. Tra cứu nơi đọc: `RewardPenaltyRepository` (`LoadActiveReasons`, join lấy tên cho lưới) [CODE].

## Quyền

`STABLEDESC` của `DLYDOTHUONGPHAT` **không gắn** `SFUNCTIONID` [DB], như Tỉnh thành. Đề xuất (Q2): quyền theo chức năng **Thưởng phạt** (`RewardPenaltyText.FunctionName`), vì danh mục chỉ phục vụ phiếu này. Dialog phiếu ở chế độ chỉ đọc thì không hiện thanh chân (như các combo khác).

## Quy tắc (theo mẫu Tỉnh thành, cập nhật theo chốt 14/12)

1. Tên bắt buộc, cắt khoảng trắng đầu cuối: `Trường "Tên lý do thưởng phạt" không được trống!`
2. Trùng tên (không phân biệt hoa thường và dấu) trong các dòng `STATUS = 30` thì chặn, hộp Cảnh báo: `Lý do thưởng phạt '<tên vừa gõ>' đã tồn tại trong hệ thống!` [APP: gõ `doanh so` trùng `Doanh số` vẫn bị chặn; tên trong câu là chữ vừa gõ]. Kiểm collation cột `NAME` trước khi viết SQL.
3. Danh sách phẳng, theo `SORTORDER`. Chỉ hiện `ITEMTYPE` 0 hoặc trống, `STATUS = 30`.
4. Xóa = chuyển **thùng rác** (`STATUS = 0`), hỏi (Xác nhận, Yes/No) [APP]: `Bạn có muốn chuyển Lý do thưởng phạt '<tên>' tới thùng rác không?`. Thùng rác có Khôi phục và Xóa vĩnh viễn (chốt 14/12, dùng `RecycleBinDialog`, mẫu `ProvinceRepository.MoveToRecycle/Restore/Delete`).
5. Xóa vĩnh viễn bị chặn khi `TTHUONGPHAT` còn tham chiếu, hoặc còn dòng `STATUS = 30` nhận nó làm cha; dùng `ReferenceChecker.BlockedMessage`.
6. Chuyển vào thùng rác lý do **đang được phiếu dùng** cho phép (Q3): phiếu giữ `DLYDOTHUONGPHATID`, lưới vẫn hiện tên vì join `LEFT JOIN DLYDOTHUONGPHAT` không lọc `STATUS` [CODE `RewardPenaltyRepository.cs:29`].
7. Phiếu đang giữ một lý do đã vào thùng rác: ô Lý do chỉ nạp `STATUS = 30` nên không có mục đó, mở sửa rồi lưu sẽ **làm mất** lý do. Phải giữ mục này trong ô (như Tỉnh thành quy tắc 7, `LoadLookup(keepId)`). Lưu phiếu không kiểm lý do còn tồn tại [CODE], không cần đổi.
8. "Giá trị mặc định" ghi `STABLEDESC.DEFAULTID` (hiện `<null>`). Chỉ lưu; **không** tự điền vào phiếu mới (như hộp Kho hàng, Tỉnh thành). Xóa lý do mặc định thì về trống.
9. Ghi lưu vết thêm/sửa/xóa/khôi phục theo cách `AuditText.Province` đang làm (thêm `AuditText.RewardPenaltyReason`).

## Đã thấy ở app gốc [APP]

- Menu NHÂN SỰ có: Danh mục nhân viên, Danh mục ca làm việc, Tạm ứng lương, Thưởng phạt, Chấm công, Tính lương. **Không có** mục Lý do thưởng phạt: danh mục chỉ mở từ ô Lý do (Q1 đã rõ).
- Ô Lý do trong phiếu: xổ ra danh sách phẳng (2 mục) và chân **3 nút Thêm / Tải / Danh mục** (gốc không có Sửa; bản mới có thêm Sửa theo [`icon-menu-o-nhap-nut-combo`](../icon-menu-o-nhap-nut-combo/index.md)).
- Hộp "Lý do thưởng phạt": dòng phụ "Cho phép bạn quản lý và chỉnh sửa danh mục lý do thưởng phạt"; thanh nút **Thêm mới ▾** (Thêm lý do thưởng phạt, Thêm thư mục, Thêm thư mục con, Thêm phân cách), **Xóa**, **Chỉnh sửa**, làm mới, **Thùng rác**; ô **Giá trị mặc định**; danh sách ảnh + tên; nút Thoát. Cùng khuôn hộp Kho hàng.
- Hộp Thêm: tiêu đề "Chỉnh sửa lý do thưởng phạt", ô **Tên lý do thưởng phạt**, **Ảnh** (combo), **Ghi chú**, nút **Ghi dữ liệu** và **Thoát**.
- Bấm chuột vào nút trong hộp con chỉ làm nút sáng lên, nhấn Space mới chạy (đã ghi ở `kinh-nghiem/app-goc.md`).

## Chưa thử ở app gốc

Giá trị mặc định có tự điền phiếu mới không (bản mới chỉ lưu, như Kho hàng); chọn Ảnh; quyền (`SFUNCTIONID` trống); Khôi phục từ thùng rác. Suy theo Tỉnh thành và Kho hàng.

## Chỗ làm khác gốc

| App gốc (dự kiến) | Bản mới |
|---|---|
| Cây, thư mục, thư mục con, phân cách | danh sách phẳng |
| Chọn Ảnh | chưa làm (Q5); dữ liệu sẵn có được giữ |
