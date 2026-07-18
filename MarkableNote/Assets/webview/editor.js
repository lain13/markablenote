window.require(['vs/editor/editor.main'], function () {
  const editor = monaco.editor.create(document.getElementById('container'), {
    value: '',
    language: 'markdown',
    theme: 'vs-dark',
    fontSize: 14,
    fontFamily: "'Cascadia Code', 'Fira Code', Consolas, monospace",
    lineNumbers: 'on',
    minimap: { enabled: true },
    wordWrap: 'on',
    scrollBeyondLastLine: true,
    automaticLayout: true,
    renderWhitespace: 'selection',
    bracketPairColorization: { enabled: true },
    smoothScrolling: true,
    cursorBlinking: 'smooth'
  });

  window.setContent = function(markdown) {
    editor.setValue(markdown || '');
  };

  window.getContent = function() {
    return editor.getValue();
  };

  window.setTheme = function(theme) {
    monaco.editor.setTheme(theme);
  };

  window.setReadOnly = function(readOnly) {
    editor.updateOptions({ readOnly: readOnly });
  };

  window.setFontSize = function(fontSize) {
    editor.updateOptions({ fontSize: Math.max(10, Math.min(40, fontSize || 14)) });
  };

  window.focusEditor = function() {
    editor.layout();
    editor.focus();
  };

  window.layoutEditor = function() {
    editor.layout();
  };

  window.insertText = function(text) {
    const selection = editor.getSelection();
    editor.executeEdits('attachment', [{ range: selection, text: text || '', forceMoveMarkers: true }]);
    editor.focus();
  };

  let applyingHostScroll = false;
  window.setScrollRatio = function(ratio) {
    const maximum = Math.max(0, editor.getScrollHeight() - editor.getLayoutInfo().height);
    applyingHostScroll = true;
    editor.setScrollTop(maximum * Math.max(0, Math.min(1, ratio || 0)));
    requestAnimationFrame(() => { applyingHostScroll = false; });
  };

  editor.onDidChangeModelContent(function() {
    window.chrome.webview.postMessage({
      type: 'contentChanged',
      content: editor.getValue()
    });
  });

  editor.onDidChangeCursorPosition(function(event) {
    window.chrome.webview.postMessage({
      type: 'cursorMoved',
      line: event.position.lineNumber,
      column: event.position.column
    });
  });

  editor.onDidScrollChange(function() {
    if (applyingHostScroll) return;
    const maximum = Math.max(0, editor.getScrollHeight() - editor.getLayoutInfo().height);
    window.chrome.webview.postMessage({
      type: 'scrollChanged',
      ratio: maximum > 0 ? editor.getScrollTop() / maximum : 0
    });
  });

  function arrayBufferToBase64(buffer) {
    const bytes = new Uint8Array(buffer);
    const chunkSize = 0x8000;
    let binary = '';
    for (let offset = 0; offset < bytes.length; offset += chunkSize) {
      binary += String.fromCharCode.apply(null, bytes.subarray(offset, offset + chunkSize));
    }
    return btoa(binary);
  }

  async function sendAttachment(file) {
    if (!file || file.size === 0 || file.size > 25 * 1024 * 1024) return;
    const buffer = await file.arrayBuffer();
    window.chrome.webview.postMessage({
      type: 'attachmentReceived',
      fileName: file.name || `pasted-image-${Date.now()}.png`,
      contentType: file.type || 'application/octet-stream',
      data: arrayBufferToBase64(buffer)
    });
  }

  document.addEventListener('paste', function(event) {
    const files = Array.from(event.clipboardData?.files || []);
    if (!files.length) return;
    event.preventDefault();
    files.forEach(file => { void sendAttachment(file); });
  });

  document.addEventListener('dragover', function(event) {
    if (event.dataTransfer?.files?.length) event.preventDefault();
  });

  document.addEventListener('drop', function(event) {
    const files = Array.from(event.dataTransfer?.files || []);
    if (!files.length) return;
    event.preventDefault();
    files.forEach(file => { void sendAttachment(file); });
  });

  window.chrome.webview.postMessage({ type: 'editorReady' });
});
