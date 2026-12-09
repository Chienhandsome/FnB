(function (win) {
  'use strict';

  var REFRESH_MS = 30000;
  var CLIP_SKIP_MS = 5000;
  var CLIP_WATCHDOG_MS = 8000;

  var s = {
    active: false,
    token: '',
    version: '',
    items: [],
    pendingItems: null,
    idx: -1,
    currentItem: null,
    slideTimer: null,
    skipTimer: null,
    watchdogTimer: null,
    refreshTimer: null,
    inFlight: false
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

  function appendToken(url, token) {
    if (!url || !token) return url || '';
    var sep = url.indexOf('?') >= 0 ? '&' : '?';
    return url + sep + 't=' + encodeURIComponent(token);
  }

  function clearPlayTimers() {
    if (s.slideTimer) { win.clearTimeout(s.slideTimer); s.slideTimer = null; }
    if (s.skipTimer) { win.clearTimeout(s.skipTimer); s.skipTimer = null; }
    if (s.watchdogTimer) { win.clearTimeout(s.watchdogTimer); s.watchdogTimer = null; }
  }

  function stopVideo() {
    var vid = el('idle-media-video');
    if (!vid) return;
    try { vid.pause(); } catch (e) {}
    vid.removeAttribute('src');
    try { vid.load(); } catch (e) {}
    setVisible(vid, false);
  }

  function showDefaultIdle() {
    clearPlayTimers();
    stopVideo();
    var img = el('idle-media-img');
    if (img) {
      img.removeAttribute('src');
      setVisible(img, false);
    }
    setVisible(el('idle-media-wrap'), false);
    setVisible(el('idle-default'), true);
    s.currentItem = null;
  }

  function showMediaMode() {
    setVisible(el('idle-default'), false);
    setVisible(el('idle-media-wrap'), true);
  }

  function updateBottomBar(store, content) {
    var storeEl = el('idle-bar-store');
    var greetEl = el('idle-bar-greeting');
    var storeText = (content && content.showStoreName && store && store.name) ? store.name : '';
    var greetText = (content && content.greeting) ? content.greeting : '';
    if (storeEl) {
      storeEl.textContent = storeText;
      setVisible(storeEl, !!storeText);
    }
    if (greetEl) {
      greetEl.textContent = greetText;
      setVisible(greetEl, !!greetText);
    }
    var bar = el('idle-media-bar');
    if (bar) {
      setVisible(bar, !!(storeText || greetText));
    }
  }

  function handleClipError(item) {
    if (!s.active || s.currentItem !== item) return;
    clearPlayTimers();
    s.skipTimer = win.setTimeout(function () {
      if (s.active && s.currentItem === item) playNext();
    }, CLIP_SKIP_MS);
  }

  function playItem(item) {
    clearPlayTimers();
    s.currentItem = item;
    var img = el('idle-media-img');
    var vid = el('idle-media-video');

    if (item.kind === 'clip') {
      if (img) setVisible(img, false);
      if (!vid) {
        s.slideTimer = win.setTimeout(playNext, 1000);
        return;
      }
      setVisible(vid, true);
      vid.muted = true;
      vid.volume = 0;
      vid.src = appendToken(item.url, s.token);
      try { vid.load(); } catch (e) {}

      s.watchdogTimer = win.setTimeout(function () {
        if (s.active && s.currentItem === item && (vid.readyState < 2 || vid.paused)) {
          handleClipError(item);
        }
      }, CLIP_WATCHDOG_MS);

      try {
        var p = vid.play();
        if (p && typeof p.then === 'function') {
          p.then(function () {}, function () { handleClipError(item); });
        }
      } catch (e) {
        handleClipError(item);
      }
      return;
    }

    stopVideo();
    if (img) {
      img.src = appendToken(item.url, s.token);
      setVisible(img, true);
    }
    var sec = (typeof item.seconds === 'number' && item.seconds >= 3) ? item.seconds : 8;
    s.slideTimer = win.setTimeout(playNext, sec * 1000);
  }

  function playNext() {
    if (!s.active) return;
    clearPlayTimers();
    if (s.pendingItems !== null) {
      s.items = s.pendingItems;
      s.pendingItems = null;
      s.idx = -1;
    }
    if (!s.items || !s.items.length) {
      showDefaultIdle();
      return;
    }
    showMediaMode();
    s.idx = (s.idx + 1) % s.items.length;
    playItem(s.items[s.idx]);
  }

  function applyFetched(parsed) {
    if (!s.active) return;
    var items = (parsed && parsed.enabled && parsed.items) ? parsed.items : [];
    var ver = (parsed && parsed.version) ? parsed.version : '';
    if (!items.length) {
      s.version = ver;
      s.items = [];
      s.pendingItems = null;
      showDefaultIdle();
      return;
    }
    if (ver && ver === s.version && s.currentItem) {
      return;
    }
    s.version = ver;
    if (!s.currentItem) {
      s.items = items;
      s.pendingItems = null;
      s.idx = -1;
      playNext();
    } else {
      s.pendingItems = items;
    }
  }

  function fetchIdleList() {
    if (!s.active || !s.token || s.inFlight) return;
    s.inFlight = true;
    var xhr = new XMLHttpRequest();
    xhr.open('GET', '/cd/api/idle', true);
    xhr.timeout = 6000;
    xhr.setRequestHeader('X-Cd-Token', s.token);
    xhr.onreadystatechange = function () {
      if (xhr.readyState !== 4) return;
      s.inFlight = false;
      if (xhr.status !== 200) return;
      var parsed = null;
      try { parsed = JSON.parse(xhr.responseText); } catch (e) {}
      if (parsed && parsed.ok) {
        applyFetched(parsed);
      }
    };
    xhr.ontimeout = function () { s.inFlight = false; };
    try { xhr.send(); } catch (e) { s.inFlight = false; }
  }

  function bindVideoEvents() {
    var vid = el('idle-media-video');
    if (!vid) return;
    vid.addEventListener('playing', function () {
      if (s.watchdogTimer) { win.clearTimeout(s.watchdogTimer); s.watchdogTimer = null; }
    });
    vid.addEventListener('ended', function () {
      if (s.active) playNext();
    });
    vid.addEventListener('error', function () {
      if (s.active && s.currentItem) handleClipError(s.currentItem);
    });
  }

  function activate(token, store, content) {
    s.token = token || '';
    updateBottomBar(store, content);
    if (!content || !content.idlePlaylistEnabled) {
      deactivate();
      return;
    }
    if (!s.active) {
      s.active = true;
      s.version = '';
      fetchIdleList();
      s.refreshTimer = win.setInterval(fetchIdleList, REFRESH_MS);
    } else {
      fetchIdleList();
    }
  }

  function deactivate() {
    s.active = false;
    s.version = '';
    s.items = [];
    s.pendingItems = null;
    s.idx = -1;
    if (s.refreshTimer) {
      win.clearInterval(s.refreshTimer);
      s.refreshTimer = null;
    }
    showDefaultIdle();
  }

  if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', bindVideoEvents);
  } else {
    bindVideoEvents();
  }

  win.CdIdle = {
    activate: activate,
    deactivate: deactivate
  };
})(window);
