# Phase 7 Verification — New Note Creation

Phase 7 adds note creation for an opened vault.

## Behavior

- The **New** button, `Ctrl+N`, and the **New Note** command open `NewNoteDialog`.
- A title is required. Tags are optional and comma-separated.
- Creating a note writes a unique `.md` file with YAML front matter.
- The new note is added to the note list and tag tree, then opened in the editor.
- Duplicate titles receive a numbered file name.
- When no vault is open, creation is blocked with a status message.

## Verification

```powershell
dotnet build MarkableNote.slnx --configuration Release
dotnet test --verbosity normal
```

Manual checks: create a note from the button, shortcut, and command palette; verify title validation, tags, duplicate titles, Cancel/ESC behavior, and the no-vault message.
