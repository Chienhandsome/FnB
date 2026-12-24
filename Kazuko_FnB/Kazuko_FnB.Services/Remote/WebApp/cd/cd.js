(function () {
  'use strict';

  var STORAGE_TOKEN = 'kazuko_cd_token';
  var POLL_INTERVAL_MS = 1000;
  var OFFLINE_DELAY_MS = 5000;

  var state = {
    token: '',
    version: 0,
    pollTimer: null,
    pollInFlight: false,
    firstFailAt: 0,
    logoVersion: -1,
    logoUrl: '',
    qrKey: '',
    qrUrl: '',
    scrollTimer: null,
    scrollPos: 0,
    scrollPauseTicks: 0
  };

  function el(id) { return document.getElementById(id); }

  function setVisible(node, show) {
    if (!node) return;
    var cls = node.className || '';
    var has = (' ' + cls + ' ').indexOf(' hidden ') >= 0;
    if (show && has) {
      node.className = (' ' + cls + ' ').replace(' hidden ', ' ').replace(/^\s+|\s+$/g, '');
    } else if (!show && !has) {
      node.className = cls ? (cls + ' hidden') : 'hidden';
    }
  }

  function safeGet(k) {
    try { return window.localStorage ? (window.localStorage.getItem(k) || '') : ''; } catch (e) { return ''; }
  }

  function safeSet(k, v) {
    try { if (window.localStorage) window.localStorage.setItem(k, v); } catch (e) {}
  }

  function safeRemove(k) {
    try { if (window.localStorage) window.localStorage.removeItem(k); } catch (e) {}
  }

  function readQueryParam(name) {
    var q = window.location.search || '';
    if (q.indexOf('?') === 0) q = q.substring(1);
    var parts = q.split('&');
    for (var i = 0; i < parts.length; i++) {
      var kv = parts[i].split('=');
      if (kv[0] === name && kv.length > 1) {
        try { return decodeURIComponent(kv[1].replace(/\+/g, ' ')); } catch (e) { return kv[1]; }
      }
    }
    return '';
  }

  function detectBrowserName() {
    var ua = (navigator && navigator.userAgent) ? navigator.userAgent : '';
    var browser = 'Trình duyệt';
    if (ua.indexOf('Edg/') >= 0) browser = 'Edge';
    else if (ua.indexOf('Chrome/') >= 0) browser = 'Chrome';
    else if (ua.indexOf('Firefox/') >= 0) browser = 'Firefox';
    else if (ua.indexOf('Safari/') >= 0) browser = 'Safari';

    var os = '';
    if (ua.indexOf('iPad') >= 0) os = 'iPad';
    else if (ua.indexOf('iPhone') >= 0) os = 'iPhone';
    else if (ua.indexOf('Android') >= 0) os = 'Android';
    else if (ua.indexOf('Windows') >= 0) os = 'Windows';
    else if (ua.indexOf('Macintosh') >= 0) os = 'Mac';
    return os ? (browser + ' / ' + os) : browser;
  }

  function showPairScreen(message) {
    stopPolling();
    stopAutoScroll();
    if (window.CdIdle) window.CdIdle.deactivate();
    setVisible(el('cd-offline'), false);
    setVisible(el('view-main'), false);
    setVisible(el('view-pair'), true);
    el('pair-status').textContent = message || 'Cần ghép lại. Quét mã QR Màn hình phụ ở máy quầy.';
  }

  function applyTheme(t) {
    if (!t || !document.documentElement || !document.documentElement.style) return;
    var root = document.documentElement.style;
    if (t.bg) root.setProperty('--bg', t.bg);
    if (t.surface) root.setProperty('--surface', t.surface);
    if (t.text) root.setProperty('--text', t.text);
    if (t.textMuted) root.setProperty('--text-muted', t.textMuted);
    if (t.primary) root.setProperty('--primary', t.primary);
    if (t.onPrimary) root.setProperty('--on-primary', t.onPrimary);
    if (t.accent) root.setProperty('--accent', t.accent);
    if (t.border) root.setProperty('--border', t.border);
    if (t.success) root.setProperty('--success', t.success);
    if (t.danger) root.setProperty('--danger', t.danger);
  }

  function buildContactLine(store, content) {
    var parts = [];
    if (content.showAddress && store.address) parts.push(store.address);
    if (content.showPhone && store.phone) parts.push(store.phone);
    return parts.join(' · ');
  }

  function applyLogoUrl(url) {
    var ids = ['idle-logo', 'bill-logo', 'thanks-logo'];
    for (var i = 0; i < ids.length; i++) {
      var img = el(ids[i]);
      if (img && url) img.src = url;
    }
  }

  function loadBlobImage(url, onLoaded, onError) {
    var xhr = new XMLHttpRequest();
    xhr.open('GET', url, true);
    xhr.responseType = 'blob';
    xhr.timeout = 8000;
    if (state.token) xhr.setRequestHeader('X-Cd-Token', state.token);
    xhr.onreadystatechange = function () {
      if (xhr.readyState !== 4) return;
      if (xhr.status === 401) { handleRevoked(); return; }
      if (xhr.status !== 200 || !xhr.response || xhr.response.size === 0) {
        if (onError) onError();
        return;
      }
      var urlObj = window.URL || window.webkitURL;
      if (urlObj && typeof urlObj.createObjectURL === 'function') {
        onLoaded(urlObj.createObjectURL(xhr.response), true);
      } else if (typeof window.FileReader === 'function') {
        var reader = new window.FileReader();
        reader.onload = function () { onLoaded(reader.result || '', false); };
        reader.readAsDataURL(xhr.response);
      } else if (onError) {
        onError();
      }
    };
    xhr.ontimeout = function () { if (onError) onError(); };
    try { xhr.send(); } catch (e) { if (onError) onError(); }
  }

  function syncLogo(store, content) {
    var wantLogo = !!(content.showLogo && store.hasLogo);
    if (!wantLogo) {
      setVisible(el('idle-logo'), false);
      setVisible(el('bill-logo'), false);
      setVisible(el('thanks-logo'), false);
      return;
    }
    var ver = typeof store.logoVersion === 'number' ? store.logoVersion : 0;
    if (ver === state.logoVersion && state.logoUrl) {
      applyLogoUrl(state.logoUrl);
      setVisible(el('idle-logo'), true);
      setVisible(el('bill-logo'), true);
      setVisible(el('thanks-logo'), true);
      return;
    }
    state.logoVersion = ver;
    loadBlobImage('/cd/api/logo?v=' + encodeURIComponent(String(ver)), function (src, isObjUrl) {
      var old = state.logoUrl;
      state.logoUrl = src;
      applyLogoUrl(src);
      setVisible(el('idle-logo'), true);
      setVisible(el('bill-logo'), true);
      setVisible(el('thanks-logo'), true);
      if (old && isObjUrl && (window.URL || window.webkitURL)) {
        try { (window.URL || window.webkitURL).revokeObjectURL(old); } catch (e) {}
      }
    }, function () {
      setVisible(el('idle-logo'), false);
      setVisible(el('bill-logo'), false);
      setVisible(el('thanks-logo'), false);
    });
  }

  function syncQr(qr) {
    var card = el('qr-card');
    var right = el('bill-right');
    if (!qr || !qr.qrKey) {
      state.qrKey = '';
      setVisible(card, false);
      right.className = 'cd-bill-right no-qr';
      return;
    }

    right.className = 'cd-bill-right';
    setVisible(card, true);
    el('qr-bank').textContent = qr.bankName || '';
    el('qr-acc').textContent = qr.accountNo ? ('STK: ' + qr.accountNo) : '';
    el('qr-amt').textContent = qr.amountText ? ('CK: ' + qr.amountText) : '';

    if (state.qrKey === qr.qrKey && state.qrUrl) {
      el('qr-img').src = state.qrUrl;
      return;
    }
    state.qrKey = qr.qrKey;
    loadBlobImage('/cd/api/qr?k=' + encodeURIComponent(qr.qrKey), function (src, isObjUrl) {
      var old = state.qrUrl;
      state.qrUrl = src;
      el('qr-img').src = src;
      if (old && isObjUrl && (window.URL || window.webkitURL)) {
        try { (window.URL || window.webkitURL).revokeObjectURL(old); } catch (e) {}
      }
    }, function () {
      setVisible(card, false);
      right.className = 'cd-bill-right no-qr';
    });
  }

  function appendTotalRow(container, label, value) {
    var row = document.createElement('div');
    row.className = 'cd-tot-row';
    var lbl = document.createElement('span');
    lbl.className = 'cd-tot-lbl';
    lbl.textContent = label;
    var val = document.createElement('span');
    val.className = 'cd-tot-val';
    val.textContent = value;
    row.appendChild(lbl);
    row.appendChild(val);
    container.appendChild(row);
  }

  function renderBill(data) {
    var store = data.store || {};
    var content = data.content || {};
    var bill = data.bill || {};

    var storeName = content.showStoreName ? (store.name || '') : '';
    el('bill-store').textContent = storeName;
    setVisible(el('bill-store'), !!storeName);

    var contact = buildContactLine(store, content);
    el('bill-contact').textContent = contact;
    setVisible(el('bill-contact'), !!contact);

    el('bill-table').textContent = bill.tableTitle || '';
    setVisible(el('bill-table'), !!(bill.tableTitle));

    var itemsBox = el('bill-items');
    while (itemsBox.firstChild) itemsBox.removeChild(itemsBox.firstChild);

    var lines = bill.lines || [];
    for (var i = 0; i < lines.length; i++) {
      var ln = lines[i];
      if (!ln) continue;
      if (ln.isHeader) {
        var hdr = document.createElement('div');
        hdr.className = 'cd-section-row';
        hdr.textContent = ln.name || '';
        itemsBox.appendChild(hdr);
        continue;
      }

      var row = document.createElement('div');
      row.className = 'cd-item-row'
        + (ln.isComboChild ? ' combo-child' : '')
        + (ln.isPromoGift ? ' promo-gift' : '');

      var colName = document.createElement('div');
      colName.className = 'col-name';
      var title = document.createElement('div');
      title.className = 'cd-item-title';
      var prefix = ln.isComboChild ? '↳ ' : (ln.isPromoGift ? '[KM] ' : '');
      title.textContent = prefix + (ln.name || '');
      colName.appendChild(title);

      if (ln.note) {
        var note = document.createElement('div');
        note.className = 'cd-item-note';
        note.textContent = ln.note;
        colName.appendChild(note);
      }

      var colQty = document.createElement('div');
      colQty.className = 'col-qty';
      colQty.textContent = ln.qtyText || '';

      var colPrice = document.createElement('div');
      colPrice.className = 'col-price';
      colPrice.textContent = ln.isComboChild ? '' : (ln.priceText || '');

      var colAmt = document.createElement('div');
      colAmt.className = 'col-amt';
      colAmt.textContent = ln.isComboChild ? '' : (ln.amountText || '');

      row.appendChild(colName);
      row.appendChild(colQty);
      row.appendChild(colPrice);
      row.appendChild(colAmt);
      itemsBox.appendChild(row);
    }

    var totalsBox = el('totals-rows');
    while (totalsBox.firstChild) totalsBox.removeChild(totalsBox.firstChild);

    appendTotalRow(totalsBox, 'Tiền hàng', bill.tienHangText || '0');
    if (bill.tienGiamGia && bill.tienGiamGia !== 0) {
      var discLbl = (bill.tileGiamGia && bill.tileGiamGia !== 0)
        ? ('Giảm giá (' + bill.tileGiamGiaText + '%)')
        : 'Giảm giá';
      appendTotalRow(totalsBox, discLbl, '-' + (bill.tienGiamGiaText || '0'));
    }
    if (bill.phiDichVu && bill.phiDichVu !== 0) {
      appendTotalRow(totalsBox, 'Phí dịch vụ', bill.phiDichVuText || '0');
    }
    if (bill.tienThue && bill.tienThue !== 0) {
      appendTotalRow(totalsBox, 'Thuế', bill.tienThueText || '0');
    }
    if (bill.datCoc && bill.datCoc !== 0) {
      appendTotalRow(totalsBox, 'Đặt cọc', '-' + (bill.datCocText || '0'));
    }
    if (bill.noCu && bill.noCu !== 0) {
      appendTotalRow(totalsBox, 'Nợ cũ', bill.noCuText || '0');
    }

    el('bill-grand').textContent = bill.tongCongText || '0';
    syncQr(bill.vietQr || null);
    startAutoScroll();
  }

  function renderState(data) {
    if (!data) return;
    applyTheme(data.theme);

    var store = data.store || {};
    var content = data.content || {};
    var mode = data.mode || 'idle';

    setVisible(el('view-pair'), false);
    setVisible(el('view-main'), true);
    setVisible(el('mode-idle'), mode === 'idle');
    setVisible(el('mode-bill'), mode === 'bill');
    setVisible(el('mode-thanks'), mode === 'thanks');

    syncLogo(store, content);

    if (mode === 'idle') {
      stopAutoScroll();
      var sName = content.showStoreName ? (store.name || '') : '';
      el('idle-store').textContent = sName;
      setVisible(el('idle-store'), !!sName);

      var contact = buildContactLine(store, content);
      el('idle-contact').textContent = contact;
      setVisible(el('idle-contact'), !!contact);

      el('idle-greeting').textContent = content.greeting || '';
      setVisible(el('idle-greeting'), !!(content.greeting));
      if (window.CdIdle) window.CdIdle.activate(state.token, store, content);
    } else if (mode === 'bill') {
      if (window.CdIdle) window.CdIdle.deactivate();
      renderBill(data);
    } else if (mode === 'thanks') {
      if (window.CdIdle) window.CdIdle.deactivate();
      stopAutoScroll();
      el('thanks-msg').textContent = content.thankYou || '';
      el('thanks-paid').textContent = 'Đã thanh toán: ' + (data.paidAmountText || '0');
    }
  }

  function stopAutoScroll() {
    if (state.scrollTimer) {
      window.clearInterval(state.scrollTimer);
      state.scrollTimer = null;
    }
    state.scrollPos = 0;
    state.scrollPauseTicks = 0;
    var box = el('bill-scroll');
    if (box) box.scrollTop = 0;
  }

  function startAutoScroll() {
    stopAutoScroll();
    state.scrollPauseTicks = 50;
    state.scrollTimer = window.setInterval(function () {
      var box = el('bill-scroll');
      if (!box) return;
      var maxScroll = box.scrollHeight - box.clientHeight;
      if (maxScroll <= 4) {
        box.scrollTop = 0;
        return;
      }
      if (state.scrollPauseTicks > 0) {
        state.scrollPauseTicks--;
        return;
      }
      state.scrollPos += 1.2;
      if (state.scrollPos >= maxScroll) {
        box.scrollTop = maxScroll;
        state.scrollPos = 0;
        state.scrollPauseTicks = 60;
        window.setTimeout(function () {
          var b = el('bill-scroll');
          if (b && state.scrollPos === 0) b.scrollTop = 0;
        }, 2000);
      } else {
        box.scrollTop = Math.floor(state.scrollPos);
      }
    }, 50);
  }

  function handleRevoked(msg) {
    state.token = '';
    state.version = 0;
    safeRemove(STORAGE_TOKEN);
    showPairScreen(msg || 'Cần ghép lại. Quét mã QR Màn hình phụ ở máy quầy.');
  }

  function markPollFailure() {
    var now = (new Date()).getTime();
    if (state.firstFailAt === 0) state.firstFailAt = now;
    if (now - state.firstFailAt >= OFFLINE_DELAY_MS) {
      setVisible(el('cd-offline'), true);
    }
  }

  function markPollSuccess() {
    state.firstFailAt = 0;
    setVisible(el('cd-offline'), false);
  }

  function pollOnce() {
    if (!state.token || state.pollInFlight) return;
    state.pollInFlight = true;
    var url = '/cd/api/state';
    if (state.version > 0) url += '?v=' + encodeURIComponent(String(state.version));

    var xhr = new XMLHttpRequest();
    xhr.open('GET', url, true);
    xhr.timeout = 4000;
    xhr.setRequestHeader('X-Cd-Token', state.token);
    xhr.onreadystatechange = function () {
      if (xhr.readyState !== 4) return;
      state.pollInFlight = false;
      if (xhr.status === 0) { markPollFailure(); return; }
      if (xhr.status === 401) { handleRevoked(); return; }
      if (xhr.status === 304) { markPollSuccess(); return; }
      var parsed = null;
      try { parsed = JSON.parse(xhr.responseText); } catch (e) {}
      if (xhr.status === 403 && parsed && parsed.data && parsed.data.notInPlan) { window.location.reload(); return; }
      if (xhr.status !== 200) { markPollFailure(); return; }

      if (!parsed || !parsed.ok) { markPollFailure(); return; }

      markPollSuccess();
      if (typeof parsed.version === 'number') state.version = parsed.version;
      if (parsed.changed) renderState(parsed);
    };
    xhr.ontimeout = function () {
      state.pollInFlight = false;
      markPollFailure();
    };
    try { xhr.send(); } catch (e) {
      state.pollInFlight = false;
      markPollFailure();
    }
  }

  function startPolling() {
    stopPolling();
    pollOnce();
    state.pollTimer = window.setInterval(pollOnce, POLL_INTERVAL_MS);
  }

  function stopPolling() {
    if (state.pollTimer) {
      window.clearInterval(state.pollTimer);
      state.pollTimer = null;
    }
    state.pollInFlight = false;
  }

  function pairWithKey(key) {
    showPairScreen('Đang ghép màn hình phụ với máy quầy…');
    var xhr = new XMLHttpRequest();
    xhr.open('POST', '/cd/api/pair', true);
    xhr.timeout = 8000;
    xhr.setRequestHeader('Content-Type', 'application/json; charset=utf-8');
    xhr.onreadystatechange = function () {
      if (xhr.readyState !== 4) return;
      if (xhr.status === 0) {
        showPairScreen('Không kết nối được tới máy quầy. Vui lòng thử quét lại QR.');
        return;
      }
      var parsed = null;
      try { parsed = JSON.parse(xhr.responseText); } catch (e) {}
      if (xhr.status !== 200 || !parsed || !parsed.ok || !parsed.token) {
        var err = (parsed && parsed.message) ? parsed.message : 'Cần ghép lại. Quét mã QR Màn hình phụ ở máy quầy.';
        showPairScreen(err);
        return;
      }
      state.token = parsed.token;
      state.version = 0;
      safeSet(STORAGE_TOKEN, state.token);
      if (window.history && typeof window.history.replaceState === 'function') {
        try { window.history.replaceState({}, document.title, '/cd/'); } catch (e) {}
      }
      startPolling();
    };
    xhr.ontimeout = function () {
      showPairScreen('Không kết nối được tới máy quầy. Vui lòng thử quét lại QR.');
    };
    try {
      xhr.send(JSON.stringify({ key: key, name: detectBrowserName() }));
    } catch (e) {
      showPairScreen('Không gửi được yêu cầu ghép thiết bị.');
    }
  }

  function init() {
    var keyFromUrl = readQueryParam('k');
    if (keyFromUrl) {
      pairWithKey(keyFromUrl);
      return;
    }
    state.token = safeGet(STORAGE_TOKEN);
    if (!state.token) {
      showPairScreen('Cần ghép lại. Quét mã QR Màn hình phụ ở máy quầy.');
      return;
    }
    startPolling();
  }

  if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', init);
  } else {
    init();
  }
})();
