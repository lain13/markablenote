using MarkableNote.Core.Models;

namespace MarkableNote.Services;

public enum DirtyNoteNavigationChoice
{
    Save,
    Discard,
    Cancel
}

public enum ExternalConflictChoice
{
    Overwrite,
    Reload,
    Cancel
}

public interface IUserPromptService
{
    DirtyNoteNavigationChoice ConfirmDirtyNoteNavigation(
        Note currentNote,
        Note? targetNote,
        bool canSave);

    ExternalConflictChoice ConfirmExternalConflict(Note currentNote);

    DirtyNoteNavigationChoice ConfirmDirtyNoteDuplication(
        Note currentNote,
        bool canSave);

    bool ConfirmMoveToRecycleBin(Note currentNote);

    DirtyNoteNavigationChoice ConfirmDirtyNoteDeletion(
        Note currentNote,
        bool canSave);

    bool TryEditTags(Note currentNote, out string tagsText);
}
