using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading.Tasks;
using Kazuko_FnB.Services.Tv;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.Tv
{
    /// <summary>Bộ nhớ đệm ảnh thu nhỏ và tải thumbnail bất đồng bộ trên luồng nền (không khóa file đĩa).</summary>
    internal sealed partial class TvAdminView
    {
        private readonly Dictionary<string, Bitmap> _thumbCache = new Dictionary<string, Bitmap>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _thumbAttempted = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private Bitmap _iconImage;
        private Bitmap _iconClip;
        private Bitmap _iconMusic;
        private Bitmap _iconMissing;
        private int _thumbGen;

        private Image GetThumbnailForMedia(TvMedia media)
        {
            if (media == null)
                return _iconMissing;
            if (!_service.MediaLibrary.FileExists(media))
                return _iconMissing;
            if (media.Kind == TvMediaKind.Clip)
                return _iconClip;
            if (media.Kind == TvMediaKind.Music)
                return _iconMusic;
            Bitmap cached;
            if (_thumbCache.TryGetValue(media.Id, out cached) && cached != null)
                return cached;
            return _iconImage;
        }

        private void QueueThumbnailsAsync(IList<TvMedia> list)
        {
            if (list == null || list.Count == 0)
                return;
            var toLoad = new List<KeyValuePair<string, string>>();
            for (int i = 0; i < list.Count; i++)
            {
                TvMedia m = list[i];
                if (m == null || m.Kind != TvMediaKind.Image)
                    continue;
                if (_thumbAttempted.Contains(m.Id))
                    continue;
                string path = _service.MediaLibrary.GetMediaFilePath(m);
                if (path.Length == 0)
                    continue;
                _thumbAttempted.Add(m.Id);
                toLoad.Add(new KeyValuePair<string, string>(m.Id, path));
            }
            if (toLoad.Count == 0)
                return;

            int gen = ++_thumbGen;
            int thumbSize = Math.Max(36, (int)Math.Round(42 * _scale));
            Task.Run(delegate
            {
                for (int i = 0; i < toLoad.Count; i++)
                {
                    if (IsDisposed || Disposing || gen != _thumbGen)
                        return;
                    string id = toLoad[i].Key;
                    Bitmap bmp = TvUiHelpers.LoadThumbnail(toLoad[i].Value, thumbSize, thumbSize);
                    if (bmp == null)
                        continue;
                    PostToUi(delegate
                    {
                        if (IsDisposed || Disposing)
                        {
                            bmp.Dispose();
                            return;
                        }
                        Bitmap old;
                        if (_thumbCache.TryGetValue(id, out old) && old != null)
                            old.Dispose();
                        _thumbCache[id] = bmp;
                        ApplyLoadedThumbnailToGrids(id, bmp);
                    });
                }
            });
        }

        private void ApplyLoadedThumbnailToGrids(string mediaId, Bitmap bmp)
        {
            for (int i = 0; i < _libraryGrid.Rows.Count; i++)
            {
                var m = _libraryGrid.Rows[i].Tag as TvMedia;
                if (m != null && string.Equals(m.Id, mediaId, StringComparison.OrdinalIgnoreCase))
                    _libraryGrid.Rows[i].Cells["colThumb"].Value = bmp;
            }
            for (int i = 0; i < _plItemsGrid.Rows.Count; i++)
            {
                var item = _plItemsGrid.Rows[i].Tag as TvPlaylistItem;
                if (item != null && string.Equals(item.MediaId, mediaId, StringComparison.OrdinalIgnoreCase))
                    _plItemsGrid.Rows[i].Cells["colThumb"].Value = bmp;
            }
        }

        private void RemoveCachedThumbnail(string mediaId)
        {
            if (string.IsNullOrEmpty(mediaId))
                return;
            _thumbAttempted.Remove(mediaId);
            Bitmap old;
            if (_thumbCache.TryGetValue(mediaId, out old))
            {
                _thumbCache.Remove(mediaId);
                if (old != null)
                    old.Dispose();
            }
        }

        private void RebuildFallbackIcons(ThemeTokens t)
        {
            int sz = Math.Max(32, (int)Math.Round(38 * _scale));
            Bitmap oldImg = _iconImage;
            Bitmap oldClip = _iconClip;
            Bitmap oldMusic = _iconMusic;
            Bitmap oldMiss = _iconMissing;

            _iconImage = TvUiHelpers.BuildKindIcon(TvMediaKind.Image, false, t, sz);
            _iconClip = TvUiHelpers.BuildKindIcon(TvMediaKind.Clip, false, t, sz);
            _iconMusic = TvUiHelpers.BuildKindIcon(TvMediaKind.Music, false, t, sz);
            _iconMissing = TvUiHelpers.BuildKindIcon(TvMediaKind.Image, true, t, sz);

            if (oldImg != null) oldImg.Dispose();
            if (oldClip != null) oldClip.Dispose();
            if (oldMusic != null) oldMusic.Dispose();
            if (oldMiss != null) oldMiss.Dispose();
        }

        private void DisposeThumbnails()
        {
            _libraryGrid.Rows.Clear();
            _plItemsGrid.Rows.Clear();

            foreach (Bitmap bmp in _thumbCache.Values)
            {
                if (bmp != null)
                    bmp.Dispose();
            }
            _thumbCache.Clear();

            if (_iconImage != null) { _iconImage.Dispose(); _iconImage = null; }
            if (_iconClip != null) { _iconClip.Dispose(); _iconClip = null; }
            if (_iconMusic != null) { _iconMusic.Dispose(); _iconMusic = null; }
            if (_iconMissing != null) { _iconMissing.Dispose(); _iconMissing = null; }
        }
    }
}
