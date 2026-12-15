using System.Collections.Generic;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>Thùng rác nhân viên trên <see cref="EmployeeService"/> (docs/specs/thung-rac-danh-muc.md §3).</summary>
    public sealed partial class EmployeeService
    {
        public List<EmployeeRow> LoadRecycledEmployees()
        {
            if (!CanView)
                return new List<EmployeeRow>();
            return _repo.LoadRecycledEmployees();
        }

        public EmployeeDeleteResult MoveToRecycle(string id)
        {
            if (string.IsNullOrEmpty(id))
                return EmployeeDeleteResult.Fail(EmployeeText.NotFound);
            if (!CanRemove)
                return EmployeeDeleteResult.Fail(EmployeeText.NoPermission);
            return _repo.MoveEmployeeToRecycle(
                id,
                _session.UserId,
                name => _activityLogger.PrepareEntries(new[]
                {
                    new ActivityLogRequest
                    {
                        FunctionName = EmployeeText.FunctionName,
                        Kind = ActivityKind.Khac,
                        BillId = id,
                        TableName = Clip(name),
                        Note = Clip("Chuyển nhân viên vào thùng rác: " + (name ?? "")),
                        Account = ResolveAccount(),
                        UserId = _session.UserId ?? ""
                    }
                }));
        }

        public EmployeeDeleteResult Restore(string id)
        {
            if (string.IsNullOrEmpty(id))
                return EmployeeDeleteResult.Fail("Không có nhân viên để khôi phục.");
            if (!CanRemove)
                return EmployeeDeleteResult.Fail(EmployeeText.NoPermission);
            return _repo.RestoreEmployee(id, _session.UserId);
        }
    }
}
