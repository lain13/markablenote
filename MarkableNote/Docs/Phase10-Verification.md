# Phase 10 Verification

## Implemented behavior

- Application-managed `.trash` behavior is completely removed. MarkableNote does not create, write, migrate, rename, recycle, or delete that directory.
- A directory named `.trash` is scanned and watched exactly like any other directory, so its Markdown files appear as ordinary notes.
- Note deletion uses the injectable `IRecycleBinService`. The Windows implementation creates an `IShellItem` with `SHCreateItemFromParsingName` and executes `IFileOperation.DeleteItem` with `FOFX_RECYCLEONDELETE`, `FOF_NOCONFIRMATION`, `FOF_SILENT`, and `FOF_NOERRORUI`.
- `GetAnyOperationsAborted` and the source path are checked after the Shell operation. Failure is reported without a permanent-delete fallback.
- `NoteService.DeleteNoteAsync` compares the current file with the note's verified raw snapshot before invoking the Recycle Bin service. Missing, replaced, or changed files are conflicts.
- Confirmation and dirty-note Save / Discard / Cancel handling occur before recycling. Lists, tags, selection, and editor state change only after the OS service succeeds.

## Automated verification

Run from the repository root:

```powershell
dotnet build MarkableNote.slnx --configuration Release
dotnet test --verbosity normal
rg -n "\.trash|TrashFolderName|IsInsideTrash" MarkableNote MarkableNote.Core MarkableNote.Tests -g "!Docs/**"
```

Automated tests use a fake Recycle Bin service and never send files to the user's Recycle Bin. Coverage includes normalized-path delegation, conflicts and missing files, transactional UI behavior, dirty-note choices, predictable adjacent selection, ordinary-folder discovery, and watcher events.

## Manual QA checklist

- [ ] Delete a real local note and restore it through Windows Recycle Bin.
- [ ] Exercise dirty Save / Discard / Cancel deletion.
- [ ] Verify external changes block deletion.
- [ ] Test failure with a locked file or unsupported location.
- [ ] Test local, removable, and network-backed vault behavior where available.
- [ ] Confirm watcher updates occur once after recycling.
- [ ] Confirm MarkableNote creates no `.trash` directory.
- [ ] Confirm a manually created `.trash/Test.md` is treated as an ordinary note.
- [ ] Confirm favorite, pin, tags, duplication, rename, save, and new note still work.

## Non-goals and limitations

There is no in-app trash browser, restore, undo-delete, permanent deletion, legacy migration, database, or cross-platform deletion path. Existing `.trash` directories are deliberately left untouched.

The safe recycle flag requires Windows 8 or later. Recycle Bin support is controlled by Windows Shell and the target filesystem; removable and network-backed locations may reject recycling. Locked files, unavailable Shell services, permissions, policy, or volume configuration can also cause failure. MarkableNote preserves application state and never falls back to permanent deletion in these cases.
