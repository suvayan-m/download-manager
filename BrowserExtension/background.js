const HOST = "com.auroradm.host";

chrome.runtime.onInstalled.addListener(() => {
  chrome.contextMenus.create({
    id: "download-with-auroradm",
    title: "Download with Aurora",
    contexts: ["link"]
  });
});

chrome.contextMenus.onClicked.addListener((info) => {
  if (info.menuItemId !== "download-with-auroradm") return;
  const url = info.linkUrl;
  chrome.runtime.sendNativeMessage(HOST, { url: url }, (response) => {
    if (chrome.runtime.lastError) console.error(chrome.runtime.lastError.message);
  });
});

chrome.runtime.onMessage.addListener((msg, sender, sendResponse) => {
  if (msg && msg.type === "download-media" && Array.isArray(msg.urls)) {
    chrome.runtime.sendNativeMessage(HOST, { urls: msg.urls }, (response) => {
      if (chrome.runtime.lastError) console.error(chrome.runtime.lastError.message);
      sendResponse(response || { status: "ok" });
    });
    return true;
  }
});