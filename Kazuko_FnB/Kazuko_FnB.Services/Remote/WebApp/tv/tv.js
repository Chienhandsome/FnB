(function (win) {
  'use strict';

  var STORAGE_TOKEN = 'kazuko_tv_token';
  var POLL_ONLINE_MS = 30000;
  var POLL_OFFLINE_MS = 10000;
  var OFFLINE_TEXT_DELAY_MS = 120000;
  var PAIR_SUCCESS_DELAY_MS = 3000;
  var INFO_OVERLAY_DURATION_MS = 5000;
  var TRIPLE_KEY_WINDOW_MS = 2000;

  var app = {
    token: '',
    version: '',
    nowPlaying: '',
    pendingError: '',
    deviceName: '',
    playlistName: '',
    pollTimer: null,
    pollInFlight: false,
    firstOfflineAt: 0,
    offlineCheckTimer: null,
    infoTimer: null,
    okPressTimes: [],
    player: null
  };

  function el(id) {
    return document.getElementById(id);
  }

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
    try { return win.localStorage ? (win.localStorage.getItem(k) || '') : ''; } catch (e) { return ''; }
  }

  function safeSet(k, v) {
    try { if (win.localStorage) win.localStorage.setItem(k, v); } catch (e) {}
  }

  function safeRemove(k) {
    try { if (win.localStorage) win.localStorage.removeItem(k); } catch (e) {}
  }

  function readQueryParam(name) {
    var q = win.location.search || '';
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

  function getServerHost() {
    return (win.location && win.location.hostname) ? win.location.hostname : (win.location.host || '');
  }

  function showMessageScreen(title, body) {
    if (app.player) app.player.stop();
    setVisible(el('tv-message-screen'), true);
    var t = el('tv-msg-title');
    var b = el('tv-msg-body');
    if (t && title) t.textContent = title;
    if (b) b.textContent = body || '';
  }

  function hideMessageScreen() {
    setVisible(el('tv-message-screen'), false);
  }

  function clearOfflineIndicator() {
    app.firstOfflineAt = 0;
    if (app.offlineCheckTimer) {
      win.clearInterval(app.offlineCheckTimer);
      app.offlineCheckTimer = null;
    }
    setVisible(el('tv-offline-dot'), false);
    setVisible(el('tv-offline-msg'), false);
  }

  function updateOfflineMessage() {
    if (app.firstOfflineAt <= 0) return;
    var elapsed = (new Date()).getTime() - app.firstOfflineAt;
    if (elapsed >= OFFLINE_TEXT_DELAY_MS) {
      var msgEl = el('tv-offline-msg');
      if (msgEl) msgEl.textContent = 'Mất kết nối máy quầy ' + getServerHost();
      setVisible(msgEl, true);
    }
  }

  function markOffline() {
    if (app.firstOfflineAt === 0) {
      app.firstOfflineAt = (new Date()).getTime();
      if (!app.offlineCheckTimer) {
        app.offlineCheckTimer = win.setInterval(updateOfflineMessage, 5000);
      }
    }
    setVisible(el('tv-offline-dot'), true);
    updateOfflineMessage();
  }

  function stopPolling() {
    if (app.pollTimer) {
      win.clearTimeout(app.pollTimer);
      app.pollTimer = null;
    }
    app.pollInFlight = false;
  }

  function scheduleNextPoll(delayMs) {
    stopPolling();
    if (!app.token) return;
    app.pollTimer = win.setTimeout(pollState, delayMs);
  }

  function handleRevoked() {
    stopPolling();
    clearOfflineIndicator();
    app.token = '';
    app.version = '';
    safeRemove(STORAGE_TOKEN);
    showMessageScreen('TV quảng cáo', 'TV đã bị thu hồi, cần ghép lại');
  }

  function handleUnknown() {
    stopPolling();
    clearOfflineIndicator();
    app.token = '';
    app.version = '';
    safeRemove(STORAGE_TOKEN);
    showMessageScreen('TV quảng cáo', 'Mở link hoặc quét QR từ máy quầy (Quản trị ▸ TV quảng cáo)');
  }

  function pollState() {
    if (!app.token || app.pollInFlight) return;
    app.pollInFlight = true;

    var sentErr = app.pendingError;
    var url = '/tv/api/state?v=' + encodeURIComponent(app.version || '')
      + '&playing=' + encodeURIComponent(app.nowPlaying || '')
      + '&err=' + encodeURIComponent(sentErr || '');

    var xhr = new XMLHttpRequest();
    xhr.open('GET', url, true);
    xhr.timeout = 8000;
    xhr.setRequestHeader('X-Tv-Token', app.token);
    xhr.onreadystatechange = function () {
      if (xhr.readyState !== 4) return;
      app.pollInFlight = false;

      if (xhr.status === 0) {
        markOffline();
        scheduleNextPoll(POLL_OFFLINE_MS);
        return;
      }

      var parsed = null;
      try { parsed = JSON.parse(xhr.responseText); } catch (e) {}

      if (xhr.status === 403 && parsed && parsed.data && parsed.data.notInPlan) {
        win.location.reload();
        return;
      }

      if (xhr.status === 401) {
        if (parsed && parsed.unknown && !parsed.revoked) {
          handleUnknown();
        } else {
          handleRevoked();
        }
        return;
      }

      if (xhr.status !== 200 || !parsed || !parsed.ok) {
        markOffline();
        scheduleNextPoll(POLL_OFFLINE_MS);
        return;
      }

      clearOfflineIndicator();
      if (sentErr && app.pendingError === sentErr) {
        app.pendingError = '';
      }

      if (parsed.reload) {
        win.location.reload();
        return;
      }

      app.deviceName = parsed.deviceName || app.deviceName;
      app.playlistName = parsed.playlistName || app.playlistName;

      var nextVer = parsed.version || '';
      var isFirstLoad = !app.version;
      if (isFirstLoad || parsed.changed || nextVer !== app.version) {
        app.version = nextVer;
        hideMessageScreen();
        app.player.applyState(parsed);
      }

      scheduleNextPoll(POLL_ONLINE_MS);
    };
    xhr.ontimeout = function () {
      app.pollInFlight = false;
      markOffline();
      scheduleNextPoll(POLL_OFFLINE_MS);
    };
    try {
      xhr.send();
    } catch (e) {
      app.pollInFlight = false;
      markOffline();
      scheduleNextPoll(POLL_OFFLINE_MS);
    }
  }

  function startPairedSession() {
    app.player.setToken(app.token);
    app.version = '';
    pollState();
  }

  function pairWithCode(pairCode) {
    stopPolling();
    clearOfflineIndicator();
    showMessageScreen('Đang ghép TV…', 'Đang kết nối tới máy quầy, vui lòng chờ trong giây lát.');

    var xhr = new XMLHttpRequest();
    xhr.open('POST', '/tv/api/pair', true);
    xhr.timeout = 10000;
    xhr.setRequestHeader('Content-Type', 'application/json; charset=utf-8');
    xhr.onreadystatechange = function () {
      if (xhr.readyState !== 4) return;
      if (xhr.status === 0) {
        showMessageScreen('Không kết nối được máy quầy', 'Hãy kiểm tra mạng Wi-Fi / LAN rồi mở lại link hoặc quét lại QR.');
        return;
      }
      var parsed = null;
      try { parsed = JSON.parse(xhr.responseText); } catch (e) {}
      if (xhr.status !== 200 || !parsed || !parsed.ok || !parsed.token) {
        var msg = (parsed && parsed.message) ? parsed.message : 'Mã ghép không hợp lệ hoặc đã hết hạn.';
        showMessageScreen('Ghép TV không thành công', msg);
        return;
      }

      app.token = parsed.token;
      app.deviceName = parsed.deviceName || '';
      safeSet(STORAGE_TOKEN, app.token);

      if (win.history && typeof win.history.replaceState === 'function') {
        try { win.history.replaceState({}, document.title, '/tv/'); } catch (e) {}
      }

      showMessageScreen('Đã ghép thành công', 'Đã ghép: ' + (app.deviceName || 'TV'));
      win.setTimeout(function () {
        startPairedSession();
      }, PAIR_SUCCESS_DELAY_MS);
    };
    xhr.ontimeout = function () {
      showMessageScreen('Không kết nối được máy quầy', 'Hết thời gian chờ phản hồi. Vui lòng quét lại mã QR.');
    };
    try {
      xhr.send(JSON.stringify({ code: pairCode }));
    } catch (e) {
      showMessageScreen('Ghép TV không thành công', 'Không gửi được yêu cầu ghép tới máy quầy.');
    }
  }

  function showInfoOverlay() {
    var box = el('tv-info-overlay');
    if (!box) return;
    el('info-tv-name').textContent = app.deviceName || '(Chưa ghép)';
    el('info-playlist-name').textContent = app.playlistName || '(Không có)';
    el('info-server-ip').textContent = win.location ? (win.location.host || '') : '';
    setVisible(box, true);
    if (app.infoTimer) win.clearTimeout(app.infoTimer);
    app.infoTimer = win.setTimeout(function () {
      setVisible(box, false);
      app.infoTimer = null;
    }, INFO_OVERLAY_DURATION_MS);
  }

  function bindRemoteKeys() {
    document.addEventListener('keydown', function (e) {
      var code = e.keyCode || e.which || 0;
      var key = e.key || '';
      var isOk = code === 13 || code === 23 || code === 66 || key === 'Enter' || key === 'Select';
      if (!isOk) return;

      if (app.player && app.player.isSoundPromptVisible()) {
        app.player.unlockAudio();
      }

      var now = (new Date()).getTime();
      app.okPressTimes.push(now);
      while (app.okPressTimes.length > 0 && (now - app.okPressTimes[0]) > TRIPLE_KEY_WINDOW_MS) {
        app.okPressTimes.shift();
      }
      if (app.okPressTimes.length >= 3) {
        app.okPressTimes = [];
        showInfoOverlay();
      }
    });
  }

  function init() {
    app.player = win.KazukoTvPlayer.create({
      onNowPlaying: function (name) {
        app.nowPlaying = name || '';
      },
      onError: function (msg) {
        app.pendingError = msg || '';
      }
    });

    bindRemoteKeys();

    var pairCode = readQueryParam('pair');
    if (pairCode) {
      pairWithCode(pairCode);
      return;
    }

    app.token = safeGet(STORAGE_TOKEN);
    if (!app.token) {
      showMessageScreen('TV quảng cáo', 'Mở link hoặc quét QR từ máy quầy (Quản trị ▸ TV quảng cáo)');
      return;
    }

    startPairedSession();
  }

  if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', init);
  } else {
    init();
  }
})(window);
