(function (win) {
  'use strict';

  var CLIP_SKIP_DELAY_MS = 5000;
  var CLIP_STALL_TIMEOUT_MS = 8000;
  var TICKER_SPEED_PX_PER_SEC = 95;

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

  function clampVolume(vol) {
    var v = typeof vol === 'number' ? vol : 60;
    if (v < 0) v = 0;
    if (v > 100) v = 100;
    return v / 100;
  }

  function musicKey(list) {
    if (!list || !list.length) return '';
    var out = [];
    for (var i = 0; i < list.length; i++) {
      if (list[i] && list[i].mediaId) out.push(list[i].mediaId);
    }
    return out.join(',');
  }

  function createPlayer(callbacks) {
    var cb = callbacks || {};
    var token = '';
    var activeState = null;
    var pendingState = null;
    var itemIndex = -1;
    var activeLayerIdx = 0;
    var slideTimer = null;
    var clipSkipTimer = null;
    var clipWatchdogTimer = null;
    var currentItem = null;
    var playingClip = false;
    var soundUnlocked = false;
    var audioBlocked = false;
    var musicList = [];
    var musicSig = '';
    var musicIndex = 0;
    var musicPausedForClip = false;
    var tickerText = '';
    var tickerTimer = null;
    var tickerX = 0;
    var tickerWidth = 0;
    var tickerLastTs = 0;
    var running = false;

    var layerA = el('tv-slide-a');
    var layerB = el('tv-slide-b');
    var videoEl = el('tv-video');
    var audioEl = el('tv-audio');
    var soundBtn = el('tv-sound-btn');
    var tickerBar = el('tv-ticker');
    var tickerTrack = el('tv-ticker-track');

    function notifyPlaying(name) {
      if (cb.onNowPlaying) cb.onNowPlaying(name || '');
    }

    function notifyError(msg) {
      if (cb.onError) cb.onError(msg || '');
    }

    function clearTimers() {
      if (slideTimer) { win.clearTimeout(slideTimer); slideTimer = null; }
      if (clipSkipTimer) { win.clearTimeout(clipSkipTimer); clipSkipTimer = null; }
      if (clipWatchdogTimer) { win.clearTimeout(clipWatchdogTimer); clipWatchdogTimer = null; }
    }

    function showSoundPrompt() {
      if (soundUnlocked) return;
      audioBlocked = true;
      setVisible(soundBtn, true);
    }

    function hideSoundPrompt() {
      audioBlocked = false;
      setVisible(soundBtn, false);
    }

    function tryPlayMedia(mediaEl, onBlocked) {
      if (!mediaEl) return;
      try {
        var res = mediaEl.play();
        if (res && typeof res.then === 'function') {
          res.then(function () {}, function () {
            if (onBlocked) onBlocked();
          });
        }
      } catch (e) {
        if (onBlocked) onBlocked();
      }
    }

    function getVolumeFraction() {
      return activeState ? clampVolume(activeState.volume) : 0.6;
    }

    function updateTicker(text) {
      var next = (text || '').replace(/^\s+|\s+$/g, '');
      if (next === tickerText) return;
      tickerText = next;
      if (tickerTimer) {
        win.clearInterval(tickerTimer);
        tickerTimer = null;
      }
      if (!next) {
        setVisible(tickerBar, false);
        tickerTrack.textContent = '';
        return;
      }
      tickerTrack.textContent = next;
      setVisible(tickerBar, true);
      tickerX = win.innerWidth || 1280;
      tickerWidth = tickerTrack.offsetWidth || 600;
      tickerLastTs = (new Date()).getTime();
      tickerTrack.style.webkitTransform = 'translateX(' + Math.round(tickerX) + 'px)';
      tickerTrack.style.transform = 'translateX(' + Math.round(tickerX) + 'px)';

      tickerTimer = win.setInterval(function () {
        var now = (new Date()).getTime();
        var dt = (now - tickerLastTs) / 1000;
        tickerLastTs = now;
        if (dt < 0 || dt > 0.5) dt = 0.03;
        tickerX -= TICKER_SPEED_PX_PER_SEC * dt;
        var w = tickerTrack.offsetWidth || tickerWidth || 600;
        if (tickerX < -w - 24) {
          tickerX = (win.innerWidth || 1280) + 24;
        }
        var tx = 'translateX(' + Math.round(tickerX) + 'px)';
        tickerTrack.style.webkitTransform = tx;
        tickerTrack.style.transform = tx;
      }, 33);
    }

    function syncMusicList(nextMusic) {
      var list = nextMusic || [];
      var sig = musicKey(list);
      if (sig === musicSig) {
        if (audioEl) audioEl.volume = getVolumeFraction();
        return;
      }
      musicSig = sig;
      musicList = list;
      musicIndex = 0;
      musicPausedForClip = false;
      if (!audioEl) return;
      try { audioEl.pause(); } catch (e) {}
      audioEl.removeAttribute('src');
      try { audioEl.load(); } catch (e) {}
      if (!playingClip && running && activeState && activeState.items && activeState.items.length > 0) {
        ensureMusicPlaying();
      }
    }

    function playMusicTrack(idx) {
      if (!audioEl || !musicList.length) return;
      musicIndex = idx % musicList.length;
      var track = musicList[musicIndex];
      if (!track || !track.url) return;
      audioEl.src = appendToken(track.url, token);
      audioEl.volume = getVolumeFraction();
      tryPlayMedia(audioEl, function () {
        showSoundPrompt();
      });
    }

    function ensureMusicPlaying() {
      if (!audioEl || !musicList.length) return;
      audioEl.volume = getVolumeFraction();
      if (musicPausedForClip && audioEl.src) {
        musicPausedForClip = false;
        tryPlayMedia(audioEl, function () {
          showSoundPrompt();
        });
        return;
      }
      if (!audioEl.src) {
        playMusicTrack(musicIndex);
      } else if (audioEl.paused) {
        tryPlayMedia(audioEl, function () {
          showSoundPrompt();
        });
      }
    }

    function pauseMusicForClip() {
      if (!audioEl || !musicList.length) return;
      if (!audioEl.paused) {
        musicPausedForClip = true;
        try { audioEl.pause(); } catch (e) {}
      }
    }

    function stopMusicCompletely() {
      musicPausedForClip = false;
      if (!audioEl) return;
      try { audioEl.pause(); } catch (e) {}
      audioEl.removeAttribute('src');
      try { audioEl.load(); } catch (e) {}
    }

    function applyStateNow(next) {
      activeState = next;
      pendingState = null;
      updateTicker(next ? next.ticker : '');
      syncMusicList(next ? next.music : []);
      if (videoEl) {
        videoEl.volume = getVolumeFraction();
      }
      var items = next && next.items ? next.items : [];
      if (!items.length) {
        enterStandby();
        return;
      }
      setVisible(el('tv-standby'), false);
      setVisible(el('tv-stage'), true);
      itemIndex = -1;
      playNextItem();
    }

    function enterStandby() {
      clearTimers();
      playingClip = false;
      currentItem = null;
      stopVideo();
      stopMusicCompletely();
      setVisible(el('tv-stage'), false);
      setVisible(el('tv-standby'), true);

      var storeEl = el('standby-store');
      if (storeEl) storeEl.textContent = (activeState && activeState.storeName) ? activeState.storeName : '';

      var logoEl = el('standby-logo');
      if (logoEl) {
        if (activeState && activeState.hasLogo && activeState.logoUrl) {
          logoEl.src = appendToken(activeState.logoUrl, token);
          setVisible(logoEl, true);
        } else {
          setVisible(logoEl, false);
        }
      }
      notifyPlaying('');
    }

    function stopVideo() {
      if (!videoEl) return;
      try { videoEl.pause(); } catch (e) {}
      videoEl.removeAttribute('src');
      try { videoEl.load(); } catch (e) {}
      setVisible(videoEl, false);
    }

    function useFade() {
      return !activeState || activeState.transition !== 'none';
    }

    function showImageItem(item) {
      playingClip = false;
      stopVideo();

      var fade = useFade();
      var nextLayer = activeLayerIdx === 0 ? layerB : layerA;
      var prevLayer = activeLayerIdx === 0 ? layerA : layerB;
      var img = document.createElement('img');
      img.alt = item.name || '';
      img.src = appendToken(item.url, token);

      while (nextLayer.firstChild) nextLayer.removeChild(nextLayer.firstChild);
      nextLayer.appendChild(img);

      nextLayer.className = 'tv-layer' + (fade ? ' fade-on' : '');
      prevLayer.className = 'tv-layer active' + (fade ? ' fade-on' : '');

      // Kích hoạt reflow để hiệu ứng mờ dần hoạt động ổn định trên Android TV WebView.
      void nextLayer.offsetWidth;
      nextLayer.className = 'tv-layer active' + (fade ? ' fade-on' : '');
      prevLayer.className = 'tv-layer' + (fade ? ' fade-on' : '');
      activeLayerIdx = activeLayerIdx === 0 ? 1 : 0;

      ensureMusicPlaying();

      var sec = typeof item.seconds === 'number' && item.seconds >= 3 ? item.seconds : 8;
      slideTimer = win.setTimeout(function () {
        onItemFinished();
      }, sec * 1000);
    }

    function handleClipFailed(item) {
      if (!running || currentItem !== item) return;
      clearTimers();
      notifyError('Không phát được clip: ' + (item.name || item.mediaId || ''));
      clipSkipTimer = win.setTimeout(function () {
        if (currentItem === item) onItemFinished();
      }, CLIP_SKIP_DELAY_MS);
    }

    function showClipItem(item) {
      playingClip = true;
      if (activeState && activeState.pauseMusicOnClip) {
        pauseMusicForClip();
      } else {
        ensureMusicPlaying();
      }

      var fade = useFade();
      layerA.className = 'tv-layer';
      layerB.className = 'tv-layer';

      videoEl.className = 'tv-video' + (fade ? ' fade-on' : '');
      setVisible(videoEl, true);
      videoEl.muted = false;
      videoEl.volume = getVolumeFraction();
      videoEl.src = appendToken(item.url, token);
      try { videoEl.load(); } catch (e) {}

      clipWatchdogTimer = win.setTimeout(function () {
        if (currentItem === item && (videoEl.readyState < 2 || videoEl.paused)) {
          handleClipFailed(item);
        }
      }, CLIP_STALL_TIMEOUT_MS);

      tryPlayMedia(videoEl, function () {
        if (currentItem !== item) return;
        showSoundPrompt();
        videoEl.muted = true;
        tryPlayMedia(videoEl, function () {
          handleClipFailed(item);
        });
      });
    }

    function playNextItem() {
      if (!running || !activeState) return;
      clearTimers();

      if (pendingState) {
        applyStateNow(pendingState);
        return;
      }

      var items = activeState.items || [];
      if (!items.length) {
        enterStandby();
        return;
      }

      itemIndex = (itemIndex + 1) % items.length;
      var item = items[itemIndex];
      currentItem = item;
      notifyPlaying(item.name || item.mediaId || '');

      if (item.kind === 'clip') {
        showClipItem(item);
      } else {
        showImageItem(item);
      }
    }

    function onItemFinished() {
      if (!running) return;
      if (pendingState) {
        applyStateNow(pendingState);
        return;
      }
      playNextItem();
    }

    function unlockAudio() {
      soundUnlocked = true;
      hideSoundPrompt();
      if (videoEl && playingClip) {
        videoEl.muted = false;
        videoEl.volume = getVolumeFraction();
        tryPlayMedia(videoEl, function () {});
      }
      if (!playingClip || (activeState && !activeState.pauseMusicOnClip)) {
        ensureMusicPlaying();
      }
    }

    if (soundBtn) {
      soundBtn.addEventListener('click', function () {
        unlockAudio();
      });
    }

    if (videoEl) {
      videoEl.addEventListener('playing', function () {
        if (clipWatchdogTimer) {
          win.clearTimeout(clipWatchdogTimer);
          clipWatchdogTimer = null;
        }
      });
      videoEl.addEventListener('ended', function () {
        if (playingClip) onItemFinished();
      });
      videoEl.addEventListener('error', function () {
        if (playingClip && currentItem) handleClipFailed(currentItem);
      });
    }

    if (audioEl) {
      audioEl.addEventListener('ended', function () {
        if (running && musicList.length > 0 && (!playingClip || (activeState && !activeState.pauseMusicOnClip))) {
          playMusicTrack(musicIndex + 1);
        }
      });
      audioEl.addEventListener('error', function () {
        if (running && musicList.length > 1) {
          win.setTimeout(function () {
            if (running && (!playingClip || (activeState && !activeState.pauseMusicOnClip))) {
              playMusicTrack(musicIndex + 1);
            }
          }, 2000);
        }
      });
    }

    return {
      setToken: function (t) {
        token = t || '';
      },
      applyState: function (nextState) {
        running = true;
        if (!activeState || !activeState.items || !activeState.items.length || !currentItem) {
          applyStateNow(nextState);
        } else {
          pendingState = nextState;
        }
      },
      stop: function () {
        running = false;
        clearTimers();
        playingClip = false;
        currentItem = null;
        activeState = null;
        pendingState = null;
        stopVideo();
        stopMusicCompletely();
        updateTicker('');
        hideSoundPrompt();
        setVisible(el('tv-stage'), false);
        setVisible(el('tv-standby'), false);
      },
      isSoundPromptVisible: function () {
        return audioBlocked && !soundUnlocked;
      },
      unlockAudio: unlockAudio
    };
  }

  win.KazukoTvPlayer = {
    create: createPlayer
  };
})(window);
