(function () {
  'use strict';

  var WARN_MINUTES = 10;
  var DANGER_MINUTES = 20;
  var S = window.__kdsSettings;

  function el(id) { return document.getElementById(id); }

  function setVisible(node, visible) {
    if (!node) return;
    var cls = node.className.replace(/\bhidden\b/g, '').replace(/\s+/g, ' ').trim();
    node.className = visible ? cls : (cls ? (cls + ' hidden') : 'hidden');
  }

  function statusName(st) {
    if (st === 0) return 'Đang chờ';
    if (st === 1) return 'Chuẩn bị';
    if (st === 2) return 'Đang chế biến';
    if (st === 3) return 'Xong';
    return 'Hủy';
  }

  function statusClass(st) {
    if (st === 0) return 'st-waiting';
    if (st === 1) return 'st-preparing';
    if (st === 2) return 'st-cooking';
    return 'st-waiting';
  }

  function buildLocationNode(item) {
    var wrap = document.createElement('div');
    wrap.className = 'card-loc';
    var label = (item.label || '').trim();
    if (item.source === 1) {
      var idx = label.indexOf('#');
      var platform = idx > 0 ? label.substring(0, idx).trim() : (label || 'AppFood');
      var rest = idx >= 0 ? label.substring(idx).trim() : '';
      var chip = document.createElement('span');
      var low = platform.toLowerCase();
      var pfCls = '';
      if (low.indexOf('grab') >= 0) pfCls = ' pf-grab';
      else if (low.indexOf('shopee') >= 0) pfCls = ' pf-shopee';
      else if (low.indexOf('be') >= 0) pfCls = ' pf-be';
      chip.className = 'appfood-chip' + pfCls;
      chip.textContent = platform;
      wrap.appendChild(chip);
      if (rest) wrap.appendChild(document.createTextNode(rest));
    } else {
      wrap.textContent = label || 'Tại bàn';
    }
    return wrap;
  }

  function buildCard(item, nowMs, ctx) {
    var card = document.createElement('div');
    var isCancel = !!item.cancelPending;
    card.className = 'kds-card ' + (isCancel ? 'st-cancel' : statusClass(item.status));

    var top = document.createElement('div');
    top.className = 'card-top';
    top.appendChild(buildLocationNode(item));

    var timeBox = document.createElement('div');
    timeBox.className = 'card-time';
    var sentMs = S.parseIsoMs(item.sentAt);
    var sentSpan = document.createElement('span');
    sentSpan.className = 'card-sent';
    sentSpan.textContent = S.formatHm(sentMs);
    timeBox.appendChild(sentSpan);

    var waitSpan = document.createElement('span');
    var elapsed = sentMs > 0 ? Math.max(0, nowMs - sentMs) : 0;
    var mins = elapsed / 60000;
    waitSpan.className = mins >= DANGER_MINUTES
      ? 'card-wait wait-danger'
      : (mins >= WARN_MINUTES ? 'card-wait wait-warn' : 'card-wait');
    waitSpan.setAttribute('data-sent-ms', String(sentMs));
    waitSpan.textContent = S.formatElapsed(elapsed);
    timeBox.appendChild(waitSpan);
    top.appendChild(timeBox);
    card.appendChild(top);

    var mid = document.createElement('div');
    mid.className = 'card-mid';
    if (isCancel) {
      var banner = document.createElement('div');
      banner.className = 'card-cancel-banner';
      var cancelNum = Number(item.cancelQty) > 0 ? item.cancelQty : item.qty;
      banner.textContent = 'HỦY ' + S.formatQty(cancelNum);
      mid.appendChild(banner);
    }

    var row = document.createElement('div');
    row.className = 'card-item-row';
    if (ctx.state.settings.showImages && item.productId) {
      var cached = ctx.state.imageCache[item.productId];
      var img = document.createElement('img');
      img.className = 'card-img hidden';
      img.alt = '';
      img.setAttribute('data-pid', item.productId);
      if (cached && cached !== 'loading' && cached !== 'none') {
        img.src = cached;
        img.className = 'card-img';
      } else if (!cached) {
        ctx.requestImage(item.productId);
      }
      row.appendChild(img);
    }

    var nameWrap = document.createElement('div');
    nameWrap.className = 'card-name-wrap';
    var nameDiv = document.createElement('div');
    nameDiv.className = 'card-name';
    nameDiv.textContent = item.name || '';
    nameWrap.appendChild(nameDiv);

    var qtyRow = document.createElement('div');
    qtyRow.className = 'card-qty-row';
    var qtySpan = document.createElement('span');
    qtySpan.className = 'card-qty';
    qtySpan.textContent = '×' + S.formatQty(item.qty);
    qtyRow.appendChild(qtySpan);
    if (item.unit) {
      var unitSpan = document.createElement('span');
      unitSpan.className = 'card-unit';
      unitSpan.textContent = item.unit;
      qtyRow.appendChild(unitSpan);
    }
    nameWrap.appendChild(qtyRow);
    row.appendChild(nameWrap);
    mid.appendChild(row);

    if (item.note) {
      var noteDiv = document.createElement('div');
      noteDiv.className = 'card-note';
      noteDiv.textContent = item.note;
      mid.appendChild(noteDiv);
    }
    card.appendChild(mid);

    var foot = document.createElement('div');
    foot.className = 'card-foot';
    if (isCancel) {
      var btnConfirm = document.createElement('button');
      btnConfirm.type = 'button';
      btnConfirm.className = 'kds-btn kds-btn-danger btn-confirm-cancel';
      btnConfirm.textContent = 'Đã nhận hủy';
      btnConfirm.onclick = function (e) {
        if (e && e.stopPropagation) e.stopPropagation();
        ctx.onConfirmCancel(item);
      };
      foot.appendChild(btnConfirm);
    } else {
      var stBadge = document.createElement('span');
      stBadge.className = 'card-status ' + statusClass(item.status);
      stBadge.textContent = statusName(item.status);
      foot.appendChild(stBadge);

      var btnDone = document.createElement('button');
      btnDone.type = 'button';
      btnDone.className = 'kds-btn kds-btn-primary';
      btnDone.textContent = 'Xong ngay';
      btnDone.onclick = function (e) {
        if (e && e.stopPropagation) e.stopPropagation();
        ctx.onComplete(item);
      };
      foot.appendChild(btnDone);

      card.onclick = function () {
        ctx.onAdvance(item);
      };
    }
    card.appendChild(foot);
    return card;
  }

  function renderMain(ctx) {
    var st = ctx.state;
    var waiting = 0, preparing = 0, cooking = 0, cancel = 0;
    var i, it;
    for (i = 0; i < st.items.length; i++) {
      it = st.items[i];
      if (it.cancelPending) cancel++;
      else if (it.status === 0) waiting++;
      else if (it.status === 1) preparing++;
      else if (it.status === 2) cooking++;
    }
    el('cnt-waiting').textContent = String(waiting);
    el('cnt-preparing').textContent = String(preparing);
    el('cnt-cooking').textContent = String(cooking);
    el('cnt-cancel').textContent = String(cancel);
    el('cnt-done').textContent = String(st.done.length);

    var grid = el('kds-grid');
    grid.innerHTML = '';
    if (st.items.length === 0) {
      setVisible(grid, false);
      setVisible(el('kds-empty'), true);
    } else {
      setVisible(grid, true);
      setVisible(el('kds-empty'), false);
      var nowMs = ctx.nowServerMs();
      for (i = 0; i < st.items.length; i++) {
        grid.appendChild(buildCard(st.items[i], nowMs, ctx));
      }
    }
    if (el('modal-done').className.indexOf('hidden') < 0) {
      renderDoneList(ctx);
    }
  }

  function renderDoneList(ctx) {
    var box = el('done-list');
    box.innerHTML = '';
    var list = ctx.state.done || [];
    if (list.length === 0) {
      var emp = document.createElement('div');
      emp.className = 'kds-notice';
      emp.textContent = 'Chưa có món nào xong trong 30 phút gần đây.';
      box.appendChild(emp);
      return;
    }
    for (var i = 0; i < list.length; i++) {
      (function (item) {
        var row = document.createElement('div');
        row.className = 'done-row';
        var info = document.createElement('div');
        info.className = 'done-info';
        var title = document.createElement('div');
        title.className = 'done-title';
        title.textContent = (item.name || '') + ' ×' + S.formatQty(item.qty);
        var meta = document.createElement('div');
        meta.className = 'done-meta';
        meta.textContent = (item.label || '') + ' · Xong lúc ' + S.formatHm(S.parseIsoMs(item.changedAt));
        info.appendChild(title);
        info.appendChild(meta);
        var btn = document.createElement('button');
        btn.type = 'button';
        btn.className = 'kds-btn kds-btn-primary';
        btn.textContent = 'Trả lại';
        btn.onclick = function () { ctx.onReturnDone(item); };
        row.appendChild(info);
        row.appendChild(btn);
        box.appendChild(row);
      })(list[i]);
    }
  }

  function updateTimers(nowMs) {
    el('kds-clock').textContent = S.formatClock(nowMs);
    var nodes = el('kds-grid').getElementsByTagName('span');
    for (var i = 0; i < nodes.length; i++) {
      var sentAttr = nodes[i].getAttribute('data-sent-ms');
      if (!sentAttr) continue;
      var sentMs = parseInt(sentAttr, 10);
      if (isNaN(sentMs) || sentMs <= 0) continue;
      var elapsed = Math.max(0, nowMs - sentMs);
      nodes[i].textContent = S.formatElapsed(elapsed);
      var mins = elapsed / 60000;
      if (mins >= DANGER_MINUTES) nodes[i].className = 'card-wait wait-danger';
      else if (mins >= WARN_MINUTES) nodes[i].className = 'card-wait wait-warn';
      else nodes[i].className = 'card-wait';
    }
  }

  function applyLoadedImage(productId, src) {
    var imgs = el('kds-grid').getElementsByTagName('img');
    for (var i = 0; i < imgs.length; i++) {
      if (imgs[i].getAttribute('data-pid') === productId) {
        imgs[i].src = src;
        setVisible(imgs[i], true);
      }
    }
  }

  function syncSettingsUi(st, ttsNote) {
    S.syncSegmented('seg-sound-mode', 'data-sound', st.settings.soundMode);
    S.syncSegmented('seg-card-size', 'data-size', st.settings.cardSize);
    S.syncSegmented('seg-theme', 'data-theme', st.settings.theme);
    el('inp-volume').value = String(st.settings.volume);
    el('lbl-volume').textContent = st.settings.volume + '%';
    el('chk-notify-new').checked = !!st.settings.notifyNew;
    el('chk-notify-cancel').checked = !!st.settings.notifyCancel;
    el('chk-notify-appfood').checked = !!st.settings.notifyAppFood;
    el('chk-show-images').checked = !!st.settings.showImages;
    el('settings-device-info').textContent = (st.deviceName || 'Bếp 1')
      + (st.stationName ? (' · ' + st.stationName) : '');
    if (ttsNote) {
      el('settings-tts-note').textContent = ttsNote;
      setVisible(el('settings-tts-note'), true);
    } else {
      setVisible(el('settings-tts-note'), false);
    }
  }

  function bindSettingsEvents(ctx) {
    var st = ctx.state;
    el('seg-sound-mode').onclick = function (e) {
      var target = e ? (e.target || e.srcElement) : null;
      var val = target ? target.getAttribute('data-sound') : null;
      if (!val) return;
      st.settings.soundMode = val;
      var note = '';
      if (val === 'tts' && !window.__kdsSound.hasVietnameseVoice()) {
        st.settings.soundMode = 'bell';
        note = 'Trình duyệt không có giọng tiếng Việt — tự chuyển về Chuông.';
      }
      S.save(st.settings);
      window.__kdsSound.updateUnlockButton();
      syncSettingsUi(st, note);
    };
    el('seg-card-size').onclick = function (e) {
      var target = e ? (e.target || e.srcElement) : null;
      var val = target ? target.getAttribute('data-size') : null;
      if (!val) return;
      st.settings.cardSize = val;
      S.save(st.settings);
      S.applyCardSize(val);
      syncSettingsUi(st, '');
    };
    el('seg-theme').onclick = function (e) {
      var target = e ? (e.target || e.srcElement) : null;
      var val = target ? target.getAttribute('data-theme') : null;
      if (!val) return;
      st.settings.theme = val;
      S.save(st.settings);
      S.applyTheme(val);
      syncSettingsUi(st, '');
    };
    function onVolChange() {
      st.settings.volume = parseInt(el('inp-volume').value, 10) || 80;
      el('lbl-volume').textContent = st.settings.volume + '%';
      S.save(st.settings);
    }
    el('inp-volume').onchange = onVolChange;
    el('inp-volume').oninput = onVolChange;
    el('chk-notify-new').onchange = function () { st.settings.notifyNew = !!el('chk-notify-new').checked; S.save(st.settings); };
    el('chk-notify-cancel').onchange = function () { st.settings.notifyCancel = !!el('chk-notify-cancel').checked; S.save(st.settings); };
    el('chk-notify-appfood').onchange = function () { st.settings.notifyAppFood = !!el('chk-notify-appfood').checked; S.save(st.settings); };
    el('chk-show-images').onchange = function () {
      st.settings.showImages = !!el('chk-show-images').checked;
      S.save(st.settings);
      renderMain(ctx);
    };
    el('btn-test-sound').onclick = function () { window.__kdsSound.playTest(); };
    el('btn-change-station').onclick = function () {
      setVisible(el('modal-settings'), false);
      ctx.onChangeStation();
    };
  }

  window.__kdsUi = {
    setVisible: setVisible,
    statusName: statusName,
    renderMain: renderMain,
    renderDoneList: renderDoneList,
    updateTimers: updateTimers,
    applyLoadedImage: applyLoadedImage,
    syncSettingsUi: syncSettingsUi,
    bindSettingsEvents: bindSettingsEvents
  };
})();
