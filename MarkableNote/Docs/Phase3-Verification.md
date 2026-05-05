# Phase 3 Verification

## Goal

Verify the 3-panel WPF layout and MVVM binding.

## Expected behavior

1. App launches.
2. Window shows three panels:
   - Left: Navigation / placeholder tag tree
   - Middle: Note list
   - Right: Monaco editor
3. Note list shows sample notes.
4. Selecting a note loads the note body into Monaco Editor.
5. Editing text in Monaco updates `EditorViewModel.CurrentContent`.
6. Editing marks `EditorViewModel.IsDirty` as `True`.
7. Cursor movement updates line and column in the status bar.
8. Theme combo box changes Monaco theme:
   - `vs-dark`
   - `vs`
   - `hc-black`
9. Read-only checkbox toggles Monaco read-only mode.
10. No exceptions are thrown.

## Commands

```powershell
dotnet build MarkableNote.slnx --configuration Release
dotnet test MarkableNote.Tests/MarkableNote.Tests.csproj --verbosity normal
dotnet run --project MarkableNote/MarkableNote.csproj
```

## Not part of Phase 3

* Real Markdown preview
* Real tag tree
* Search filtering
* Keyboard shortcuts
* Settings persistence
* Disk save workflow
