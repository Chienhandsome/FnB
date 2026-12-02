namespace Kazuko_FnB.Domain
{
    /// <summary>Một nút trong cây ghi chú pha chế sẵn (DGHICHUPHACHE, docs/specs/ghi-chu-dong-mon.md).</summary>
    public sealed class LineNoteNode
    {
        public string Id { get; set; }
        public string ParentId { get; set; }
        public string Name { get; set; }
    }
}
