using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using FastReport;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;
using Kazuko_FnB.UI.Printing;

namespace Kazuko_FnB.UI.Diagnostics
{
    /// <summary>
    /// Selftest chức năng In phiếu thu, phiếu chi và bốn loại phiếu kho (docs/specs/in-phieu/).
    /// Tự tạo dữ liệu mẫu trên bản sao CSDL và dọn sạch trong finally; kiểm dữ liệu thật đổ vào DataSet/Parameters
    /// và nội dung chữ thật trên trang đã Prepare qua <see cref="FastReportEngine.ExtractPreparedPageTexts"/>.
    /// Phần phiếu kho nằm ở <c>SelfTest.Print.VoucherStock.Stock.cs</c>;
    /// phần UI hộp phiếu và In danh sách nằm ở <c>SelfTest.Print.VoucherStock.Ui.cs</c>.
    /// </summary>
    public static partial class SelfTest
    {
        private sealed class VoucherStockPrintFixture
        {
            public string StoreId;
            public string WhInId;
            public string WhOutId;
            public string SupplierId;
            public string EmpExpId;
            public string EmpImpId;
            public string ReasonIncomeId;
            public string ReasonExpenseId;
            public string GroupId;
            public string UnitBaseId;
            public string UnitBigId;
            public string ProdTwoUnitId;
            public string ProdSingleId;
            public string IncomeVoucherId;
            public string ExpenseVoucherId;
            public string PurchaseId;
            public string ExportId;
            public string TransferId;
            public string StockTakeId;
            public List<string> ExtraVoucherIds = new List<string>();
            public List<string> ExtraOrderIds = new List<string>();
        }

        private static void PrintVoucherStockTests(string db)
        {
            UserSession savedSession = AppSession.Current;
            var adminSession = new UserSession
            {
                UserId = "selftest_inphieu",
                UserName = "nv_inphieu",
                DisplayName = "Nguyễn Văn In Phiếu",
                IsAdmin = true,
                DatabasePath = db,
                Permissions = new FunctionPermissions(true)
            };
            AppSession.Current = adminSession;

            VoucherStockPrintFixture fx = null;
            try
            {
                fx = CreateVoucherStockPrintFixture(db, adminSession);
                var tplRepo = new PrintTemplateRepository(db);
                var docRepo = new DocumentPrintRepository(db);
                var company = new CompanyPrintInfo
                {
                    CompanyName = "CÔNG TY KAZUKO IN PHIẾU",
                    CompanyAddress = "88 Đồng Khởi",
                    CompanyPhone = "02833334444",
                    CompanyEmail = "inphieu@kazuko.test",
                    CompanyFax = "02855556666"
                };

                Dictionary<string, string> tplSnapBefore = SnapshotStemplate(db);
                string voucherSnapBefore = SnapshotVoucherTable(db);
                string stockSnapBefore = SnapshotTableCountsAndTotals(db, "TDONHANG", "TDONHANGCHITIET");

                // 1. Tiêu chí 1 & 2 (Phiếu thu & Phiếu chi): đọc mẫu theo SFORMID, dựng tất cả mẫu, số tiền & tiền bằng chữ khớp, không lặp "đồng chẵn".
                TestVoucherTemplatesAndContent(db, adminSession, tplRepo, docRepo, company, fx);

                // 2. Tiêu chí 1, 2, 3, 4, 5 (Bốn phiếu kho: Nhập, Xuất, Chuyển, Kiểm kê + Q2 + Q3 + chưa lưu/đã xóa).
                TestStockTemplatesAndRules(db, adminSession, tplRepo, docRepo, company, fx);

                // 3. Tiêu chí 5: In không ghi CSDL (STEMPLATE, TTHUCHI, TDONHANG/TDONHANGCHITIET bất biến).
                Dictionary<string, string> tplSnapAfter = SnapshotStemplate(db);
                string voucherSnapAfter = SnapshotVoucherTable(db);
                string stockSnapAfter = SnapshotTableCountsAndTotals(db, "TDONHANG", "TDONHANGCHITIET");
                Check("In phiếu (TC5 bất biến CSDL): STEMPLATE, TTHUCHI và TDONHANG/TDONHANGCHITIET không đổi sau khi in 6 loại phiếu",
                    SnapshotsEqual(tplSnapBefore, tplSnapAfter)
                    && voucherSnapBefore == voucherSnapAfter
                    && stockSnapBefore == stockSnapAfter,
                    SingleLineDetail("tpl=" + SnapshotsEqual(tplSnapBefore, tplSnapAfter)
                        + ", tc=" + (voucherSnapBefore == voucherSnapAfter)
                        + ", kho=" + (stockSnapBefore == stockSnapAfter)));

                // 4. Q3 không ảnh hưởng bản in Báo giá / Đặt hàng (cờ DeduplicateVndWordsSuffix mặc định false).
                TestQuoteAndBookingUnchangedByQ3(company);

                // 5. UI hộp phiếu (Lưu & In, Lưu & Xem in, lưu hỏng không in, phiếu đã lưu in thẳng, Ctrl+P, chỉ đọc) & In danh sách.
                TestVoucherStockPrintUi(db, adminSession, fx);
            }
            catch (Exception ex)
            {
                Check("In phiếu: ngoại lệ không mong đợi", false, SingleLineDetail(ex.GetType().Name + ": " + ex.Message));
            }
            finally
            {
                CleanupVoucherStockPrintFixture(db, fx);
                AppSession.Current = savedSession;
            }
        }

        private static void TestVoucherTemplatesAndContent(
            string db,
            UserSession adminSession,
            PrintTemplateRepository tplRepo,
            DocumentPrintRepository docRepo,
            CompanyPrintInfo company,
            VoucherStockPrintFixture fx)
        {
            List<PrintTemplateRecord> incTpls = tplRepo.LoadTemplatesForFormPrefix(PrintConstants.IncomeVoucherFormIdPrefix);
            List<PrintTemplateRecord> expTpls = tplRepo.LoadTemplatesForFormPrefix(PrintConstants.ExpenseVoucherFormIdPrefix);

            int incDefIdx, expDefIdx;
            List<PrintTemplateRecord> incOrdered = PrintTemplateOrdering.OrderAndFindDefault(
                incTpls, PrintDialogOptions.ForVoucherReportDialog(VoucherKind.Income), out incDefIdx);
            List<PrintTemplateRecord> expOrdered = PrintTemplateOrdering.OrderAndFindDefault(
                expTpls, PrintDialogOptions.ForVoucherReportDialog(VoucherKind.Expense), out expDefIdx);

            bool defPickOk = incOrdered.Count >= 4 && expOrdered.Count >= 4
                && incDefIdx >= 0 && incOrdered[incDefIdx].Name.IndexOf("80", StringComparison.OrdinalIgnoreCase) >= 0
                && expDefIdx >= 0 && expOrdered[expDefIdx].Name.IndexOf("80", StringComparison.OrdinalIgnoreCase) >= 0;

            VoucherPrintDocument incDoc = docRepo.LoadVoucherForPrint(fx.IncomeVoucherId, VoucherKind.Income);
            VoucherPrintDocument expDoc = docRepo.LoadVoucherForPrint(fx.ExpenseVoucherId, VoucherKind.Expense);

            bool incAllOk = incDoc != null && incOrdered.Count >= 4;
            bool incContentOk = false;
            bool incNoDupWords = true;
            string incErr = "";

            if (incDoc != null)
            {
                using (PrintJobData job = VoucherPrintDataBuilder.Build(incDoc, company, adminSession.DisplayName))
                {
                    bool typesOk = job.Parameters["NGAY"] is DateTime
                        && job.Parameters["THU"] is decimal
                        && (decimal)job.Parameters["THU"] == 123456m
                        && job.DataSet != null && job.DataSet.Tables["Table0"] != null
                        && job.DataSet.Tables["Table0"].Columns.Contains("SOTIEN")
                        && job.DataSet.Tables["Table0"].Columns.Contains("SOPHIEU")
                        && job.DataSet.Tables["Table0"].Columns.Contains("GIATRIDONHANG");
                    incAllOk = incAllOk && typesOk;

                    for (int i = 0; i < incOrdered.Count; i++)
                    {
                        Report rpt;
                        string err;
                        if (!FastReportEngine.TryPrepare(incOrdered[i], job, out rpt, out err))
                        {
                            incAllOk = false;
                            incErr += incOrdered[i].Name + ":" + SingleLineDetail(err) + "; ";
                            continue;
                        }
                        using (rpt)
                        {
                            List<KeyValuePair<string, string>> texts = FastReportEngine.ExtractPreparedPageTexts(rpt);
                            if (rpt.PreparedPages.Count < 1)
                                incAllOk = false;
                            if (HasDuplicateDongChan(texts))
                                incNoDupWords = false;
                            if (PageTextsContain(texts, "PT26/IP001")
                                && PageTextsContain(texts, "Khách Thu Mẫu")
                                && PageTextsContain(texts, "Thu tiền mẫu 123456")
                                && PageTextsContain(texts, "123")
                                && PageTextsContain(texts, "Một trăm hai mươi ba ngàn"))
                            {
                                incContentOk = true;
                            }
                        }
                    }
                }
            }

            bool expAllOk = expDoc != null && expOrdered.Count >= 4;
            bool expContentOk = false;
            bool expNoDupWords = true;
            string expErr = "";

            if (expDoc != null)
            {
                using (PrintJobData job = VoucherPrintDataBuilder.Build(expDoc, company, adminSession.DisplayName))
                {
                    bool typesOk = job.Parameters["NGAY"] is DateTime
                        && job.Parameters["CHI"] is decimal
                        && (decimal)job.Parameters["CHI"] == 450000m;
                    expAllOk = expAllOk && typesOk;

                    for (int i = 0; i < expOrdered.Count; i++)
                    {
                        Report rpt;
                        string err;
                        if (!FastReportEngine.TryPrepare(expOrdered[i], job, out rpt, out err))
                        {
                            expAllOk = false;
                            expErr += expOrdered[i].Name + ":" + SingleLineDetail(err) + "; ";
                            continue;
                        }
                        using (rpt)
                        {
                            List<KeyValuePair<string, string>> texts = FastReportEngine.ExtractPreparedPageTexts(rpt);
                            if (rpt.PreparedPages.Count < 1)
                                expAllOk = false;
                            if (HasDuplicateDongChan(texts))
                                expNoDupWords = false;
                            if (PageTextsContain(texts, "PC26/IP001")
                                && PageTextsContain(texts, "Đối Tượng Chi Mẫu")
                                && PageTextsContain(texts, "450")
                                && PageTextsContain(texts, "Bốn trăm năm mươi ngàn"))
                            {
                                expContentOk = true;
                            }
                        }
                    }
                }
            }

            Check("In phiếu (TC1 & TC2 Phiếu thu/chi): dựng đủ mẫu 6a447203 & 9f094553, chọn sẵn 80, đúng số/chữ/diễn giải, không lặp đồng chẵn",
                defPickOk && incAllOk && incContentOk && incNoDupWords && expAllOk && expContentOk && expNoDupWords,
                SingleLineDetail("thu=" + incOrdered.Count + "/" + incAllOk + "/" + incContentOk
                    + ", chi=" + expOrdered.Count + "/" + expAllOk + "/" + expContentOk
                    + ", def=" + defPickOk + ", noDup=" + (incNoDupWords && expNoDupWords)
                    + (incErr.Length > 0 ? ", errT=" + incErr : "")
                    + (expErr.Length > 0 ? ", errC=" + expErr : "")));

            // TC4: Phiếu thu/chi chưa lưu hoặc đã xóa không in được, báo một câu rõ.
            var coord = new DocumentPrintCoordinator();
            var recMissing = new CapturingPrintOutputRecorder();
            string msgMissing = null;
            bool missingRes = coord.PrintVoucher(null, null, db, adminSession, VoucherKind.Income,
                "id-khong-ton-tai-ip", true, recMissing, null, null, delegate (string m) { msgMissing = m; });
            bool emptyRes = coord.PrintVoucher(null, null, db, adminSession, VoucherKind.Expense,
                "", true, recMissing, null, null, null);
            Check("In phiếu (TC4 Phiếu thu/chi chưa lưu/đã xóa): trả false và báo câu rõ",
                !missingRes && !emptyRes && msgMissing == VoucherConstants.VoucherNotFound && recMissing.ErrorMessages.Count == 2,
                SingleLineDetail("msg=" + (msgMissing ?? "") + ", errs=" + recMissing.ErrorMessages.Count));
        }

        private static void TestQuoteAndBookingUnchangedByQ3(CompanyPrintInfo company)
        {
            var qDoc = new QuotePrintDocument
            {
                Header = new QuoteRow { Id = "q1", Name = "BG-TEST", Ngay = DateTime.Today, TongCong = 100000m }
            };
            using (PrintJobData qJob = QuotePrintDataBuilder.Build(qDoc, company, "Tester"))
            {
                var bDoc = new BookingPrintDocument
                {
                    Header = new BookingRow { Id = "b1", Name = "DH-TEST", Ngay = DateTime.Today, TongCong = 100000m }
                };
                using (PrintJobData bJob = BookingPrintDataBuilder.Build(bDoc, company, "Tester"))
                {
                    Check("In phiếu (Q3 không đổi Báo giá & Đặt hàng): DeduplicateVndWordsSuffix và HideMoneyFields đều false",
                        !qJob.DeduplicateVndWordsSuffix && !qJob.HideMoneyFields
                        && !bJob.DeduplicateVndWordsSuffix && !bJob.HideMoneyFields);
                }
            }
        }

        private static bool HasDuplicateDongChan(List<KeyValuePair<string, string>> texts)
        {
            if (texts == null)
                return false;
            for (int i = 0; i < texts.Count; i++)
            {
                string val = texts[i].Value ?? "";
                int first = val.IndexOf("đồng chẵn", StringComparison.OrdinalIgnoreCase);
                if (first >= 0)
                {
                    int second = val.IndexOf("đồng chẵn", first + "đồng chẵn".Length, StringComparison.OrdinalIgnoreCase);
                    if (second >= 0)
                        return true;
                }
            }
            return false;
        }

        private static string SnapshotVoucherTable(string db)
        {
            return DbHelper.Read(db, conn =>
            {
                DataTable dt = DbHelper.Table(conn, null,
                    "SELECT COUNT(*) AS CNT, COALESCE(SUM(\"THU\"), 0) AS S_THU, COALESCE(SUM(\"CHI\"), 0) AS S_CHI FROM \"TTHUCHI\"");
                return DbHelper.Int(dt.Rows[0]["CNT"]) + "|"
                    + DbHelper.Dec(dt.Rows[0]["S_THU"]).ToString(CultureInfo.InvariantCulture) + "|"
                    + DbHelper.Dec(dt.Rows[0]["S_CHI"]).ToString(CultureInfo.InvariantCulture);
            });
        }

        private static VoucherStockPrintFixture CreateVoucherStockPrintFixture(string db, UserSession adminSession)
        {
            var fx = new VoucherStockPrintFixture
            {
                StoreId = DbHelper.NewId(),
                WhInId = DbHelper.NewId(),
                WhOutId = DbHelper.NewId(),
                SupplierId = DbHelper.NewId(),
                EmpExpId = DbHelper.NewId(),
                EmpImpId = DbHelper.NewId(),
                ReasonIncomeId = DbHelper.NewId(),
                ReasonExpenseId = DbHelper.NewId(),
                GroupId = DbHelper.NewId(),
                UnitBaseId = DbHelper.NewId(),
                UnitBigId = DbHelper.NewId(),
                ProdTwoUnitId = DbHelper.NewId(),
                ProdSingleId = DbHelper.NewId()
            };

            BookingExec(db,
                "INSERT INTO \"DCUAHANG\" (\"ID\", \"NAME\", \"STATUS\", \"USERCREATEDID\") VALUES (@id, @n, 30, 'selftest')",
                "@id", fx.StoreId, "@n", "CH In Phiếu");
            BookingExec(db,
                "INSERT INTO \"DKHOHANG\" (\"ID\", \"NAME\", \"DCUAHANGID\", \"CHOPHEPAMKHO\", \"STATUS\", \"USERCREATEDID\") VALUES (@id, @n, @st, 30, 30, 'selftest')",
                "@id", fx.WhInId, "@n", "KHO NHẬP IN PHIẾU", "@st", fx.StoreId);
            BookingExec(db,
                "INSERT INTO \"DKHOHANG\" (\"ID\", \"NAME\", \"DCUAHANGID\", \"CHOPHEPAMKHO\", \"STATUS\", \"USERCREATEDID\") VALUES (@id, @n, @st, 30, 30, 'selftest')",
                "@id", fx.WhOutId, "@n", "KHO XUẤT IN PHIẾU", "@st", fx.StoreId);
            BookingExec(db,
                "INSERT INTO \"DNHACUNGCAP\" (\"ID\", \"MANHACUNGCAP\", \"NAME\", \"DIACHI\", \"DIENTHOAI\", \"STATUS\", \"USERCREATEDID\") VALUES (@id, @c, @n, @a, @p, 30, 'selftest')",
                "@id", fx.SupplierId, "@c", "NCC-IP1", "@n", "NCC In Phiếu", "@a", "45 Nguyễn Huệ", "@p", "0901234567");
            BookingExec(db,
                "INSERT INTO \"DNHANVIEN\" (\"ID\", \"NAME\", \"STATUS\", \"USERCREATEDID\") VALUES (@id, @n, 30, 'selftest')",
                "@id", fx.EmpExpId, "@n", "NV Xuất Mẫu");
            BookingExec(db,
                "INSERT INTO \"DNHANVIEN\" (\"ID\", \"NAME\", \"STATUS\", \"USERCREATEDID\") VALUES (@id, @n, 30, 'selftest')",
                "@id", fx.EmpImpId, "@n", "NV Nhập Mẫu");
            BookingExec(db,
                "INSERT INTO \"DLYDOTHUCHI\" (\"ID\", \"NAME\", \"LALYDOTHU\", \"LOAILYDO\", \"STATUS\", \"USERCREATEDID\") VALUES (@id, @n, 30, -1, 30, 'selftest')",
                "@id", fx.ReasonIncomeId, "@n", "Lý do thu IP");
            BookingExec(db,
                "INSERT INTO \"DLYDOTHUCHI\" (\"ID\", \"NAME\", \"LALYDOTHU\", \"LOAILYDO\", \"STATUS\", \"USERCREATEDID\") VALUES (@id, @n, 0, 2, 30, 'selftest')",
                "@id", fx.ReasonExpenseId, "@n", "Lý do chi IP");
            BookingExec(db,
                "INSERT INTO \"DNHOMMATHANG\" (\"ID\", \"NAME\", \"CODE\", \"STATUS\", \"USERCREATEDID\") VALUES (@id, @n, @c, 30, 'selftest')",
                "@id", fx.GroupId, "@n", "NHÓM IP", "@c", "IPGRP");
            BookingExec(db,
                "INSERT INTO \"DDONVITINH\" (\"ID\", \"NAME\", \"STATUS\", \"USERCREATEDID\") VALUES (@id, @n, 30, 'selftest')",
                "@id", fx.UnitBaseId, "@n", "LonIP");
            BookingExec(db,
                "INSERT INTO \"DDONVITINH\" (\"ID\", \"NAME\", \"STATUS\", \"USERCREATEDID\") VALUES (@id, @n, 30, 'selftest')",
                "@id", fx.UnitBigId, "@n", "ThùngIP");
            BookingExec(db,
                "INSERT INTO \"DMATHANG\" (\"ID\", \"CODE\", \"NAME\", \"DLOAIMATHANGID\", \"DNHOMMATHANGID\", \"DDONVITINHID\", \"DDONVITINHCHANID\", \"QUYDOI\", \"GIANHAP\", \"GIABAN\", \"STATUS\", \"USERCREATEDID\") " +
                "VALUES (@id, @c, @n, '2', @g, @u1, @u2, 12, 120000, 150000, 30, 'selftest')",
                "@id", fx.ProdTwoUnitId, "@c", "IP-2DVT", "@n", "Sữa đặc 2 ĐVT", "@g", fx.GroupId, "@u1", fx.UnitBaseId, "@u2", fx.UnitBigId);
            BookingExec(db,
                "INSERT INTO \"DMATHANG\" (\"ID\", \"CODE\", \"NAME\", \"DLOAIMATHANGID\", \"DNHOMMATHANGID\", \"DDONVITINHID\", \"GIANHAP\", \"GIABAN\", \"STATUS\", \"USERCREATEDID\") " +
                "VALUES (@id, @c, @n, '2', @g, @u1, 12500, 20000, 30, 'selftest')",
                "@id", fx.ProdSingleId, "@c", "IP-1DVT", "@n", "Trà xanh nguyên liệu", "@g", fx.GroupId, "@u1", fx.UnitBaseId);

            // Tạo Phiếu thu 123.456 và Phiếu chi 450.000 (chuyển khoản không cần quỹ tiền mặt).
            var vSvc = new VoucherService(adminSession);
            VoucherSaveResult incRes = vSvc.Save(new VoucherRow
            {
                Kind = VoucherKind.Income,
                Name = "PT26/IP001",
                Date = new DateTime(2026, 12, 3),
                ObjectType = 0,
                ObjectName = "Khách Thu Mẫu",
                Address = "10 Lê Lợi",
                StoreId = fx.StoreId,
                ReasonId = fx.ReasonIncomeId,
                Amount = 123456m,
                Description = "Thu tiền mẫu 123456",
                OriginalDoc = "HD26/00099",
                Note = "Ghi chú thu"
            });
            fx.IncomeVoucherId = incRes.SavedId;

            VoucherSaveResult expRes = vSvc.Save(new VoucherRow
            {
                Kind = VoucherKind.Expense,
                Name = "PC26/IP001",
                Date = new DateTime(2026, 12, 3),
                ObjectType = 0,
                ObjectName = "Đối Tượng Chi Mẫu",
                Address = "20 Hai Bà Trưng",
                StoreId = fx.StoreId,
                ReasonId = fx.ReasonExpenseId,
                Amount = 450000m,
                Description = "Chi tiền mẫu 450000",
                OriginalDoc = "PN26/00088",
                Note = "Ghi chú chi",
                NoDebtChange = true
            });
            if (!expRes.Ok)
            {
                // Nếu quỹ tiền mặt trên DB thử không đủ 450k thì chèn thẳng phiếu chi mẫu vào TTHUCHI.
                string expId = DbHelper.NewId();
                BookingExec(db,
                    "INSERT INTO \"TTHUCHI\" (\"ID\", \"NAME\", \"NGAY\", \"LOAI\", \"LOAIDOITUONG\", \"TENDOITUONG\", \"DIACHI\", " +
                    "\"DCUAHANGID\", \"DLYDOTHUCHIID\", \"DIENGIAI\", \"CHUNGTUGOC\", \"NOTE\", \"THU\", \"CHI\", \"CHUYENKHOAN\", \"STATUS\", \"USERCREATEDID\", \"TIMECREATED\") " +
                    "VALUES (@id, 'PC26/IP001', @ngay, 1, 0, 'Đối Tượng Chi Mẫu', '20 Hai Bà Trưng', @st, @r, 'Chi tiền mẫu 450000', 'PN26/00088', 'Ghi chú chi', 0, 450000, 0, 30, 'selftest', @now)",
                    "@id", expId, "@ngay", new DateTime(2026, 12, 3), "@st", fx.StoreId, "@r", fx.ReasonExpenseId, "@now", DateTime.Now);
                fx.ExpenseVoucherId = expId;
            }
            else
            {
                fx.ExpenseVoucherId = expRes.SavedId;
            }

            // Tạo 4 phiếu kho qua service thật (Nhập, Xuất, Chuyển, Kiểm kê).
            SeedStockDocumentsForPrintTest(adminSession, fx);
            return fx;
        }

        private static void CleanupVoucherStockPrintFixture(string db, VoucherStockPrintFixture fx)
        {
            if (fx == null)
                return;
            var allOrders = new List<string>(fx.ExtraOrderIds);
            foreach (string id in new[] { fx.StockTakeId, fx.TransferId, fx.ExportId, fx.PurchaseId })
                if (!string.IsNullOrEmpty(id)) allOrders.Add(id);
            foreach (string oid in allOrders)
            {
                try { BookingExec(db, "DELETE FROM \"TDONHANGCHITIET\" WHERE \"TDONHANGID\" = @id", "@id", oid); } catch { }
                try { BookingExec(db, "DELETE FROM \"TDONHANG\" WHERE \"ID\" = @id", "@id", oid); } catch { }
                try { BookingExec(db, "DELETE FROM \"TLUUVET\" WHERE \"TDONHANGID\" = @id", "@id", oid); } catch { }
            }

            var allVouchers = new List<string>(fx.ExtraVoucherIds);
            foreach (string id in new[] { fx.IncomeVoucherId, fx.ExpenseVoucherId })
                if (!string.IsNullOrEmpty(id)) allVouchers.Add(id);
            foreach (string vid in allVouchers)
            {
                try { BookingExec(db, "DELETE FROM \"TTHUCHI\" WHERE \"ID\" = @id", "@id", vid); } catch { }
                try { BookingExec(db, "DELETE FROM \"TLUUVET\" WHERE \"TDONHANGID\" = @id", "@id", vid); } catch { }
            }

            try { BookingExec(db, "DELETE FROM \"DMATHANG\" WHERE \"ID\" IN (@a, @b)", "@a", fx.ProdTwoUnitId, "@b", fx.ProdSingleId); } catch { }
            try { BookingExec(db, "DELETE FROM \"DNHOMMATHANG\" WHERE \"ID\" = @id", "@id", fx.GroupId); } catch { }
            try { BookingExec(db, "DELETE FROM \"DDONVITINH\" WHERE \"ID\" IN (@a, @b)", "@a", fx.UnitBaseId, "@b", fx.UnitBigId); } catch { }
            try { BookingExec(db, "DELETE FROM \"DLYDOTHUCHI\" WHERE \"ID\" IN (@a, @b)", "@a", fx.ReasonIncomeId, "@b", fx.ReasonExpenseId); } catch { }
            try { BookingExec(db, "DELETE FROM \"DNHANVIEN\" WHERE \"ID\" IN (@a, @b)", "@a", fx.EmpExpId, "@b", fx.EmpImpId); } catch { }
            try { BookingExec(db, "DELETE FROM \"DNHACUNGCAP\" WHERE \"ID\" = @id", "@id", fx.SupplierId); } catch { }
            try { BookingExec(db, "DELETE FROM \"DKHOHANG\" WHERE \"ID\" IN (@a, @b)", "@a", fx.WhInId, "@b", fx.WhOutId); } catch { }
            try { BookingExec(db, "DELETE FROM \"DCUAHANG\" WHERE \"ID\" = @id", "@id", fx.StoreId); } catch { }
        }
    }
}
