namespace Kazuko_FnB.Services.Remote.Web
{
    /// <summary>
    /// JavaScript thuần (ES2017, tương thích Safari iOS 13+) cho web app Order từ xa đợt 1:
    /// Đăng nhập, Sơ đồ bàn chỉ xem (tự làm tươi 5 giây), thanh mất kết nối, xử lý hết phiên / đổi mã kết nối.
    /// </summary>
    internal static class RemoteWebJs
    {
        public const string Script = @"
(function () {
  'use strict';

  var STORAGE_KEY = 'kazuko_remote_k';
  var STORAGE_USER = 'kazuko_remote_user';

  var state = {
    accessKey: '',
    user: null,
    areas: [],
    selectedAreaId: '',
    tables: [],
    filter: 'all',
    offline: false,
    refreshTimer: null,
    pingTimer: null
  };

  function el(id) { return document.getElementById(id); }

  function readQueryKey() {
    var q = window.location.search || '';
    if (q.indexOf('?') === 0) q = q.substring(1);
    var parts = q.split('&');
    for (var i = 0; i < parts.length; i++) {
      var kv = parts[i].split('=');
      if (kv[0] === 'k' && kv.length > 1) {
        try { return decodeURIComponent(kv[1]); } catch (e) { return kv[1]; }
      }
    }
    return '';
  }

  function safeStorageGet(k) {
    try { return window.localStorage.getItem(k) || ''; } catch (e) { return ''; }
  }

  function safeStorageSet(k, v) {
    try { window.localStorage.setItem(k, v || ''); } catch (e) {}
  }

  function newReqId() {
    if (window.crypto && window.crypto.getRandomValues) {
      var arr = new Uint8Array(12);
      window.crypto.getRandomValues(arr);
      var out = '';
      for (var i = 0; i < arr.length; i++) {
        out += (arr[i] < 16 ? '0' : '') + arr[i].toString(16);
      }
      return out;
    }
    var t = Date.now().toString(36);
    var r = Math.random().toString(36).substring(2, 10);
    return t + '-' + r;
  }

  function formatMoney(v) {
    if (v === null || v === undefined) return '—';
    var n = Number(v);
    if (isNaN(n)) return '—';
    return Math.round(n).toString().replace(/\B(?=(\d{3})+(?!\d))/g, '.');
  }

  function formatMinutes(m) {
    if (m === null || m === undefined) return '';
    var mins = parseInt(m, 10);
    if (isNaN(mins) || mins < 0) return '';
    if (mins < 60) return mins + '\'';
    return Math.floor(mins / 60) + 'h ' + (mins % 60) + '\'';
  }

  function showView(name) {
    state.currentView = name;
    el('view-invalid').classList.toggle('hidden', name !== 'invalid');
    el('view-login').classList.toggle('hidden', name !== 'login');
    el('view-map').classList.toggle('hidden', name !== 'map');
    var ov = el('view-order');
    if (ov) ov.classList.toggle('hidden', name !== 'order');
    var pv = el('view-pay');
    if (pv) pv.classList.toggle('hidden', name !== 'pay');
    if (name !== 'map') stopMapRefresh();
  }

  function showModal(message) {
    el('modal-msg').textContent = message || '';
    el('modal-backdrop').classList.remove('hidden');
  }

  function hideModal() {
    el('modal-backdrop').classList.add('hidden');
  }

  function setOffline(isOff) {
    if (state.offline === isOff) return;
    state.offline = isOff;
    el('offline-bar').classList.toggle('hidden', !isOff);
    el('btn-login').disabled = isOff;
    el('btn-logout').disabled = isOff;
    if (isOff) {
      startPingLoop();
    } else {
      stopPingLoop();
      if (state.user && state.currentView === 'map') {
        loadAreasAndTables();
      }
    }
    if (window.__kazukoOrder && window.__kazukoOrder.onOfflineChange) {
      window.__kazukoOrder.onOfflineChange(isOff);
    }
  }

  function startPingLoop() {
    if (state.pingTimer) return;
    state.pingTimer = window.setInterval(function () {
      fetch('/ping', { credentials: 'same-origin', cache: 'no-store' })
        .then(function (r) { return r.ok ? r.json() : null; })
        .then(function (j) {
          if (j && j.ok) setOffline(false);
        })
        .catch(function () {});
    }, 5000);
  }

  function stopPingLoop() {
    if (state.pingTimer) {
      window.clearInterval(state.pingTimer);
      state.pingTimer = null;
    }
  }

  function startMapRefresh() {
    stopMapRefresh();
    state.refreshTimer = window.setInterval(function () {
      if (!state.offline && state.user) {
        loadTablesOnly();
      }
    }, 5000);
  }

  function stopMapRefresh() {
    if (state.refreshTimer) {
      window.clearInterval(state.refreshTimer);
      state.refreshTimer = null;
    }
  }

  async function apiFetch(url, options) {
    var opts = options || {};
    opts.credentials = 'same-origin';
    opts.cache = 'no-store';
    opts.headers = opts.headers || {};
    if (state.accessKey) {
      opts.headers['X-Remote-Key'] = state.accessKey;
    }
    if (opts.method === 'POST') {
      opts.headers['Content-Type'] = 'application/json; charset=utf-8';
      if (!opts.headers['X-Req-Id']) {
        opts.headers['X-Req-Id'] = newReqId();
      }
    }
    var resp;
    try {
      resp = await fetch(url, opts);
    } catch (err) {
      setOffline(true);
      throw err;
    }
    setOffline(false);
    var json = null;
    try { json = await resp.json(); } catch (e) { json = { ok: false, data: null, message: 'Lỗi phản hồi máy chủ.' }; }

    if (resp.status === 403 && json && json.data && json.data.invalidKey) {
      state.user = null;
      if (window.__kazukoOrder && window.__kazukoOrder.onSessionEnded) window.__kazukoOrder.onSessionEnded();
      showView('invalid');
      return { handled: true, status: resp.status, json: json };
    }
    if (resp.status === 401 && url !== '/api/login') {
      var wasLoggedIn = state.user !== null;
      state.user = null;
      if (window.__kazukoOrder && window.__kazukoOrder.onSessionEnded) window.__kazukoOrder.onSessionEnded();
      showLogin(wasLoggedIn ? 'Phiên đăng nhập đã hết hạn. Vui lòng đăng nhập lại.' : '');
      return { handled: true, status: resp.status, json: json };
    }
    return { handled: false, status: resp.status, json: json };
  }

  function showLogin(notice) {
    var savedUser = safeStorageGet(STORAGE_USER);
    if (savedUser && !el('inp-user').value) {
      el('inp-user').value = savedUser;
    }
    el('inp-pass').value = '';
    el('login-error').textContent = notice || '';
    showView('login');
  }

  async function doLogin(evt) {
    evt.preventDefault();
    if (state.offline) return;
    var user = (el('inp-user').value || '').trim();
    var pass = el('inp-pass').value || '';
    el('login-error').textContent = '';
    if (!user) {
      el('login-error').textContent = 'Mời nhập tên đăng nhập.';
      return;
    }
    el('btn-login').disabled = true;
    try {
      var res = await apiFetch('/api/login', {
        method: 'POST',
        body: JSON.stringify({ k: state.accessKey, user: user, pass: pass })
      });
      if (res.handled) return;
      if (!res.json || !res.json.ok) {
        el('login-error').textContent = (res.json && res.json.message) ? res.json.message : 'Đăng nhập thất bại.';
        return;
      }
      safeStorageSet(STORAGE_USER, user);
      el('inp-pass').value = '';
      enterMap(res.json.data);
    } catch (e) {
      el('login-error').textContent = 'Không kết nối được tới máy quầy.';
    } finally {
      el('btn-login').disabled = state.offline;
    }
  }

  async function doLogout() {
    if (state.offline) return;
    if (window.__kazukoOrder && window.__kazukoOrder.onSessionEnded) window.__kazukoOrder.onSessionEnded();
    try {
      await apiFetch('/api/logout', { method: 'POST', body: '{}' });
    } catch (e) {}
    state.user = null;
    showLogin('');
  }

  function enterMap(userData) {
    state.user = userData;
    el('topbar-user-name').textContent = (userData && (userData.displayName || userData.userName)) || '';
    showView('map');
    loadAreasAndTables();
    startMapRefresh();
  }

  async function loadAreasAndTables() {
    try {
      var res = await apiFetch('/api/areas');
      if (res.handled || !res.json || !res.json.ok) return;
      state.areas = res.json.data || [];
      if (state.areas.length > 0) {
        var exists = false;
        for (var i = 0; i < state.areas.length; i++) {
          if (state.areas[i].id === state.selectedAreaId) { exists = true; break; }
        }
        if (!exists) state.selectedAreaId = state.areas[0].id;
      } else {
        state.selectedAreaId = '';
      }
      renderAreas();
      await loadTablesOnly();
    } catch (e) {}
  }

  async function loadTablesOnly() {
    try {
      var qs = state.selectedAreaId ? ('?area=' + encodeURIComponent(state.selectedAreaId)) : '';
      var res = await apiFetch('/api/tables' + qs);
      if (res.handled || !res.json || !res.json.ok) return;
      var data = res.json.data || {};
      state.tables = data.tables || [];
      if (state.user && typeof data.canViewPrice === 'boolean') {
        state.user.canViewPrice = data.canViewPrice;
      }
      renderFilterCounts();
      renderTables();
    } catch (e) {}
  }

  function renderAreas() {
    var box = el('area-tabs');
    box.innerHTML = '';
    for (var i = 0; i < state.areas.length; i++) {
      (function (area) {
        var btn = document.createElement('button');
        btn.type = 'button';
        btn.className = 'area-tab' + (area.id === state.selectedAreaId ? ' active' : '');
        btn.textContent = area.name || '';
        btn.addEventListener('click', function () {
          state.selectedAreaId = area.id;
          renderAreas();
          loadTablesOnly();
        });
        box.appendChild(btn);
      })(state.areas[i]);
    }
  }

  function isOccupiedTable(t) {
    return t.status === 'in_use' || t.status === 'temp_printed';
  }

  function renderFilterCounts() {
    var total = state.tables.length;
    var busy = 0;
    var empty = 0;
    for (var i = 0; i < state.tables.length; i++) {
      if (isOccupiedTable(state.tables[i])) busy++;
      else if (state.tables[i].status === 'empty') empty++;
    }
    el('flt-all').textContent = 'Tất cả (' + total + ')';
    el('flt-empty').textContent = 'Trống (' + empty + ')';
    el('flt-busy').textContent = 'Có khách (' + busy + ')';
  }

  function renderTables() {
    var grid = el('tables-grid');
    grid.innerHTML = '';
    var canViewPrice = !!(state.user && state.user.canViewPrice);
    var shown = 0;

    for (var i = 0; i < state.tables.length; i++) {
      var t = state.tables[i];
      var busy = isOccupiedTable(t);
      if (state.filter === 'empty' && t.status !== 'empty') continue;
      if (state.filter === 'busy' && !busy) continue;
      shown++;

      var tile = document.createElement('button');
      tile.type = 'button';
      tile.className = 'table-tile st-' + (t.status || 'empty') + (t.lockedByOther ? ' locked' : '');

      var top = document.createElement('div');
      top.className = 'tile-top';
      var nameSpan = document.createElement('span');
      nameSpan.className = 'tile-name';
      nameSpan.textContent = t.name || '';
      var badge = document.createElement('span');
      badge.className = 'tile-badge';
      if (t.status === 'temp_printed') badge.textContent = 'Tạm tính';
      else if (t.status === 'in_use') badge.textContent = formatMinutes(t.minutes);
      else badge.textContent = t.statusLabel || '';
      top.appendChild(nameSpan);
      top.appendChild(badge);
      tile.appendChild(top);

      if (busy) {
        var mid = document.createElement('div');
        mid.className = 'tile-mid';
        mid.textContent = canViewPrice ? formatMoney(t.total) : '—';
        tile.appendChild(mid);

        var sub = document.createElement('div');
        sub.className = 'tile-sub';
        var parts = [];
        if (t.startTime) parts.push('vào ' + t.startTime);
        if (t.status === 'temp_printed' && t.minutes !== null && t.minutes !== undefined) {
          parts.push(formatMinutes(t.minutes));
        }
        sub.textContent = parts.join(' · ');
        tile.appendChild(sub);
      } else {
        var emptySub = document.createElement('div');
        emptySub.className = 'tile-sub';
        emptySub.textContent = t.statusLabel || 'Trống';
        tile.appendChild(emptySub);
      }

      if (t.lockedByOther && t.lockedBy) {
        var lk = document.createElement('div');
        lk.className = 'tile-lock';
        lk.textContent = 'Đang giữ: ' + t.lockedBy;
        tile.appendChild(lk);
      }

      (function (captured) {
        tile.addEventListener('click', function () {
          if (window.__kazukoOrder && window.__kazukoOrder.onTableClick) {
            window.__kazukoOrder.onTableClick(captured);
          }
        });
      })(t);
      grid.appendChild(tile);
    }

    if (shown === 0) {
      var emp = document.createElement('div');
      emp.className = 'empty-state';
      emp.textContent = 'Không có bàn phù hợp.';
      grid.appendChild(emp);
    }
  }

  function bindFilter(id, value) {
    el(id).addEventListener('click', function () {
      state.filter = value;
      el('flt-all').classList.toggle('active', value === 'all');
      el('flt-empty').classList.toggle('active', value === 'empty');
      el('flt-busy').classList.toggle('active', value === 'busy');
      renderTables();
    });
  }

  async function init() {
    var queryKey = readQueryKey();
    if (queryKey) {
      state.accessKey = queryKey;
      safeStorageSet(STORAGE_KEY, queryKey);
    } else {
      state.accessKey = safeStorageGet(STORAGE_KEY);
    }

    el('login-form').addEventListener('submit', doLogin);
    el('btn-logout').addEventListener('click', doLogout);
    el('modal-close').addEventListener('click', hideModal);
    bindFilter('flt-all', 'all');
    bindFilter('flt-empty', 'empty');
    bindFilter('flt-busy', 'busy');

    try {
      var res = await apiFetch('/api/me');
      if (res.handled) return;
      if (res.json && res.json.ok && res.json.data) {
        enterMap(res.json.data);
        return;
      }
    } catch (e) {}
    showLogin('');
  }

  window.__kazukoCore = {
    state: state,
    el: el,
    apiFetch: apiFetch,
    newReqId: newReqId,
    formatMoney: formatMoney,
    formatMinutes: formatMinutes,
    showView: showView,
    showModal: showModal,
    hideModal: hideModal,
    enterMap: enterMap,
    loadTablesOnly: loadTablesOnly,
    startMapRefresh: startMapRefresh,
    safeStorageGet: safeStorageGet,
    safeStorageSet: safeStorageSet
  };

  if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', init);
  } else {
    init();
  }
})();
";
    }
}
