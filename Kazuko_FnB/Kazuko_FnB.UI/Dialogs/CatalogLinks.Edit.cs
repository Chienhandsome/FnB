using System;
using System.Windows.Forms;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI.Dialogs
{
    /// <summary>
    /// Mở hộp sửa bản ghi đang chọn cho 23 danh mục trong <see cref="CatalogLinks"/>
    /// (docs/specs/icon-menu-o-nhap-nut-combo/nghiep-vu.md §3).
    /// 11 hộp nhận mã trực tiếp (Khu vực và Phòng/Bàn kiểm tồn tại trước khi mở);
    /// 12 hộp nhận bản ghi đọc theo mã qua repository/service sẵn có (Trạm chế biến đặt ở ProductGroupEditDialog).
    /// </summary>
    internal static partial class CatalogLinks
    {
        private static Action<IWin32Window, string> BindEdit(
            UserSession session,
            Action<IWin32Window, UserSession, string> opener)
        {
            return delegate(IWin32Window owner, string id) { opener(owner, ResolveSession(session), id); };
        }

        private static void ShowEditDialog(
            IWin32Window owner,
            UserSession session,
            string id,
            Func<UserSession, ThemedDialog> createDialog)
        {
            UserSession s = ResolveSession(session);
            if (s == null || string.IsNullOrEmpty(s.DatabasePath) || string.IsNullOrWhiteSpace(id))
                return;
            using (ThemedDialog dlg = createDialog(s))
                dlg.ShowDialog(owner);
        }

        private static void LoadAndEdit<TRow>(
            IWin32Window owner,
            UserSession session,
            string id,
            Func<UserSession, string, TRow> loadRow,
            Func<TRow, bool> isActive,
            string notFoundMessage,
            Func<UserSession, TRow, ThemedDialog> createDialog)
            where TRow : class
        {
            UserSession s = ResolveSession(session);
            if (s == null || string.IsNullOrEmpty(s.DatabasePath) || string.IsNullOrWhiteSpace(id))
                return;
            TRow row;
            try
            {
                row = loadRow(s, id);
            }
            catch (DataAccessException ex)
            {
                Msg.Error(owner, "Không tải được dữ liệu: " + UserError.Text(ex));
                return;
            }
            if (row == null || (isActive != null && !isActive(row)))
            {
                Msg.Warning(owner, notFoundMessage);
                return;
            }
            using (ThemedDialog dlg = createDialog(s, row))
                dlg.ShowDialog(owner);
        }

        // ------------------------------------------------------------------ 11 hộp sửa nhận mã

        private static void EditCustomer(IWin32Window owner, UserSession session, string id)
        {
            ShowEditDialog(owner, session, id, s => new CustomerEditDialog(s, id, null, false));
        }

        private static void EditEmployee(IWin32Window owner, UserSession session, string id)
        {
            ShowEditDialog(owner, session, id, s => new EmployeeEditDialog(s, id, false));
        }

        private static void EditSupplier(IWin32Window owner, UserSession session, string id)
        {
            ShowEditDialog(owner, session, id, s => new SupplierEditDialog(s, id, null, false));
        }

        private static void EditPrepaidCard(IWin32Window owner, UserSession session, string id)
        {
            ShowEditDialog(owner, session, id, s => new PrepaidCardEditDialog(s, id, null, false));
        }

        private static void EditStore(IWin32Window owner, UserSession session, string id)
        {
            ShowEditDialog(owner, session, id, s => new StoreEditDialog(s, id, false));
        }

        private static void EditArea(IWin32Window owner, UserSession session, string id)
        {
            LoadAndEdit(
                owner,
                session,
                id,
                (s, key) => new AreaRepository(s.DatabasePath).Load(key),
                r => r.Status == RecycleBin.ActiveStatus,
                RoomText.AreaGone,
                (s, r) => new AreaEditDialog(s, r.Id, null));
        }

        private static void EditRoom(IWin32Window owner, UserSession session, string id)
        {
            LoadAndEdit(
                owner,
                session,
                id,
                (s, key) => new RoomRepository(s.DatabasePath).LoadRoom(key),
                r => r.Status == RecycleBin.ActiveStatus,
                RoomText.RoomGone,
                (s, r) => new RoomEditDialog(s, r.Id, null, null));
        }

        private static void EditShift(IWin32Window owner, UserSession session, string id)
        {
            ShowEditDialog(owner, session, id, s => new ShiftEditDialog(s, id, false));
        }

        private static void EditBankAccount(IWin32Window owner, UserSession session, string id)
        {
            ShowEditDialog(owner, session, id, s => new BankAccountEditDialog(s, id, false));
        }

        private static void EditCashReason(IWin32Window owner, UserSession session, string id)
        {
            ShowEditDialog(owner, session, id, s => new CashReasonEditDialog(s, id, false));
        }

        private static void EditWarehouse(IWin32Window owner, UserSession session, string id)
        {
            ShowEditDialog(owner, session, id, s => new WarehouseEditDialog(s, id, false));
        }

        // ------------------------------------------------------------------ 12 hộp sửa nhận bản ghi

        private static void EditCustomerGroup(IWin32Window owner, UserSession session, string id)
        {
            LoadAndEdit(
                owner,
                session,
                id,
                (s, key) => new CustomerGroupRepository(s.DatabasePath).Load(key),
                r => r.Status == RecycleBin.ActiveStatus,
                "Nhóm khách hàng không còn tồn tại.",
                (s, r) => new CustomerGroupEditDialog(s, r, null, false));
        }

        internal static void EditProductGroup(IWin32Window owner, UserSession session, string id)
        {
            LoadAndEdit(
                owner,
                session,
                id,
                (s, key) => new ProductGroupRepository(s.DatabasePath).Load(key),
                r => r.Status == RecycleBin.ActiveStatus,
                "Nhóm mặt hàng không còn tồn tại.",
                (s, r) => new ProductGroupEditDialog(s, r, null));
        }

        private static void EditSupplierGroup(IWin32Window owner, UserSession session, string id)
        {
            LoadAndEdit(
                owner,
                session,
                id,
                (s, key) => new SupplierGroupService(s).LoadById(key),
                r => r.Status == RecycleBin.ActiveStatus,
                SupplierText.GroupNotFound,
                (s, r) => new SupplierGroupEditDialog(s, r, null, false));
        }

        private static void EditGiftVoucherGroup(IWin32Window owner, UserSession session, string id)
        {
            LoadAndEdit(
                owner,
                session,
                id,
                (s, key) => new GiftVoucherGroupService(s).LoadById(key),
                r => r.Status == RecycleBin.ActiveStatus,
                GiftVoucherText.GroupNotFound,
                (s, r) => new GiftVoucherGroupEditDialog(s, r, null, false));
        }

        private static void EditPrepaidCardGroup(IWin32Window owner, UserSession session, string id)
        {
            LoadAndEdit(
                owner,
                session,
                id,
                (s, key) => new PrepaidCardGroupService(s).LoadById(key),
                r => r.Status == RecycleBin.ActiveStatus,
                PrepaidCardText.GroupNotFound,
                (s, r) => new PrepaidCardGroupEditDialog(s, r, null, false));
        }

        private static void EditWifiGroup(IWin32Window owner, UserSession session, string id)
        {
            LoadAndEdit(
                owner,
                session,
                id,
                (s, key) => new WifiGroupService(s).LoadById(key),
                r => r.Status == RecycleBin.ActiveStatus,
                WifiPasswordText.GroupNotFound,
                (s, r) => new WifiGroupEditDialog(s, r, null, false));
        }

        private static void EditBookingMethod(IWin32Window owner, UserSession session, string id)
        {
            LoadAndEdit(
                owner,
                session,
                id,
                (s, key) => new BookingMethodRepository(s.DatabasePath).Load(key),
                r => r.Status == RecycleBin.ActiveStatus,
                BookingMethodRepository.Gone,
                (s, r) => new BookingMethodEditDialog(s, r, null));
        }

        private static void EditBookingPurpose(IWin32Window owner, UserSession session, string id)
        {
            LoadAndEdit(
                owner,
                session,
                id,
                (s, key) => new BookingPurposeRepository(s.DatabasePath).Load(key),
                null,
                BookingPurposeRepository.Gone,
                (s, r) => new BookingPurposeEditDialog(s, r));
        }

        private static void EditRoomType(IWin32Window owner, UserSession session, string id)
        {
            LoadAndEdit(
                owner,
                session,
                id,
                (s, key) => new RoomTypeRepository(s.DatabasePath).Load(key),
                null,
                RoomTypeRepository.Gone,
                (s, r) => new RoomTypeEditDialog(s, r, false));
        }

        private static void EditProductType(IWin32Window owner, UserSession session, string id)
        {
            LoadAndEdit(
                owner,
                session,
                id,
                (s, key) => new ProductTypeRepository(s.DatabasePath).Load(key),
                null,
                ProductTypeText.Gone,
                (s, r) => new ProductTypeEditDialog(s, r));
        }

        private static void EditUnit(IWin32Window owner, UserSession session, string id)
        {
            LoadAndEdit(
                owner,
                session,
                id,
                (s, key) => new UnitRepository(s.DatabasePath).Load(key),
                null,
                UnitText.Gone,
                (s, r) => new UnitEditDialog(s, r));
        }

        private static void EditRewardPenaltyReason(IWin32Window owner, UserSession session, string id)
        {
            LoadAndEdit(
                owner,
                session,
                id,
                (s, key) => new RewardPenaltyReasonRepository(s.DatabasePath).Load(key),
                null,
                RewardPenaltyReasonRepository.Gone,
                (s, r) => new RewardPenaltyReasonEditDialog(s, r));
        }

        private static void EditProvince(IWin32Window owner, UserSession session, string id)
        {
            LoadAndEdit(
                owner,
                session,
                id,
                (s, key) => new ProvinceRepository(s.DatabasePath).Load(key),
                null,
                ProvinceRepository.Gone,
                (s, r) => new ProvinceEditDialog(s, r));
        }
    }
}
