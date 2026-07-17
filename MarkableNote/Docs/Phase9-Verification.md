# Phase 9 Verification

## Implemented behavior

- Toggle favorite and pin for the current disk-backed note from the editor header or command palette.
- Persist `favorited`, `pinned`, and normalized tags through the Phase 8 conflict-aware atomic save path.
- Update Favorites and tag counts immediately while preserving the current editor note when a filter removes it.
- Sort pinned notes before unpinned notes when search is empty; retain relevance ordering during search.
- Edit comma-separated tags in a focused dialog. Input is trimmed, empty values are removed, case-insensitive duplicates are removed, and nested paths such as `Work/ProjectA` are retained.
- Duplicate the resolved persisted note with a unique path, copied body and tags, fresh timestamps, and favorite/pin disabled.
- Require Save / Discard / Cancel before duplicating a dirty note and block duplication on unresolved external conflicts.
- Show compact favorite and pin indicators in the note list. Sample-note organization actions remain blocked with a status message.

All metadata writes continue to use `NoteService.SaveNoteAsync`, including optimistic snapshot checks, unknown front matter preservation, and same-directory atomic replacement.

## Automated verification

Run from the repository root:

```powershell
dotnet build MarkableNote.slnx --configuration Release
dotnet test --verbosity normal
```

The Phase 9 tests cover persistence and reload, favorite counts/filter transitions, metadata rollback on conflicts, pinned ordering and selection, tag normalization and unknown YAML fields, tag cancel/conflict behavior, duplicate uniqueness/content/timestamps/default flags, and dirty/conflicted duplicate blocking. Existing Phase 8 conflict, watcher, malformed front matter, and atomic-save tests remain in the full suite.

## Manual QA checklist

- [ ] Open a real vault note, toggle Favorite, restart, and confirm the star and Favorites count persist.
- [ ] While Favorites is active, unfavorite the current note; confirm it leaves the list without another note opening. Favorite it again from the editor header and confirm it returns.
- [ ] Pin several notes with different modified dates; confirm pinned notes lead each group and the current editor note remains selected after reordering.
- [ ] Enter a search query and confirm pinning does not override search relevance ordering.
- [ ] Edit tags using whitespace, empty entries, mixed-case duplicates, and nested paths; confirm normalized tags and navigation counts update.
- [ ] Remove the active tag from the current note; confirm the filtered list becomes empty while the editor content remains available.
- [ ] Add an unknown YAML front matter field externally, edit tags, and confirm the field survives.
- [ ] Cancel the tag dialog and confirm neither the file nor the visible tags change.
- [ ] With a dirty note, try Duplicate using Save, Discard, and Cancel; confirm Cancel creates no file and the other choices duplicate only the resolved state.
- [ ] Change a note externally before favorite, pin, tag, and duplicate actions; confirm Reload / Overwrite / Cancel behavior never silently overwrites the file.
- [ ] Confirm duplicate titles use `(Copy)`, paths remain unique, the new note opens, and favorite/pin start disabled.
- [ ] Try all four organization actions on sample notes and confirm a clear non-saveable status appears.
- [ ] Confirm `.trash` changes do not enter the note list and metadata saves leave no temporary files behind.
- [ ] Verify the compact header actions, tooltips, keyboard focus, high-DPI layout, and light/dark theme contrast on Windows.

## Non-goals

Phase 9 does not add a database, cloud sync, packaging, import/export, backlinks, graph view, plugins, multi-window support, permanent deletion, a full YAML editor, or a broad UI redesign. It does not replace WPF, MVVM Toolkit, WebView2, Monaco, Markdig, or YamlDotNet.

## Remaining manual verification

File watcher timing, Windows file-lock behavior, WebView/editor focus, high-DPI rendering, accessibility announcements, and theme-specific icon contrast require validation in the running WPF application on representative Windows systems.
