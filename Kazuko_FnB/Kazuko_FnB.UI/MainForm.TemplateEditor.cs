using System;
using System.Windows.Forms;
using Kazuko_FnB.Theme;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI
{
    internal sealed partial class MainForm
    {
        /// <summary>Mở (hoặc chuyển tới) tab "Sửa mẫu" cho một mẫu in; chỉ khi phiên đã mở khóa nhà phát triển.</summary>
        internal void OpenTemplateEditorTab(string templateId, string templateName)
        {
            if (!Services.DeveloperGate.IsUnlocked(_session))
            {
                Msg.Warning(this, "Cần mở khóa nhà phát triển ở tab Mẫu hóa đơn trước khi sửa mẫu.");
                return;
            }
            string key = "tpl:" + templateId;
            if (_tabs.Find(key) == null)
            {
                Dialogs.TemplateEditorView view;
                try
                {
                    view = new Dialogs.TemplateEditorView(_session, templateId, templateName);
                }
                catch (Exception ex)
                {
                    Msg.Error(this, "Không mở được trình thiết kế mẫu: " + UserError.Text(ex));
                    return;
                }
                view.Dock = DockStyle.Fill;
                view.Visible = false;
                view.ApplyTheme(ThemeManager.Current);
                _views[key] = view;
                _content.Controls.Add(view);
                _tabs.Add(key, templateName, false);
            }
            _tabs.Select(key);
        }
    }
}
