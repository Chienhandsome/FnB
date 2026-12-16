using System;
using System.Collections.Generic;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Lớp nền trung gian cho các hộp danh mục gọn có cây cha-con (PARENTID):
    /// dùng chung thuật toán xếp cây thụt cấp (<see cref="FlattenHierarchy{T}"/>),
    /// menu chuột phải "Thêm mục con" và helper mở hộp sửa lắng nghe sự kiện <see cref="ThemedDialog.Saved"/>.
    /// </summary>
    internal abstract class HierarchicalCatalogView : SimpleCatalogView
    {
        private ToolStripMenuItem _addChildMenuItem;

        internal ToolStripMenuItem AddChildMenuItemForTest { get { return _addChildMenuItem; } }

        protected HierarchicalCatalogView(UserSession session)
            : base(session)
        {
        }

        protected string ActorId
        {
            get { return Session != null && !string.IsNullOrEmpty(Session.UserId) ? Session.UserId : (AppSession.UserId ?? "admin"); }
        }

        protected override void BuildExtraContextMenuItems(ThemedContextMenu menu)
        {
            if (CanAdd)
                _addChildMenuItem = menu.AddItem("Thêm mục con", delegate { AddChild(); });
        }

        protected override void UpdateExtraContextMenuItems(ThemedContextMenu menu, bool hasSelectedRow)
        {
            if (_addChildMenuItem != null)
                _addChildMenuItem.Enabled = CanAdd && hasSelectedRow;
        }

        private void AddChild()
        {
            string parentId = SelectedId;
            if (!CanAdd || string.IsNullOrEmpty(parentId))
                return;
            OpenAddChildDialog(parentId, delegate(string savedId) { Reload(savedId); });
        }

        protected abstract void OpenAddChildDialog(string parentId, Action<string> onSaved);

        /// <summary>
        /// Mở hộp thêm/sửa nhóm có nút "Lưu" / "Lưu &amp; Mới": lắng nghe <see cref="ThemedDialog.Saved"/>
        /// để làm mới danh sách ngay khi lưu, kể cả khi người dùng đóng hộp bằng "Đóng" (trả Cancel).
        /// </summary>
        protected void ShowSaveAwareDialog<TDialog>(
            TDialog dlg,
            bool readOnly,
            Func<TDialog, string> getSavedId,
            Func<TDialog, DialogResult> testOpener,
            Action<string> onSaved)
            where TDialog : ThemedDialog
        {
            bool savedFired = false;
            if (!readOnly && onSaved != null)
            {
                dlg.Saved += delegate
                {
                    savedFired = true;
                    onSaved(getSavedId(dlg));
                };
            }
            DialogResult res = testOpener != null
                ? testOpener(dlg)
                : dlg.ShowDialog(FindForm());
            if (!readOnly && !savedFired && res == DialogResult.OK && onSaved != null)
                onSaved(getSavedId(dlg));
        }

        /// <summary>
        /// Xếp thứ tự cây cha rồi con (trong cùng cấp giữ nguyên thứ tự từ LoadAll);
        /// dòng có cha không còn dùng (rỗng, tự trỏ chính mình, đã xóa hoặc trong thùng rác) hiện ở cấp gốc (IndentLevel = 0).
        /// </summary>
        protected static List<SimpleCatalogItem> FlattenHierarchy<T>(
            IList<T> rows,
            Func<T, string> getId,
            Func<T, string> getParentId,
            Func<T, string> getName,
            Func<T, string> getImageId)
        {
            var result = new List<SimpleCatalogItem>(rows == null ? 0 : rows.Count);
            if (rows == null || rows.Count == 0)
                return result;

            var activeIds = new HashSet<string>(StringComparer.Ordinal);
            foreach (T r in rows)
            {
                string id = getId(r);
                if (!string.IsNullOrEmpty(id))
                    activeIds.Add(id);
            }

            var byParent = new Dictionary<string, List<T>>(StringComparer.Ordinal);
            foreach (T r in rows)
            {
                string id = getId(r);
                string parentId = getParentId(r);
                string key = string.IsNullOrEmpty(parentId)
                    || string.Equals(parentId, id, StringComparison.Ordinal)
                    || !activeIds.Contains(parentId)
                    ? ""
                    : parentId;
                List<T> list;
                if (!byParent.TryGetValue(key, out list))
                    byParent[key] = list = new List<T>();
                list.Add(r);
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            AppendChildren(result, "", byParent, seen, 0, getId, getName, getImageId);
            foreach (T r in rows)
            {
                string id = getId(r);
                if (!string.IsNullOrEmpty(id) && seen.Add(id))
                {
                    result.Add(new SimpleCatalogItem
                    {
                        Id = id,
                        Name = getName(r) ?? "",
                        ImageId = getImageId(r),
                        IndentLevel = 0
                    });
                }
            }
            return result;
        }

        private static void AppendChildren<T>(
            List<SimpleCatalogItem> result,
            string parentKey,
            Dictionary<string, List<T>> byParent,
            HashSet<string> seen,
            int depth,
            Func<T, string> getId,
            Func<T, string> getName,
            Func<T, string> getImageId)
        {
            List<T> kids;
            if (depth > 32 || !byParent.TryGetValue(parentKey, out kids))
                return;
            foreach (T m in kids)
            {
                string id = getId(m);
                if (string.IsNullOrEmpty(id) || !seen.Add(id))
                    continue;
                result.Add(new SimpleCatalogItem
                {
                    Id = id,
                    Name = getName(m) ?? "",
                    ImageId = getImageId(m),
                    IndentLevel = depth
                });
                AppendChildren(result, id, byParent, seen, depth + 1, getId, getName, getImageId);
            }
        }
    }
}
