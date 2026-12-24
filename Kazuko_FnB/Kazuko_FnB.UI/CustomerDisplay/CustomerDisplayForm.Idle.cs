using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using Kazuko_FnB.Services.CustomerDisplay;
using Kazuko_FnB.Services.Tv;
using Kazuko_FnB.Services;
using Kazuko_FnB.Theme;

namespace Kazuko_FnB.UI.CustomerDisplay
{
    /// <summary>
    /// Phần chiếu ảnh lúc rảnh cho cửa sổ màn hình phụ WinForms (màn 2) khi bật "Lúc rảnh chiếu danh sách phát"
    /// (docs/specs/tv-quang-cao/nghiep-vu.md §7). Chỉ chiếu ảnh (bỏ qua clip), đọc file ngoài luồng UI qua MemoryStream
    /// để không khóa file trên đĩa, và giải phóng Image cũ mỗi lần chuyển.
    /// </summary>
    internal sealed partial class CustomerDisplayForm
    {
        private sealed class IdleImageSlide
        {
            public string MediaId;
            public string FilePath;
            public int Seconds;
        }

        private Timer _idleSlideTimer;
        private Timer _idleRefreshTimer;
        private List<IdleImageSlide> _idleSlides = new List<IdleImageSlide>();
        private int _idleSlideIndex = -1;
        private Bitmap _idleSlideBitmap;
        private string _idleCurrentMediaId = "";
        private string _idleActivePlaylistId = "";
        private int _idleGeneration;
        private bool _idleActive;

        private void SyncIdleSlideshow()
        {
            CustomerDisplayState st = _state;
            CustomerDisplayContentOptions content = st != null ? st.Content : null;
            bool wantSlideshow = EffectiveMode() == CustomerDisplayMode.Idle
                && content != null
                && content.IdlePlaylistEnabled && FeatureGate.Has(FeaturePart.Tv);

            if (!wantSlideshow)
            {
                StopIdleSlideshow();
                return;
            }

            string targetPlaylistId = content.IdlePlaylistId ?? "";
            bool playlistChanged = !string.Equals(_idleActivePlaylistId, targetPlaylistId, StringComparison.OrdinalIgnoreCase);

            if (!_idleActive || playlistChanged)
            {
                _idleActive = true;
                _idleActivePlaylistId = targetPlaylistId;
                _idleSlideIndex = -1;
                EnsureIdleTimers();
                _idleRefreshTimer.Start();
                ReloadIdleSlidesAsync(targetPlaylistId, true);
            }
        }

        private void EnsureIdleTimers()
        {
            if (_idleSlideTimer == null)
            {
                _idleSlideTimer = new Timer { Interval = TvPlaylistItem.DefaultImageSeconds * 1000 };
                _idleSlideTimer.Tick += OnIdleSlideTick;
                HandleCreated += OnIdleHandleCreated;
            }
            if (_idleRefreshTimer == null)
            {
                _idleRefreshTimer = new Timer { Interval = 30000 };
                _idleRefreshTimer.Tick += OnIdleRefreshTick;
            }
        }

        private void OnIdleHandleCreated(object sender, EventArgs e)
        {
            if (_idleActive && _idleSlideBitmap == null && !IsDisposed && !Disposing)
                ReloadIdleSlidesAsync(_idleActivePlaylistId, true);
        }

        private void OnIdleRefreshTick(object sender, EventArgs e)
        {
            if (!_idleActive || IsDisposed || Disposing)
                return;
            ReloadIdleSlidesAsync(_idleActivePlaylistId, false);
        }

        private void OnIdleSlideTick(object sender, EventArgs e)
        {
            if (!_idleActive || IsDisposed || Disposing)
                return;
            AdvanceIdleSlide();
        }

        private void ReloadIdleSlidesAsync(string playlistId, bool startImmediately)
        {
            string dbPath = _hub != null ? _hub.DatabasePath : "";
            int gen = ++_idleGeneration;

            Task.Run(delegate
            {
                List<IdleImageSlide> loaded = LoadPlayableImageSlides(dbPath, playlistId, DateTime.Now);
                PostIdleToUi(delegate
                {
                    if (!_idleActive || gen != _idleGeneration)
                        return;

                    _idleSlides = loaded;
                    if (_idleSlides.Count == 0)
                    {
                        if (_idleSlideTimer != null)
                            _idleSlideTimer.Stop();
                        DisposeIdleBitmap();
                        Invalidate();
                        return;
                    }

                    if (startImmediately || _idleSlideBitmap == null)
                    {
                        _idleSlideIndex = -1;
                        AdvanceIdleSlide();
                    }
                    else if (_idleSlideIndex >= _idleSlides.Count)
                    {
                        _idleSlideIndex = _idleSlides.Count - 1;
                    }
                });
            });
        }

        private void AdvanceIdleSlide()
        {
            if (!_idleActive || _idleSlides == null || _idleSlides.Count == 0)
            {
                if (_idleSlideTimer != null)
                    _idleSlideTimer.Stop();
                DisposeIdleBitmap();
                Invalidate();
                return;
            }

            _idleSlideIndex = (_idleSlideIndex + 1) % _idleSlides.Count;
            IdleImageSlide slide = _idleSlides[_idleSlideIndex];
            int delayMs = TvPlaylistItem.ClampImageSeconds(slide.Seconds) * 1000;

            EnsureIdleTimers();
            _idleSlideTimer.Stop();
            _idleSlideTimer.Interval = delayMs;
            _idleSlideTimer.Start();

            if (_idleSlideBitmap != null && string.Equals(_idleCurrentMediaId, slide.MediaId, StringComparison.OrdinalIgnoreCase))
            {
                Invalidate();
                return;
            }

            int gen = _idleGeneration;
            string path = slide.FilePath;
            string mediaId = slide.MediaId;

            Task.Run(delegate
            {
                Bitmap decoded = TryLoadBitmapWithoutLock(path);
                PostIdleToUi(delegate
                {
                    if (!_idleActive || gen != _idleGeneration)
                    {
                        if (decoded != null)
                            decoded.Dispose();
                        return;
                    }
                    if (decoded == null)
                    {
                        if (_idleSlides.Count > 1)
                            AdvanceIdleSlide();
                        return;
                    }
                    DisposeIdleBitmap();
                    _idleSlideBitmap = decoded;
                    _idleCurrentMediaId = mediaId;
                    Invalidate();
                });
            });
        }

        private bool TryPaintIdleSlideshow(Graphics g, ThemeTokens t, CustomerDisplayState st, float u)
        {
            if (!_idleActive || _idleSlideBitmap == null)
                return false;

            CustomerDisplayStoreInfo store = st.Store ?? new CustomerDisplayStoreInfo();
            CustomerDisplayContentOptions content = st.Content ?? CustomerDisplayContentOptions.FromSettings(null);

            string storeName = content.ShowStoreName ? (store.Name ?? "").Trim() : "";
            string greeting = (content.Greeting ?? "").Trim();
            bool hasBar = storeName.Length > 0 || greeting.Length > 0;
            int barH = hasBar ? Math.Max(46, (int)(66 * u)) : 0;

            var stageRect = new Rectangle(0, 0, ClientSize.Width, Math.Max(40, ClientSize.Height - barH));
            DrawImageFitted(g, _idleSlideBitmap, stageRect);

            if (hasBar)
            {
                var barRect = new Rectangle(0, stageRect.Bottom, ClientSize.Width, Math.Max(0, ClientSize.Height - stageRect.Bottom));
                using (var br = new SolidBrush(t.Primary))
                    g.FillRectangle(br, barRect);

                int padX = (int)(24 * u);
                int innerW = Math.Max(60, barRect.Width - padX * 2);
                using (var storeFont = new Font(ThemeManager.HeadingFontName, Math.Max(14f, 20f * u), FontStyle.Bold))
                using (var greetFont = new Font(ThemeManager.BodyFontName, Math.Max(13f, 18f * u), FontStyle.Bold))
                {
                    if (storeName.Length > 0 && greeting.Length > 0)
                    {
                        int leftW = (int)(innerW * 0.45f);
                        int rightW = Math.Max(60, innerW - leftW - (int)(16 * u));
                        TextRenderer.DrawText(g, storeName, storeFont,
                            new Rectangle(padX, barRect.Y, leftW, barRect.Height), t.OnPrimary,
                            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                        TextRenderer.DrawText(g, greeting, greetFont,
                            new Rectangle(barRect.Right - padX - rightW, barRect.Y, rightW, barRect.Height), t.OnPrimary,
                            TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                    }
                    else
                    {
                        string only = storeName.Length > 0 ? storeName : greeting;
                        Font f = storeName.Length > 0 ? storeFont : greetFont;
                        TextRenderer.DrawText(g, only, f,
                            new Rectangle(padX, barRect.Y, innerW, barRect.Height), t.OnPrimary,
                            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                    }
                }
            }

            return true;
        }

        private void StopIdleSlideshow()
        {
            _idleActive = false;
            _idleGeneration++;
            _idleActivePlaylistId = "";
            _idleSlideIndex = -1;
            _idleSlides = new List<IdleImageSlide>();
            if (_idleSlideTimer != null)
                _idleSlideTimer.Stop();
            if (_idleRefreshTimer != null)
                _idleRefreshTimer.Stop();
            DisposeIdleBitmap();
        }

        private void DisposeIdleSlideshow()
        {
            StopIdleSlideshow();
            HandleCreated -= OnIdleHandleCreated;
            if (_idleSlideTimer != null)
            {
                _idleSlideTimer.Tick -= OnIdleSlideTick;
                _idleSlideTimer.Dispose();
                _idleSlideTimer = null;
            }
            if (_idleRefreshTimer != null)
            {
                _idleRefreshTimer.Tick -= OnIdleRefreshTick;
                _idleRefreshTimer.Dispose();
                _idleRefreshTimer = null;
            }
        }

        private void DisposeIdleBitmap()
        {
            if (_idleSlideBitmap != null)
            {
                _idleSlideBitmap.Dispose();
                _idleSlideBitmap = null;
            }
            _idleCurrentMediaId = "";
        }

        private void PostIdleToUi(Action action)
        {
            if (IsDisposed || Disposing || !IsHandleCreated)
                return;
            try
            {
                BeginInvoke((Action)delegate
                {
                    if (!IsDisposed && !Disposing)
                        action();
                });
            }
            catch (ObjectDisposedException)
            {
            }
            catch (InvalidOperationException)
            {
            }
        }

        private static List<IdleImageSlide> LoadPlayableImageSlides(string databasePath, string playlistId, DateTime now)
        {
            var result = new List<IdleImageSlide>();
            try
            {
                TvConfig cfg = new TvConfigStore(databasePath).Load();
                var lib = new TvMediaLibrary(databasePath);
                TvPlaylist pl = !string.IsNullOrWhiteSpace(playlistId)
                    ? TvService.FindPlaylist(cfg, playlistId)
                    : null;
                if (pl == null)
                    pl = TvService.FindPlaylist(cfg, TvConfig.DefaultPlaylistId);
                if (pl == null)
                    return result;

                List<TvPlaylistItem> playable = TvScheduleRules.FilterPlayableItems(pl, cfg.Media, m => lib.FileExists(m), now);
                for (int i = 0; i < playable.Count; i++)
                {
                    TvPlaylistItem it = playable[i];
                    TvMedia media = TvService.FindMedia(cfg, it.MediaId);
                    if (media == null || media.Kind != TvMediaKind.Image)
                        continue;
                    string path = lib.GetMediaFilePath(media);
                    if (string.IsNullOrWhiteSpace(path))
                        continue;
                    result.Add(new IdleImageSlide
                    {
                        MediaId = media.Id,
                        FilePath = path,
                        Seconds = TvPlaylistItem.ClampImageSeconds(it.ImageSeconds)
                    });
                }
            }
            catch
            {
            }
            return result;
        }

        private static Bitmap TryLoadBitmapWithoutLock(string filePath)
        {
            if (string.IsNullOrWhiteSpace(filePath) || !File.Exists(filePath))
                return null;
            try
            {
                byte[] bytes = File.ReadAllBytes(filePath);
                if (bytes == null || bytes.Length == 0)
                    return null;
                using (var ms = new MemoryStream(bytes))
                using (Image img = Image.FromStream(ms))
                {
                    return new Bitmap(img);
                }
            }
            catch
            {
                return null;
            }
        }
    }
}
