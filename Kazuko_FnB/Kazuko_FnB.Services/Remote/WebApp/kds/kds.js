(function () {
  'use strict';

  var STORAGE_TOKEN = 'kazuko_kds_token';
  var STORAGE_DEVICE_NAME = 'kazuko_kds_device_name';
  var STORAGE_STATION_ID = 'kazuko_kds_station_id';
  var STORAGE_STATION_NAME = 'kazuko_kds_station_name';
  var DONE_RETENTION_MS = 30 * 60 * 1000;

  var S = window.__kdsSettings;
  var Sound = window.__kdsSound;
  var Ui = window.__kdsUi;

  var state = {
    token: '',
    deviceName: '',
    pairKey: '',
    stationId: '',
    stationName: '',
    stations: [],
    version: -1,
    hasLoadedStation: false,
    serverOffsetMs: 0,
    items: [],
    done: [],
    seenIds: {},
    seenCancelIds: {},
    failCount: 0,
    offline: false,
    pollTimer: null,
    tickTimer: null,
    pollInFlight: false,
    undoInfo: null,
    undoTimer: null,
    settings: S.load(),
    imageCache: {}
  };

  function el(id) { return document.getElementById(id); }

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

  function showView(viewId) {
    var ids = ['view-pair', 'view-revoked', 'view-stations', 'view-main'];
    for (var i = 0; i < ids.length; i++) {
      Ui.setVisible(el(ids[i]), ids[i] === viewId);
    }
    if (viewId !== 'view-main') {
      stopPolling();
      Sound.stopCancelLoop();
    }
  }

  function nowServerMs() {
    return (new Date()).getTime() + state.serverOffsetMs;
  }

  function updateServerOffset(serverTimeIso) {
    var srvMs = S.parseIsoMs(serverTimeIso);
    if (srvMs > 0) {
      state.serverOffsetMs = srvMs - (new Date()).getTime();
    }
  }

  function xhrJson(method, url, bodyObj, withAuth, callback) {
    var xhr = new XMLHttpRequest();
    xhr.open(method, url, true);
    xhr.timeout = 8000;
    if (withAuth && state.token) {
      xhr.setRequestHeader('X-Kds-Token', state.token);
    }
    if (method === 'POST') {
      xhr.setRequestHeader('Content-Type', 'application/json; charset=utf-8');
    }
    xhr.onreadystatechange = function () {
      if (xhr.readyState !== 4) return;
      if (xhr.status === 0) {
        callback({ networkError: true, status: 0, json: null });
        return;
      }
      var parsed = null;
      try { parsed = JSON.parse(xhr.responseText); } catch (e) {}
      if (xhr.status === 403 && parsed && parsed.data && parsed.data.notInPlan) {
        window.location.reload();
        return;
      }
      if (xhr.status === 401 && withAuth) {
        handleRevoked();
        callback({ handled: true, status: 401, json: parsed });
        return;
      }
      callback({ networkError: false, handled: false, status: xhr.status, json: parsed });
    };
    xhr.ontimeout = function () {
      callback({ networkError: true, status: 0, json: null });
    };
    try {
      xhr.send(bodyObj ? JSON.stringify(bodyObj) : null);
    } catch (e) {
      callback({ networkError: true, status: 0, json: null });
    }
  }

  function handleRevoked() {
    stopPolling();
    Sound.stopCancelLoop();
    state.token = '';
    S.safeRemove(STORAGE_TOKEN);
    setOffline(false);
    hideUndoBar();
    showView('view-revoked');
  }

  function setOffline(isOff) {
    state.offline = isOff;
    Ui.setVisible(el('kds-offline'), isOff);
    var dot = el('kds-conn-dot');
    if (dot) {
      dot.className = isOff ? 'kds-conn-dot offline' : 'kds-conn-dot online';
      dot.title = isOff ? 'Mất kết nối máy quầy' : 'Đang kết nối';
    }
  }

  function showPairView(key) {
    state.pairKey = key || '';
    el('pair-error').textContent = '';
    Ui.setVisible(el('pair-no-key'), !state.pairKey);
    Ui.setVisible(el('pair-form'), !!state.pairKey);
    if (state.pairKey) {
      el('inp-device-name').value = state.deviceName || 'Bếp 1';
    }
    showView('view-pair');
  }

  function submitPair(evt) {
    if (evt && evt.preventDefault) evt.preventDefault();
    if (!state.pairKey) return;
    var name = (el('inp-device-name').value || '').trim() || 'Bếp 1';
    el('btn-pair').disabled = true;
    el('pair-error').textContent = '';
    xhrJson('POST', '/kds/api/pair', { key: state.pairKey, name: name }, false, function (res) {
      el('btn-pair').disabled = false;
      if (res.networkError) {
        el('pair-error').textContent = 'Không kết nối được tới máy quầy.';
        return;
      }
      if (!res.json || !res.json.ok || !res.json.token) {
        el('pair-error').textContent = (res.json && res.json.message)
          ? res.json.message
          : 'Ghép thiết bị thất bại.';
        return;
      }
      state.token = res.json.token;
      state.deviceName = res.json.name || name;
      S.safeSet(STORAGE_TOKEN, state.token);
      S.safeSet(STORAGE_DEVICE_NAME, state.deviceName);
      if (window.history && typeof window.history.replaceState === 'function') {
        try { window.history.replaceState({}, document.title, '/kds/'); } catch (e) {}
      }
      loadStations(true);
    });
  }

  function loadStations(autoEnterSaved) {
    showView('view-stations');
    el('stations-list').innerHTML = '';
    Ui.setVisible(el('stations-empty'), false);
    Ui.setVisible(el('btn-stations-retry'), false);
    xhrJson('GET', '/kds/api/stations', null, true, function (res) {
      if (res.handled) return;
      if (res.networkError || !res.json || !res.json.ok) {
        el('stations-empty').textContent = 'Không tải được danh sách trạm từ máy quầy.';
        Ui.setVisible(el('stations-empty'), true);
        Ui.setVisible(el('btn-stations-retry'), true);
        return;
      }
      state.stations = res.json.stations || [];
      if (autoEnterSaved && state.stationId) {
        for (var i = 0; i < state.stations.length; i++) {
          if (state.stations[i].id === state.stationId) {
            selectStation(state.stations[i].id, state.stations[i].name);
            return;
          }
        }
      }
      renderStationsList();
    });
  }

  function renderStationsList() {
    var box = el('stations-list');
    box.innerHTML = '';
    if (!state.stations || state.stations.length === 0) {
      el('stations-empty').textContent = 'Chưa có trạm chế biến nào bật chế độ Màn hình. Hãy cấu hình ở Quản trị ▸ Cấu hình máy in.';
      Ui.setVisible(el('stations-empty'), true);
      Ui.setVisible(el('btn-stations-retry'), true);
      return;
    }
    Ui.setVisible(el('stations-empty'), false);
    Ui.setVisible(el('btn-stations-retry'), false);
    for (var i = 0; i < state.stations.length; i++) {
      (function (st) {
        var btn = document.createElement('button');
        btn.type = 'button';
        btn.className = 'kds-station-pick';
        btn.textContent = st.name || '';
        btn.onclick = function () { selectStation(st.id, st.name); };
        box.appendChild(btn);
      })(state.stations[i]);
    }
  }

  function selectStation(id, name) {
    state.stationId = id;
    state.stationName = name || '';
    state.version = -1;
    state.hasLoadedStation = false;
    state.items = [];
    state.done = [];
    state.seenIds = {};
    state.seenCancelIds = {};
    S.safeSet(STORAGE_STATION_ID, id);
    S.safeSet(STORAGE_STATION_NAME, state.stationName);
    el('btn-station-name').textContent = state.stationName || 'Trạm';
    showView('view-main');
    Ui.renderMain(uiContext());
    startPolling();
    pollOnce(true);
  }

  function startPolling() {
    stopPolling();
    state.pollTimer = window.setInterval(function () { pollOnce(false); }, 2000);
    state.tickTimer = window.setInterval(onSecondTick, 1000);
    onSecondTick();
  }

  function stopPolling() {
    if (state.pollTimer) { window.clearInterval(state.pollTimer); state.pollTimer = null; }
    if (state.tickTimer) { window.clearInterval(state.tickTimer); state.tickTimer = null; }
    state.pollInFlight = false;
  }

  function pollOnce(forceFull) {
    if (!state.token || !state.stationId) return;
    if (state.pollInFlight && !forceFull) return;
    state.pollInFlight = true;
    var url = '/kds/api/items?station=' + encodeURIComponent(state.stationId);
    if (!forceFull && state.version >= 0) {
      url += '&since=' + encodeURIComponent(String(state.version));
    }
    xhrJson('GET', url, null, true, function (res) {
      state.pollInFlight = false;
      if (res.handled) return;
      if (res.networkError || !res.json || !res.json.ok) {
        state.failCount++;
        if (state.failCount >= 2) setOffline(true);
        return;
      }
      state.failCount = 0;
      if (state.offline) setOffline(false);
      if (res.json.serverTime) updateServerOffset(res.json.serverTime);
      if (typeof res.json.version === 'number') state.version = res.json.version;

      if (res.json.changed) {
        applyItemsData(res.json.items || [], res.json.done || []);
      } else {
        pruneExpiredDone();
      }
    });
  }

  function applyItemsData(nextItems, nextDone) {
    var firstLoad = !state.hasLoadedStation;
    state.hasLoadedStation = true;

    var newlyAdded = [];
    var newlyCancelled = [];
    var cancelActive = [];
    var i, it;

    for (i = 0; i < nextItems.length; i++) {
      it = nextItems[i];
      if (!it || !it.id) continue;
      if (it.cancelPending) {
        cancelActive.push(it);
        if (!firstLoad && !state.seenCancelIds[it.id]) newlyCancelled.push(it);
        state.seenCancelIds[it.id] = true;
      }
      if (!state.seenIds[it.id]) {
        if (!firstLoad && !it.cancelPending) newlyAdded.push(it);
        state.seenIds[it.id] = true;
      }
    }

    state.items = nextItems;
    state.done = nextDone;
    pruneExpiredDone();
    Ui.renderMain(uiContext());

    if (!firstLoad) {
      for (i = 0; i < newlyCancelled.length && i < 3; i++) Sound.playEvent('cancel', newlyCancelled[i]);
      for (i = 0; i < newlyAdded.length && i < 3; i++) {
        Sound.playEvent(newlyAdded[i].source === 1 ? 'appfood' : 'new', newlyAdded[i]);
      }
    }
    Sound.syncCancelLoop(cancelActive);
  }

  function pruneExpiredDone() {
    var cutoff = nowServerMs() - DONE_RETENTION_MS;
    var kept = [];
    for (var i = 0; i < state.done.length; i++) {
      var changedMs = S.parseIsoMs(state.done[i].changedAt);
      if (changedMs === 0 || changedMs >= cutoff) kept.push(state.done[i]);
    }
    var changed = kept.length !== state.done.length;
    state.done = kept;
    el('cnt-done').textContent = String(state.done.length);
    if (changed && el('modal-done').className.indexOf('hidden') < 0) {
      Ui.renderDoneList(uiContext());
    }
  }

  function onSecondTick() {
    pruneExpiredDone();
    Ui.updateTimers(nowServerMs());
  }

  function requestProductImage(productId) {
    if (!productId || state.imageCache[productId]) return;
    state.imageCache[productId] = 'loading';
    var xhr = new XMLHttpRequest();
    xhr.open('GET', '/kds/api/image?id=' + encodeURIComponent(productId), true);
    xhr.responseType = 'blob';
    xhr.timeout = 8000;
    if (state.token) xhr.setRequestHeader('X-Kds-Token', state.token);
    xhr.onreadystatechange = function () {
      if (xhr.readyState !== 4) return;
      if (xhr.status === 401) { handleRevoked(); return; }
      if (xhr.status !== 200 || xhr.getResponseHeader('X-Kds-Empty-Image') === '1' || !xhr.response || xhr.response.size <= 70) {
        state.imageCache[productId] = 'none';
        return;
      }
      var urlObj = window.URL || window.webkitURL;
      if (urlObj && typeof urlObj.createObjectURL === 'function') {
        state.imageCache[productId] = urlObj.createObjectURL(xhr.response);
        Ui.applyLoadedImage(productId, state.imageCache[productId]);
      } else if (typeof window.FileReader === 'function') {
        var reader = new window.FileReader();
        reader.onload = function () {
          state.imageCache[productId] = reader.result || 'none';
          if (state.imageCache[productId] !== 'none') Ui.applyLoadedImage(productId, state.imageCache[productId]);
        };
        reader.readAsDataURL(xhr.response);
      } else {
        state.imageCache[productId] = 'none';
      }
    };
    try { xhr.send(); } catch (e) { state.imageCache[productId] = 'none'; }
  }

  function nextStatusFor(st) {
    if (st === 0) return 1;
    if (st === 1) return 2;
    if (st === 2) return 3;
    return -1;
  }

  function advanceItem(item) {
    var next = nextStatusFor(item.status);
    if (next < 0) return;
    xhrJson('POST', '/kds/api/advance', { id: item.id, status: item.status }, true, function (res) {
      if (res.handled) return;
      if (res.json && res.json.ok) showUndoBar(item.id, item.name, next, item.status);
      pollOnce(true);
    });
  }

  function completeItem(item) {
    xhrJson('POST', '/kds/api/complete', { id: item.id, status: item.status }, true, function (res) {
      if (res.handled) return;
      if (res.json && res.json.ok) showUndoBar(item.id, item.name, 3, item.status);
      pollOnce(true);
    });
  }

  function confirmCancel(item) {
    xhrJson('POST', '/kds/api/confirm-cancel', { id: item.id }, true, function (res) {
      if (res.handled) return;
      pollOnce(true);
    });
  }

  function returnDoneItem(item) {
    xhrJson('POST', '/kds/api/return', { id: item.id }, true, function (res) {
      if (res.handled) return;
      if (res.json && res.json.ok) showUndoBar(item.id, item.name, 2, 3);
      pollOnce(true);
    });
  }

  function showUndoBar(itemId, itemName, newStatus, prevStatus) {
    hideUndoBar();
    state.undoInfo = { id: itemId, status: newStatus, previous: prevStatus };
    el('kds-undo-text').textContent = 'Đã chuyển ' + (itemName || 'món') + ' sang ' + Ui.statusName(newStatus) + ' — ';
    Ui.setVisible(el('kds-undo-bar'), true);
    state.undoTimer = window.setTimeout(hideUndoBar, 10000);
  }

  function hideUndoBar() {
    state.undoInfo = null;
    if (state.undoTimer) { window.clearTimeout(state.undoTimer); state.undoTimer = null; }
    Ui.setVisible(el('kds-undo-bar'), false);
  }

  function executeUndo() {
    if (!state.undoInfo) return;
    var payload = state.undoInfo;
    hideUndoBar();
    xhrJson('POST', '/kds/api/undo', payload, true, function (res) {
      if (res.handled) return;
      pollOnce(true);
    });
  }

  function uiContext() {
    return {
      state: state,
      nowServerMs: nowServerMs,
      requestImage: requestProductImage,
      onAdvance: advanceItem,
      onComplete: completeItem,
      onConfirmCancel: confirmCancel,
      onReturnDone: returnDoneItem,
      onChangeStation: function () { loadStations(false); }
    };
  }

  function init() {
    S.applyTheme(state.settings.theme);
    S.applyCardSize(state.settings.cardSize);
    Sound.init({
      getSettings: function () { return state.settings; },
      getCancelItems: function () {
        var out = [];
        for (var i = 0; i < state.items.length; i++) {
          if (state.items[i].cancelPending) out.push(state.items[i]);
        }
        return out;
      },
      onTtsFallback: function (note) {
        S.save(state.settings);
        Ui.syncSettingsUi(state, note);
      }
    });

    el('pair-form').onsubmit = submitPair;
    el('btn-stations-retry').onclick = function () { loadStations(false); };
    el('btn-station-name').onclick = function () { loadStations(false); };
    el('btn-sound-unlock').onclick = function () { Sound.unlock(); };
    el('btn-undo').onclick = executeUndo;
    el('btn-done-list').onclick = function () { Ui.renderDoneList(uiContext()); Ui.setVisible(el('modal-done'), true); };
    el('btn-done-close').onclick = function () { Ui.setVisible(el('modal-done'), false); };
    el('btn-settings').onclick = function () { Ui.syncSettingsUi(state, ''); Ui.setVisible(el('modal-settings'), true); };
    el('btn-settings-close').onclick = function () { Ui.setVisible(el('modal-settings'), false); };
    el('btn-theme-toggle').onclick = function () {
      state.settings.theme = state.settings.theme === 'dark' ? 'light' : 'dark';
      S.save(state.settings);
      S.applyTheme(state.settings.theme);
    };
    Ui.bindSettingsEvents(uiContext());

    state.token = S.safeGet(STORAGE_TOKEN);
    state.deviceName = S.safeGet(STORAGE_DEVICE_NAME) || 'Bếp 1';
    state.stationId = S.safeGet(STORAGE_STATION_ID);
    state.stationName = S.safeGet(STORAGE_STATION_NAME);

    var keyFromUrl = readQueryParam('k');
    if (keyFromUrl) { showPairView(keyFromUrl); return; }
    if (!state.token) { showPairView(''); return; }
    loadStations(true);
  }

  if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', init);
  } else {
    init();
  }
})();
