namespace Kazuko_FnB.Infrastructure
{
    /// <summary>
    /// Thông tin sản phẩm và liên hệ hiện ở hộp "Đăng ký bản quyền" và "Thông tin phần mềm"
    /// (docs/specs/ban-quyen-thong-tin.md). Dòng liên hệ để trống thì không hiện.
    /// </summary>
    public static class ProductInfo
    {
        public const string Name = "KAZUKO F&B";
        public const string ReleaseDate = "03/12/2026";
        public const string Copyright = "(C) KAZUKO-2026";

        // Chưa có thông tin liên hệ chính thức; Chiến cung cấp thì điền vào đây.
        public static readonly string CompanyName = "";
        public static readonly string Website = "";
        public static readonly string Email = "";
        public static readonly string Facebook = "";
        public static readonly string Phone = "";
    }
}
