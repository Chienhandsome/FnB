using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Infrastructure;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Thanh công cụ tùy chỉnh (docs/specs/thanh-cong-cu.md): phần người dùng chọn + Ghi chú, Báo cáo, Thoát, Tùy chỉnh
    /// (Báo cáo cố định theo docs/specs/tab-bao-cao).
    /// Bộ mặc định là các nút do <see cref="MainMenuBuilder"/> dựng.
    /// </summary>
    internal sealed class ToolbarLayout
    {
        public const string CustomizeId = "tb.customize";
        private const string NoteId = "tb.note";
        private const string ExitId = "tb.exit";
        private const string ReportId = ReportBrowserView.MenuId;

        private readonly MenuModel _model;
        private readonly UserSession _session;
        private IconToolbar _toolbar;
        private EventHandler<MenuNode> _onClick;
        private readonly List<MenuNode> _defaults = new List<MenuNode>();
        // ID → nút: nút mặc định (giữ nhãn rút gọn) ưu tiên, còn lại lấy từ mục cuối của thanh menu.
        private readonly Dictionary<string, MenuNode> _known = new Dictionary<string, MenuNode>(StringComparer.Ordinal);

        public ToolbarLayout(MenuModel model, UserSession session)
        {
            _model = model;
            _session = session;
            foreach (MenuNode n in model.Toolbar)
            {
                if (IsFixed(n))
                    continue;
                _defaults.Add(n);
                if (!n.IsSeparator)
                    _known[n.Id] = n;
            }
            Trim(_defaults);
            foreach (MenuNode root in model.Roots)
            {
                if (root.IsLeaf)
                    _known[root.Id] = root;
                else
                    Index(root);
            }
        }

        /// <summary>Đổ nút lên thanh và xử lý bấm (kể cả nút "Tùy chỉnh").</summary>
        public void Attach(IconToolbar toolbar, Form owner, Action<MenuNode> open)
        {
            toolbar.SetItems(Compose());
            _toolbar = toolbar;
            _onClick = delegate (object s, MenuNode n)
            {
                if (n.Id != CustomizeId)
                    open(n);
                else if (Customize(owner))
                    toolbar.SetItems(Compose());
            };
            toolbar.ItemClicked += _onClick;
        }

        /// <summary>Gỡ khỏi thanh trước khi gắn bộ nút dựng lại (đổi gói khi app đang mở).</summary>
        public void Detach()
        {
            if (_toolbar != null)
                _toolbar.ItemClicked -= _onClick;
            _toolbar = null;
        }

        /// <summary>Toàn bộ nút để vẽ lên thanh.</summary>
        public List<MenuNode> Compose()
        {
            List<MenuNode> items = Current();
            if (items.Count > 0)
                items.Add(Separator());
            foreach (MenuNode n in _model.Toolbar)
                if (IsFixed(n))
                    items.Add(n);
            items.Add(new MenuNode { Id = CustomizeId, Title = "Tùy chỉnh", FullTitle = "Tùy chỉnh thanh công cụ" });
            return items;
        }

        /// <summary>Mở hộp tùy chỉnh; true khi đã lưu (cần vẽ lại thanh).</summary>
        public bool Customize(Form owner)
        {
            using (var dlg = new ToolbarCustomizeDialog(_model.Roots, Current(), _defaults))
            {
                if (dlg.ShowDialog(owner) != DialogResult.OK)
                    return false;
                var keys = new List<string>();
                foreach (MenuNode n in dlg.Result)
                {
                    keys.Add(n.IsSeparator ? ToolbarSettings.Separator : n.Id);
                    if (!n.IsSeparator && !_known.ContainsKey(n.Id))
                        _known[n.Id] = n;
                }
                KeepKeysOutOfPlan(keys);
                try
                {
                    ToolbarSettings.Save(_session.DatabasePath, _session.UserId, keys);
                }
                catch (IOException ex)
                {
                    Msg.Error(owner, "Không lưu được thanh công cụ: " + UserError.Text(ex));
                    return false;
                }
                catch (UnauthorizedAccessException ex)
                {
                    Msg.Error(owner, "Không lưu được thanh công cụ: " + UserError.Text(ex));
                    return false;
                }
                return true;
            }
        }

        /// <summary>
        /// Nút đã ghim thuộc phần chưa có trong gói không hiện ở hộp tùy chỉnh, nên trả lại vào danh sách lưu
        /// (sau nút đứng trước nó) để nâng gói là hiện lại.
        /// </summary>
        private void KeepKeysOutOfPlan(List<string> keys)
        {
            List<string> saved = ToolbarSettings.Load(_session.DatabasePath, _session.UserId);
            if (saved == null)
                return;
            string previous = null;
            foreach (string key in saved)
            {
                if (key == ToolbarSettings.Separator)
                    continue;
                if (!FeatureMap.AllowsMenu(key) && !keys.Contains(key))
                {
                    int at = previous == null ? -1 : keys.IndexOf(previous);
                    keys.Insert(previous == null ? 0 : at < 0 ? keys.Count : at + 1, key);
                }
                previous = key;
            }
        }

        private List<MenuNode> Current()
        {
            List<string> saved = ToolbarSettings.Load(_session.DatabasePath, _session.UserId);
            if (saved == null)
                return new List<MenuNode>(_defaults);
            var items = new List<MenuNode>();
            foreach (string key in saved)
            {
                MenuNode n;
                if (key == ToolbarSettings.Separator)
                    items.Add(Separator());
                else if (_known.TryGetValue(key, out n)) // mất quyền / mục không còn: bỏ qua, file giữ nguyên
                    items.Add(n);
            }
            Trim(items);
            return items;
        }

        private void Index(MenuNode node)
        {
            foreach (MenuNode c in node.Children)
            {
                if (c.IsSeparator)
                    continue;
                if (!c.IsLeaf)
                    Index(c);
                else if (!string.IsNullOrEmpty(c.Id) && !_known.ContainsKey(c.Id))
                    _known[c.Id] = c;
            }
        }

        /// <summary>Nút cố định sát mép phải, không đổi được qua Tùy chỉnh.</summary>
        private static bool IsFixed(MenuNode n)
        {
            return n.Id == NoteId || n.Id == ReportId || n.Id == ExitId;
        }

        internal static MenuNode Separator()
        {
            return new MenuNode { Id = "tb.sep.user", Title = "", IsSeparator = true };
        }

        /// <summary>Bỏ vạch ngăn ở đầu, cuối và liền nhau.</summary>
        internal static void Trim(List<MenuNode> items)
        {
            for (int i = items.Count - 1; i >= 0; i--)
                if (items[i].IsSeparator && (i == 0 || i == items.Count - 1 || items[i - 1].IsSeparator))
                    items.RemoveAt(i);
        }
    }
}
