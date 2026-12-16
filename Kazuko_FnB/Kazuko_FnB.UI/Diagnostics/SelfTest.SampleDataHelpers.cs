using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using FirebirdSql.Data.FirebirdClient;
using Kazuko_FnB.Data;
using Kazuko_FnB.Domain;
using Kazuko_FnB.Services;

namespace Kazuko_FnB.UI.Diagnostics
{
    public static partial class SelfTest
    {
        private static void CheckThuNganDeleteBlocked(string db, GroupRepository groups, UserAdminRepository users, GroupRow thuNgan)
        {
            int existingUsers = DbHelper.Read(db, conn =>
                DbHelper.Int(DbHelper.Scalar(conn, null,
                    "SELECT COUNT(*) FROM SUSER WHERE SGROUPUSERID = @G", "@G", thuNgan.Id)));
            string tag = DbHelper.NewId().Substring(0, 8);
            string probeUserId = null;
            try
            {
                probeUserId = users.Save(new UserRow
                {
                    Name = "THU NGAN THU " + tag,
                    UserName = "thungan.thu." + tag,
                    Password = "p1",
                    Email = "",
                    GroupId = thuNgan.Id
                }, new string[0], "selftest");
                int expectedRefs = existingUsers + 1;
                int actualRefs = groups.CountReferences(thuNgan.Id);
                Check("Không xóa được nhóm còn tài khoản: đếm đúng số tài khoản như app gốc",
                    actualRefs == expectedRefs,
                    "actual=" + actualRefs + ", expected=" + expectedRefs);
                string expectedMsg = "Bạn không thể xóa nhóm người dùng 'Thu ngân' vì còn (" + expectedRefs + ") dữ liệu khác liên kết tới 'Thu ngân'";
                string actualMsg = ReferenceChecker.BlockedMessage("nhóm người dùng", "Thu ngân", actualRefs);
                Check("Thông báo xóa nhóm đúng chữ gốc", actualMsg == expectedMsg, actualMsg);
            }
            finally
            {
                if (probeUserId != null)
                {
                    try { users.Delete(probeUserId); } catch { }
                }
            }
        }

        private static void CheckBookingMethodLoadAll(string db, BookingMethodRepository methods)
        {
            string tag = DbHelper.NewId().Substring(0, 8);
            string activeId = null;
            string inactiveId = null;
            try
            {
                string err;
                activeId = methods.Save(new BookingMethodRow { Name = "PTD DANG DUNG " + tag }, "selftest", out err);
                inactiveId = InsertInactiveBookingMethod(db, "PTD KHONG DUNG " + tag);

                List<string> expectedIds = DbHelper.Read(db, conn =>
                {
                    DataTable dt = DbHelper.Table(conn, null,
                        "SELECT ID FROM DPHUONGTHUCDAT WHERE STATUS = 30 ORDER BY SORTORDER, NAME");
                    var ids = new List<string>(dt.Rows.Count);
                    foreach (DataRow r in dt.Rows)
                        ids.Add(DbHelper.Str(r[0]));
                    return ids;
                });

                List<BookingMethodRow> loaded = methods.LoadAll();
                bool exactMatch = loaded.Count == expectedIds.Count;
                if (exactMatch)
                {
                    for (int i = 0; i < loaded.Count; i++)
                    {
                        if (!string.Equals(loaded[i].Id, expectedIds[i], StringComparison.Ordinal))
                        {
                            exactMatch = false;
                            break;
                        }
                    }
                }
                bool hasActive = activeId != null && loaded.Exists(r => r.Id == activeId);
                bool excludesInactive = inactiveId != null && !loaded.Exists(r => r.Id == inactiveId);
                Check("Phương thức đặt: LoadAll trả đúng tập thư mục STATUS = 30 (gồm dòng đang dùng, loại dòng STATUS = 0)",
                    exactMatch && hasActive && excludesInactive,
                    "loaded=" + loaded.Count + ", expected=" + expectedIds.Count +
                    ", hasActive=" + hasActive + ", excludesInactive=" + excludesInactive);
            }
            finally
            {
                if (activeId != null)
                {
                    try { BookingExec(db, "DELETE FROM DPHUONGTHUCDAT WHERE ID = @I", "@I", activeId); } catch { }
                }
                if (inactiveId != null)
                {
                    try { BookingExec(db, "DELETE FROM DPHUONGTHUCDAT WHERE ID = @I", "@I", inactiveId); } catch { }
                }
            }
        }

        private static string InsertInactiveBookingMethod(string db, string name)
        {
            string id = DbHelper.NewId();
            DbHelper.InTransaction(db, (conn, tx) =>
            {
                object maxAuto = DbHelper.Scalar(conn, tx, "SELECT MAX(AUTOID) FROM DPHUONGTHUCDAT");
                int autoId = maxAuto == null || maxAuto is DBNull ? 1 : Convert.ToInt32(maxAuto) + 1;
                DbHelper.Exec(conn, tx,
                    "INSERT INTO DPHUONGTHUCDAT (ID, NAME, NOTE, STATUS, USERCREATEDID, TIMECREATED, SORTORDER, PARENTID, PARENTDIR, ITEMTYPE, AUTOID, SIMAGEID) " +
                    "VALUES (@ID, @NAME, @NOTE, 0, 'selftest', @TC, 'ZZZ0', '', '', 0, @AUTO, @IMG)",
                    "@ID", id, "@NAME", name, "@NOTE", null, "@TC", DbHelper.Now(), "@AUTO", autoId, "@IMG", null);
            });
            return id;
        }

        private static int CountActiveRoomsSql(string db)
        {
            return DbHelper.Read(db, conn =>
                DbHelper.Int(DbHelper.Scalar(conn, null, "SELECT COUNT(*) FROM DBAN WHERE STATUS = 30")));
        }

        private static string PredictNextBookingNumberSql(string db, DateTime date, int offset)
        {
            DateTime d = date.Date;
            return DbHelper.Read(db, conn =>
            {
                object rawTpl = DbHelper.Scalar(conn, null,
                    "SELECT FIRST 1 NOTEMPLATE FROM STABLEDESC WHERE NAME = 'TDATHANG' AND STATUS = 30");
                string template = DbHelper.Str(rawTpl);
                if (string.IsNullOrWhiteSpace(template))
                    template = DocumentNumberCatalog.Get(DocumentNumberKind.Booking).DefaultTemplate;

                DocumentNumberPattern pattern = DocumentNumber.Parse(template, d);
                var args = new List<object> { "@Len", pattern.ExpectedLength };
                var where = new List<string>
                {
                    "NAME IS NOT NULL",
                    "CHAR_LENGTH(NAME) = @Len"
                };
                if (pattern.Prefix.Length > 0)
                {
                    where.Add("NAME STARTING WITH @Prefix");
                    args.Add("@Prefix");
                    args.Add(pattern.Prefix);
                }
                if (pattern.HasYear)
                {
                    where.Add("EXTRACT(YEAR FROM NGAY) = @Yr");
                    args.Add("@Yr");
                    args.Add(d.Year);
                }
                if (pattern.HasMonth)
                {
                    where.Add("EXTRACT(MONTH FROM NGAY) = @Mo");
                    args.Add("@Mo");
                    args.Add(d.Month);
                }
                if (pattern.HasDay)
                {
                    where.Add("EXTRACT(DAY FROM NGAY) = @Dy");
                    args.Add("@Dy");
                    args.Add(d.Day);
                }
                DataTable dt = DbHelper.Table(conn, null,
                    "SELECT NAME FROM TDATHANG WHERE " + string.Join(" AND ", where.ToArray()),
                    args.ToArray());
                int maxSeq = 0;
                foreach (DataRow row in dt.Rows)
                {
                    int seq = pattern.ExtractSequence(DbHelper.Str(row[0]), true);
                    if (seq > maxSeq)
                        maxSeq = seq;
                }
                return pattern.FormatSequence(maxSeq + offset);
            });
        }

        private sealed class CalendarBaselineSql
        {
            public int TypeCount;
            public int RoomCount;
            public int BarCount;
            public int[] SoldPerDay;
        }

        private static CalendarBaselineSql ReadCalendarBaselineSql(string db, DateTime from, int days)
        {
            DateTime to = from.AddDays(days - 1);
            return DbHelper.Read(db, conn =>
            {
                var baseline = new CalendarBaselineSql
                {
                    TypeCount = DbHelper.Int(DbHelper.Scalar(conn, null,
                        "SELECT COUNT(*) FROM DLOAIPHONG WHERE STATUS = 30")),
                    RoomCount = DbHelper.Int(DbHelper.Scalar(conn, null,
                        "SELECT COUNT(*) FROM DBAN B INNER JOIN DLOAIPHONG T ON T.ID = B.DLOAIPHONGID AND T.STATUS = 30 WHERE B.STATUS = 30")),
                    SoldPerDay = new int[days]
                };
                var booked = new HashSet<string>(StringComparer.Ordinal);
                using (FbCommand cmd = new FbCommand(
                    "SELECT A.DBANID, A.TUNGAY, A.DENNGAY " +
                    "FROM TDATHANG A INNER JOIN DBAN B ON B.ID = A.DBANID " +
                    "WHERE A.STATUS = 30 AND (A.TUNGAY BETWEEN @from AND @to OR A.DENNGAY BETWEEN @from AND @to)", conn))
                {
                    cmd.Parameters.Add("@from", FbDbType.TimeStamp).Value = from;
                    cmd.Parameters.Add("@to", FbDbType.TimeStamp).Value = to;
                    using (FbDataReader r = cmd.ExecuteReader())
                    {
                        while (r.Read())
                        {
                            baseline.BarCount++;
                            if (r.IsDBNull(0) || r.IsDBNull(1) || r.IsDBNull(2))
                                continue;
                            string roomId = r.GetString(0);
                            DateTime tuNgay = r.GetDateTime(1);
                            DateTime denNgay = r.GetDateTime(2);
                            int first, last;
                            if (!BookingCalendarRules.TryClipBar(tuNgay, denNgay, from, days, out first, out last))
                                continue;
                            for (int day = first; day <= last; day++)
                            {
                                string key = roomId + "|" + day.ToString(CultureInfo.InvariantCulture);
                                if (booked.Add(key))
                                    baseline.SoldPerDay[day]++;
                            }
                        }
                    }
                }
                return baseline;
            });
        }

        private static void CheckCalendarTotalsOnDb(BookingCalendarRules.CalendarTotals lt, int existingRooms, int[] baselineSoldPerDay)
        {
            int expectedTotalRooms = existingRooms + 4;
            int[] addedSold = { 1, 2, 3, 1, 0, 0, 0 };
            var expectedSold = new int[7];
            var expectedRemaining = new int[7];
            for (int d = 0; d < 7; d++)
            {
                int baseSold = baselineSoldPerDay != null && d < baselineSoldPerDay.Length ? baselineSoldPerDay[d] : 0;
                expectedSold[d] = baseSold + addedSold[d];
                expectedRemaining[d] = expectedTotalRooms - expectedSold[d];
            }

            bool soldOk = lt.SoldPerDay != null && lt.SoldPerDay.Length == 7;
            for (int d = 0; soldOk && d < 7; d++)
                if (lt.SoldPerDay[d] != expectedSold[d])
                    soldOk = false;
            string actualSoldStr = lt.SoldPerDay == null
                ? "null"
                : string.Join(",", Array.ConvertAll(lt.SoldPerDay, i => i.ToString(CultureInfo.InvariantCulture)));
            string expectedSoldStr = string.Join(",", Array.ConvertAll(expectedSold, i => i.ToString(CultureInfo.InvariantCulture)));
            Check("Lịch tổng trên DB: Đã bán khớp ban đầu + [1,2,3,1,0,0,0] đủ 7 ngày",
                soldOk,
                "actual=[" + actualSoldStr + "], expected=[" + expectedSoldStr + "]");

            bool remainingOk = lt.RemainingPerDay != null && lt.RemainingPerDay.Length == 7;
            for (int d = 0; remainingOk && d < 7; d++)
                if (lt.RemainingPerDay[d] != expectedRemaining[d])
                    remainingOk = false;
            string actualRem = lt.RemainingPerDay == null
                ? "null"
                : string.Join(",", Array.ConvertAll(lt.RemainingPerDay, i => i.ToString(CultureInfo.InvariantCulture)));
            string expectedRem = string.Join(",", Array.ConvertAll(expectedRemaining, i => i.ToString(CultureInfo.InvariantCulture)));
            Check("Lịch tổng trên DB: Còn lại khớp (P + 4) - Đã bán đủ 7 ngày",
                remainingOk,
                "actual=[" + actualRem + "], expected=[" + expectedRem + "] (P=" + existingRooms + ")");

            double expectedCapDay2 = Math.Round(expectedSold[2] * 100.0 / expectedTotalRooms, 1, MidpointRounding.AwayFromZero);
            Check("Lịch tổng trên DB: Công suất ngày 2 = Đã bán / (P + 4)",
                lt.CapacityPerDay[2] == expectedCapDay2,
                "actual=" + lt.CapacityPerDay[2] + ", expected=" + expectedCapDay2 + " (sold=" + expectedSold[2] + ", P=" + existingRooms + ")");
        }
    }
}
