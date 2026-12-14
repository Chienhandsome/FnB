using System;
using System.Windows.Forms;

namespace Kazuko_FnB.UI.Dialogs
{
    internal sealed partial class ConfigDialog
    {
        private ConfigTemplatePage _templatePage;

        internal ConfigTemplatePage TemplatePageForTest { get { return _templatePage; } }

        /// <summary>Mẫu người dùng bấm Sửa mẫu: hộp đóng lại và cửa sổ chính mở tab trình thiết kế (null nếu không có).</summary>
        internal string TemplateToEditId { get; private set; }
        internal string TemplateToEditName { get; private set; }

        /// <summary>Trang "Mẫu hóa đơn": khóa mật khẩu, rồi cây thư mục + danh sách mẫu (chỉ xem). Xem docs/specs/mau-hoa-don.md.</summary>
        private void BuildTemplatesPage()
        {
            _building = true;
            _flow.SuspendLayout();
            _flow.AutoScroll = false;
            try
            {
                HideCachedRows();
                ClearTransientPages();
                float s = PageScale;
                int full = _pageWidth - (int)(8 * s);
                int h = Math.Max((int)(300 * s), _flow.ClientSize.Height - (int)(8 * s));
                _templatePage = new ConfigTemplatePage(_session, full, h) { Margin = new Padding(0) };
                _templatePage.EditRequested += delegate(string id, string name)
                {
                    TemplateToEditId = id;
                    TemplateToEditName = name;
                    DialogResult = DialogResult.OK;
                    Close();
                };
                if (_touchScale > 1f)
                    _templatePage.HideEditButton();
                _flow.Controls.Add(_templatePage);
                ThemeApplier.Apply(_templatePage, Theme.ThemeManager.Current, Theme.ThemeManager.Current.Surface);
            }
            finally
            {
                _flow.AutoScroll = true;
                _flow.ResumeLayout(true);
                _building = false;
            }
        }
    }
}
