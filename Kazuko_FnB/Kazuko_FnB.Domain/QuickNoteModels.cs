using System;

namespace Kazuko_FnB.Domain
{
    /// <summary>Một bản ghi ghi chú nhanh của người dùng trong bảng SQUICKNOTE.</summary>
    public sealed class QuickNoteRecord
    {
        public string Id { get; set; }
        public byte[] NoteData { get; set; }
        public DateTime? TimeCreated { get; set; }
        public DateTime? TimeModified { get; set; }
        public string UserCreatedId { get; set; }
        public string UserModifiedId { get; set; }
    }

    /// <summary>Hằng số nghiệp vụ cho chức năng Ghi chú nhanh (docs/specs/ghi-chu-nhanh.md).</summary>
    public static class QuickNoteConstants
    {
        public const string ToolbarMenuId = "tb.note";
        public const string PreviewScreenId = "preview.quicknote";
        public const int ActiveStatus = 30;
        public const string DefaultFontName = "Segoe UI";
        public const float DefaultFontSize = 9f;
        public const string DeleteConfirmMessage = "Bạn có chắc muốn xóa ghi chú không?";
        public const string HorizontalRule = "----------------------------------------";
    }
}
