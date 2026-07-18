# Phase 1 — Notable Compatibility Foundation

## Implemented behavior

- A new or empty data directory is initialized with `notes/` and `attachments/`.
- A directory with an existing `notes/` folder is opened as a Notable data directory.
- An older MarkableNote folder containing Markdown outside `notes/` is opened in legacy mode without moving or rewriting files.
- Notes are loaded, created, and watched from the resolved notes directory.
- The previous in-memory Phase 5 sample notes are no longer used as startup or error fallback data.
- First launch shows a data-directory onboarding state.
- Monaco initialization validates its host and bundled assets, reports WebView2/navigation/process failures, times out if Monaco never becomes ready, and exposes a retry action.
- Notable-style front matter, nested tags, unknown metadata, and special `@note`, `@attachment`, `@tag`, and `@search` links are covered by a disk round-trip fixture.

## Automated verification

```powershell
dotnet build MarkableNote.slnx --configuration Release
dotnet test MarkableNote.slnx --configuration Release --no-build
```

## Manual QA checklist

- [ ] Launch without saved settings and confirm no sample notes appear.
- [ ] Select an empty folder and confirm `notes/` and `attachments/` are created.
- [ ] Create a note and confirm the file is written under `notes/`.
- [ ] Open a Notable data directory and confirm metadata and nested tags load.
- [ ] Open an older flat MarkableNote folder and confirm files remain in place.
- [ ] Temporarily remove `Assets/monaco/vs/loader.js`, launch, and confirm the editor error and retry UI are readable.
- [ ] Restore the asset, retry, and confirm `Editor Ready: True`.
- [ ] Test on a machine without WebView2 Runtime and confirm the diagnostic suggests installing it.

## Non-goals

Phase 1 preserves Notable links but does not navigate or render attachments yet. Link routing, attachment paste/drop, KaTeX, Mermaid, and the read/edit/split experience belong to Phase 3.
