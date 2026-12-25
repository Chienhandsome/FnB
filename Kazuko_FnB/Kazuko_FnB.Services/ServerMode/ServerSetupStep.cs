namespace Kazuko_FnB.Services.ServerMode
{
    /// <summary>Mã thoát của tiến trình quyền quản trị: 0 = xong, số khác = bước bị hỏng (đã gỡ phần làm dở).</summary>
    public enum ServerSetupStep
    {
        Done = 0,
        Prepare = 20,
        CopyFiles = 21,
        CreateService = 22,
        Permissions = 23,
        StartService = 24,
        Password = 25,
        OpenData = 26,
        Firewall = 27,
        SaveSettings = 28,
        RemoveService = 30
    }

    public static class ServerSetupText
    {
        public static string Failed(ServerSetupStep step)
        {
            switch (step)
            {
                case ServerSetupStep.Prepare:
                    return "Chưa chuẩn bị được: thiếu tệp trong thư mục cài, hoặc các cổng 3055 đến 3064 đều đang bận.";
                case ServerSetupStep.CopyFiles:
                    return "Không chép được tệp dịch vụ vào Program Files.";
                case ServerSetupStep.CreateService:
                    return "Không tạo được dịch vụ Windows. Phần mềm diệt virus có thể đang chặn.";
                case ServerSetupStep.Permissions:
                    return "Không cấp được quyền vào thư mục dữ liệu cho dịch vụ.";
                case ServerSetupStep.StartService:
                    return "Dịch vụ dữ liệu không chạy lên được. Phần mềm diệt virus có thể đang chặn.";
                case ServerSetupStep.Password:
                    return "Không đặt được mật khẩu cho dịch vụ dữ liệu.";
                case ServerSetupStep.OpenData:
                    return "Dịch vụ không mở được dữ liệu. Có thể phần mềm khác đang mở tệp dữ liệu; hãy đóng rồi thử lại.";
                case ServerSetupStep.Firewall:
                    return "Không mở được tường lửa Windows cho máy con.";
                case ServerSetupStep.SaveSettings:
                    return "Không ghi được thiết lập máy chủ.";
                case ServerSetupStep.RemoveService:
                    return "Chưa gỡ hết được dịch vụ dữ liệu. Hãy khởi động lại máy rồi thử lại.";
                default:
                    return "Bước cài đặt dừng giữa chừng.";
            }
        }
    }
}
