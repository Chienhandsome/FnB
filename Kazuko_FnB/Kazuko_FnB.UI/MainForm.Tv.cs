namespace Kazuko_FnB.UI
{
    internal sealed partial class MainForm
    {
        /// <summary>Đóng tab theo khóa từ nút Thoát bên trong màn hình tab (vẫn đi qua IConfirmCloseView).</summary>
        internal void CloseTabByKey(string key)
        {
            CloseTab(key);
        }
    }
}
