using System;
using System.Collections.Generic;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Danh mục Tài khoản ngân hàng (DTAIKHOANNGANHANG), mở trong <see cref="CatalogHostDialog"/> cỡ gọn từ menu
    /// QUỸ &gt; Danh mục tài khoản ngân hàng và nút "Danh mục" cạnh ô chọn Tài khoản ngân hàng (docs/specs/danh-muc-hop-thoai/index.md).
    /// Giữ toàn bộ quyền <see cref="VoucherRules.CanBankAccountCatalog"/>, chặn xóa khi đang tham chiếu, thùng rác và lưu vết.
    /// </summary>
    internal sealed class BankAccountCatalogView : SimpleCatalogView
    {
        private readonly BankAccountRepository _repo;

        internal Func<BankAccountEditDialog, DialogResult> EditDialogOpenerForTest { get; set; }
        internal static Func<IWin32Window, CatalogHostDialog, DialogResult> HostDialogOpenerForTest { get; set; }

        public BankAccountCatalogView(UserSession session)
            : base(session)
        {
            _repo = new BankAccountRepository(Session.DatabasePath);
            InitializeCatalog();
        }

        protected override string CatalogKindName { get { return VoucherConstants.BankKind; } }
        protected override string NameColumnHeader { get { return "Tên tài khoản"; } }
        protected override bool CanView { get { return VoucherRules.CanBankAccountCatalog(Session, RoleModes.View); } }
        protected override bool CanAdd { get { return VoucherRules.CanBankAccountCatalog(Session, RoleModes.Add); } }
        protected override bool CanEdit { get { return VoucherRules.CanBankAccountCatalog(Session, RoleModes.Edit); } }
        protected override bool CanRemove { get { return VoucherRules.CanBankAccountCatalog(Session, RoleModes.Remove); } }

        private string ActorId
        {
            get { return Session != null && !string.IsNullOrEmpty(Session.UserId) ? Session.UserId : (AppSession.UserId ?? "admin"); }
        }

        internal static CatalogHostDialog CreateHostDialog(UserSession session, IWin32Window owner = null)
        {
            return CreateHostDialogForView(
                new BankAccountCatalogView(session),
                VoucherConstants.BankCatalogTitle,
                VoucherConstants.BankCatalogSubtitle,
                owner);
        }

        internal static void ShowCatalogDialog(IWin32Window owner, UserSession session)
        {
            ShowCatalogDialogForView(owner, session, CreateHostDialog, HostDialogOpenerForTest);
        }

        protected override IList<SimpleCatalogItem> LoadActiveRows()
        {
            if (!CanView)
                return new List<SimpleCatalogItem>();
            List<BankAccountRow> rows = _repo.LoadAll();
            var items = new List<SimpleCatalogItem>(rows.Count);
            foreach (BankAccountRow row in rows)
                items.Add(new SimpleCatalogItem { Id = row.Id, Name = row.Name ?? "", ImageId = row.ImageId });
            return items;
        }

        protected override IList<LookupItem> LoadRecycledRows()
        {
            if (!CanView)
                return new List<LookupItem>();
            List<BankAccountRow> rows = _repo.LoadRecycledBankAccounts();
            var items = new List<LookupItem>(rows.Count);
            foreach (BankAccountRow row in rows)
                items.Add(new LookupItem { Id = row.Id, Name = row.Name ?? "" });
            return items;
        }

        protected override string LoadDefaultId()
        {
            return CanView ? _repo.LoadDefaultId() : null;
        }

        protected override void SaveDefaultId(string id)
        {
            if (CanEdit)
                _repo.SaveDefaultId(id);
        }

        protected override void OpenEditDialog(string id, bool readOnly, Action<string> onSaved)
        {
            using (var dlg = new BankAccountEditDialog(Session, id, readOnly))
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
            if (!CanRemove)
                return VoucherConstants.NoPermission;
            SimpleCatalogDeleteResult res = _repo.MoveBankAccountToRecycle(
                id,
                ActorId,
                name => AuditText.BankAccountRecycledEntries(Session.DatabasePath, Session, id, name));
            return res.Ok ? null : (res.ErrorMessage ?? "Không xóa được dữ liệu.");
        }

        protected override string RestoreFromRecycle(string id)
        {
            if (!CanRemove)
                return VoucherConstants.NoPermission;
            SimpleCatalogDeleteResult res = _repo.RestoreBankAccount(id, ActorId);
            return res.Ok ? null : (res.ErrorMessage ?? "Không khôi phục được dữ liệu.");
        }

        protected override string DeletePermanently(string id)
        {
            if (!CanRemove)
                return VoucherConstants.NoPermission;
            SimpleCatalogDeleteResult res = _repo.Delete(
                id,
                name => AuditText.BankAccountDeletedEntries(Session.DatabasePath, Session, id, name));
            return res.Ok ? null : (res.ErrorMessage ?? "Không xóa được dữ liệu.");
        }
    }
}
