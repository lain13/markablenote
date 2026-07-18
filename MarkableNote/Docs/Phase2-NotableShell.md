# Phase 2 — Notable-style Application Shell

## Implemented behavior

- The main window now uses a native `File / Edit / View / Window / Help` menu.
- A compact application toolbar exposes new-note, open-directory, command-palette, and theme actions.
- Navigation, note list, and note reader are independent resizable panes.
- Navigation includes All Notes, Favorites, Untagged, and the indefinitely nested tag tree.
- The right pane defaults to rendered reading mode; the pencil action or `Ctrl+E` switches to Markdown editing.
- Navigation and note-list panes can be hidden from the View menu. Their resized widths persist through existing settings.
- Light and dark palettes update WPF chrome, Monaco, and Markdown preview together.
- The diagnostic blue status bar has been replaced with a quiet status line.
- First-run, no-result, and no-selection states have dedicated UI.
- Toolbar actions use the Windows Segoe Fluent icon font and include tooltips and automation names.

## Automated verification

```powershell
dotnet build MarkableNote.slnx --configuration Release
dotnet test MarkableNote.slnx --configuration Release --no-build
```

Coverage includes the five-menu shell, named three-pane layout, reader-default binding, removal of readiness diagnostics, Untagged filtering/counts, and existing data-safety behavior.

## Manual QA checklist

- [ ] Confirm the first-run window renders at 960x600 and 1440x900.
- [ ] Open a populated data directory and verify the three-pane flow.
- [ ] Select a note and confirm rendered Markdown is the default surface.
- [ ] Toggle edit mode with the pencil and `Ctrl+E`.
- [ ] Resize, hide, restore, and reset both left panes.
- [ ] Switch light/dark theme and inspect menu, navigation, list, preview, and editor contrast.
- [ ] Navigate the menu, tree, list, reader actions, and command palette using only the keyboard.
- [ ] Verify common controls at 100%, 150%, and 200% Windows display scaling.

## Non-goals

Split editing, attachment handling, internal-link routing, KaTeX, Mermaid, synchronized scrolling, and richer editor formatting remain Phase 3 work.
