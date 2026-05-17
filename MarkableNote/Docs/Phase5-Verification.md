# Phase 5 Verification

## Goal

Verify search, keyboard shortcuts, dark theme polish, settings persistence, vault loading, and manual save.

## Expected behavior

1. App launches.
2. If no vault path is configured, sample notes load.
3. User can click Open Vault and choose a folder.
4. `.md` notes load from selected vault.
5. Tag tree rebuilds from loaded notes.
6. Search box filters notes by title, body, file name, and tags.
7. Search combines with selected tag filter.
8. Ctrl+F focuses search.
9. Esc clears search when search box is focused.
10. Ctrl+O opens vault picker.
11. Ctrl+P toggles preview.
12. Ctrl+S manually saves current real note.
13. Ctrl+S does not autosave sample notes.
14. Settings persist to AppData.
15. Restarting app reloads vault path and preview visibility.
16. Dark theme resources are centralized.
17. Build has 0 errors and 0 warnings.
18. Tests pass.

## Commands

```powershell
dotnet build MarkableNote.slnx --configuration Release
dotnet test MarkableNote.Tests/MarkableNote.Tests.csproj --verbosity normal
dotnet run --project MarkableNote/MarkableNote.csproj
```

## Explicitly not part of Phase 5

* Delete note
* Autosave
* Rename note
* File watcher
* Command palette
* Background indexing
