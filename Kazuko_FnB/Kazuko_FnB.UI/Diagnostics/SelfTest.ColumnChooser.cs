using System.Linq;
using System.Windows.Forms;
using Kazuko_FnB.UI.Dialogs;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>Selftest hộp "Chọn cột hiển thị" dùng chung (docs/specs/chon-cot-hien-thi.md).</summary>
    public static partial class SelfTest
    {
        private static DataGridView MakeChooserGrid(out Form host)
        {
            var g = new DataGridView { AllowUserToAddRows = false };
            foreach (string n in new[] { "A", "B", "C", "D", "E" })
                g.Columns.Add("c" + n, "Cột " + n);
            g.Columns.Add("cBtn", "");                 // cột không tiêu đề (nút bấm): không nằm trong hộp
            g.Columns["cD"].Visible = false;
            g.Columns["cE"].Visible = false;
            host = new Form();
            host.Controls.Add(g);
            host.Show();
            return g;
        }

        private static string ChooserOrder(DataGridView g)
        {
            return string.Join(",", g.Columns.Cast<DataGridViewColumn>()
                .Where(c => c.Visible).OrderBy(c => c.DisplayIndex).Select(c => c.Name));
        }

        private static void ColumnChooserTests()
        {
            Form host;
            DataGridView g = MakeChooserGrid(out host);
            try
            {
                // 1. Hai danh sách đúng: cột ẩn D,E (không có cột nút); cột hiện A,B,C,cBtn không có trong hộp.
                ColumnChooserDialog dlg = new ColumnChooserDialog(g);
                ShowDialogOffscreen(dlg);
                bool lists = dlg.ShownListForTest.Items.Count == 3 && dlg.HiddenListForTest.Items.Count == 2
                    && (string)dlg.HiddenListForTest.Items[0] == "Cột D";

                // 2. Thêm D vào hiện (cuối), chuyển D lên đầu, xóa B -> hiện: D,A,C. Hủy (đóng) không đổi lưới.
                dlg.MoveToShownForTest(0);
                dlg.ShiftForTest(3, -1);
                dlg.ShiftForTest(2, -1);
                dlg.ShiftForTest(1, -1);
                dlg.MoveToHiddenForTest(2);
                bool lstOk = string.Join(",", dlg.ShownListForTest.Items.Cast<string>()) == "Cột D,Cột A,Cột C";
                string beforeAccept = ChooserOrder(g);
                dlg.Close();
                bool cancelNoChange = beforeAccept == "cA,cB,cC,cBtn" && ChooserOrder(g) == beforeAccept;

                // 3. Chấp nhận áp ẩn/hiện và thứ tự; cột nút giữ vị trí.
                dlg = new ColumnChooserDialog(g);
                ShowDialogOffscreen(dlg);
                dlg.MoveToShownForTest(0);          // D
                dlg.ShiftForTest(3, -1);
                dlg.ShiftForTest(2, -1);
                dlg.ShiftForTest(1, -1);            // D lên đầu
                dlg.MoveToHiddenForTest(2);         // bỏ B
                dlg.AcceptForTest();
                string applied = ChooserOrder(g);
                bool acceptOk = g.Columns["cB"].Visible == false && g.Columns["cD"].Visible
                    && applied.StartsWith("cD,cA,cC") && applied.EndsWith("cBtn");

                // 4. Không cho bỏ hết cột.
                Msg.SilentForTest = true;
                dlg = new ColumnChooserDialog(g);
                ShowDialogOffscreen(dlg);
                while (dlg.ShownListForTest.Items.Count > 0)
                    dlg.MoveToHiddenForTest(0);
                dlg.AcceptForTest();
                bool lastGuard = g.Columns["cD"].Visible && g.Columns["cA"].Visible && g.Columns["cC"].Visible;
                dlg.Close();

                // 5. Khôi phục về trạng thái lúc mở lần đầu (A,B,C hiện; D,E ẩn).
                dlg = new ColumnChooserDialog(g);
                ShowDialogOffscreen(dlg);
                dlg.RestoreForTest();
                dlg.AcceptForTest();
                bool restored = ChooserOrder(g) == "cA,cB,cC,cBtn" && !g.Columns["cD"].Visible;

                // 6. Cột bị khóa (thiếu quyền) đang ẩn không xuất hiện trong hộp.
                ColumnChooserDialog.SetLockedColumns(g, new[] { "cE" });
                dlg = new ColumnChooserDialog(g);
                ShowDialogOffscreen(dlg);
                bool locked = dlg.HiddenListForTest.Items.Count == 1 && (string)dlg.HiddenListForTest.Items[0] == "Cột D";
                dlg.Close();
                ColumnChooserDialog.SetLockedColumns(g, null);

                Check("Chọn cột hiển thị: hai danh sách đúng, Hủy không đổi, Chấp nhận áp ẩn/hiện + thứ tự, chặn bỏ hết cột, Khôi phục, cột khóa",
                    lists && lstOk && cancelNoChange && acceptOk && lastGuard && restored && locked,
                    SingleLine("lists=" + lists + ", lst=" + lstOk + ", cancel=" + cancelNoChange + ", accept=" + acceptOk
                        + "(" + applied + "), guard=" + lastGuard + ", restore=" + restored + ", locked=" + locked));
            }
            finally
            {
                Msg.SilentForTest = true;
                host.Close();
            }
        }
    }
}
