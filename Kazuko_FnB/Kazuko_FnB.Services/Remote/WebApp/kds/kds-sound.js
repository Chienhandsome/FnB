(function () {
  'use strict';

  var audioCtx = null;
  var audioUnlocked = false;
  var viVoice = null;
  var voicesChecked = false;
  var cancelLoopTimer = null;
  var getSettingsFn = null;
  var getCancelItemsFn = null;
  var onTtsFallbackFn = null;

  function getAudioContext() {
    if (audioCtx) return audioCtx;
    var Ctor = window.AudioContext || window.webkitAudioContext;
    if (!Ctor) return null;
    try {
      audioCtx = new Ctor();
    } catch (e) {
      audioCtx = null;
    }
    return audioCtx;
  }

  function detectVietnameseVoice() {
    viVoice = null;
    voicesChecked = true;
    if (!window.speechSynthesis || typeof window.speechSynthesis.getVoices !== 'function') {
      return null;
    }
    var list;
    try {
      list = window.speechSynthesis.getVoices() || [];
    } catch (e) {
      return null;
    }
    for (var i = 0; i < list.length; i++) {
      var v = list[i];
      if (v && v.lang && String(v.lang).toLowerCase().indexOf('vi') === 0) {
        viVoice = v;
        return v;
      }
    }
    return null;
  }

  function hasVietnameseVoice() {
    if (!voicesChecked || !viVoice) {
      detectVietnameseVoice();
    }
    return viVoice !== null;
  }

  function currentVolume() {
    var s = getSettingsFn ? getSettingsFn() : null;
    var vol = s ? Number(s.volume) : 80;
    if (isNaN(vol)) vol = 80;
    return Math.max(0.05, Math.min(1.0, vol / 100));
  }

  function playTone(freq, startOffsetSec, durationSec, waveType, gainScale) {
    var ctx = getAudioContext();
    if (!ctx) return;
    if (ctx.state === 'suspended' && typeof ctx.resume === 'function') {
      try { ctx.resume(); } catch (e) {}
    }
    try {
      var now = ctx.currentTime + (startOffsetSec || 0);
      var osc = ctx.createOscillator();
      var gain = ctx.createGain();
      var peak = Math.max(0.02, currentVolume() * (gainScale || 0.45));
      osc.type = waveType || 'sine';
      osc.frequency.setValueAtTime(freq, now);
      gain.gain.setValueAtTime(0.001, now);
      gain.gain.linearRampToValueAtTime(peak, now + 0.015);
      gain.gain.exponentialRampToValueAtTime(0.001, now + durationSec);
      osc.connect(gain);
      gain.connect(ctx.destination);
      osc.start(now);
      osc.stop(now + durationSec + 0.02);
    } catch (e) {}
  }

  function playBell(kind) {
    if (kind === 'cancel') {
      playTone(880, 0.0, 0.16, 'square', 0.35);
      playTone(620, 0.19, 0.16, 'square', 0.35);
      playTone(880, 0.38, 0.22, 'square', 0.35);
      return;
    }
    if (kind === 'appfood') {
      playTone(660, 0.0, 0.16, 'triangle', 0.48);
      playTone(880, 0.18, 0.16, 'triangle', 0.48);
      playTone(1174, 0.36, 0.28, 'triangle', 0.48);
      return;
    }
    playTone(784, 0.0, 0.18, 'sine', 0.5);
    playTone(1046, 0.18, 0.28, 'sine', 0.5);
  }

  function speakText(text) {
    if (!text || !window.speechSynthesis || typeof window.SpeechSynthesisUtterance !== 'function') {
      return false;
    }
    var voice = viVoice || detectVietnameseVoice();
    if (!voice) return false;
    try {
      var u = new window.SpeechSynthesisUtterance(text);
      u.voice = voice;
      u.lang = voice.lang || 'vi-VN';
      u.volume = currentVolume();
      u.rate = 1.0;
      window.speechSynthesis.speak(u);
      return true;
    } catch (e) {
      return false;
    }
  }

  function updateUnlockButton() {
    var btn = document.getElementById('btn-sound-unlock');
    if (!btn) return;
    var s = getSettingsFn ? getSettingsFn() : null;
    var needUnlock = !audioUnlocked && (!s || s.soundMode !== 'off');
    btn.className = needUnlock ? 'kds-btn kds-btn-warn' : 'kds-btn kds-btn-warn hidden';
  }

  function unlockAudio() {
    audioUnlocked = true;
    var ctx = getAudioContext();
    if (ctx && ctx.state === 'suspended' && typeof ctx.resume === 'function') {
      try { ctx.resume(); } catch (e) {}
    }
    playTone(880, 0.0, 0.08, 'sine', 0.15);
    detectVietnameseVoice();
    updateUnlockButton();
  }

  function enforceTtsAvailability(settings) {
    if (!settings || settings.soundMode !== 'tts') return true;
    if (hasVietnameseVoice()) return true;
    settings.soundMode = 'bell';
    if (onTtsFallbackFn) {
      onTtsFallbackFn('Trình duyệt không có giọng tiếng Việt — tự chuyển về Chuông.');
    }
    return false;
  }

  function playEvent(kind, item) {
    var s = getSettingsFn ? getSettingsFn() : null;
    if (!s || s.soundMode === 'off') return;
    if (kind === 'new' && !s.notifyNew) return;
    if (kind === 'cancel' && !s.notifyCancel) return;
    if (kind === 'appfood' && !s.notifyAppFood) return;

    if (s.soundMode === 'tts') {
      if (enforceTtsAvailability(s)) {
        var text = window.__kdsSettings.buildSpeechText(item, kind === 'cancel');
        if (kind === 'cancel') playBell('cancel');
        if (!speakText(text)) {
          playBell(kind);
        }
        return;
      }
    }
    playBell(kind);
  }

  function playTest() {
    audioUnlocked = true;
    updateUnlockButton();
    var s = getSettingsFn ? getSettingsFn() : null;
    if (!s || s.soundMode === 'off') {
      playBell('new');
      return;
    }
    if (s.soundMode === 'tts') {
      if (enforceTtsAvailability(s)) {
        if (!speakText('Bàn 5, hai trà sữa trân châu')) {
          playBell('new');
        }
        return;
      }
    }
    playBell('new');
  }

  function startCancelLoop() {
    if (cancelLoopTimer) return;
    cancelLoopTimer = window.setInterval(function () {
      var s = getSettingsFn ? getSettingsFn() : null;
      if (!s || s.soundMode === 'off' || !s.notifyCancel) return;
      var list = getCancelItemsFn ? getCancelItemsFn() : [];
      if (!list || list.length === 0) {
        stopCancelLoop();
        return;
      }
      playEvent('cancel', list[0]);
    }, 10000);
  }

  function stopCancelLoop() {
    if (cancelLoopTimer) {
      window.clearInterval(cancelLoopTimer);
      cancelLoopTimer = null;
    }
  }

  function syncCancelLoop(cancelItems) {
    if (cancelItems && cancelItems.length > 0) {
      startCancelLoop();
    } else {
      stopCancelLoop();
    }
  }

  function init(opts) {
    getSettingsFn = opts.getSettings;
    getCancelItemsFn = opts.getCancelItems;
    onTtsFallbackFn = opts.onTtsFallback;
    detectVietnameseVoice();
    if (window.speechSynthesis && 'onvoiceschanged' in window.speechSynthesis) {
      window.speechSynthesis.onvoiceschanged = function () {
        detectVietnameseVoice();
      };
    }
    updateUnlockButton();
  }

  window.__kdsSound = {
    init: init,
    unlock: unlockAudio,
    updateUnlockButton: updateUnlockButton,
    hasVietnameseVoice: hasVietnameseVoice,
    enforceTtsAvailability: enforceTtsAvailability,
    playEvent: playEvent,
    playTest: playTest,
    syncCancelLoop: syncCancelLoop,
    stopCancelLoop: stopCancelLoop
  };
})();
