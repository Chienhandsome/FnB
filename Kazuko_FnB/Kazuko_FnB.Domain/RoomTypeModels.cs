namespace Kazuko_FnB.Domain
{
    /// <summary>Một loại phòng (DLOAIPHONG), docs/specs/danh-muc-loai-phong/nghiep-vu.md §1.</summary>
    public sealed class RoomTypeRow
    {
        /// <summary>Màu nền mặc định khi thêm mới: trắng (mapper_AfterFillData của app gốc).</summary>
        public const int DefaultBackArgb = unchecked((int)0xFFFFFFFF);

        /// <summary>Màu chữ mặc định khi thêm mới: đen.</summary>
        public const int DefaultForeArgb = unchecked((int)0xFF000000);

        public RoomTypeRow()
        {
            ForeArgb = DefaultForeArgb;
            BackArgb = DefaultBackArgb;
        }

        public string Id { get; set; }
        public string Name { get; set; }
        /// <summary>SIMAGEID (thư viện ảnh), có thể trống.</summary>
        public string ImageId { get; set; }
        /// <summary>MAUCHU, số nguyên ARGB.</summary>
        public int ForeArgb { get; set; }
        /// <summary>MAUNEN, số nguyên ARGB.</summary>
        public int BackArgb { get; set; }
        public string Note { get; set; }
    }
}
