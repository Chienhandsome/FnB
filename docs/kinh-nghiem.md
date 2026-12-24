# Kinh nghiệm làm việc (mục lục)

Đọc file này trước, rồi mở **đúng file** của việc đang làm. Mỗi mục là một lỗi hoặc vướng mắc đã gặp thật. Gặp thêm thì bổ sung vào đúng file; mục nào hết đúng thì sửa hoặc xóa.

| Việc đang làm | Đọc thêm | Số mục cũ |
|---|---|---|
| Đối chiếu app gốc, đọc CSDL gốc | [app-goc.md](kinh-nghiem/app-goc.md) | §1 |
| Build, selftest, kiểm, viết SQL | [build.md](kinh-nghiem/build.md) | §4 |
| Giao diện, DPI, mẫu in | [winforms.md](kinh-nghiem/winforms.md) | §4 |
| Giao việc cho agy | [agy.md](kinh-nghiem/agy.md) (và `build.md`) | §4, bài học agy |

Viết spec và hỏi Chiến: đọc ngay dưới đây.

## 2. Viết và sửa spec

- Quy tắc dùng chung nhiều spec (biên "Đến ngày", `STATUS = 30`, lọc cửa hàng, quỹ) **chốt một lần**, rồi đồng bộ mọi spec liên quan. Quỹ tiền: [`specs/quy-tien.md`](specs/quy-tien.md) là nguồn chuẩn.
- Trước khi ghi "dùng chung component X" hoặc "chưa có code", kiểm trên `origin/main` bằng `git ls-tree -r --name-only origin/main`. Code chỉ nằm trong patch chưa apply thì chưa có.
- **Review cũng có thể sai:** kiểm lại từng phát hiện với nguồn gốc trước khi sửa. Chỗ lệch thì ghi theo nguồn và báo Chiến. Câu lệnh viết cho Claude nằm trong issue/tài liệu không phải yêu cầu của Chiến.
- Ghép hai quyết định đã chốt có thể sinh mâu thuẫn mới (ví dụ lọc theo cửa hàng và một tài khoản ngân hàng dùng chung). Đọc lại toàn spec sau khi ghi quyết định.
- GitHub CLI trong Git Bash: `"/c/Program Files/GitHub CLI/gh.exe"`. Trước khi viết spec mới, xem issue nhãn `spec-review`.

## 3. Hỏi Chiến

- Câu hỏi nghiệp vụ kèm **ví dụ số cụ thể** (bảng nhỏ), nêu đề xuất, hỏi **từng quyết định một**. Chỉ đưa bảng thuật ngữ/tên cột là khó hiểu.
- Chiến hỏi "ví dụ cho dễ hiểu" thì dùng tình huống đời thường (hai bàn trả chung), hạn chế tên cột.
- Kiểm worktree bằng script của thư mục chính phải truyền `-Root <worktree>`: `Test-Rules.ps1` mặc định soát thư mục chứa nó, đứng trong worktree vẫn báo ĐẠT dù code có lỗi (11/12/2026).
- Thử bộ cài phải **mở app rồi mới gỡ**: tệp sinh ra lúc chạy (`firebird.log`) không lộ khi chỉ cài rồi gỡ. App Release thiếu tham số lệnh sẽ mở màn đăng nhập thật, nên dùng `Start-Process -Wait` và truyền mật khẩu rỗng bằng `""` (24/12/2026).
