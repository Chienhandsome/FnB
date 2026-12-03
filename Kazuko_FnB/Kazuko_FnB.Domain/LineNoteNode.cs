namespace Kazuko_FnB.Domain
{
    /// <summary>Một nút trong cây ghi chú pha chế sẵn (DGHICHUPHACHE, docs/specs/ghi-chu-dong-mon.md).</summary>
    public sealed class LineNoteNode
    {
        public string Id { get; set; }
        public string ParentId { get; set; }
        public string ParentDir { get; set; }
        public string SortOrder { get; set; }
        public string Name { get; set; }
    }

    /// <summary>Kết quả một thao tác quản trị danh mục ghi chú pha chế sẵn.</summary>
    public sealed class LineNoteOpResult
    {
        public bool Ok { get; set; }
        public string ErrorMessage { get; set; }
        public string SavedId { get; set; }
        public int DeletedCount { get; set; }

        public static LineNoteOpResult Fail(string message)
        {
            return new LineNoteOpResult { Ok = false, ErrorMessage = message };
        }
    }
}
