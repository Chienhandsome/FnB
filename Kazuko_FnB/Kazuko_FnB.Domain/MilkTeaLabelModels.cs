using System;
using System.Collections.Generic;

namespace Kazuko_FnB.Domain
{
    /// <summary>Cách ra của một trạm chế biến trên bản trà sữa (TS_TRAM_TEM.CACHRA).</summary>
    public enum CupLabelOutputMode
    {
        /// <summary>Chỉ ra phiếu bếp như cũ (mặc định khi trạm chưa cấu hình tem).</summary>
        TicketOnly = 0,
        /// <summary>Chỉ ra tem ly cho món trà sữa (món khác và dòng hủy vẫn ra phiếu).</summary>
        LabelOnly = 1,
        /// <summary>Ra cả tem ly lẫn phiếu bếp.</summary>
        Both = 2
    }

    /// <summary>Khổ giấy tem ly (TS_TRAM_TEM.KHO).</summary>
    public enum CupLabelSize
    {
        Size50x30 = 0,
        Size40x30 = 1
    }

    /// <summary>Cài đặt in tem ly cho từng trạm chế biến (lưu ở bảng TS_TRAM_TEM trong tệp phụ _TRASUA.FDB).</summary>
    public sealed class StationLabelSetting
    {
        public string StationId { get; set; }
        public CupLabelOutputMode OutputMode { get; set; }
        public CupLabelSize LabelSize { get; set; }
        public string LabelPrinterName { get; set; }
        public bool ShowPrice { get; set; }

        public StationLabelSetting()
        {
            OutputMode = CupLabelOutputMode.TicketOnly;
            LabelSize = CupLabelSize.Size50x30;
            LabelPrinterName = "";
            ShowPrice = true;
        }

        public bool UsesLabel
        {
            get { return OutputMode == CupLabelOutputMode.LabelOnly || OutputMode == CupLabelOutputMode.Both; }
        }

        public bool UsesTicket
        {
            get { return OutputMode == CupLabelOutputMode.TicketOnly || OutputMode == CupLabelOutputMode.Both; }
        }

        public static StationLabelSetting CreateDefault(string stationId)
        {
            return new StationLabelSetting
            {
                StationId = (stationId ?? "").Trim(),
                OutputMode = CupLabelOutputMode.TicketOnly,
                LabelSize = CupLabelSize.Size50x30,
                LabelPrinterName = "",
                ShowPrice = true
            };
        }

        public static CupLabelOutputMode NormalizeOutputMode(int raw)
        {
            if (raw == (int)CupLabelOutputMode.LabelOnly)
                return CupLabelOutputMode.LabelOnly;
            if (raw == (int)CupLabelOutputMode.Both)
                return CupLabelOutputMode.Both;
            return CupLabelOutputMode.TicketOnly;
        }

        public static CupLabelSize NormalizeLabelSize(int raw)
        {
            return raw == (int)CupLabelSize.Size40x30
                ? CupLabelSize.Size40x30
                : CupLabelSize.Size50x30;
        }

        public static string OutputModeLabel(CupLabelOutputMode mode)
        {
            switch (mode)
            {
                case CupLabelOutputMode.LabelOnly: return "Ra tem";
                case CupLabelOutputMode.Both: return "Cả hai";
                default: return "Ra phiếu";
            }
        }

        public static string LabelSizeLabel(CupLabelSize size)
        {
            return size == CupLabelSize.Size40x30 ? "40 × 30 mm" : "50 × 30 mm";
        }
    }

    /// <summary>Dữ liệu đầy đủ để in một chiếc tem dán ly (đã định dạng sẵn chuỗi hiển thị).</summary>
    public sealed class CupLabelData
    {
        public string StationId { get; set; }
        public string StationName { get; set; }
        public CupLabelSize LabelSize { get; set; }
        public string LabelPrinterName { get; set; }
        public bool ShowPrice { get; set; }

        /// <summary>Dòng 1 trái: tên bàn (đơn bàn) hoặc "#027" (đơn tại quầy).</summary>
        public string HeaderLeft { get; set; }
        /// <summary>Số thứ tự ly i trong tổng N ly của lần gửi.</summary>
        public int Index { get; set; }
        /// <summary>Tổng số tem N của lần gửi.</summary>
        public int TotalCount { get; set; }
        /// <summary>Dòng 2: tên món gốc viết hoa + " (size)", hoặc tên mặt hàng nếu không tra được.</summary>
        public string ProductTitle { get; set; }
        /// <summary>Dòng 3: mức đường và đá trên một dòng (vd. "50% đường, Ít đá").</summary>
        public string OptionsLine { get; set; }
        /// <summary>Dòng 4: danh sách topping nối nhau bằng ", " (vd. "+ Trân châu x2, + Thạch dừa").</summary>
        public string ToppingsLine { get; set; }
        /// <summary>Dòng 5: ghi chú khách có tiền tố "Ghi chú: ", rỗng nếu không có.</summary>
        public string NoteLine { get; set; }
        public decimal UnitPrice { get; set; }
        /// <summary>Giá một ly dạng "48,000" (rỗng khi tắt hiện giá).</summary>
        public string PriceText { get; set; }
        public DateTime PrintedAt { get; set; }
        /// <summary>Ngày giờ in dạng dd/MM HH:mm.</summary>
        public string TimeText { get; set; }

        public string CounterText
        {
            get { return Index + "/" + Math.Max(1, TotalCount); }
        }
    }

    /// <summary>Kế hoạch ra tem và phần món vẫn cần ra phiếu giấy cho một batch trạm chế biến.</summary>
    public sealed class CupLabelBatchPlan
    {
        public string StationId { get; set; }
        public StationLabelSetting Setting { get; set; }
        public List<CupLabelData> Labels { get; set; }
        public List<KitchenPendingItem> PaperItems { get; set; }
        public List<KitchenPendingItem> LabeledItems { get; set; }

        public CupLabelBatchPlan()
        {
            Labels = new List<CupLabelData>();
            PaperItems = new List<KitchenPendingItem>();
            LabeledItems = new List<KitchenPendingItem>();
        }
    }

    /// <summary>Kế hoạch ra tem của cả lần gửi bếp (đánh số i/N liên tục trên mọi trạm ra tem).</summary>
    public sealed class CupLabelPlan
    {
        public int TotalLabels { get; set; }
        public List<CupLabelBatchPlan> Batches { get; set; }
        public Dictionary<string, CupLabelBatchPlan> ByStationId { get; set; }

        public CupLabelPlan()
        {
            Batches = new List<CupLabelBatchPlan>();
            ByStationId = new Dictionary<string, CupLabelBatchPlan>(StringComparer.Ordinal);
        }
    }
}
