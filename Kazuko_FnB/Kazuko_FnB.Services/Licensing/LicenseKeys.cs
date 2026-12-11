namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Khóa CÔNG KHAI để kiểm mã đăng ký. Lấy bằng lệnh "tao-khoa" của tools/license.
    /// Để trống thì app chưa chặn gì (chưa ai cấp được mã). Khóa riêng không bao giờ được đưa vào repo.
    /// </summary>
    public static class LicenseKeys
    {
        public static readonly string PublicKey =
            "RUNTMSAAAACmyHOMcF8D4zsPUXMGc3XZmmThyhxe3r+kUOTGJ4yVBf37cpnoF+9MOfy2PB89H3ogrzrGHE9r/Y2qCV6Z2Rp1";
    }
}
