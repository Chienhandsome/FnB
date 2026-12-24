namespace Kazuko_FnB.UI
{
    /// <summary>
    /// Cửa sổ có thao tác ghi dữ liệu chạy lâu (sao lưu, phục hồi, xóa, tính lại giá vốn, xuất hóa đơn điện tử):
    /// đang bận thì màn khóa chờ, không phủ lên và không cho thoát giữa chừng.
    /// </summary>
    internal interface IBusyForm
    {
        bool IsBusy { get; }
    }
}
