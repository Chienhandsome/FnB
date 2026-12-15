using System.Collections.Generic;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI
{
    internal sealed partial class BookingCalendarView
    {
        /// <summary>
        /// Ô lọc loại phòng: popup Thêm/Tải/Danh mục (docs/specs/danh-muc-loai-phong/). Danh sách là mọi loại đang dùng;
        /// chọn loại mới thêm thì lịch lọc theo loại đó (ValueChanged -> Reload).
        /// </summary>
        private void AttachTypeCatalogLink()
        {
            _cboType.CatalogLink = CatalogLinks.RoomTypes(null, LoadTypeLookupItems);
        }

        private IList<LookupItem> LoadTypeLookupItems()
        {
            return new RoomTypeRepository(_databasePath).LoadLookupItems();
        }
    }
}
