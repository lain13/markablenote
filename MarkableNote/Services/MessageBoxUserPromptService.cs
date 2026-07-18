using MarkableNote.Core.Models;
using System.Windows;

namespace MarkableNote.Services;

public sealed class MessageBoxUserPromptService : IUserPromptService
{
    public DirtyNoteNavigationChoice ConfirmDirtyNoteNavigation(
        Note currentNote,
        Note? targetNote,
        bool canSave)
    {
        var destination = targetNote is null
            ? "close the current note"
            : $"open '{targetNote.Title}'";

        if (!canSave)
        {
            var sampleResult = MessageBox.Show(
                $"Changes to the sample note '{currentNote.Title}' cannot be saved. " +
                $"Discard them and {destination}?",
                "Unsaved Sample Changes",
                MessageBoxButton.OKCancel,
                MessageBoxImage.Warning);

            return sampleResult == MessageBoxResult.OK
                ? DirtyNoteNavigationChoice.Discard
                : DirtyNoteNavigationChoice.Cancel;
        }

        var result = MessageBox.Show(
            $"Save changes to '{currentNote.Title}' before you {destination}?\n\n" +
            "Yes: Save   No: Discard   Cancel: Stay on this note",
            "Unsaved Changes",
            MessageBoxButton.YesNoCancel,
            MessageBoxImage.Warning);

        return result switch
        {
            MessageBoxResult.Yes => DirtyNoteNavigationChoice.Save,
            MessageBoxResult.No => DirtyNoteNavigationChoice.Discard,
            _ => DirtyNoteNavigationChoice.Cancel
        };
    }

    public ExternalConflictChoice ConfirmExternalConflict(Note currentNote)
    {
        var result = MessageBox.Show(
            $"'{currentNote.Title}' changed outside MarkableNote while you were editing it.\n\n" +
            "Yes: Overwrite the external file with your editor content\n" +
            "No: Reload the external file and discard your editor changes\n" +
            "Cancel: Keep editing without saving",
            "External File Conflict",
            MessageBoxButton.YesNoCancel,
            MessageBoxImage.Warning);

        return result switch
        {
            MessageBoxResult.Yes => ExternalConflictChoice.Overwrite,
            MessageBoxResult.No => ExternalConflictChoice.Reload,
            _ => ExternalConflictChoice.Cancel
        };
    }

    public DirtyNoteNavigationChoice ConfirmDirtyNoteDuplication(
        Note currentNote,
        bool canSave)
    {
        if (!canSave)
            return DirtyNoteNavigationChoice.Cancel;

        var result = MessageBox.Show(
            $"Save changes to '{currentNote.Title}' before duplicating it?\n\n" +
            "Yes: Save   No: Discard   Cancel: Do not duplicate",
            "Unsaved Changes",
            MessageBoxButton.YesNoCancel,
            MessageBoxImage.Warning);

        return result switch
        {
            MessageBoxResult.Yes => DirtyNoteNavigationChoice.Save,
            MessageBoxResult.No => DirtyNoteNavigationChoice.Discard,
            _ => DirtyNoteNavigationChoice.Cancel
        };
    }

    public bool ConfirmMoveToRecycleBin(Note currentNote)
    {
        var result = MessageBox.Show(
            $"Move '{currentNote.Title}' to the Windows Recycle Bin?",
            "Delete Note",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        return result == MessageBoxResult.Yes;
    }

    public DirtyNoteNavigationChoice ConfirmDirtyNoteDeletion(
        Note currentNote,
        bool canSave)
    {
        if (!canSave)
            return DirtyNoteNavigationChoice.Cancel;

        var result = MessageBox.Show(
            $"Save changes to '{currentNote.Title}' before moving it to the " +
            "Windows Recycle Bin?\n\n" +
            "Yes: Save   No: Discard   Cancel: Do not delete",
            "Unsaved Changes",
            MessageBoxButton.YesNoCancel,
            MessageBoxImage.Warning);

        return result switch
        {
            MessageBoxResult.Yes => DirtyNoteNavigationChoice.Save,
            MessageBoxResult.No => DirtyNoteNavigationChoice.Discard,
            _ => DirtyNoteNavigationChoice.Cancel
        };
    }

    public bool TryEditTags(Note currentNote, out string tagsText)
    {
        var dialog = new Views.Dialogs.EditTagsDialog(currentNote.Tags)
        {
            Owner = Application.Current.MainWindow
        };

        var accepted = dialog.ShowDialog() == true;
        tagsText = accepted ? dialog.TagsText : string.Empty;
        return accepted;
    }
}
