using System.Collections.Generic;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI.Dialogs
{
    internal sealed partial class RepairNoticeEditDialog
    {
        private void AttachCatalogLinks()
        {
            _room.CatalogLink = CatalogLinks.Rooms(_session, LoadRoomLookupItems);
            _employee.CatalogLink = CatalogLinks.Employees(_session, LoadEmployeeLookupItems);
            _roomType.CatalogLink = CatalogLinks.RoomTypes(_session, LoadRoomTypeLookupItems);
        }

        private IList<LookupItem> LoadRoomLookupItems()
        {
            _rooms = _service.LoadActiveRooms();
            var items = new List<LookupItem>(_rooms.Count);
            foreach (RepairRoomLookup r in _rooms)
                items.Add(new LookupItem { Id = r.Id, Name = r.Name });
            return items;
        }

        private IList<LookupItem> LoadRoomTypeLookupItems()
        {
            var roomTypes = new List<LookupItem> { new LookupItem { Id = null, Name = "(Không chọn)" } };
            roomTypes.AddRange(_service.LoadActiveRoomTypes());
            return roomTypes;
        }

        private IList<LookupItem> LoadEmployeeLookupItems()
        {
            var employees = new List<LookupItem> { new LookupItem { Id = null, Name = "(Không chọn)" } };
            employees.AddRange(_service.LoadActiveEmployees());
            return employees;
        }
    }
}
