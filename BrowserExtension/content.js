(function () {
  function findMedia() {
    const urls = new Set();
    document.querySelectorAll("video, audio").forEach((el) => {
      if (el.src) urls.add(el.src);
      el.querySelectorAll("source").forEach((s) => { if (s.src) urls.add(s.src); });
    });
    // Scan anchors for media file extensions.
    document.querySelectorAll("a[href]").forEach((a) => {
      const h = a.getAttribute("href");
      if (h && /\.(mp4|m3u8|mpd|webm|mkv|avi|mov|mp3|aac|flv)(\?|$)/i.test(h)) {
        try { urls.add(new URL(h, location.href).href); } catch (e) {}
      }
    });
    return Array.from(urls);
  }

  function showButton(urls) {
    if (document.getElementById("auroradm-btn")) return;
    const btn = document.createElement("button");
    btn.id = "auroradm-btn";
    btn.textContent = "Download media with Aurora";
    btn.style.cssText = "position:fixed;bottom:12px;right:12px;z-index:2147483647;padding:8px 12px;background:#2563eb;color:#fff;border:none;border-radius:6px;font:13px sans-serif;cursor:pointer;box-shadow:0 2px 6px rgba(0,0,0,.3)";
    btn.onclick = () => {
      chrome.runtime.sendMessage({ type: "download-media", urls: urls });
      btn.textContent = "Sent to Aurora";
      setTimeout(() => btn.remove(), 1500);
    };
    document.body.appendChild(btn);
  }

  function check() {
    const urls = findMedia();
    if (urls.length > 0) showButton(urls);
  }

  // Run once and on DOM changes.
  check();
  const obs = new MutationObserver(check);
  obs.observe(document.documentElement, { childList: true, subtree: true });
})();