// C# -> web page bridge (template Assets/WebGLTemplates/BienDaoMobile/index.html).
mergeInto(LibraryManager.library, {
  // The scene finished building: the loading screen plays the catch and shows "tap to continue".
  BienDaoGameReady: function () {
    if (typeof window.bienDaoGameReady === "function") window.bienDaoGameReady();
  },
  // Phone vibration for a fish jerk.
  //  - Android (Chrome, Firefox...): navigator.vibrate(ms).
  //  - iPhone (Safari has no navigator.vibrate): toggling a hidden <input type="checkbox" switch> plays the
  //    system haptic tick (iOS 18+). Strong jerks (ms >= 90) tick twice. Older iOS / desktop: silently nothing.
  BienDaoVibrate: function (ms) {
    try {
      if (typeof navigator.vibrate === "function") { navigator.vibrate(ms); return; }
    } catch (e) {}
    try {
      var tick = function () {
        var label = document.createElement("label");
        label.setAttribute("aria-hidden", "true");
        label.style.display = "none";
        var input = document.createElement("input");
        input.type = "checkbox";
        input.setAttribute("switch", "");
        label.appendChild(input);
        document.head.appendChild(label);
        label.click();
        document.head.removeChild(label);
      };
      tick();
      if (ms >= 90) setTimeout(tick, 70);
    } catch (e) {}
  },

  // ---- Save storage (SaveStore.cs) ----
  // Unity keeps PlayerPrefs in IndexedDB under a path derived from the page URL, which changes with every itch.io upload,
  // so players would lose progress on each update. These keep the save in localStorage under a fixed key instead.
  // Returns null (0) when the key is missing or storage is blocked.
  BienDaoStoreGet: function (keyPtr) {
    try {
      var v = window.localStorage.getItem(UTF8ToString(keyPtr));
      if (v === null) return 0;
      var n = lengthBytesUTF8(v) + 1;
      var buf = _malloc(n);
      stringToUTF8(v, buf, n);
      return buf;
    } catch (e) { return 0; }
  },
  // 1 = saved, 0 = failed (private mode, quota, storage blocked) – the PlayerPrefs copy still exists then.
  BienDaoStoreSet: function (keyPtr, valuePtr) {
    try { window.localStorage.setItem(UTF8ToString(keyPtr), UTF8ToString(valuePtr)); return 1; } catch (e) { return 0; }
  },
  BienDaoStoreDelete: function (keyPtr) {
    try { window.localStorage.removeItem(UTF8ToString(keyPtr)); } catch (e) {}
  },
  // Ask the browser to keep this site's storage (not auto-evicted when the device is low on space). Best effort.
  BienDaoStorePersist: function () {
    try { if (navigator.storage && navigator.storage.persist) navigator.storage.persist(); } catch (e) {}
  }
});
