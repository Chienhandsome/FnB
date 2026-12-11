using System;

namespace Kazuko_FnB.Domain
{
    /// <summary>Nội dung đã được ký trong mã đăng ký (docs/specs/kich-hoat-ban-quyen/nghiep-vu.md §1).</summary>
    public sealed class LicenseInfo
    {
        public string MachineCode { get; set; }
        public string Name { get; set; }
        public string Unit { get; set; }
        public DateTime IssueDate { get; set; }
        public DateTime WarrantyEnd { get; set; }
    }

    public enum LicenseStatus
    {
        Valid,
        Invalid,
        OtherMachine,
        SaveFailed
    }
}
