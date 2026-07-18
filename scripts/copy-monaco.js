const fs = require('fs');
const path = require('path');

const src = path.join(__dirname, '..', 'node_modules', 'monaco-editor', 'min');
const dest = path.join(__dirname, '..', 'MarkableNote', 'Assets', 'monaco');

function copyDir(from, to) {
  fs.mkdirSync(to, { recursive: true });
  for (const entry of fs.readdirSync(from, { withFileTypes: true })) {
    const srcPath = path.join(from, entry.name);
    const destPath = path.join(to, entry.name);
    if (entry.isDirectory()) copyDir(srcPath, destPath);
    else fs.copyFileSync(srcPath, destPath);
  }
}

copyDir(src, dest);
fs.copyFileSync(
  path.join(__dirname, '..', 'node_modules', 'monaco-editor', 'LICENSE'),
  path.join(dest, 'LICENSE')
);
fs.copyFileSync(
  path.join(__dirname, '..', 'node_modules', 'monaco-editor', 'ThirdPartyNotices.txt'),
  path.join(dest, 'ThirdPartyNotices.txt')
);
console.log('Monaco Editor assets and license notices copied to MarkableNote/Assets/monaco/');
