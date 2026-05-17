# Phase 6 Verification

## Goal

Verify delete, autosave, rename, file watcher, and command palette.

## Expected behavior

### Delete

1. Select a real note from a vault.
2. Press Delete or click Delete.
3. Confirmation dialog appears.
4. Confirming moves the note to `.trash`.
5. Note disappears from note list.
6. Tag tree updates.
7. No permanent deletion occurs.

### Rename

1. Select a real note.
2. Press F2 or click Rename.
3. Rename dialog appears.
4. Enter a new title.
5. File is renamed on disk.
6. YAML title is updated.
7. Note list updates.
8. Current selection is preserved.

### Autosave

1. Select a real note.
2. Edit content.
3. Wait approximately 1.5 seconds.
4. Note autosaves.
5. Dirty becomes False.
6. Status shows Autosaved.
7. Sample notes do not autosave.

### File watcher

1. Open a real vault.
2. Add a `.md` file externally.
3. App detects it and updates note list.
4. Modify a non-dirty selected note externally.
5. App reloads it.
6. Modify a dirty selected note externally.
7. App does not overwrite local changes silently.
8. Status shows external conflict.
9. Delete or rename a note externally.
10. App updates note list and tag tree.

### Command palette

1. Press Ctrl+Shift+P.
2. Command palette opens.
3. Type part of a command.
4. List filters.
5. Up/Down changes selection.
6. Enter executes command.
7. Esc closes palette.

## Commands

```powershell
dotnet build MarkableNote.slnx --configuration Release
dotnet test MarkableNote.Tests/MarkableNote.Tests.csproj --verbosity normal
dotnet run --project MarkableNote/MarkableNote.csproj
```

## Not part of Phase 6

* Cloud sync
* Plugin system
* Multi-window support
* Background indexing
* Advanced conflict resolution UI
* Permanent delete
