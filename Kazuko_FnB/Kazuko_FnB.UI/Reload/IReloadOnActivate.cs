namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Màn mở dạng tab: được gọi khi người dùng quay lại tab để đọc lại CSDL
    /// (docs/specs/tu-nap-lai-tab.md). Phần đang nhập dở chưa lưu bị bỏ, không hỏi.
    /// </summary>
    internal interface IReloadOnActivate
    {
        void ReloadOnActivate();
    }
}
