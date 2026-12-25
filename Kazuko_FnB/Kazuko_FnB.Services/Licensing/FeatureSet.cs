using System.Collections.Generic;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Các phần của gói đọc MỘT lần ở đầu thao tác ghi tiền, kho, nợ: đổi gói giữa chừng không làm nửa hóa đơn theo gói cũ,
    /// nửa theo gói mới (docs/specs/ban-theo-goi/dot-3.md §2).
    /// </summary>
    public sealed class FeatureSet
    {
        private readonly HashSet<string> _granted; // null = đủ chức năng

        internal FeatureSet(HashSet<string> granted, bool packaged)
        {
            _granted = granted;
            IsPackaged = packaged;
        }

        /// <summary>Key có ghi gói (chữ GOI). Key cũ, dùng thử: false, mọi việc chạy y như trước khi bán theo gói.</summary>
        public bool IsPackaged { get; private set; }

        public bool Stock { get { return Has(FeaturePart.Kho); } }
        public bool Debt { get { return Has(FeaturePart.CongNo); } }
        public bool Promotion { get { return Has(FeaturePart.KhuyenMai); } }
        public bool PrepaidCard { get { return Has(FeaturePart.TheTraTruoc); } }
        public bool Points { get { return Has(FeaturePart.TichDiem); } }

        public static FeatureSet Current()
        {
            return LicenseGate.CurrentFeatures();
        }

        private bool Has(string part)
        {
            return _granted == null || _granted.Contains(part);
        }
    }
}
