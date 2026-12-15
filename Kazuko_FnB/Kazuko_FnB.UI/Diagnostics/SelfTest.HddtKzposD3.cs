using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Selftest cho phiếu hddt-kzpos-d — Phần 3:
    /// AC8 trên MainForm (poller báo đơn mới khi không xem tab AppFood phát ngay đúng 1 lần không phát đúp,
    /// chu kỳ 0 không phát lại, rời tab AppFood không làm mất âm báo đơn mới đến sau) và hàm dựng dữ liệu dùng chung.
    /// </summary>
    public static partial class SelfTest
    {
        private static void HddtKzposDAc8MainFormPollerSoundTest(string sourceDb, string tempDir)
        {
            string tempDb = Path.Combine(tempDir, "MAIN_D_POLLER_SND.FDB");
            File.Copy(sourceDb, tempDb, true);

            UserSession oldSession = AppSession.Current;
            UserSession session = HddtKzposDMakeSession(tempDb, true, null);
            var svc = new AppFoodService(session);

            AppFoodUi.SoundEnabled = true;
            AppFoodUi.RemindNewOrderSeconds = 0;

            DateTime fakeNow = new DateTime(2026, 12, 15, 15, 0, 0);
            int soundCount = 0;

            try
            {
                using (var main = new MainForm(session))
                {
                    main.SkipConfirm = true;
                    main.WindowState = FormWindowState.Normal;
                    main.ShowInTaskbar = false;
                    main.StartPosition = FormStartPosition.Manual;
                    main.Location = new Point(-20000, -20000);
                    main.AppFoodClockForTest = () => fakeNow;
                    main.AppFoodSoundPlayerForTest = () => soundCount++;
                    main.Show();
                    Application.DoEvents();
                    try
                    {
                        // 1. Đang ở tab Home (không xem tab AppFood), poller báo 1 đơn mới với chu kỳ 0 -> phát ngay đúng 1 lần (không đúp).
                        AppFoodResult r1 = svc.CreateOrder(HddtKzposDMakeSampleOrder(AppFoodPlatform.GrabFood, "MP-001", fakeNow, 45000m));
                        var pollerEvt = new AppFoodPollerChangedEventArgs { OrdersChanged = true };
                        pollerEvt.NewOrders.Add(r1.Order);
                        main.SimulateAppFoodPollerChangedForTest(pollerEvt);
                        int afterPoller = soundCount;

                        // 2. Chu kỳ = 0: thời gian trôi qua và quét tiếp -> KHÔNG phát lại.
                        fakeNow = fakeNow.AddSeconds(30);
                        main.SimulateAppFoodTickForTest();
                        fakeNow = fakeNow.AddSeconds(30);
                        main.SimulateAppFoodTickForTest();
                        int afterZeroTicks = soundCount;

                        // 3. Mở tab AppFood, xử lý hết đơn mới, rời tab AppFood về Home -> đơn mới đến sau lúc rời tab phải báo ngay ở lần quét đầu!
                        main.OpenAppFoodTabForTest();
                        Application.DoEvents();
                        main.SimulateAppFoodTickForTest();
                        svc.ChangeStatus(r1.Order.Id, AppFoodStatus.Accepted, null, null);
                        main.SelectHomeTabForTest();
                        Application.DoEvents();

                        fakeNow = fakeNow.AddSeconds(5);
                        svc.CreateOrder(HddtKzposDMakeSampleOrder(AppFoodPlatform.GrabFood, "MP-002", fakeNow, 55000m));
                        fakeNow = fakeNow.AddSeconds(10);
                        main.SimulateAppFoodTickForTest();
                        int afterLeaveTabNew = soundCount;

                        // 4. Vẫn chu kỳ 0: quét tiếp không phát lại.
                        fakeNow = fakeNow.AddSeconds(25);
                        main.SimulateAppFoodTickForTest();
                        int afterLeaveTabWait = soundCount;

                        bool ok = afterPoller == 1
                            && afterZeroTicks == 1
                            && afterLeaveTabNew == 2
                            && afterLeaveTabWait == 2;
                        Check("hddt-kzpos-d AC8 (MainForm poller & rời tab): poller báo đơn mới khi không xem tab phát ngay 1 lần, chu kỳ 0 không phát lại, rời tab không mất âm đơn mới",
                            ok,
                            "cnt=" + afterPoller + "/" + afterZeroTicks + "/" + afterLeaveTabNew + "/" + afterLeaveTabWait);
                    }
                    finally
                    {
                        main.Close();
                        Application.DoEvents();
                    }
                }
            }
            finally
            {
                AppSession.Current = oldSession;
            }
        }

        private static Form HddtKzposDCreateHost()
        {
            return new Form
            {
                StartPosition = FormStartPosition.Manual,
                ShowInTaskbar = false,
                Location = new Point(-20000, -20000),
                ClientSize = new Size(1340, 720)
            };
        }

        private static UserSession HddtKzposDMakeSession(string dbPath, bool isAdmin, List<StoreRecord> stores)
        {
            var list = stores ?? new List<StoreRecord>();
            return new UserSession
            {
                UserId = isAdmin ? "selftest-d-admin" : "selftest-d-staff",
                UserName = isAdmin ? "admin_d" : "staff_d",
                DisplayName = isAdmin ? "Admin D" : "Staff D",
                IsAdmin = isAdmin,
                DatabasePath = dbPath,
                Stores = list,
                CurrentStore = list.Count > 0 ? list[0] : null,
                Permissions = new FunctionPermissions(isAdmin)
            };
        }

        private static AppFoodOrder HddtKzposDMakeSampleOrder(AppFoodPlatform platform, string code, DateTime receivedAt, decimal collected, string storeId = null, decimal qty = 1m)
        {
            return new AppFoodOrder
            {
                Platform = platform,
                PlatformOrderId = code,
                StoreId = storeId,
                ReceivedAt = receivedAt,
                CustomerName = "Khách " + code,
                CollectedTotal = collected,
                Lines = new List<AppFoodOrderLine>
                {
                    new AppFoodOrderLine
                    {
                        PlatformItemCode = "ITEM-" + code,
                        PlatformItemName = "Món " + code,
                        Quantity = qty,
                        UnitPrice = qty > 0m ? collected / qty : collected
                    }
                }
            };
        }

        private static bool HddtKzposDSelectComboText(ComboBox combo, string text)
        {
            for (int i = 0; i < combo.Items.Count; i++)
            {
                if (string.Equals(combo.Items[i].ToString(), text, StringComparison.Ordinal))
                {
                    combo.SelectedIndex = i;
                    return true;
                }
            }
            return false;
        }

        private static bool HddtKzposDSelectProductById(ComboBox combo, string productId)
        {
            for (int i = 0; i < combo.Items.Count; i++)
            {
                var p = combo.Items[i] as AppFoodProduct;
                if (p != null && string.Equals(p.Id, productId, StringComparison.Ordinal))
                {
                    combo.SelectedIndex = i;
                    return true;
                }
            }
            return false;
        }

        private static DataGridViewRow HddtKzposDFindMappingRow(DataGridView grid, string itemCode)
        {
            foreach (DataGridViewRow row in grid.Rows)
            {
                var m = row.Tag as AppFoodMapping;
                if (m != null && string.Equals(m.PlatformItemCode, itemCode, StringComparison.Ordinal))
                    return row;
            }
            return null;
        }
    }
}
