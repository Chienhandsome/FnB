using System;
using System.Collections.Generic;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Danh mục Nhân viên (DNHANVIEN, danh sách phẳng ảnh + tên, bỏ cây thư mục/phân cách),
    /// mở trong <see cref="CatalogHostDialog"/> cỡ gọn từ menu NHÂN SỰ &gt; Danh mục nhân viên
    /// và nút "Danh mục" cạnh ô chọn Nhân viên (docs/specs/danh-muc-hop-thoai/index.md Đợt 2).
    /// Dùng lại toàn bộ luật, quyền, thùng rác, lưu vết của <see cref="EmployeeService"/>.
    /// </summary>
    internal sealed class EmployeeCatalogView : SimpleCatalogView
    {
        private readonly EmployeeService _service;

        internal Func<EmployeeEditDialog, DialogResult> EditDialogOpenerForTest { get; set; }
        internal static Func<IWin32Window, CatalogHostDialog, DialogResult> HostDialogOpenerForTest { get; set; }

        public EmployeeCatalogView(UserSession session)
            : base(session)
        {
            _service = new EmployeeService(Session);
            InitializeCatalog();
        }

        protected override string CatalogKindName { get { return EmployeeText.Kind; } }
        protected override string NameColumnHeader { get { return "Tên nhân viên"; } }
        protected override bool CanView { get { return _service.CanView; } }
        protected override bool CanAdd { get { return _service.CanAdd; } }
        protected override bool CanEdit { get { return _service.CanEdit; } }
        protected override bool CanRemove { get { return _service.CanRemove; } }

        internal static CatalogHostDialog CreateHostDialog(UserSession session, IWin32Window owner = null)
        {
            return CreateHostDialogForView(
                new EmployeeCatalogView(session),
                EmployeeText.CatalogTitle,
                EmployeeText.CatalogSubtitle,
                owner);
        }

        internal static void ShowCatalogDialog(IWin32Window owner, UserSession session)
        {
            ShowCatalogDialogForView(owner, session, CreateHostDialog, HostDialogOpenerForTest);
        }

        protected override IList<SimpleCatalogItem> LoadActiveRows()
        {
            List<EmployeeRow> rows = _service.LoadAll();
            var items = new List<SimpleCatalogItem>(rows.Count);
            foreach (EmployeeRow row in rows)
                items.Add(new SimpleCatalogItem { Id = row.Id, Name = row.Name ?? "", ImageId = row.ImageId });
            return items;
        }

        protected override IList<LookupItem> LoadRecycledRows()
        {
            List<EmployeeRow> rows = _service.LoadRecycledEmployees();
            var items = new List<LookupItem>(rows.Count);
            foreach (EmployeeRow row in rows)
                items.Add(new LookupItem { Id = row.Id, Name = row.Name ?? "" });
            return items;
        }

        protected override string LoadDefaultId()
        {
            return _service.LoadDefaultId();
        }

        protected override void SaveDefaultId(string id)
        {
            _service.SaveDefaultId(id);
        }

        protected override void OpenEditDialog(string id, bool readOnly, Action<string> onSaved)
        {
            using (var dlg = new EmployeeEditDialog(Session, id, readOnly))
            {
                if (!readOnly && onSaved != null)
                    dlg.Saved += delegate { onSaved(dlg.SavedId); };
                if (EditDialogOpenerForTest != null)
                    EditDialogOpenerForTest(dlg);
                else
                    dlg.ShowDialog(FindForm());
            }
        }

        protected override string MoveToRecycle(string id)
        {
            EmployeeDeleteResult res = _service.MoveToRecycle(id);
            return res.Ok ? null : (res.ErrorMessage ?? "Không xóa được dữ liệu.");
        }

        protected override string RestoreFromRecycle(string id)
        {
            EmployeeDeleteResult res = _service.Restore(id);
            return res.Ok ? null : (res.ErrorMessage ?? "Không khôi phục được dữ liệu.");
        }

        protected override string DeletePermanently(string id)
        {
            EmployeeDeleteResult res = _service.Delete(id);
            return res.Ok ? null : (res.ErrorMessage ?? "Không xóa được dữ liệu.");
        }
    }
}
