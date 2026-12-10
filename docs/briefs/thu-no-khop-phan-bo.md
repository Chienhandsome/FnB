# Thu nợ theo đơn: số tiền thu phải khớp phân bổ (10/12/2026)

Patch `thu-no-khop-phan-bo.patch`, apply trên `0c14cd5`. Đã áp và commit trên `main`.

- Lỗi: gõ số tiền thu lớn hơn tổng nợ thì lưới chỉ phân bổ tới tổng nợ, phiếu vẫn lưu theo phân bổ mà không báo.
- Sửa: bấm Lưu mà số tiền thu khác tổng cột "Lần này" thì cảnh báo, không lưu (`DebtRules.CheckCollectAmount`).
- Gốc: `Phiếu thu công nợ` code.cs tính `THU` = Σ `LANNAY`. Chiến duyệt 10/12; đã ghi vào `cong-no.md` §7 T1.

Đã kiểm: build đạt, `Test-Rules.ps1` đạt, `git apply --check` đạt.
Chưa kiểm: chưa bấm thử trên app, không chạy selftest (ca `Công nợ` hiện có thu 250.000 trên nợ 350.000 nên về mã không bị chặn).
