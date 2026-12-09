namespace Kazuko_FnB.Services.Remote.Web
{
    /// <summary>
    /// CSS cho màn hình Bill, Thực đơn, Gửi bếp và các hộp thao tác đợt 2a (giao-dien.md §2.3–§2.6).
    /// Toàn bộ màu đi qua biến CSS /theme.css từ ThemeTokens; cảm ứng nút >= 44px, chữ >= 16px.
    /// </summary>
    internal static class RemoteWebCssOrder
    {
        public const string Styles = @"
/* Màn hình Order / Bill */
.order-shell { display: flex; flex-direction: column; height: 100vh; overflow: hidden; background: var(--bg); }
.order-topbar { flex: 0 0 auto; background: var(--primary); color: var(--on-primary); padding: 8px 10px; display: flex; align-items: center; gap: 8px; }
.btn-back { min-height: 44px; min-width: 70px; padding: 6px 12px; border-radius: 8px; border: 1.5px solid var(--on-primary); background: transparent; color: var(--on-primary); font-size: 16px; font-weight: 700; cursor: pointer; flex-shrink: 0; }
.order-head-info { flex: 1 1 auto; min-width: 0; }
.order-table-name { font-size: 18px; font-weight: 700; white-space: nowrap; overflow: hidden; text-overflow: ellipsis; }
.order-meta-row { display: flex; align-items: center; gap: 8px; font-size: 14px; opacity: 0.92; }
.btn-guests { min-height: 44px; padding: 6px 10px; border-radius: 8px; border: 1.5px solid var(--on-primary); background: transparent; color: var(--on-primary); font-size: 16px; font-weight: 600; cursor: pointer; flex-shrink: 0; }
.order-head-total { font-size: 17px; font-weight: 700; text-align: right; white-space: nowrap; flex-shrink: 0; }

.order-body { flex: 1 1 auto; min-height: 0; display: flex; overflow: hidden; }
.order-pane { flex: 1 1 100%; min-width: 0; min-height: 0; display: flex; flex-direction: column; overflow: hidden; }
.order-pane.pane-hidden-mobile { display: none; }

@media (min-width: 768px) {
  .order-pane.pane-hidden-mobile { display: flex !important; }
  #pane-menu { flex: 1 1 56%; border-right: 1.5px solid var(--border-strong); }
  #pane-bill { flex: 1 1 44%; }
  .mobile-tab-btn { display: none !important; }
}

/* Thực đơn */
.menu-search-bar { flex: 0 0 auto; display: flex; gap: 6px; padding: 8px 10px; background: var(--surface); border-bottom: 1px solid var(--border); }
.menu-search-input { flex: 1 1 auto; min-height: 44px; padding: 8px 12px; font-size: 16px; color: var(--text); background: var(--bg); border: 1.5px solid var(--border-strong); border-radius: 8px; outline: none; }
.menu-search-input:focus { border-color: var(--primary); }
.btn-clear-search { min-width: 44px; min-height: 44px; border-radius: 8px; border: 1.5px solid var(--border-strong); background: var(--surface); color: var(--text); font-size: 18px; font-weight: 700; cursor: pointer; }

.menu-groups { flex: 0 0 auto; display: flex; gap: 8px; padding: 8px 10px; overflow-x: auto; -webkit-overflow-scrolling: touch; background: var(--surface); border-bottom: 1px solid var(--border-strong); }
.group-pill { flex: 0 0 auto; display: inline-flex; align-items: center; gap: 6px; min-height: 44px; padding: 6px 14px; border-radius: 22px; border: 1.5px solid var(--border-strong); background: var(--bg); color: var(--text); font-size: 16px; font-weight: 600; cursor: pointer; white-space: nowrap; }
.group-pill.active { background: var(--primary); color: var(--on-primary); border-color: var(--primary); }
.group-thumb { width: 24px; height: 24px; border-radius: 50%; object-fit: cover; background: var(--surface); }

.menu-grid { flex: 1 1 auto; min-height: 0; overflow-y: auto; -webkit-overflow-scrolling: touch; display: grid; grid-template-columns: repeat(auto-fill, minmax(150px, 1fr)); align-content: start; gap: 8px; padding: 10px; }
.menu-card { display: flex; flex-direction: column; justify-content: space-between; min-height: 92px; padding: 10px; border-radius: 10px; border: 1.5px solid var(--border-strong); background: var(--surface); color: var(--text); text-align: left; font-family: inherit; font-size: 16px; cursor: pointer; transition: transform 0.08s ease; }
.menu-card:active { transform: scale(0.97); }
.menu-card.card-flash { background: var(--primary-soft); border-color: var(--primary); }
.menu-card.card-locked { opacity: 0.55; }
.menu-card-img { width: 100%; height: 84px; object-fit: cover; border-radius: 6px; margin-bottom: 6px; background: var(--bg); }
.menu-card-name { font-size: 16px; font-weight: 700; line-height: 1.3; word-break: break-word; }
.menu-card-foot { display: flex; justify-content: space-between; align-items: baseline; gap: 6px; margin-top: 8px; }
.menu-card-price { font-size: 16px; font-weight: 700; color: var(--primary); }
.menu-card-unit { font-size: 14px; color: var(--text-muted); }
.menu-card-tag { display: inline-block; margin-top: 4px; padding: 2px 6px; border-radius: 6px; font-size: 13px; font-weight: 600; background: var(--warn-bg); color: var(--warn-text); }

/* Danh sách dòng bill */
.bill-banner { flex: 0 0 auto; padding: 6px 10px; background: var(--surface); border-bottom: 1px solid var(--border); font-size: 14px; color: var(--text-muted); display: flex; justify-content: space-between; align-items: center; gap: 8px; }
.bill-promo-tag { color: var(--success); font-weight: 700; }
.bill-lines { flex: 1 1 auto; min-height: 0; overflow-y: auto; -webkit-overflow-scrolling: touch; padding: 8px 10px; }
.line-card { background: var(--surface); border: 1.5px solid var(--border); border-radius: 10px; padding: 10px; margin-bottom: 8px; }
.line-card.line-pending { border-color: var(--primary); }
.line-card.line-child { margin-left: 16px; background: var(--bg); padding: 7px 10px; }
.line-card.line-gift { border-color: var(--success); background: var(--success-bg); }
.line-top { display: flex; justify-content: space-between; align-items: flex-start; gap: 8px; cursor: pointer; }
.line-name { font-size: 16px; font-weight: 700; color: var(--text); word-break: break-word; }
.line-note { margin-top: 3px; font-size: 14px; color: var(--text-muted); word-break: break-word; }
.line-promo { margin-top: 2px; font-size: 14px; font-weight: 600; color: var(--success); }
.kitchen-badge { flex-shrink: 0; padding: 3px 8px; border-radius: 12px; font-size: 13px; font-weight: 700; white-space: nowrap; }
.kitchen-badge.kb-pending { background: var(--warn-bg); color: var(--warn-text); border: 1px solid var(--warn-border); }
.kitchen-badge.kb-sent { background: var(--success-bg); color: var(--success); }
.line-bottom { display: flex; justify-content: space-between; align-items: center; gap: 8px; margin-top: 8px; }
.qty-stepper { display: inline-flex; align-items: center; gap: 6px; }
.btn-step { min-width: 44px; min-height: 44px; border-radius: 8px; border: 1.5px solid var(--border-strong); background: var(--bg); color: var(--text); font-size: 20px; font-weight: 700; cursor: pointer; }
.btn-step:disabled { opacity: 0.45; cursor: not-allowed; }
.qty-val { min-width: 36px; text-align: center; font-size: 17px; font-weight: 700; }
.line-amount-box { text-align: right; cursor: pointer; }
.line-amount { font-size: 16px; font-weight: 700; color: var(--primary); }
.line-unit-price { font-size: 14px; color: var(--text-muted); }

.bill-totals { flex: 0 0 auto; background: var(--surface); border-top: 1.5px solid var(--border-strong); padding: 8px 12px; }
.total-row { display: flex; justify-content: space-between; font-size: 15px; color: var(--text-muted); margin-bottom: 3px; }
.total-row.total-grand { font-size: 18px; font-weight: 700; color: var(--primary); margin-top: 4px; margin-bottom: 0; }

/* Thanh đáy */
.order-bottombar { flex: 0 0 auto; display: flex; gap: 8px; padding: 8px 10px; background: var(--surface); border-top: 2px solid var(--border-strong); }
.mobile-tab-btn { flex: 1 1 0; min-height: 48px; padding: 6px 8px; border-radius: 8px; border: 1.5px solid var(--border-strong); background: var(--bg); color: var(--text); font-size: 16px; font-weight: 700; cursor: pointer; }
.mobile-tab-btn.active { background: var(--primary-soft); border-color: var(--primary); color: var(--primary); }
.btn-kitchen { flex: 1.2 1 0; min-height: 48px; padding: 8px 14px; border-radius: 8px; border: 1.5px solid var(--primary); background: var(--primary); color: var(--on-primary); font-size: 17px; font-weight: 700; cursor: pointer; }
.btn-kitchen.has-pending { box-shadow: 0 0 0 2px var(--accent); }
.btn-kitchen:disabled { opacity: 0.55; cursor: not-allowed; }

/* Toast & Hộp thoại tương tác */
.toast { position: fixed; left: 50%; bottom: 72px; transform: translateX(-50%); z-index: 2500; background: var(--text); color: var(--surface); padding: 10px 18px; border-radius: 22px; font-size: 16px; font-weight: 600; max-width: 90vw; text-align: center; pointer-events: none; }
.dialog-box { width: 100%; max-width: 420px; max-height: 88vh; overflow-y: auto; background: var(--surface); border: 1.5px solid var(--border-strong); border-radius: 14px; padding: 18px 16px; text-align: left; }
.dialog-title { margin: 0 0 10px 0; font-size: 18px; font-weight: 700; color: var(--primary); }
.dialog-msg { margin: 0 0 12px 0; font-size: 16px; color: var(--text); white-space: pre-line; }
.dialog-body { margin-bottom: 14px; }
.dialog-input, .dialog-select { width: 100%; min-height: 46px; padding: 10px 12px; font-size: 16px; color: var(--text); background: var(--bg); border: 1.5px solid var(--border-strong); border-radius: 8px; outline: none; }
.dialog-input:focus, .dialog-select:focus { border-color: var(--primary); }
.dialog-label { display: block; margin: 10px 0 6px 0; font-size: 16px; font-weight: 600; }
.dialog-actions { display: flex; flex-wrap: wrap; gap: 8px; }
.dialog-actions .btn { flex: 1 1 110px; }
.btn-danger { background: var(--danger); color: var(--on-primary); border-color: var(--danger); }
.btn-danger-outline { background: var(--danger-bg); color: var(--danger); border-color: var(--danger); }
.sheet-grid { display: grid; grid-template-columns: 1fr 1fr; gap: 8px; }
.quick-notes-wrap { display: flex; flex-wrap: wrap; gap: 6px; margin-top: 10px; max-height: 180px; overflow-y: auto; }
.note-chip { min-height: 44px; padding: 6px 12px; border-radius: 20px; border: 1.5px solid var(--border-strong); background: var(--bg); color: var(--text); font-size: 16px; cursor: pointer; }
.guests-row { display: flex; align-items: center; justify-content: center; gap: 12px; }
.guests-row .dialog-input { width: 110px; text-align: center; font-size: 20px; font-weight: 700; }

/* Nút ⋯ và sơ đồ bàn thu nhỏ chọn bàn đích (đợt 2b) */
.btn-more { min-width: 44px; min-height: 44px; padding: 4px 10px; border-radius: 8px; border: 1.5px solid var(--on-primary); background: transparent; color: var(--on-primary); font-size: 22px; font-weight: 700; line-height: 1; cursor: pointer; flex-shrink: 0; }
.btn-more:disabled { opacity: 0.5; cursor: not-allowed; }
.sheet-stack { display: flex; flex-direction: column; gap: 10px; }
.dialog-box.dialog-wide { max-width: 560px; }
.picker-areas { display: flex; gap: 6px; overflow-x: auto; -webkit-overflow-scrolling: touch; padding-bottom: 8px; margin-bottom: 8px; border-bottom: 1px solid var(--border); }
.picker-grid { display: grid; grid-template-columns: repeat(auto-fill, minmax(120px, 1fr)); gap: 8px; max-height: 48vh; overflow-y: auto; -webkit-overflow-scrolling: touch; padding: 2px; }
.picker-tile { display: flex; flex-direction: column; justify-content: space-between; min-height: 70px; padding: 8px 10px; border-radius: 10px; border: 2px solid var(--border-strong); background: var(--bg); color: var(--text); text-align: left; font-family: inherit; font-size: 16px; cursor: pointer; }
.picker-tile.st-in_use { background: var(--tile-inuse-bg); border-color: var(--tile-inuse-border); }
.picker-tile.st-temp_printed { background: var(--tile-temp-bg); border-color: var(--tile-temp-border); }
.picker-tile.st-reserved { background: var(--tile-reserved-bg); border-color: var(--tile-reserved-border); }
.picker-tile.st-cleaning { background: var(--tile-clean-bg); border-color: var(--tile-clean-border); }
.picker-tile.st-repair { background: var(--tile-repair-bg); border-color: var(--tile-repair-border); }
.picker-tile.picker-dim { opacity: 0.42; cursor: not-allowed; }
.picker-name { font-size: 16px; font-weight: 700; word-break: break-word; }
.picker-sub { margin-top: 4px; font-size: 14px; color: var(--text-muted); }
.picker-lock { margin-top: 3px; font-size: 13px; font-weight: 600; color: var(--danger); }
.transfer-qty-row { display: flex; align-items: center; gap: 8px; flex-wrap: wrap; }
.transfer-qty-row .dialog-input { flex: 1 1 90px; min-width: 80px; text-align: center; font-size: 18px; font-weight: 700; }

/* Nút Thanh toán trên bill & Màn hình Thanh toán (đợt 3) */
.btn-pay-bill { margin-top: 8px; min-height: 46px; font-size: 17px; font-weight: 700; }
.modal-msg { white-space: pre-line; }
.pay-shell { display: flex; flex-direction: column; height: 100vh; overflow: hidden; background: var(--bg); }
.pay-body { flex: 1 1 auto; min-height: 0; overflow-y: auto; -webkit-overflow-scrolling: touch; padding: 10px 12px 16px 12px; display: flex; flex-direction: column; gap: 10px; }
.pay-col-main { display: flex; flex-direction: column; gap: 10px; min-width: 0; }
.pay-card { background: var(--surface); border: 1.5px solid var(--border-strong); border-radius: 10px; padding: 12px; }
.pay-row { display: flex; justify-content: space-between; align-items: baseline; gap: 8px; font-size: 16px; color: var(--text); margin-bottom: 6px; }
.pay-row:last-child { margin-bottom: 0; }
.pay-row-due { margin-top: 6px; padding-top: 8px; border-top: 1px solid var(--border); font-size: 18px; font-weight: 700; color: var(--primary); }
.pay-row-due strong { font-size: 24px; }
.pay-row-change { font-size: 18px; font-weight: 700; color: var(--success); }
.pay-field-label { display: block; font-size: 16px; font-weight: 700; color: var(--text); margin-bottom: 8px; }
.pay-head-row { display: flex; justify-content: space-between; align-items: center; gap: 8px; margin-bottom: 8px; }
.pay-head-row .pay-field-label { margin-bottom: 0; }
.btn-sm { min-height: 44px; padding: 6px 12px; font-size: 15px; font-weight: 700; }
.pay-money-row { display: flex; align-items: center; gap: 6px; }
.pay-money-input { flex: 1 1 auto; min-width: 0; min-height: 48px; padding: 8px 12px; font-size: 22px; font-weight: 700; text-align: right; color: var(--text); background: var(--bg); border: 1.5px solid var(--border-strong); border-radius: 8px; outline: none; }
.pay-money-input:focus { border-color: var(--primary); }
.pay-quick-row { display: flex; flex-wrap: wrap; gap: 6px; margin-top: 8px; }
.pay-quick-btn { flex: 1 1 auto; min-width: 84px; min-height: 44px; padding: 6px 10px; border-radius: 8px; border: 1.5px solid var(--border-strong); background: var(--bg); color: var(--text); font-size: 15px; font-weight: 700; cursor: pointer; }
.pay-quick-btn.pay-quick-exact { background: var(--primary-soft); border-color: var(--primary); color: var(--primary); }
.pay-warn { margin-top: 6px; font-size: 16px; font-weight: 700; color: var(--danger); }
.pay-check-row { display: flex; align-items: center; gap: 10px; min-height: 44px; font-size: 16px; font-weight: 600; cursor: pointer; }
.pay-check-row input[type=checkbox] { width: 22px; height: 22px; accent-color: var(--primary); }
.pay-qr-card { text-align: center; }
.vietqr-title { font-size: 17px; font-weight: 700; color: var(--primary); margin-bottom: 10px; }
.vietqr-wrap { display: flex; justify-content: center; margin-bottom: 10px; }
.vietqr-img { width: 240px; max-width: 100%; height: auto; border-radius: 8px; border: 1px solid var(--border-strong); display: block; }
.vietqr-info { text-align: left; font-size: 15px; line-height: 1.5; color: var(--text); background: var(--bg); border: 1px solid var(--border); border-radius: 8px; padding: 10px 12px; margin-bottom: 8px; word-break: break-word; }
.vietqr-note { font-size: 15px; font-weight: 700; color: var(--warn-text); background: var(--warn-bg); border: 1px solid var(--warn-border); border-radius: 8px; padding: 8px 10px; }
.pay-footer { flex: 0 0 auto; padding: 10px 12px; background: var(--surface); border-top: 2px solid var(--border-strong); }
.btn-pay-submit { min-height: 50px; font-size: 18px; font-weight: 700; }

@media (min-width: 768px) {
  .pay-body { flex-direction: row; align-items: flex-start; gap: 14px; padding: 14px 16px; }
  .pay-col-main { flex: 1 1 56%; }
  .pay-qr-card { flex: 1 1 44%; position: sticky; top: 0; }
}
";
    }
}
