const fs = require('fs');
const path = require('path');

const root = path.join(__dirname, '..');
const destination = path.join(root, 'MarkableNote', 'Assets', 'webview', 'vendor');

function copyFile(source, relativeDestination) {
  const target = path.join(destination, relativeDestination);
  fs.mkdirSync(path.dirname(target), { recursive: true });
  fs.copyFileSync(path.join(root, 'node_modules', source), target);
}

function copyDirectory(source, relativeDestination) {
  const from = path.join(root, 'node_modules', source);
  const to = path.join(destination, relativeDestination);
  fs.mkdirSync(to, { recursive: true });

  for (const entry of fs.readdirSync(from, { withFileTypes: true })) {
    const sourcePath = path.join(from, entry.name);
    const targetPath = path.join(to, entry.name);
    if (entry.isDirectory()) {
      fs.cpSync(sourcePath, targetPath, { recursive: true });
    } else {
      fs.copyFileSync(sourcePath, targetPath);
    }
  }
}

copyFile('katex/dist/katex.min.js', 'katex/katex.min.js');
copyFile('katex/dist/katex.min.css', 'katex/katex.min.css');
copyFile('katex/dist/contrib/auto-render.min.js', 'katex/auto-render.min.js');
copyFile('katex/LICENSE', 'katex/LICENSE');
copyDirectory('katex/dist/fonts', 'katex/fonts');
copyFile('mermaid/dist/mermaid.min.js', 'mermaid/mermaid.min.js');
copyFile('mermaid/LICENSE', 'mermaid/LICENSE');
copyFile('@highlightjs/cdn-assets/highlight.min.js', 'highlight/highlight.min.js');
copyFile('@highlightjs/cdn-assets/LICENSE', 'highlight/LICENSE');

console.log('Copied KaTeX, Mermaid and highlight.js browser assets.');
