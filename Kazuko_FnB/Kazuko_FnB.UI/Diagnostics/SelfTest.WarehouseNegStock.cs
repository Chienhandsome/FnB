namespace Kazuko_FnB.UI.Diagnostics
{
    public static partial class SelfTest
    {
        /// <summary>
        /// Bật/tắt "Cho phép âm kho" của một kho thử (DKHOHANG.CHOPHEPAMKHO = 30/0).
        /// Từ am-kho-theo-kho (14/12) app chỉ đọc cờ của từng kho, không đọc SCONFIG.ChoPhepAmKho nữa.
        /// </summary>
        private static void SetWarehouseNegStock(string db, string warehouseId, bool allow)
        {
            BookingExec(db, "UPDATE DKHOHANG SET CHOPHEPAMKHO = @V WHERE ID = @I", "@V", allow ? 30 : 0, "@I", warehouseId);
        }
    }
}
