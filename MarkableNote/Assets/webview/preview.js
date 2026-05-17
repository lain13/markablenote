window.setHtml = function(html) {
  document.getElementById('content').innerHTML = html || '';
};

window.setTheme = function(theme) {
  document.body.className = theme === 'light' ? 'light-theme' : '';
};

window.chrome.webview.postMessage({ type: 'previewReady' });
