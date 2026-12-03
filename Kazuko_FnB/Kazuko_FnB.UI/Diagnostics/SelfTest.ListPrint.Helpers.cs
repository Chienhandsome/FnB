using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using FastReport;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.UI.Printing;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Helper dựng/dọn dữ liệu mẫu, ghi nhận bản in FastReport đã Prepare và tra cứu ô chữ cho <c>SelfTest.ListPrint.cs</c>.
    /// </summary>
    public static partial class SelfTest
    {
        private sealed class ListPrintFixture
        {
            public string GroupId;
            public string UnitId;
            public string ProdAId;
            public string ProdBId;
            public string ProdCId;
        }

        private sealed class ListPrintCapture : IPrintOutputHandler
        {
            public int PreviewCount;
            public string LastPreviewTitle;
            public int LastPageCount;
            public List<KeyValuePair<string, string>> LastTexts = new List<KeyValuePair<string, string>>();
            public Dictionary<string, HorzAlign> LastAligns = new Dictionary<string, HorzAlign>(StringComparer.Ordinal);
            public float LastTitleBandWidth;
            public float LastHeaderWidthSum;
            public List<string> Errors = new List<string>();
            public List<string> Infos = new List<string>();

            public void ShowPreview(IWin32Window owner, Report preparedReport, PrintTemplateRecord template, string title)
            {
                PreviewCount++;
                LastPreviewTitle = title;
                LastPageCount = preparedReport != null && preparedReport.PreparedPages != null
                    ? preparedReport.PreparedPages.Count
                    : 0;
                LastTexts = FastReportEngine.ExtractPreparedPageTexts(preparedReport);
                LastAligns.Clear();
                LastTitleBandWidth = 0f;
                LastHeaderWidthSum = 0f;
                if (preparedReport != null && preparedReport.PreparedPages != null && preparedReport.PreparedPages.Count > 0)
                {
                    ReportPage page0 = preparedReport.PreparedPages.GetPage(0);
                    if (page0 != null)
                    {
                        var summedHdrs = new HashSet<string>(StringComparer.Ordinal);
                        foreach (Base obj in page0.AllObjects)
                        {
                            var titleBand = obj as ReportTitleBand;
                            if (titleBand != null && LastTitleBandWidth <= 0f)
                                LastTitleBandWidth = titleBand.Width;
                            var txt = obj as TextObject;
                            if (txt != null && !string.IsNullOrEmpty(txt.Name))
                            {
                                if (!LastAligns.ContainsKey(txt.Name))
                                    LastAligns[txt.Name] = txt.HorzAlign;
                                if (txt.Name.StartsWith("ListHdr_", StringComparison.Ordinal) && summedHdrs.Add(txt.Name))
                                    LastHeaderWidthSum += txt.Width;
                            }
                        }
                    }
                }
            }

            public void PrintToPrinter(Report preparedReport, PrintTemplateRecord template, string printerName) { }
            public string PromptSaveFile(IWin32Window owner, PrintActionKind exportKind, string defaultFileName) { return null; }
            public void ExportExcel(Report preparedReport, PrintTemplateRecord template, string filePath) { }
            public void ExportPdf(Report preparedReport, PrintTemplateRecord template, string filePath) { }
            public bool ConfirmOpenFile(IWin32Window owner, string filePath) { return false; }
            public void OpenFile(string filePath) { }
            public void ShowError(IWin32Window owner, string message) { Errors.Add(SingleLine(message)); }
            public void ShowInfo(IWin32Window owner, string message) { Infos.Add(SingleLine(message)); }
        }

        private static ListPrintFixture CreateListPrintFixture(string db)
        {
            var fx = new ListPrintFixture
            {
                GroupId = DbHelper.NewId(),
                UnitId = DbHelper.NewId(),
                ProdAId = DbHelper.NewId(),
                ProdBId = DbHelper.NewId(),
                ProdCId = DbHelper.NewId()
            };
            BookingExec(db,
                "INSERT INTO \"DNHOMMATHANG\" (\"ID\", \"NAME\", \"CODE\", \"STATUS\", \"USERCREATEDID\") VALUES (@id, @n, @c, 30, 'selftest')",
                "@id", fx.GroupId, "@n", "NHÓM INDS", "@c", "IDSGRP");
            BookingExec(db,
                "INSERT INTO \"DDONVITINH\" (\"ID\", \"NAME\", \"STATUS\", \"USERCREATEDID\") VALUES (@id, @n, 30, 'selftest')",
                "@id", fx.UnitId, "@n", "LyIDS");
            BookingExec(db,
                "INSERT INTO \"DMATHANG\" (\"ID\", \"CODE\", \"NAME\", \"DNHOMMATHANGID\", \"DDONVITINHID\", \"GIABAN\", \"GIANHAP\", \"TAMKHOA\", \"STATUS\", \"USERCREATEDID\") " +
                "VALUES (@id, @c, @n, @g, @u, @p, @b, @lk, 30, 'selftest')",
                "@id", fx.ProdAId, "@c", "IDS-A", "@n", "IDS Cà phê [x] & < > \" '", "@g", fx.GroupId, "@u", fx.UnitId, "@p", 25000m, "@b", 777777m, "@lk", 30);
            BookingExec(db,
                "INSERT INTO \"DMATHANG\" (\"ID\", \"CODE\", \"NAME\", \"DNHOMMATHANGID\", \"DDONVITINHID\", \"GIABAN\", \"GIANHAP\", \"TAMKHOA\", \"STATUS\", \"USERCREATEDID\") " +
                "VALUES (@id, @c, @n, @g, @u, @p, @b, @lk, 30, 'selftest')",
                "@id", fx.ProdBId, "@c", "IDS-B", "@n", "IDS Trà đào", "@g", fx.GroupId, "@u", fx.UnitId, "@p", 1250.5m, "@b", 888888m, "@lk", 0);
            BookingExec(db,
                "INSERT INTO \"DMATHANG\" (\"ID\", \"CODE\", \"NAME\", \"DNHOMMATHANGID\", \"DDONVITINHID\", \"GIABAN\", \"GIANHAP\", \"TAMKHOA\", \"STATUS\", \"USERCREATEDID\") " +
                "VALUES (@id, @c, @n, @g, @u, @p, @b, @lk, 30, 'selftest')",
                "@id", fx.ProdCId, "@c", "IDS-C", "@n", "IDS Bánh flan", "@g", fx.GroupId, "@u", fx.UnitId, "@p", 15000m, "@b", 999999m, "@lk", 0);
            return fx;
        }

        private static void CleanupListPrintFixture(string db, ListPrintFixture fx)
        {
            if (fx == null)
                return;
            try { BookingExec(db, "DELETE FROM \"DMATHANG\" WHERE \"ID\" IN (@a, @b, @c)", "@a", fx.ProdAId, "@b", fx.ProdBId, "@c", fx.ProdCId); } catch { }
            try { BookingExec(db, "DELETE FROM \"DNHOMMATHANG\" WHERE \"ID\" = @id", "@id", fx.GroupId); } catch { }
            try { BookingExec(db, "DELETE FROM \"DDONVITINH\" WHERE \"ID\" = @id", "@id", fx.UnitId); } catch { }
        }

        private static DialogResult DriveListPrintDialogOffscreen(ListPrintConfigDialog dlg, Action<ListPrintConfigDialog> action)
        {
            dlg.StartPosition = FormStartPosition.Manual;
            dlg.ShowInTaskbar = false;
            dlg.Location = new Point(-20000, -20000);
            dlg.Show();
            Application.DoEvents();
            try
            {
                if (action != null)
                    action(dlg);
                Application.DoEvents();
                return dlg.DialogResult;
            }
            finally
            {
                if (!dlg.IsDisposed && dlg.Visible)
                    dlg.Close();
            }
        }

        private static ToolStripMenuItem FindMenuItemByText(ContextMenuStrip menu, string text)
        {
            if (menu == null)
                return null;
            for (int i = 0; i < menu.Items.Count; i++)
            {
                var mi = menu.Items[i] as ToolStripMenuItem;
                if (mi != null && string.Equals(mi.Text, text, StringComparison.Ordinal))
                    return mi;
            }
            return null;
        }

        private static ToolStripMenuItem FindSubMenuItemByText(ToolStripMenuItem parent, string text)
        {
            for (int i = 0; i < parent.DropDownItems.Count; i++)
            {
                var mi = parent.DropDownItems[i] as ToolStripMenuItem;
                if (mi != null && string.Equals(mi.Text, text, StringComparison.Ordinal))
                    return mi;
            }
            return null;
        }

        private static bool HasListHeaderText(List<KeyValuePair<string, string>> texts, string expected)
        {
            for (int i = 0; i < texts.Count; i++)
            {
                if (texts[i].Key.StartsWith("ListHdr_", StringComparison.Ordinal)
                    && string.Equals(texts[i].Value, expected, StringComparison.Ordinal))
                {
                    return true;
                }
            }
            return false;
        }

        private static bool HasListCellText(List<KeyValuePair<string, string>> texts, string expected)
        {
            for (int i = 0; i < texts.Count; i++)
            {
                if (texts[i].Key.StartsWith("ListCell_", StringComparison.Ordinal)
                    && string.Equals(texts[i].Value, expected, StringComparison.Ordinal))
                {
                    return true;
                }
            }
            return false;
        }

        private static int FindListHeaderColumnIndex(List<KeyValuePair<string, string>> texts, string headerText)
        {
            for (int i = 0; i < texts.Count; i++)
            {
                if (texts[i].Key.StartsWith("ListHdr_", StringComparison.Ordinal)
                    && string.Equals(texts[i].Value, headerText, StringComparison.Ordinal))
                {
                    int idx;
                    if (int.TryParse(texts[i].Key.Substring("ListHdr_".Length), NumberStyles.Integer, CultureInfo.InvariantCulture, out idx))
                        return idx;
                }
            }
            return -1;
        }

        private static List<string> ExtractListColumnCellValues(List<KeyValuePair<string, string>> texts, string cellObjName)
        {
            var list = new List<string>();
            for (int i = 0; i < texts.Count; i++)
            {
                if (string.Equals(texts[i].Key, cellObjName, StringComparison.Ordinal))
                    list.Add(texts[i].Value ?? "");
            }
            return list;
        }
    }
}
