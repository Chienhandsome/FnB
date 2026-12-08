namespace Kazuko_FnB.Services.Remote.Web
{
    /// <summary>
    /// CSS cho web app Order từ xa (giao-dien.md §2): cảm ứng (nút >= 44px, chữ >= 16px),
    /// toàn bộ màu lấy từ biến CSS do /theme.css sinh ra từ ThemeTokens (không hard-code màu).
    /// </summary>
    internal static class RemoteWebCss
    {
        public const string Styles = @"
* { box-sizing: border-box; -webkit-tap-highlight-color: transparent; }
html, body {
  margin: 0; padding: 0;
  background: var(--bg);
  color: var(--text);
  font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, Arial, sans-serif;
  font-size: 16px;
  line-height: 1.4;
  min-height: 100%;
}
.hidden { display: none !important; }

.offline-bar {
  position: sticky; top: 0; z-index: 1000;
  background: var(--warn-bg);
  color: var(--warn-text);
  border-bottom: 2px solid var(--warn-border);
  padding: 10px 16px;
  text-align: center;
  font-weight: 600;
  font-size: 16px;
}

/* Trang lỗi mã kết nối & Trang đăng nhập */
.center-page {
  min-height: 100vh;
  display: flex;
  align-items: center;
  justify-content: center;
  padding: 16px;
}
.card {
  width: 100%;
  max-width: 400px;
  background: var(--surface);
  border: 1px solid var(--border-strong);
  border-radius: 12px;
  padding: 24px 20px;
}
.store-title {
  margin: 0 0 6px 0;
  font-size: 22px;
  font-weight: 700;
  color: var(--primary);
  text-align: center;
}
.subtitle {
  margin: 0 0 20px 0;
  font-size: 16px;
  color: var(--text-muted);
  text-align: center;
}
.field { margin-bottom: 14px; }
.field label {
  display: block;
  margin-bottom: 6px;
  font-weight: 600;
  font-size: 16px;
}
.field input {
  width: 100%;
  min-height: 46px;
  padding: 10px 12px;
  font-size: 16px;
  color: var(--text);
  background: var(--surface);
  border: 1.5px solid var(--border-strong);
  border-radius: 8px;
  outline: none;
}
.field input:focus { border-color: var(--primary); }

.btn {
  display: inline-flex;
  align-items: center;
  justify-content: center;
  min-height: 46px;
  padding: 10px 16px;
  font-size: 16px;
  font-weight: 600;
  border-radius: 8px;
  border: 1.5px solid var(--border-strong);
  background: var(--surface);
  color: var(--text);
  cursor: pointer;
  text-decoration: none;
}
.btn-primary {
  background: var(--primary);
  color: var(--on-primary);
  border-color: var(--primary);
}
.btn-full { width: 100%; }
.btn:disabled { opacity: 0.55; cursor: not-allowed; }
.error-text {
  margin-top: 12px;
  color: var(--danger);
  font-weight: 600;
  font-size: 16px;
  text-align: center;
  min-height: 22px;
}
.invalid-msg {
  font-size: 18px;
  font-weight: 600;
  color: var(--danger);
  text-align: center;
  line-height: 1.5;
  margin: 12px 0 0 0;
}

/* Sơ đồ bàn */
.topbar {
  background: var(--primary);
  color: var(--on-primary);
  padding: 10px 12px;
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 8px;
}
.topbar-title {
  font-size: 18px;
  font-weight: 700;
  overflow: hidden;
  text-overflow: ellipsis;
  white-space: nowrap;
}
.topbar-user {
  display: flex;
  align-items: center;
  gap: 8px;
  flex-shrink: 0;
}
.user-name { font-size: 16px; font-weight: 600; }
.btn-logout {
  min-height: 44px;
  padding: 6px 12px;
  font-size: 16px;
  font-weight: 600;
  border-radius: 8px;
  border: 1.5px solid var(--on-primary);
  background: transparent;
  color: var(--on-primary);
  cursor: pointer;
}

.area-tabs {
  display: flex;
  gap: 8px;
  padding: 10px 12px;
  overflow-x: auto;
  -webkit-overflow-scrolling: touch;
  background: var(--surface);
  border-bottom: 1px solid var(--border-strong);
}
.area-tab {
  flex: 0 0 auto;
  min-height: 44px;
  padding: 8px 16px;
  border-radius: 22px;
  border: 1.5px solid var(--border-strong);
  background: var(--bg);
  color: var(--text);
  font-size: 16px;
  font-weight: 600;
  cursor: pointer;
  white-space: nowrap;
}
.area-tab.active {
  background: var(--primary);
  color: var(--on-primary);
  border-color: var(--primary);
}

.filter-bar {
  display: flex;
  gap: 8px;
  padding: 10px 12px 6px 12px;
  flex-wrap: wrap;
}
.filter-btn {
  flex: 1 1 auto;
  min-height: 44px;
  padding: 8px 10px;
  border-radius: 8px;
  border: 1.5px solid var(--border-strong);
  background: var(--surface);
  color: var(--text);
  font-size: 16px;
  font-weight: 600;
  cursor: pointer;
}
.filter-btn.active {
  background: var(--primary);
  color: var(--on-primary);
  border-color: var(--primary);
}

.tables-grid {
  display: grid;
  grid-template-columns: repeat(auto-fill, minmax(150px, 1fr));
  gap: 10px;
  padding: 10px 12px 20px 12px;
}
@media (min-width: 768px) {
  .tables-grid {
    grid-template-columns: repeat(auto-fill, minmax(175px, 1fr));
    gap: 12px;
    padding: 12px 16px 24px 16px;
  }
}

.table-tile {
  display: flex;
  flex-direction: column;
  justify-content: space-between;
  min-height: 104px;
  padding: 10px 12px;
  border-radius: 10px;
  border: 2px solid var(--border-strong);
  background: var(--surface);
  color: var(--text);
  text-align: left;
  cursor: pointer;
  font-family: inherit;
  font-size: 16px;
}
.table-tile.st-in_use {
  background: var(--tile-inuse-bg);
  border-color: var(--tile-inuse-border);
}
.table-tile.st-temp_printed {
  background: var(--tile-temp-bg);
  border-color: var(--tile-temp-border);
}
.table-tile.st-reserved {
  background: var(--tile-reserved-bg);
  border-color: var(--tile-reserved-border);
}
.table-tile.st-cleaning {
  background: var(--tile-clean-bg);
  border-color: var(--tile-clean-border);
}
.table-tile.st-repair {
  background: var(--tile-repair-bg);
  border-color: var(--tile-repair-border);
}
.table-tile.locked { opacity: 0.62; }

.tile-top {
  display: flex;
  justify-content: space-between;
  align-items: flex-start;
  gap: 6px;
}
.tile-name { font-size: 18px; font-weight: 700; word-break: break-word; }
.tile-badge {
  font-size: 13px;
  font-weight: 700;
  color: var(--text-muted);
  white-space: nowrap;
}
.tile-mid {
  margin-top: 6px;
  font-size: 16px;
  font-weight: 700;
  color: var(--primary);
}
.tile-sub {
  margin-top: 4px;
  font-size: 14px;
  color: var(--text-muted);
}
.tile-lock {
  margin-top: 4px;
  font-size: 14px;
  font-weight: 600;
  color: var(--danger);
}
.empty-state {
  grid-column: 1 / -1;
  text-align: center;
  padding: 36px 16px;
  color: var(--text-muted);
  font-size: 16px;
}

/* Hộp thoại thông báo */
.modal-backdrop {
  position: fixed; inset: 0; z-index: 2000;
  background: var(--overlay-bg);
  display: flex;
  align-items: center;
  justify-content: center;
  padding: 16px;
}
.modal-box {
  width: 100%;
  max-width: 360px;
  background: var(--surface);
  border: 1.5px solid var(--border-strong);
  border-radius: 12px;
  padding: 20px;
  text-align: center;
}
.modal-msg {
  font-size: 17px;
  margin: 0 0 18px 0;
  color: var(--text);
}
";
    }
}
