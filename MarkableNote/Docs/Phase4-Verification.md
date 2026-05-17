# Phase 4 Verification

## Goal

Verify Markdown preview and real tag tree.

## Expected behavior

1. App launches.
2. Three-panel layout remains visible.
3. Right panel shows Monaco editor and Markdown preview side-by-side.
4. Preview checkbox toggles preview visibility.
5. Editing Markdown updates preview.
6. Selecting a different note updates both editor and preview.
7. Left navigation shows:
   - All Notes
   - Favorites
   - Tags
   - Actual nested tag nodes
8. Selecting All Notes shows all notes.
9. Selecting Favorites shows only favorited notes.
10. Selecting a parent tag such as Dev shows nested tag matches.
11. Selecting a child tag such as Planning/Phase4 filters notes correctly.
12. Theme selector updates editor theme and preview theme.
13. No exceptions are thrown.

## Commands

```powershell
dotnet build MarkableNote.slnx --configuration Release
dotnet test MarkableNote.Tests/MarkableNote.Tests.csproj --verbosity normal
dotnet run --project MarkableNote/MarkableNote.csproj
```

## Not part of Phase 4

* Full-text search
* Keyboard shortcuts
* Settings persistence
* Disk save workflow
* Final visual theme polish
