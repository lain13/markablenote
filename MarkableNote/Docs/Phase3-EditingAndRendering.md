# Phase 3 — Editing, Rendering, Links, and Attachments

## Implemented behavior

- The document surface has explicit Read, Edit, and Split modes.
- Split mode keeps one Monaco instance and one preview instance alive and synchronizes their scroll position in both directions.
- Monaco retains line numbers, minimap, multi-cursor support, word wrap, syntax highlighting, and scrolling beyond the last line.
- Markdown preview renders GFM/task lists through Markdig and enhances code blocks with highlight.js.
- KaTeX math and Mermaid fenced diagrams render entirely from bundled offline assets.
- Code blocks expose a one-click Copy action.
- `@note`, `@tag`, `@search`, and safe `@attachment` links are routed to application navigation or local files.
- `[[Note]]` and `[[Label|Note.md]]` wiki links are converted to Notable-compatible note links.
- Pasted or dropped files are limited to 25 MB, assigned a safe unique name, atomically written under `attachments/`, and inserted at the Monaco cursor as Notable Markdown.
- Attachment rendering resolves only paths contained by the active `attachments/` directory; traversal attempts remain unresolved.
- The save indicator uses the existing conflict-aware autosave pipeline after inserted attachment Markdown changes the document.

## Bundled rendering dependencies

- KaTeX 0.18.0
- Mermaid 11.16.0
- highlight.js browser assets 11.11.1
- DOMPurify is overridden to 3.4.12 for transitive dependency security fixes.

The copy script includes each dependency's license beside its runtime assets. `npm audit --omit=dev` reports zero known vulnerabilities at the time of Phase 3 verification.

## Automated verification

```powershell
npm run copy:assets
npm audit --omit=dev
dotnet build MarkableNote.slnx --configuration Release
dotnet test MarkableNote.slnx --configuration Release --no-build
node --check MarkableNote/Assets/webview/preview.js
```

Coverage includes editor modes, attachment naming and writes, attachment path containment, wiki links, Mermaid markers, internal note/tag/search routing, bundled assets, browser bridge messages, and all earlier data-safety behavior.

## Manual QA checklist

- [ ] Switch repeatedly between Read, Edit, and Split without losing cursor or content.
- [ ] Edit a long note in Split mode and scroll each side independently to verify bidirectional synchronization.
- [ ] Paste a clipboard image and drop image, PDF, and text files into Monaco.
- [ ] Paste two attachments with the same name and confirm both files and links remain valid.
- [ ] Render inline/display KaTeX, a Mermaid diagram, and several fenced programming languages.
- [ ] Copy a code block using the preview Copy button.
- [ ] Open `@note`, wiki, `@tag`, `@search`, attachment, HTTP, and HTTPS links.
- [ ] Verify missing note/tag/attachment links fail without crashing or writing outside the data directory.
- [ ] Confirm light/dark rendering for KaTeX, Mermaid, highlighted code, and attachments.

## Non-goals

Outline navigation, backlinks, attachment management UI, multi-note bulk editing, fuzzy indexing, import/export, and PDF generation remain later-phase work.
