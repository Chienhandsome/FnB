using Kazuko_FnB.UI;

namespace Kazuko_FnB.UI.Dialogs
{
    internal sealed partial class TemplateEditorView : IReloadOnActivate
    {
        void IReloadOnActivate.ReloadOnActivate()
        {
            LoadFromDatabase(); // bỏ phần sửa mẫu chưa lưu, theo spec
        }
    }
}
