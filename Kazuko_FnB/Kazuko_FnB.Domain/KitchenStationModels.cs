using System;

namespace Kazuko_FnB.Domain
{
    /// <summary>Chế độ nhận món của trạm chế biến (lưu ở cột TR_TRAM.HIENTHI, docs/specs/kds/nghiep-vu.md §1).</summary>
    public enum KitchenDisplayMode
    {
        Paper = 0,
        Screen = 1,
        PaperAndScreen = 2
    }

    /// <summary>
    /// Một trạm chế biến (bếp / quầy bar) lưu trong file phụ &lt;CSDL&gt;_TRAM.FDB (bảng TR_TRAM).
    /// Xem docs/specs/tram-che-bien/nghiep-vu.md §1–§2 và docs/specs/kds/nghiep-vu.md §1.
    /// </summary>
    public sealed class KitchenStation
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string PrinterName { get; set; }
        public int Copies { get; set; }
        public bool Active { get; set; }
        public int SortOrder { get; set; }
        public KitchenDisplayMode DisplayMode { get; set; }

        public KitchenStation()
        {
            Copies = 1;
            Active = true;
            DisplayMode = KitchenDisplayMode.Paper;
        }
    }

    /// <summary>
    /// Cấu hình trạm chế biến và thuế suất riêng gắn trực tiếp cho một nhóm mặt hàng (bảng TR_NHOM).
    /// StationId rỗng = không đưa vào trạm (kế thừa cha nếu có); TaxRate null = theo thuế chung (kế thừa cha nếu có).
    /// </summary>
    public sealed class ProductGroupStationSetting
    {
        public string GroupId { get; set; }
        public string StationId { get; set; }
        public decimal? TaxRate { get; set; }
    }
}
