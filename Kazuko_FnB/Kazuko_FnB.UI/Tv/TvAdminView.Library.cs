using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Kazuko_FnB.Services.Tv;
using Kazuko_FnB.Theme;
using Kazuko_FnB.UI.Controls;
using Kazuko_FnB.UI.Dialogs;
using Kazuko_FnB.Domain;

namespace Kazuko_FnB.UI.Tv
{
    /// <summary>
    /// Tab 2 — Thư viện media: lọc theo loại, lưới có ảnh thu nhỏ bất đồng bộ, Thêm file có tiến độ + hủy,
    /// Đổi tên, Xóa (hỏi khi đang dùng), Xem, Mở thư mục và chân lưới hiển thị dung lượng / giới hạn.
    /// </summary>
    internal sealed partial class TvAdminView
    {
        private readonly FlowLayoutPanel _libToolbar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            WrapContents = false
        };
        private readonly Panel _libProgressPanel = new Panel
        {
            Dock = DockStyle.Top,
            Visible = false
        };
        private readonly Label _lblImportProgress = new Label
        {
            Dock = DockStyle.Top,
            AutoSize = false,
            UseMnemonic = false
        };
        private readonly ProgressBar _prgImport = new ProgressBar
        {
            Dock = DockStyle.Fill,
            Minimum = 0,
            Maximum = 100
        };
        private readonly DataGridView _libraryGrid = new DataGridView { Dock = DockStyle.Fill };
        private readonly Label _lblNoMedia = new Label
        {
            AutoSize = false,
            UseMnemonic = false,
            TextAlign = ContentAlignment.MiddleCenter,
            Tag = "muted",
            Text = "Chưa có file media nào. Bấm \"Thêm file…\" để chọn ảnh, clip hoặc nhạc."
        };
        private readonly Label _lblLibFooter = new Label
        {
            Dock = DockStyle.Bottom,
            AutoSize = false,
            UseMnemonic = false,
            Tag = "muted",
            TextAlign = ContentAlignment.MiddleLeft
        };

        private FlatButton _btnLibFilterAll;
        private FlatButton _btnLibFilterImage;
        private FlatButton _btnLibFilterClip;
        private FlatButton _btnLibFilterMusic;
        private FlatButton _btnLibAdd;
        private FlatButton _btnLibRename;
        private FlatButton _btnLibDelete;
        private FlatButton _btnLibView;
        private FlatButton _btnLibOpenFolder;
        private FlatButton _btnCancelImport;

        private TvMediaKind? _libFilter;
        private bool _importing;
        private CancellationTokenSource _importCts;

        private void BuildLibraryTab(float s)
        {
            int pad = (int)Math.Round(8 * s);
            _tabLibrary.Padding = new Padding(pad);

            _libToolbar.Height = (int)Math.Round(44 * s);
            _libToolbar.Padding = new Padding(0, (int)Math.Round(2 * s), 0, (int)Math.Round(6 * s));

            _btnLibFilterAll = RegisterButton(TvUiHelpers.MakeButton(s, _font, "Tất cả", "selected", delegate { SetLibraryFilter(null); }));
            _btnLibFilterImage = RegisterButton(TvUiHelpers.MakeButton(s, _font, "Ảnh", null, delegate { SetLibraryFilter(TvMediaKind.Image); }));
            _btnLibFilterClip = RegisterButton(TvUiHelpers.MakeButton(s, _font, "Clip", null, delegate { SetLibraryFilter(TvMediaKind.Clip); }));
            _btnLibFilterMusic = RegisterButton(TvUiHelpers.MakeButton(s, _font, "Nhạc", null, delegate { SetLibraryFilter(TvMediaKind.Music); }));

            var sep = new Panel { Width = (int)Math.Round(12 * s), Height = 1, Margin = new Padding(0) };

            _btnLibAdd = RegisterButton(TvUiHelpers.MakeButton(s, _font, "Thêm file…", "primary", delegate { OnAddMediaFilesClick(); }));
            _btnLibRename = RegisterButton(TvUiHelpers.MakeButton(s, _font, "Đổi tên", null, delegate { OnRenameMediaClick(); }));
            _btnLibDelete = RegisterButton(TvUiHelpers.MakeButton(s, _font, "Xóa", "danger", delegate { OnDeleteMediaClick(); }));
            _btnLibView = RegisterButton(TvUiHelpers.MakeButton(s, _font, "Xem", null, delegate { OnViewMediaClick(); }));
            _btnLibOpenFolder = RegisterButton(TvUiHelpers.MakeButton(s, _font, "Mở thư mục", null, delegate { OnOpenMediaFolderClick(); }));

            _libToolbar.Controls.Add(_btnLibFilterAll);
            _libToolbar.Controls.Add(_btnLibFilterImage);
            _libToolbar.Controls.Add(_btnLibFilterClip);
            _libToolbar.Controls.Add(_btnLibFilterMusic);
            _libToolbar.Controls.Add(sep);
            _libToolbar.Controls.Add(_btnLibAdd);
            _libToolbar.Controls.Add(_btnLibRename);
            _libToolbar.Controls.Add(_btnLibDelete);
            _libToolbar.Controls.Add(_btnLibView);
            _libToolbar.Controls.Add(_btnLibOpenFolder);

            _libProgressPanel.Height = (int)Math.Round(56 * s);
            _libProgressPanel.Padding = new Padding(0, (int)Math.Round(2 * s), 0, (int)Math.Round(6 * s));
            _lblImportProgress.Font = _smallFont;
            _lblImportProgress.Height = (int)Math.Round(20 * s);
            _btnCancelImport = RegisterButton(TvUiHelpers.MakeButton(s, _font, "Hủy", "danger", delegate { CancelActiveImport(); }));
            _btnCancelImport.Dock = DockStyle.Right;
            _btnCancelImport.Margin = new Padding((int)Math.Round(8 * s), 0, 0, 0);

            var prgRow = new Panel { Dock = DockStyle.Fill };
            prgRow.Controls.Add(_prgImport);
            prgRow.Controls.Add(_btnCancelImport);
            _prgImport.BringToFront();
            _libProgressPanel.Controls.Add(prgRow);
            _libProgressPanel.Controls.Add(_lblImportProgress);
            prgRow.BringToFront();

            TvUiHelpers.StyleGrid(_libraryGrid, s, _font, 48);
            _libraryGrid.Columns.Add(TvUiHelpers.ThumbColumn(s, "colThumb", 56));
            _libraryGrid.Columns.Add(TvUiHelpers.TextColumn(s, "colName", "Tên", 260, true));
            _libraryGrid.Columns.Add(TvUiHelpers.TextColumn(s, "colKind", "Loại", 76));
            _libraryGrid.Columns.Add(TvUiHelpers.TextColumn(s, "colSize", "Dung lượng", 96));
            _libraryGrid.Columns.Add(TvUiHelpers.TextColumn(s, "colDuration", "Thời lượng", 88));
            _libraryGrid.Columns.Add(TvUiHelpers.TextColumn(s, "colAdded", "Ngày thêm", 136));
            _libraryGrid.Columns.Add(TvUiHelpers.TextColumn(s, "colUsed", "Đang dùng ở", 120));

            _libraryGrid.SelectionChanged += delegate { UpdateLibraryActionButtons(); };
            _libraryGrid.CellDoubleClick += delegate (object sender, DataGridViewCellEventArgs e)
            {
                if (e.RowIndex >= 0)
                    OnViewMediaClick();
            };
            _libraryGrid.Resize += delegate { LayoutEmptyOverlay(_libraryGrid, _lblNoMedia); };

            _lblNoMedia.Font = _font;
            _libraryGrid.Controls.Add(_lblNoMedia);

            _lblLibFooter.Font = _smallFont;
            _lblLibFooter.Height = (int)Math.Round(26 * s);

            _tabLibrary.Controls.Add(_libraryGrid);
            _tabLibrary.Controls.Add(_lblLibFooter);
            _tabLibrary.Controls.Add(_libProgressPanel);
            _tabLibrary.Controls.Add(_libToolbar);
            _libraryGrid.BringToFront();
        }

        private void SetLibraryFilter(TvMediaKind? kind)
        {
            _libFilter = kind;
            _btnLibFilterAll.Tag = kind == null ? "selected" : null;
            _btnLibFilterImage.Tag = kind == TvMediaKind.Image ? "selected" : null;
            _btnLibFilterClip.Tag = kind == TvMediaKind.Clip ? "selected" : null;
            _btnLibFilterMusic.Tag = kind == TvMediaKind.Music ? "selected" : null;

            ThemeTokens t = ThemeManager.Current;
            ThemeApplier.ApplyButton(_btnLibFilterAll, t, _btnLibFilterAll.Tag as string);
            ThemeApplier.ApplyButton(_btnLibFilterImage, t, _btnLibFilterImage.Tag as string);
            ThemeApplier.ApplyButton(_btnLibFilterClip, t, _btnLibFilterClip.Tag as string);
            ThemeApplier.ApplyButton(_btnLibFilterMusic, t, _btnLibFilterMusic.Tag as string);
            RefreshLibraryGrid();
        }

        private void RefreshLibraryGrid()
        {
            if (_config == null)
                return;
            string keepId = SelectedMediaId();
            _libraryGrid.Rows.Clear();
            ThemeTokens t = ThemeManager.Current;
            int restoreIdx = -1;
            var visibleImages = new List<TvMedia>();

            for (int i = 0; i < _config.Media.Count; i++)
            {
                TvMedia m = _config.Media[i];
                if (_libFilter.HasValue && m.Kind != _libFilter.Value)
                    continue;

                bool missing = !_service.MediaLibrary.FileExists(m);
                string displayName = missing ? m.DisplayName + " (Thiếu file)" : m.DisplayName;
                string addedText = m.AddedAt == DateTime.MinValue
                    ? ""
                    : m.AddedAt.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);
                int usedCount = TvService.GetPlaylistNamesUsingMedia(_config, m.Id).Count;
                string usedText = usedCount > 0 ? usedCount + " danh sách" : "—";

                int idx = _libraryGrid.Rows.Add(
                    GetThumbnailForMedia(m),
                    displayName,
                    TvMediaRules.KindLabel(m.Kind),
                    missing ? "Thiếu file" : TvMediaRules.FormatSize(m.SizeBytes),
                    TvMediaRules.FormatDuration(m.DurationSeconds),
                    addedText,
                    usedText);
                _libraryGrid.Rows[idx].Tag = m;
                if (missing)
                {
                    _libraryGrid.Rows[idx].Cells["colName"].Style.ForeColor = t.Danger;
                    _libraryGrid.Rows[idx].Cells["colSize"].Style.ForeColor = t.Danger;
                }
                else if (m.Kind == TvMediaKind.Image)
                {
                    visibleImages.Add(m);
                }

                if (keepId != null && string.Equals(m.Id, keepId, StringComparison.OrdinalIgnoreCase))
                    restoreIdx = idx;
            }

            if (restoreIdx >= 0 && restoreIdx < _libraryGrid.Rows.Count)
                _libraryGrid.Rows[restoreIdx].Selected = true;

            _lblNoMedia.Visible = _libraryGrid.Rows.Count == 0;
            LayoutEmptyOverlay(_libraryGrid, _lblNoMedia);
            UpdateLibraryFooter();
            UpdateLibraryActionButtons();
            QueueThumbnailsAsync(visibleImages);
        }

        private void UpdateLibraryFooter()
        {
            int imgCount = 0;
            int clipCount = 0;
            int musicCount = 0;
            long totalBytes = 0;
            for (int i = 0; i < _config.Media.Count; i++)
            {
                TvMedia m = _config.Media[i];
                if (m.Kind == TvMediaKind.Image) imgCount++;
                else if (m.Kind == TvMediaKind.Clip) clipCount++;
                else if (m.Kind == TvMediaKind.Music) musicCount++;
                if (m.SizeBytes > 0)
                    totalBytes += m.SizeBytes;
            }
            _lblLibFooter.Text = string.Format(
                "Tổng dung lượng: {0} / 4 GB   ·   Ảnh: {1}/{2}   ·   Clip: {3}/{4}   ·   Nhạc: {5}/{6}",
                TvMediaRules.FormatSize(totalBytes),
                imgCount, TvMediaRules.MaxImageCount,
                clipCount, TvMediaRules.MaxClipCount,
                musicCount, TvMediaRules.MaxMusicCount);
        }

        private TvMedia SelectedMedia()
        {
            if (_libraryGrid.SelectedRows.Count == 0)
                return null;
            return _libraryGrid.SelectedRows[0].Tag as TvMedia;
        }

        private string SelectedMediaId()
        {
            TvMedia m = SelectedMedia();
            return m != null ? m.Id : null;
        }

        private void UpdateLibraryActionButtons()
        {
            bool hasSel = SelectedMedia() != null;
            _btnLibAdd.Enabled = !_importing;
            _btnLibRename.Enabled = !_importing && hasSel;
            _btnLibDelete.Enabled = !_importing && hasSel;
            _btnLibView.Enabled = !_importing && hasSel;
        }

        private void OnAddMediaFilesClick()
        {
            if (_importing)
                return;
            string[] files;
            using (var dlg = new OpenFileDialog
            {
                Title = "Chọn ảnh, clip hoặc nhạc thêm vào thư viện TV",
                Filter = TvMediaRules.OpenFileFilter,
                Multiselect = true
            })
            {
                if (dlg.ShowDialog(FindForm()) != DialogResult.OK || dlg.FileNames == null || dlg.FileNames.Length == 0)
                    return;
                files = dlg.FileNames;
            }

            List<TvMedia> snapshot = new List<TvMedia>(_config.Media.Count);
            for (int i = 0; i < _config.Media.Count; i++)
                snapshot.Add(_config.Media[i].Clone());

            _importing = true;
            _importCts = new CancellationTokenSource();
            CancellationToken token = _importCts.Token;
            _prgImport.Value = 0;
            _lblImportProgress.Text = "Đang kiểm tra và chép " + files.Length + " file…";
            _libProgressPanel.Visible = true;
            UpdateLibraryActionButtons();

            Task.Run(delegate
            {
                TvImportResult result = _service.MediaLibrary.ImportFiles(
                    files,
                    snapshot,
                    prog => PostToUi(delegate
                    {
                        _prgImport.Value = Math.Max(0, Math.Min(100, prog.Percent));
                        _lblImportProgress.Text = string.IsNullOrEmpty(prog.CurrentFileName)
                            ? "Đang hoàn tất…"
                            : string.Format("Đang chép ({0}/{1}): {2} ({3}%)", prog.CurrentIndex, prog.TotalCount, prog.CurrentFileName, prog.Percent);
                    }),
                    token);

                PostToUi(delegate { CompleteImport(result); });
            });
        }

        private void CompleteImport(TvImportResult result)
        {
            _importing = false;
            _libProgressPanel.Visible = false;
            if (_importCts != null)
            {
                _importCts.Dispose();
                _importCts = null;
            }

            try
            {
                if (result != null && result.Added.Count > 0)
                    _service.AddMediaImmediate(_config, result.Added);
            }
            catch (Exception ex)
            {
                Msg.Error(FindForm(), "Đã chép file nhưng không lưu được vào cấu hình: " + UserError.Text(ex));
            }

            RefreshLibraryGrid();
            UpdateLibraryActionButtons();

            if (result == null)
                return;

            if (result.Rejected.Count > 0)
            {
                var sb = new StringBuilder();
                if (result.Added.Count > 0)
                    sb.AppendLine("Đã thêm thành công " + result.Added.Count + " file hợp lệ.");
                sb.AppendLine("Có " + result.Rejected.Count + " file bị từ chối:");
                int maxLines = Math.Min(result.Rejected.Count, 12);
                for (int i = 0; i < maxLines; i++)
                    sb.AppendLine("• " + result.Rejected[i].FileName + ": " + result.Rejected[i].Reason);
                if (result.Rejected.Count > maxLines)
                    sb.AppendLine("… và " + (result.Rejected.Count - maxLines) + " file khác.");
                Msg.Warning(FindForm(), sb.ToString().TrimEnd());
            }
            else if (result.Cancelled)
            {
                _lblFooterStatus.Text = "Đã hủy chép file (đã giữ " + result.Added.Count + " file chép xong).";
            }
            else if (result.Added.Count > 0)
            {
                _lblFooterStatus.Text = "Đã thêm " + result.Added.Count + " file vào thư viện media.";
            }
        }

        private void CancelActiveImport()
        {
            if (_importCts != null && !_importCts.IsCancellationRequested)
            {
                try { _importCts.Cancel(); }
                catch { }
            }
        }

        private void OnRenameMediaClick()
        {
            TvMedia current = SelectedMedia();
            if (current == null)
                return;
            string next = PromptDialog.Ask(FindForm(), "ĐỔI TÊN MEDIA", "Nhập tên hiển thị mới cho file:", current.DisplayName);
            if (next == null)
                return;
            string err;
            if (!_service.RenameMedia(_config, current.Id, next, out err))
            {
                Msg.Warning(FindForm(), err);
                return;
            }
            MarkDirty();
            RefreshLibraryGrid();
            RefreshCurrentPlaylistDetails();
        }

        private void OnDeleteMediaClick()
        {
            TvMedia current = SelectedMedia();
            if (current == null)
                return;

            List<string> usedIn = TvService.GetPlaylistNamesUsingMedia(_config, current.Id);
            string confirmMsg = usedIn.Count > 0
                ? string.Format(
                    "File \"{0}\" đang dùng trong {1} danh sách phát ({2}).\r\nXóa sẽ gỡ khỏi các danh sách phát này và xóa file khỏi máy. Bạn có chắc muốn xóa?",
                    current.DisplayName,
                    usedIn.Count,
                    string.Join(", ", usedIn.ToArray()))
                : "Xóa file \"" + current.DisplayName + "\" khỏi thư viện media? Thao tác này xóa ngay file khỏi máy.";

            if (!Msg.Confirm(FindForm(), confirmMsg))
                return;

            try
            {
                _service.DeleteMediaImmediate(_config, current.Id);
                RemoveCachedThumbnail(current.Id);
                RefreshLibraryGrid();
                RefreshCurrentPlaylistDetails();
                _lblFooterStatus.Text = "Đã xóa file \"" + current.DisplayName + "\" khỏi thư viện.";
            }
            catch (Exception ex)
            {
                Msg.Error(FindForm(), "Không xóa được file media: " + UserError.Text(ex));
            }
        }

        private void OnViewMediaClick()
        {
            TvMedia current = SelectedMedia();
            if (current == null)
                return;
            string path = _service.MediaLibrary.GetMediaFilePath(current);
            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                Msg.Warning(FindForm(), "File \"" + current.DisplayName + "\" không còn tồn tại trong thư mục tv-media.");
                RefreshLibraryGrid();
                return;
            }

            if (current.Kind == TvMediaKind.Image)
            {
                using (var dlg = new TvImagePreviewDialog(current.DisplayName, path))
                    dlg.ShowDialog(FindForm());
                return;
            }

            try
            {
                Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                Msg.Error(FindForm(), "Không mở được file: " + UserError.Text(ex));
            }
        }

        private void OnOpenMediaFolderClick()
        {
            try
            {
                string folder = _service.MediaLibrary.EnsureFolderExists();
                Process.Start(new ProcessStartInfo(folder) { UseShellExecute = true });
            }
            catch (Exception ex)
            {
                Msg.Error(FindForm(), "Không mở được thư mục tv-media: " + UserError.Text(ex));
            }
        }
    }
}
