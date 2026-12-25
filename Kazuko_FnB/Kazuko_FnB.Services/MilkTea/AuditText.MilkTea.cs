using System.Globalization;

namespace Kazuko_FnB.Services
{
    /// <summary>Hằng tên chức năng và câu lưu vết cho khai báo Món trà sữa.</summary>
    public static partial class AuditText
    {
        public const string FuncMilkTea = "Món trà sữa";

        public static string MilkTeaProductSaved(bool isNew, string productName)
        {
            return Clip((isNew ? "Thêm mới món trà sữa: " : "Cập nhật món trà sữa: ") + (productName ?? "").Trim());
        }

        public static string MilkTeaProductDeleted(string productName)
        {
            return Clip("Xóa món trà sữa: " + (productName ?? "").Trim());
        }

        public static string MilkTeaProductMoved(string productName)
        {
            return Clip("Cập nhật thứ tự món trà sữa: " + (productName ?? "").Trim());
        }

        public static string MilkTeaConfigCopied(string sourceName, int targetCount)
        {
            return Clip(string.Format(
                CultureInfo.InvariantCulture,
                "Chép cách khai báo món trà sữa: {0} -> {1} món",
                (sourceName ?? "").Trim(),
                targetCount));
        }

        public static string MilkTeaOptionsSaved(int optionCount)
        {
            return Clip(string.Format(
                CultureInfo.InvariantCulture,
                "Cập nhật các mức đường, đá ({0} mức)",
                optionCount));
        }

        public static string MilkTeaToppingsSaved(int toppingCount)
        {
            return Clip(string.Format(
                CultureInfo.InvariantCulture,
                "Cập nhật danh sách topping ({0} mặt hàng)",
                toppingCount));
        }

        public static string MilkTeaLabelSettingSaved(string stationName, Domain.StationLabelSetting setting)
        {
            string mode = setting != null ? Domain.StationLabelSetting.OutputModeLabel(setting.OutputMode) : "Ra phiếu";
            string size = setting != null ? Domain.StationLabelSetting.LabelSizeLabel(setting.LabelSize) : "50 × 30 mm";
            string printer = setting != null ? (setting.LabelPrinterName ?? "").Trim() : "";
            string suffix = printer.Length > 0 ? (", " + printer) : "";
            return Clip("Cập nhật cấu hình tem ly trạm " + (stationName ?? "").Trim() + ": " + mode + " (" + size + suffix + ")");
        }

        public static string CupLabelReprinted(string itemName, int labelCount)
        {
            return Clip(string.Format(
                CultureInfo.InvariantCulture,
                "In lại tem: {0} ({1} tem)",
                (itemName ?? "").Trim(),
                labelCount));
        }
    }
}
