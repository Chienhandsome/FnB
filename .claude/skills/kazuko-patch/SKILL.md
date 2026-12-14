---
name: kazuko-patch
description: Quy trình làm patch cho Kazuko_FnB (repo FnB). Dùng khi Chiến yêu cầu sửa code, làm tính năng, hoặc fix bug trong repo này.
---

# Skill: làm patch Kazuko_FnB

## 1. Base
- `git fetch origin main`, rồi `git log --oneline -1 origin/main`.
- Patch build trên commit mới nhất của `origin/main`.
- Thư mục chính lệch main hoặc có thay đổi chưa commit: hỏi Chiến. Không tự reset.

## 2. Sửa code
- Đọc `CLAUDE.md`, spec và brief liên quan trước.
- 1 patch = 1 task.
- Không đổi cấu trúc CSDL (trừ 6 cột ở `nang-cap-csdl-va-du-lieu-pos-tap.md` §2). Không sửa `POS TAP/`. Không commit file DB.
- Không commit, push khi chưa được bảo (ngoại lệ ghi trong `CLAUDE.md`).

## 3. BOM và line ending
- Strip BOM ở file đã sửa/thêm. Ngoại lệ: `.ps1` có chữ Việt phải giữ BOM.
- Giữ line ending như repo.

## 4. Kiểm
- Tắt app của workspace này nếu đang khoá DLL, rồi build bằng MSBuild.
- Chạy `tools/check/Test-Rules.ps1`, phải ĐẠT.
- Không tự chạy selftest.
- `git apply --check <ten>.patch` trên worktree main sạch đúng base. Build ở đó
  cần chép thêm `Kazuko_FnB/lib/` và `POS TAP/Data/TEMPLATE.FDB`.

## 5. Gửi patch
- Dòng: `patch này apply trên <sha đầy đủ của origin/main>`.
- Lệnh: `git apply <ten>.patch`
- Checklist test tay ngắn.
- Ghi `docs/briefs/<ten>.md` và một dòng vào `docs/hieu-qua.md` theo `CLAUDE.md`.
