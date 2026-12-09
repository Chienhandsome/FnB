using System;
using System.Collections.Generic;
using System.Net;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.Services.Remote
{
    /// <summary>
    /// Các lệnh đọc thực đơn, ảnh nhóm/món (có cache 10 phút) và danh mục ghi chú nhanh (chỉ đọc).
    /// </summary>
    internal sealed partial class RemoteOrderRouter
    {
        private static readonly TimeSpan ImageCacheTtl = TimeSpan.FromMinutes(10);
        // Ảnh PNG 1×1 trong suốt hợp lệ: trả về khi không tìm thấy ảnh để trình duyệt không báo lỗi.
        internal static readonly byte[] EmptyPngBytes = Convert.FromBase64String(
            "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNkYAAAAAYAAjCB0C8AAAAASUVORK5CYII=");

        private readonly object _imgCacheLock = new object();
        private Dictionary<string, byte[]> _imgCache;
        private DateTime _imgCacheLoadedAt = DateTime.MinValue;

        private void HandleGetMenu(RemoteSession session, HttpListenerRequest req, HttpListenerResponse res)
        {
            var svc = CreateTableService(session, GetClientIp(req));
            bool canViewPrice = svc.CanViewPrice();
            bool canEditUnitPrice = svc.CanEditUnitPrice();

            string priceLevelId = "1";
            string tableId = (req.QueryString["tableId"] ?? "").Trim();
            if (tableId.Length > 0)
            {
                ServiceTableInfo tbl;
                bool forbidden;
                if (TryLoadAllowedTable(svc, tableId, out tbl, out forbidden) && tbl != null && !string.IsNullOrEmpty(tbl.AreaPriceLevelId))
                    priceLevelId = tbl.AreaPriceLevelId;
            }

            List<ProductGroupRow> rawGroups = svc.LoadMenuGroups();
            List<ServiceMenuItem> rawItems = svc.LoadMenuItems();
            List<LookupItem> rawUnits = svc.LoadUnits();

            var groups = new List<object>(rawGroups.Count);
            for (int i = 0; i < rawGroups.Count; i++)
            {
                ProductGroupRow g = rawGroups[i];
                groups.Add(new
                {
                    id = g.Id ?? "",
                    name = g.Name ?? "",
                    parentId = g.ParentId ?? "",
                    imageId = g.ImageId ?? ""
                });
            }

            var items = new List<object>(rawItems.Count);
            for (int i = 0; i < rawItems.Count; i++)
            {
                ServiceMenuItem it = rawItems[i];
                // Bỏ món nguyên liệu giống desktop (LoadMenuItems đã lọc loại '2'; kiểm thêm phòng trường hợp nhóm nguyên liệu '4').
                if (it.ProductTypeId == ProductRules.TypeMaterial || string.Equals(it.DrinkTypeId, "4", StringComparison.Ordinal))
                    continue;

                decimal? price = canViewPrice ? (decimal?)OrderCalculator.ResolveAreaPrice(it, priceLevelId) : null;
                items.Add(new
                {
                    id = it.Id ?? "",
                    code = it.Code ?? "",
                    name = it.Name ?? "",
                    groupId = it.GroupId ?? "",
                    unitId = it.UnitId ?? "",
                    unitName = it.UnitName ?? "",
                    price = price,
                    isOpen = it.ProductTypeId == ProductRules.TypeOpen,
                    isComboOpen = it.ProductTypeId == ProductRules.TypeComboOpen,
                    isPriceByTime = it.PriceByTime,
                    tempLocked = it.TempLocked,
                    imageId = ""
                });
            }

            var units = new List<object>(rawUnits.Count);
            for (int i = 0; i < rawUnits.Count; i++)
            {
                LookupItem u = rawUnits[i];
                units.Add(new { id = u.Id ?? "", name = u.Name ?? "" });
            }

            WriteJson(res, 200, true, new
            {
                canViewPrice = canViewPrice,
                canEditUnitPrice = canEditUnitPrice,
                groups = groups,
                items = items,
                units = units
            }, "");
        }

        private void HandleGetImage(RemoteSession session, HttpListenerRequest req, HttpListenerResponse res)
        {
            string id = (req.QueryString["id"] ?? "").Trim();
            if (id.Length == 0)
            {
                WriteBytes(res, 200, "image/png", EmptyPngBytes, "private, max-age=3600");
                return;
            }

            byte[] bytes = GetCachedImage(session, id);
            if (bytes != null && bytes.Length > 0)
            {
                WriteBytes(res, 200, DetectImageContentType(bytes), bytes, "private, max-age=3600");
                return;
            }

            WriteBytes(res, 200, "image/png", EmptyPngBytes, "private, max-age=3600");
        }

        private byte[] GetCachedImage(RemoteSession session, string id)
        {
            DateTime now = DateTime.UtcNow;
            lock (_imgCacheLock)
            {
                if (_imgCache == null || (now - _imgCacheLoadedAt) > ImageCacheTtl)
                {
                    var map = new Dictionary<string, byte[]>(StringComparer.OrdinalIgnoreCase);
                    try
                    {
                        var svc = new TableService(session.User);
                        List<ImageRecord> records = svc.LoadMenuImages();
                        for (int i = 0; i < records.Count; i++)
                        {
                            ImageRecord r = records[i];
                            if (r != null && !string.IsNullOrEmpty(r.Id) && r.Data != null && r.Data.Length > 0)
                                map[r.Id] = r.Data;
                        }
                    }
                    catch
                    {
                    }
                    _imgCache = map;
                    _imgCacheLoadedAt = now;
                }

                byte[] found;
                return _imgCache.TryGetValue(id, out found) ? found : null;
            }
        }

        private void HandleGetNotes(HttpListenerResponse res)
        {
            List<LineNoteNode> raw = new LineNoteService(_databasePath).LoadAll();
            var list = new List<object>(raw.Count);
            for (int i = 0; i < raw.Count; i++)
            {
                LineNoteNode n = raw[i];
                list.Add(new
                {
                    id = n.Id ?? "",
                    parentId = n.ParentId ?? "",
                    name = n.Name ?? ""
                });
            }
            WriteJson(res, 200, true, list, "");
        }
    }
}
