const content = document.getElementById('content');
let currentTheme = 'dark';
let applyingHostScroll = false;

function configureMermaid() {
  if (!window.mermaid) return;
  window.mermaid.initialize({
    startOnLoad: false,
    securityLevel: 'strict',
    theme: currentTheme === 'light' ? 'default' : 'dark',
    suppressErrorRendering: true
  });
}

async function enhanceContent() {
  if (window.renderMathInElement) {
    window.renderMathInElement(content, {
      throwOnError: false,
      delimiters: [
        { left: '$$', right: '$$', display: true },
        { left: '$', right: '$', display: false },
        { left: '\\[', right: '\\]', display: true },
        { left: '\\(', right: '\\)', display: false }
      ]
    });
  }

  const mermaidBlocks = Array.from(content.querySelectorAll('pre.mermaid, pre code.language-mermaid'));
  for (const block of mermaidBlocks) {
    const container = document.createElement('div');
    container.className = 'mermaid';
    container.textContent = block.textContent;
    (block.matches('pre') ? block : block.closest('pre')).replaceWith(container);
  }

  if (mermaidBlocks.length && window.mermaid) {
    try {
      configureMermaid();
      await window.mermaid.run({ nodes: content.querySelectorAll('.mermaid') });
    } catch (error) {
      console.error('Mermaid rendering failed', error);
    }
  }

  if (window.hljs) {
    content.querySelectorAll('pre:not(.mermaid) code:not(.language-mermaid)').forEach(block => {
      window.hljs.highlightElement(block);
    });
  }

  content.querySelectorAll('pre').forEach(pre => {
    if (pre.querySelector('.copy-code')) return;
    const button = document.createElement('button');
    button.className = 'copy-code';
    button.type = 'button';
    button.textContent = 'Copy';
    button.addEventListener('click', async () => {
      const code = pre.querySelector('code')?.textContent || '';
      try {
        await navigator.clipboard.writeText(code);
        button.textContent = 'Copied';
        setTimeout(() => { button.textContent = 'Copy'; }, 1200);
      } catch {
        window.chrome.webview.postMessage({ type: 'copyRequested', text: code });
      }
    });
    pre.appendChild(button);
  });
}

window.setHtml = async function(html) {
  content.innerHTML = html || '';
  await enhanceContent();
};

window.setTheme = function(theme) {
  currentTheme = theme === 'light' ? 'light' : 'dark';
  document.body.className = currentTheme === 'light' ? 'light-theme' : '';
  configureMermaid();
};

window.setScrollRatio = function(ratio) {
  const maximum = Math.max(0, document.documentElement.scrollHeight - window.innerHeight);
  applyingHostScroll = true;
  window.scrollTo({ top: maximum * Math.max(0, Math.min(1, ratio || 0)), behavior: 'auto' });
  requestAnimationFrame(() => { applyingHostScroll = false; });
};

content.addEventListener('click', event => {
  const task = event.target.closest('input[type="checkbox"][data-task-index]');
  if (task) {
    const index = Number.parseInt(task.dataset.taskIndex, 10);
    if (Number.isInteger(index) && index >= 0) {
      window.chrome.webview.postMessage({
        type: 'taskToggled',
        index,
        isChecked: task.checked
      });
    }
    return;
  }

  const anchor = event.target.closest('a');
  if (!anchor) return;
  const target = anchor.getAttribute('href') || '';
  if (!target || target.startsWith('#')) return;
  event.preventDefault();
  window.chrome.webview.postMessage({ type: 'linkActivated', target });
});

let scrollFrame = 0;
window.addEventListener('scroll', () => {
  if (applyingHostScroll || scrollFrame) return;
  scrollFrame = requestAnimationFrame(() => {
    scrollFrame = 0;
    const maximum = Math.max(0, document.documentElement.scrollHeight - window.innerHeight);
    window.chrome.webview.postMessage({
      type: 'scrollChanged',
      ratio: maximum > 0 ? window.scrollY / maximum : 0
    });
  });
}, { passive: true });

configureMermaid();
window.chrome.webview.postMessage({ type: 'previewReady' });
