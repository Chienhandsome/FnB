# Spec: Trả nợ nhà cung cấp theo từng phiếu nhập

- Trạng thái: **CHỜ CHIẾN DUYỆT**. Chiến chốt hướng 14/12/2026 (sếp: "thanh toán từng đơn còn nợ" = trả nợ NCC theo từng phiếu nhập). Base `b227e5a`.
- Loại: **nặng** (công nợ, quỹ). Làm theo mẫu đã có của khách: hộp "Thu nợ theo đơn" (`CustomerDebtCollectDialog*`, `docs/specs/cong-no.md` T1, code `eafcc4e`).

## 1. Hiện tại
- Màn Công nợ NCC có nút **Chi trả nợ** mở hộp Phiếu chi của Quỹ (số tiền = Còn nợ), **không phân bổ** theo phiếu nhập.
- Công thức nợ NCC (`cong-no.md` §2, `reference/cong-thuc-cong-no.md` §2): `Σ sign × (TONGCONG − TIENTHANHTOAN)` của `TDONHANG LOAI IN (1, 2, 98)` trừ `Σ (CHI − THU)` của `TTHUCHI` gắn NCC.

## 2. Hộp "Trả nợ theo phiếu" (mới)
- Mở từ màn Công nợ NCC (nút **Trả nợ theo phiếu**, cạnh Chi trả nợ; Chi trả nợ cũ giữ nguyên).
- Lưới các phiếu còn nợ của NCC: Số phiếu, Ngày, Kho, Tổng cộng, Đã trả lúc nhập (`TIENTHANHTOAN`), **Đã trả hàng** (Σ phiếu xuất trả gắn phiếu này, §2b), Đã trả sau (Σ phân bổ trước), **Còn nợ**, **Lần này** (nhập). Phiếu nợ đầu `LOAI = 98` là một dòng. Phiếu xuất trả **chưa gắn** phiếu nhập (dữ liệu cũ) hiện số tổng "Trả hàng chưa gắn phiếu" ở đầu hộp và Số tiền trả không vượt nợ tổng.

## 2b. Xuất trả NCC gắn phiếu nhập gốc (Chiến chốt 14/12)
- Cột mới `TDONHANG.TDONHANGGOCID` (thêm qua `nang-cap-csdl-va-du-lieu-pos-tap.md` §2).
- Hộp phiếu xuất trả NCC (`LOAI = 2`): thêm ô **"Trả cho phiếu nhập"** (chọn trong các phiếu nhập `LOAI = 1` của cùng NCC, mới nhất trước; bắt buộc khi phiếu có NCC). Lưu ID vào `TDONHANGGOCID`.
- Còn nợ của phiếu nhập = `TONGCONG − TIENTHANHTOAN − Σ TONGCONG phiếu xuất trả gắn nó (đã tính TIENTHANHTOAN của phiếu trả) − Σ phân bổ trả nợ`. Tiền trả hàng vượt Còn nợ của phiếu nhập: cảnh báo, vẫn lưu (phần vượt làm giảm tổng nợ như hiện nay).
- Công thức **tổng nợ NCC không đổi** (`cong-no.md` §2); liên kết chỉ để phân bổ theo phiếu.
- Ô **Số tiền trả**: nhập thì phân bổ từ phiếu cũ nhất tới hết (sửa tay cột Lần này được). Tổng Lần này phải bằng Số tiền trả, lệch thì không lưu.
- Ô **Hình thức**: Tiền mặt / Chuyển khoản (theo luật quỹ của hộp Phiếu chi hiện có: loại quỹ, tài khoản ngân hàng); chi tiền mặt vượt quỹ bị chặn như Quỹ.
- Lý do, Ghi chú, Ngày: như hộp Phiếu chi.

## 3. Lưu (một giao dịch)
- **Một phiếu chi** `TTHUCHI`: `DNHACUNGCAPID` = NCC, `CHI` = tổng, lý do chi trả nợ NCC (lý do hệ thống đang dùng cho Chi trả nợ), cùng các cột mà hộp Phiếu chi hiện ghi.
- Kèm các dòng **`TCHITIETTHANHTOAN`** (`TTHUCHIID`, `TDONHANGID` = phiếu nhập, `SOTIEN`) như thu nợ khách. **Không sửa** `TIENTHANHTOAN` của phiếu nhập (nợ giảm nhờ phiếu chi, tránh trừ hai lần).
- Mỗi phiếu không trả quá Còn nợ của phiếu đó.
- Phiếu chi loại này: ở màn Quỹ không sửa/xóa được (giống phiếu thu nợ khách), quản lý ở Công nợ; xóa ở Công nợ thì xóa cả dòng phân bổ.

## 4. Nghiệm thu
- [ ] NCC có 2 phiếu nhập nợ 3.000.000 và 2.000.000, trả 4.000.000: phiếu cũ hết nợ, phiếu sau còn 1.000.000; đúng 1 phiếu chi 4.000.000 + 2 dòng `TCHITIETTHANHTOAN`; tổng nợ NCC giảm 4.000.000; `TIENTHANHTOAN` hai phiếu không đổi.
- [ ] Trả quá Còn nợ một phiếu: chặn. Chi tiền mặt vượt quỹ: chặn. Lỗi giữa chừng: rollback.
- [ ] Mở lại hộp: Còn nợ từng phiếu đã trừ lần trả trước.
- [ ] Báo cáo công nợ NCC và Quỹ khớp số trước/sau.

- [ ] Phiếu nhập 5.000.000, xuất trả 1.000.000 gắn phiếu đó: Còn nợ phiếu = 4.000.000; tổng nợ NCC giảm 1.000.000 như cũ.

## 5. Còn phải kiểm
- Q1 đã chốt 14/12: xuất trả chọn phiếu nhập gốc (§2b).
- Q2: App gốc có ghi `TCHITIETTHANHTOAN` cho phiếu chi NCC không? Đối chiếu app gốc (mở bản chép, báo Chiến trước); khác thì ghi vào `docs/khac-app-goc.md`.
