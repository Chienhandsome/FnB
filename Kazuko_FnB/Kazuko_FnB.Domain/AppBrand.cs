namespace Kazuko_FnB.Domain
{
    /// <summary>Tên hiện cho khách ở mọi màn, trang web và bản in (docs/specs/theo-kivaro/giao-dien.md §6).</summary>
    public static class AppBrand
    {
#if TRASUA
        public const string Name = "Kivaro Trà Sữa";
        public const string ProductCode = "KIVARO-TRASUA";
        public const string FolderName = "Kivaro Tra Sua";
        public const string ObjectPrefix = "KivaroTraSua";
        public const int FirstPort = 8330;
        public const int LastPort = 8350;
        public const int PairingPort = 3066;
        public const bool IsMilkTea = true;
#else
        public const string Name = "Kivaro FnB";
        public const string ProductCode = "KIVARO-FNB";
        public const string FolderName = "Kivaro FnB";
        public const string ObjectPrefix = "KivaroFnB";
        public const int FirstPort = 8240;
        public const int LastPort = 8260;
        public const int PairingPort = 3065;
        public const bool IsMilkTea = false;
#endif
        public const string Slogan = "Chìa khóa vận hành, bứt phá doanh số";
        public const string InvoiceFooter = "Powered by KIVARO";
    }
}
