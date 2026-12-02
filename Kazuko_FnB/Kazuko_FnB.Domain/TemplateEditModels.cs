namespace Kazuko_FnB.Domain
{
    /// <summary>Một mẫu in đọc để sửa trong trình thiết kế (docs/specs/mau-hoa-don.md §8): ID, tên và nội dung TEMPLATE.</summary>
    public sealed class TemplateEditRecord
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public byte[] Content { get; set; }
    }
}
