using System;
using System.Collections.Generic;

namespace Kazuko_FnB.Domain
{
    /// <summary>Một máy con đã ghép với máy chủ (_MAYCON.FDB, bảng MC_MAYCON).</summary>
    public sealed class ClientMachine
    {
        public string Id { get; set; }

        /// <summary>Tên Windows của máy.</summary>
        public string MachineName { get; set; }

        /// <summary>Tên quán tự đặt, ví dụ "Quầy 2".</summary>
        public string DisplayName { get; set; }
        public DateTime PairedAt { get; set; }
        public DateTime? LastSeen { get; set; }
        public string Version { get; set; }
        public bool Removed { get; set; }
    }

    /// <summary>Những gì máy con cần biết về máy chủ, đọc trong một lần hỏi.</summary>
    public sealed class SharedShopState
    {
        public DateTime ServerNow { get; set; }

        /// <summary>Số phiên bản phần mềm ở máy chủ; rỗng khi máy chủ chưa ghi.</summary>
        public string ServerVersion { get; set; }

        /// <summary>Tên tệp dữ liệu quán đang dùng, ví dụ DATA.FDB.</summary>
        public string Database { get; set; }

        /// <summary>Máy chủ đang bảo trì (phục hồi, xóa dữ liệu, nâng cấp).</summary>
        public bool Paused { get; set; }

        /// <summary>null khi máy này không có trong danh sách.</summary>
        public ClientMachine Me { get; set; }

        /// <summary>Số máy đang dùng được ghép trước máy này.</summary>
        public int PairedBefore { get; set; }

        /// <summary>Bản sao key của máy chủ; rỗng khi máy chủ chưa ghi.</summary>
        public string License { get; set; }
    }

    /// <summary>Tên các dòng trong bảng MC_THIETLAP.</summary>
    public static class SharedSettingNames
    {
        public const string Version = "PHIENBAN";
        public const string Database = "CSDL";
        public const string Paused = "BAOTRI";
        public const string VietQr = "VIETQR";
        public const string License = "BANQUYEN";
    }
}
