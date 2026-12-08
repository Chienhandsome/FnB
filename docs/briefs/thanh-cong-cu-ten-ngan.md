# Brief: Tên ngắn và nút nhỏ hơn trên thanh công cụ

- 08/12/2026, base `d4ac3f9`.
- Đã làm: bảng nhãn ngắn `Kazuko_FnB.UI/Shell/ToolbarShortTitles.cs` (mọi mục menu lá trong SMENU bản dev + Danh sách HĐĐT), áp cho cả nút thêm qua Tùy chỉnh (`IconToolbar.SetItems` gán `Label`); tooltip hiện tên đầy đủ khi nhãn khác. Nút nhỏ hơn: cao 92 → 84, rộng tối đa 128 → 112, icon 28 → 25 px (× DPI). Spec `thanh-cong-cu.md` mục Nhãn cập nhật.
- Đã kiểm: build ĐẠT, Test-Rules ĐẠT, chụp `--render-main` 1920×1000 trên bản copy DB.
- Chưa kiểm: thanh công cụ của user đã tùy chỉnh (AppFood, Từ xa, HĐĐT) trên máy thật; DPI 125/150%. Không chạy selftest.
