// Magnet Mayhem ad-network bridge.
// Store link priority: Meta (FbPlayableAd) -> Google (ExitApi) -> MRAID (mraid.open) -> window.open.
// Visibility: document.visibilitychange + MRAID viewableChange + optional page events (mm-pause / mm-resume).
var MagnetMayhemBridge = {
  $MMBridge: {
    pageHidden: false,
    mraidHidden: false,
    manualHidden: false,
    lastSent: -1,
    pendingUrl: null,
    gestureHooked: false,

    isIOS: function () {
      var ua = navigator.userAgent || '';
      return /iPhone|iPad|iPod/i.test(ua) || (/Macintosh/i.test(ua) && navigator.maxTouchPoints > 1);
    },

    // window.open is only allowed inside a user gesture, but Unity handles input a frame later.
    // So the fallback opens on the next pointerup/touchend/click, which is still part of the tap.
    openOnNextGesture: function (url) {
      MMBridge.pendingUrl = url;
      if (MMBridge.gestureHooked) return;
      MMBridge.gestureHooked = true;
      var fire = function () {
        if (!MMBridge.pendingUrl) return;
        var target = MMBridge.pendingUrl;
        MMBridge.pendingUrl = null;
        try { window.open(target, '_blank'); } catch (e) { window.location.href = target; }
      };
      ['pointerup', 'touchend', 'mouseup', 'click'].forEach(function (name) {
        document.addEventListener(name, fire, true);
      });
    }
  },

  MM_Init: function (visibilityCallback) {
    var notify = function () {
      var visible = !(MMBridge.pageHidden || MMBridge.mraidHidden || MMBridge.manualHidden) ? 1 : 0;
      if (visible === MMBridge.lastSent) return;
      MMBridge.lastSent = visible;
      {{{ makeDynCall('vi', 'visibilityCallback') }}}(visible);
    };

    document.addEventListener('visibilitychange', function () {
      MMBridge.pageHidden = document.hidden === true;
      notify();
    });
    window.addEventListener('pagehide', function () { MMBridge.pageHidden = true; notify(); });
    window.addEventListener('pageshow', function () { MMBridge.pageHidden = document.hidden === true; notify(); });
    // Hooks for networks with their own pause API: dispatch these from the page.
    window.addEventListener('mm-pause', function () { MMBridge.manualHidden = true; notify(); });
    window.addEventListener('mm-resume', function () { MMBridge.manualHidden = false; notify(); });

    try {
      if (typeof mraid !== 'undefined' && mraid.addEventListener) {
        mraid.addEventListener('viewableChange', function (viewable) {
          MMBridge.mraidHidden = !viewable;
          notify();
        });
        if (mraid.getState && mraid.getState() !== 'loading' && mraid.isViewable && mraid.isViewable() === false) {
          MMBridge.mraidHidden = true;
        }
      }
    } catch (e) { }

    MMBridge.pageHidden = document.hidden === true;
    notify();
  },

  MM_OpenStore: function (iosUrlPtr, androidUrlPtr) {
    var url = MMBridge.isIOS() ? UTF8ToString(iosUrlPtr) : UTF8ToString(androidUrlPtr);
    if (typeof window.MM_STORE_URL === 'string' && window.MM_STORE_URL.length > 0) url = window.MM_STORE_URL;
    try {
      if (typeof FbPlayableAd !== 'undefined' && FbPlayableAd.onCTAClick) { FbPlayableAd.onCTAClick(); return; }
      if (typeof ExitApi !== 'undefined' && ExitApi.exit) { ExitApi.exit(); return; }
      if (typeof mraid !== 'undefined' && mraid.open) { mraid.open(url); return; }
    } catch (e) { }
    MMBridge.openOnNextGesture(url);
  },

  MM_GameReady: function () {
    try { if (typeof window.gameReady === 'function') window.gameReady(); } catch (e) { }
  },

  MM_GameEnd: function () {
    try { if (typeof window.gameEnd === 'function') window.gameEnd(); } catch (e) { }
    try { window.dispatchEvent(new Event('mm-game-end')); } catch (e) { }
  }
};

autoAddDeps(MagnetMayhemBridge, '$MMBridge');
mergeInto(LibraryManager.library, MagnetMayhemBridge);
