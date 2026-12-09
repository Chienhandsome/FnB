(function () {
  'use strict';

  var STORAGE_SETTINGS = 'kazuko_kds_settings_v1';
  var DEFAULTS = {
    theme: 'dark',
    cardSize: 'medium',
    showImages: false,
    soundMode: 'bell',
    volume: 80,
    notifyNew: true,
    notifyCancel: true,
    notifyAppFood: true
  };

  var NUM_WORDS = {
    1: 'một',
    2: 'hai',
    3: 'ba',
    4: 'bốn',
    5: 'năm',
    6: 'sáu',
    7: 'bảy',
    8: 'tám',
    9: 'chín',
    10: 'mười'
  };

  function safeGet(key) {
    try { return window.localStorage.getItem(key) || ''; } catch (e) { return ''; }
  }

  function safeSet(key, val) {
    try { window.localStorage.setItem(key, val || ''); } catch (e) {}
  }

  function safeRemove(key) {
    try { window.localStorage.removeItem(key); } catch (e) {}
  }

  function copyDefaults() {
    return {
      theme: DEFAULTS.theme,
      cardSize: DEFAULTS.cardSize,
      showImages: DEFAULTS.showImages,
      soundMode: DEFAULTS.soundMode,
      volume: DEFAULTS.volume,
      notifyNew: DEFAULTS.notifyNew,
      notifyCancel: DEFAULTS.notifyCancel,
      notifyAppFood: DEFAULTS.notifyAppFood
    };
  }

  function loadSettings() {
    var s = copyDefaults();
    var raw = safeGet(STORAGE_SETTINGS);
    if (!raw) return s;
    try {
      var parsed = JSON.parse(raw);
      if (!parsed || typeof parsed !== 'object') return s;
      if (parsed.theme === 'light' || parsed.theme === 'dark') s.theme = parsed.theme;
      if (parsed.cardSize === 'small' || parsed.cardSize === 'medium' || parsed.cardSize === 'large') {
        s.cardSize = parsed.cardSize;
      }
      if (typeof parsed.showImages === 'boolean') s.showImages = parsed.showImages;
      if (parsed.soundMode === 'bell' || parsed.soundMode === 'tts' || parsed.soundMode === 'off') {
        s.soundMode = parsed.soundMode;
      }
      if (typeof parsed.volume === 'number' && !isNaN(parsed.volume)) {
        s.volume = Math.max(10, Math.min(100, Math.round(parsed.volume)));
      }
      if (typeof parsed.notifyNew === 'boolean') s.notifyNew = parsed.notifyNew;
      if (typeof parsed.notifyCancel === 'boolean') s.notifyCancel = parsed.notifyCancel;
      if (typeof parsed.notifyAppFood === 'boolean') s.notifyAppFood = parsed.notifyAppFood;
    } catch (e) {}
    return s;
  }

  function saveSettings(s) {
    try {
      safeSet(STORAGE_SETTINGS, JSON.stringify(s));
    } catch (e) {}
  }

  function escapeHtml(text) {
    var s = (text === null || text === undefined) ? '' : String(text);
    return s
      .replace(/&/g, '&amp;')
      .replace(/</g, '&lt;')
      .replace(/>/g, '&gt;')
      .replace(/"/g, '&quot;')
      .replace(/'/g, '&#39;');
  }

  function formatQty(val) {
    var n = Number(val);
    if (isNaN(n)) return '0';
    var rounded = Math.round(n * 100) / 100;
    if (Math.floor(rounded) === rounded) return String(rounded);
    return String(rounded).replace('.', ',');
  }

  function qtyToVietnameseSpeech(val) {
    var n = Number(val);
    if (isNaN(n)) return '0';
    var rounded = Math.round(n * 100) / 100;
    if (Math.floor(rounded) === rounded && rounded >= 1 && rounded <= 10) {
      return NUM_WORDS[rounded];
    }
    return formatQty(rounded);
  }

  function buildSpeechText(item, isCancel) {
    var loc = (item && item.label) ? String(item.label).trim() : '';
    var name = (item && item.name) ? String(item.name).trim() : '';
    var qtyVal = isCancel
      ? ((item && Number(item.cancelQty) > 0) ? item.cancelQty : (item ? item.qty : 1))
      : (item ? item.qty : 1);
    var qtyWord = qtyToVietnameseSpeech(qtyVal);
    var body = (loc ? (loc + ', ') : '') + qtyWord + ' ' + name;
    return isCancel ? ('Hủy: ' + body) : body;
  }

  function parseIsoMs(isoText) {
    if (!isoText) return 0;
    var s = String(isoText).trim();
    var m = /^(\d{4})-(\d{2})-(\d{2})[T ](\d{2}):(\d{2}):(\d{2})/.exec(s);
    if (m) {
      return new Date(
        parseInt(m[1], 10),
        parseInt(m[2], 10) - 1,
        parseInt(m[3], 10),
        parseInt(m[4], 10),
        parseInt(m[5], 10),
        parseInt(m[6], 10)
      ).getTime();
    }
    var parsed = Date.parse(s);
    return isNaN(parsed) ? 0 : parsed;
  }

  function pad2(n) {
    return n < 10 ? ('0' + n) : String(n);
  }

  function formatClock(ms) {
    var d = new Date(ms);
    return pad2(d.getHours()) + ':' + pad2(d.getMinutes()) + ':' + pad2(d.getSeconds());
  }

  function formatHm(ms) {
    if (!ms) return '';
    var d = new Date(ms);
    return pad2(d.getHours()) + ':' + pad2(d.getMinutes());
  }

  function formatElapsed(elapsedMs) {
    var totalSec = Math.floor(elapsedMs / 1000);
    if (totalSec < 0) totalSec = 0;
    var mins = Math.floor(totalSec / 60);
    var secs = totalSec % 60;
    return pad2(mins) + ':' + pad2(secs);
  }

  function applyTheme(theme) {
    var isLight = theme === 'light';
    document.body.className = isLight ? 'theme-light' : 'theme-dark';
    var btn = document.getElementById('btn-theme-toggle');
    if (btn) btn.textContent = isLight ? 'Tối' : 'Sáng';
  }

  function applyCardSize(cardSize) {
    var grid = document.getElementById('kds-grid');
    if (!grid) return;
    var cls = 'size-medium';
    if (cardSize === 'small') cls = 'size-small';
    else if (cardSize === 'large') cls = 'size-large';
    grid.className = 'kds-grid ' + cls;
  }

  function syncSegmented(containerId, attrName, activeValue) {
    var box = document.getElementById(containerId);
    if (!box) return;
    var btns = box.getElementsByTagName('button');
    for (var i = 0; i < btns.length; i++) {
      var val = btns[i].getAttribute(attrName);
      if (val === activeValue) {
        btns[i].className = 'kds-seg-btn active';
      } else {
        btns[i].className = 'kds-seg-btn';
      }
    }
  }

  window.__kdsSettings = {
    safeGet: safeGet,
    safeSet: safeSet,
    safeRemove: safeRemove,
    load: loadSettings,
    save: saveSettings,
    escapeHtml: escapeHtml,
    formatQty: formatQty,
    qtyToVietnameseSpeech: qtyToVietnameseSpeech,
    buildSpeechText: buildSpeechText,
    parseIsoMs: parseIsoMs,
    formatClock: formatClock,
    formatHm: formatHm,
    formatElapsed: formatElapsed,
    applyTheme: applyTheme,
    applyCardSize: applyCardSize,
    syncSegmented: syncSegmented
  };
})();
