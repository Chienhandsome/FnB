using System;
using System.Collections.Generic;
using System.Globalization;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services
{
    /// <summary>
    /// Hàm dựng câu lưu vết và ActivityLogEntry cho nhóm vận hành &amp; tiện ích Đợt 2b:
    /// đơn giao đồ ăn, đặt bàn, cách đặt bàn, trạm bếp, ghi chú nhanh, ghi chú món, thư viện ảnh.
    /// </summary>
    public static partial class AuditText
    {
        public const string FuncAppFood = "Đơn giao đồ ăn";
        public const string FuncBooking = BookingText.FunctionName;
        public const string FuncBookingMethod = "Cách đặt bàn";
        public const string FuncKitchenStation = "Trạm bếp";
        public const string FuncQuickNote = "Ghi chú nhanh";
        public const string FuncLineNote = "Ghi chú món";
        public const string FuncImageLibrary = "Thư viện ảnh";

        // ------------------------------------------------------------------ Dựng câu NOTE (AppFood)

        public static string AppFoodOrderCreated(string platformName, string platformOrderId)
        {
            return Clip("Thêm mới đơn giao đồ ăn: " + JoinPair(platformName, platformOrderId, " "));
        }

        public static string AppFoodOrderStatusChanged(
            string platformName,
            string platformOrderId,
            string fromStatus,
            string toStatus)
        {
            string target = JoinPair(platformName, platformOrderId, " ");
            string from = (fromStatus ?? "").Trim();
            string to = (toStatus ?? "").Trim();
            if (from.Length > 0 && to.Length > 0)
                return Clip("Cập nhật đơn giao đồ ăn: " + target + " (" + from + " -> " + to + ")");
            if (to.Length > 0)
                return Clip("Cập nhật đơn giao đồ ăn: " + target + " (" + to + ")");
            return Clip("Cập nhật đơn giao đồ ăn: " + target);
        }

        public static string AppFoodOrderCancelled(
            string platformName,
            string platformOrderId,
            string statusLabel,
            string reason)
        {
            string target = JoinPair(platformName, platformOrderId, " ");
            string label = (statusLabel ?? "").Trim();
            string why = (reason ?? "").Trim();
            string body = label.Length > 0 ? target + " (" + label + ")" : target;
            if (why.Length > 0)
                return Clip("Hủy đơn giao đồ ăn: " + body + " - " + why);
            return Clip("Hủy đơn giao đồ ăn: " + body);
        }

        public static string AppFoodConnectionSaved(string platformName, bool enabled, int alertMinutes)
        {
            return Clip(string.Format(
                CultureInfo.InvariantCulture,
                "Cập nhật kết nối đơn giao đồ ăn: {0} ({1}, cảnh báo {2} phút)",
                (platformName ?? "").Trim(),
                enabled ? "Bật" : "Tắt",
                alertMinutes));
        }

        public static string AppFoodMappingSaved(string platformName, string externalName)
        {
            return Clip("Cập nhật ánh xạ món giao đồ ăn: " + JoinPair(platformName, externalName, " - "));
        }

        public static string AppFoodMappingDeleted(string platformName, string externalName)
        {
            return Clip("Xóa ánh xạ món giao đồ ăn: " + JoinPair(platformName, externalName, " - "));
        }

        // ------------------------------------------------------------------ Dựng câu NOTE (Đặt bàn & Cách đặt)

        public static string BookingSaved(bool isNew, string number, string customerName, int roomCount)
        {
            string target = FormatBookingTarget(number, customerName);
            string suffix = roomCount > 1
                ? string.Format(CultureInfo.InvariantCulture, " ({0} phòng)", roomCount)
                : "";
            return Clip((isNew ? "Thêm mới đặt bàn: " : "Cập nhật đặt bàn: ") + target + suffix);
        }

        public static string BookingCancelled(string number, string customerName)
        {
            return Clip("Hủy đặt bàn: " + FormatBookingTarget(number, customerName));
        }

        public static string BookingDragMoved(string number, string customerName, string targetRoomName)
        {
            string target = FormatBookingTarget(number, customerName);
            string room = (targetRoomName ?? "").Trim();
            if (room.Length > 0)
                return Clip("Cập nhật lịch đặt bàn: " + target + " -> " + room);
            return Clip("Cập nhật lịch đặt bàn: " + target);
        }

        public static string BookingMethodSaved(bool isNew, string name)
        {
            return Clip((isNew ? "Thêm mới cách đặt bàn: " : "Cập nhật cách đặt bàn: ") + (name ?? "").Trim());
        }

        public static string BookingMethodDeleted(string name)
        {
            return Clip("Xóa cách đặt bàn: " + (name ?? "").Trim());
        }

        // ------------------------------------------------------------------ Dựng câu NOTE (Trạm bếp)

        public static string KitchenStationSaved(bool isNew, string stationName)
        {
            return Clip((isNew ? "Thêm mới trạm bếp: " : "Cập nhật trạm bếp: ") + (stationName ?? "").Trim());
        }

        public static string KitchenStationDeleted(string stationName)
        {
            return Clip("Xóa trạm bếp: " + (stationName ?? "").Trim());
        }

        public static string KitchenStationMoved(string stationName)
        {
            return Clip("Cập nhật thứ tự trạm bếp: " + (stationName ?? "").Trim());
        }

        public static string KitchenStationGroupSettingSaved(string groupLabel)
        {
            return Clip("Cập nhật cấu hình trạm bếp nhóm hàng: " + (groupLabel ?? "").Trim());
        }

        // ------------------------------------------------------------------ Dựng câu NOTE (Ghi chú & Thư viện ảnh)

        public static string QuickNoteCreated(string title)
        {
            return Clip("Thêm mới ghi chú nhanh: " + NormalizeTitle(title));
        }

        public static string QuickNoteUpdated(string title)
        {
            return Clip("Cập nhật ghi chú nhanh: " + NormalizeTitle(title));
        }

        public static string QuickNoteDeleted(string title)
        {
            return Clip("Xóa ghi chú nhanh: " + NormalizeTitle(title));
        }

        public static string LineNoteAdded(string name)
        {
            return Clip("Thêm mới ghi chú món: " + (name ?? "").Trim());
        }

        public static string LineNoteRenamed(string name)
        {
            return Clip("Cập nhật ghi chú món: " + (name ?? "").Trim());
        }

        public static string LineNoteDeleted(string name)
        {
            return Clip("Xóa ghi chú món: " + (name ?? "").Trim());
        }

        public static string ImageAdded(string name)
        {
            return Clip("Thêm mới ảnh thư viện: " + (name ?? "").Trim());
        }

        public static string ImageReplaced(string name)
        {
            return Clip("Cập nhật ảnh thư viện: " + (name ?? "").Trim());
        }

        public static string ImageRenamed(string name)
        {
            return Clip("Cập nhật tên ảnh thư viện: " + (name ?? "").Trim());
        }

        public static string ImageDeleted(string name)
        {
            return Clip("Xóa ảnh thư viện: " + (name ?? "").Trim());
        }

        // ------------------------------------------------------------------ Dựng ActivityLogEntry (Đặt bàn, Ghi chú, Ảnh)

        public static List<ActivityLogEntry> BookingSavedEntries(
            string databasePath,
            UserSession session,
            bool isNew,
            string bookingId,
            string number,
            string customerName,
            int roomCount)
        {
            string target = FormatBookingTarget(number, customerName);
            return SingleEntry(databasePath, session, FuncBooking, bookingId, target, BookingSaved(isNew, number, customerName, roomCount));
        }

        public static List<ActivityLogEntry> BookingCancelledEntries(
            string databasePath,
            UserSession session,
            string bookingId,
            string number,
            string customerName)
        {
            string target = FormatBookingTarget(number, customerName);
            return SingleEntry(databasePath, session, FuncBooking, bookingId, target, BookingCancelled(number, customerName));
        }

        public static List<ActivityLogEntry> BookingDragMovedEntries(
            string databasePath,
            UserSession session,
            string bookingId,
            string number,
            string customerName,
            string targetRoomName)
        {
            string target = FormatBookingTarget(number, customerName);
            return SingleEntry(databasePath, session, FuncBooking, bookingId, target, BookingDragMoved(number, customerName, targetRoomName));
        }

        public static List<ActivityLogEntry> BookingMethodSavedEntries(
            string databasePath,
            UserSession session,
            bool isNew,
            string methodId,
            string name)
        {
            return SingleEntry(databasePath, session, FuncBookingMethod, methodId, name, BookingMethodSaved(isNew, name));
        }

        public static List<ActivityLogEntry> BookingMethodDeletedEntries(
            string databasePath,
            UserSession session,
            string methodId,
            string name)
        {
            return SingleEntry(databasePath, session, FuncBookingMethod, methodId, name, BookingMethodDeleted(name));
        }

        public static List<ActivityLogEntry> QuickNoteCreatedEntries(
            string databasePath,
            UserSession session,
            string noteId,
            string title)
        {
            string label = NormalizeTitle(title);
            return SingleEntry(databasePath, session, FuncQuickNote, noteId, label, QuickNoteCreated(title));
        }

        public static List<ActivityLogEntry> QuickNoteUpdatedEntries(
            string databasePath,
            UserSession session,
            string noteId,
            string title)
        {
            string label = NormalizeTitle(title);
            return SingleEntry(databasePath, session, FuncQuickNote, noteId, label, QuickNoteUpdated(title));
        }

        public static List<ActivityLogEntry> QuickNoteDeletedEntries(
            string databasePath,
            UserSession session,
            string noteId,
            string title)
        {
            string label = NormalizeTitle(title);
            return SingleEntry(databasePath, session, FuncQuickNote, noteId, label, QuickNoteDeleted(title));
        }

        public static List<ActivityLogEntry> LineNoteAddedEntries(
            string databasePath,
            UserSession session,
            string noteId,
            string name)
        {
            return SingleEntry(databasePath, session, FuncLineNote, noteId, name, LineNoteAdded(name));
        }

        public static List<ActivityLogEntry> LineNoteRenamedEntries(
            string databasePath,
            UserSession session,
            string noteId,
            string name)
        {
            return SingleEntry(databasePath, session, FuncLineNote, noteId, name, LineNoteRenamed(name));
        }

        public static List<ActivityLogEntry> LineNoteDeletedEntries(
            string databasePath,
            UserSession session,
            string noteId,
            string name)
        {
            return SingleEntry(databasePath, session, FuncLineNote, noteId, name, LineNoteDeleted(name));
        }

        public static List<ActivityLogEntry> ImageAddedEntries(
            string databasePath,
            UserSession session,
            string imageId,
            string name)
        {
            return SingleEntry(databasePath, session, FuncImageLibrary, imageId, name, ImageAdded(name));
        }

        public static List<ActivityLogEntry> ImageReplacedEntries(
            string databasePath,
            UserSession session,
            string imageId,
            string name)
        {
            return SingleEntry(databasePath, session, FuncImageLibrary, imageId, name, ImageReplaced(name));
        }

        public static List<ActivityLogEntry> ImageRenamedEntries(
            string databasePath,
            UserSession session,
            string imageId,
            string name)
        {
            return SingleEntry(databasePath, session, FuncImageLibrary, imageId, name, ImageRenamed(name));
        }

        public static List<ActivityLogEntry> ImageDeletedEntries(
            string databasePath,
            UserSession session,
            string imageId,
            string name)
        {
            return SingleEntry(databasePath, session, FuncImageLibrary, imageId, name, ImageDeleted(name));
        }

        // ------------------------------------------------------------------ Phụ trợ định dạng

        private static string JoinPair(string left, string right, string separator)
        {
            string a = (left ?? "").Trim();
            string b = (right ?? "").Trim();
            if (a.Length > 0 && b.Length > 0)
                return a + separator + b;
            return a.Length > 0 ? a : b;
        }

        private static string FormatBookingTarget(string number, string customerName)
        {
            string num = (number ?? "").Trim();
            string cust = (customerName ?? "").Trim();
            if (num.Length > 0 && cust.Length > 0)
                return num + " (" + cust + ")";
            return num.Length > 0 ? num : cust;
        }

        public static string ExtractQuickNoteTitle(string plainText)
        {
            if (string.IsNullOrWhiteSpace(plainText))
                return "";
            string[] lines = plainText.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.Length > 0)
                    return line.Length > 60 ? line.Substring(0, 60) : line;
            }
            return "";
        }

        private static string NormalizeTitle(string title)
        {
            string t = (title ?? "").Trim();
            return t.Length > 0 ? t : "(không tiêu đề)";
        }
    }
}
