using MarkableNote.Core.Models;

namespace MarkableNote.Core.Services.Interfaces;

public interface INoteService
{
    Task<IReadOnlyList<Note>> LoadAllNotesAsync(string vaultPath,
        CancellationToken ct = default);

    Task<Note> LoadNoteAsync(string filePath,
        CancellationToken ct = default);

    Task SaveNoteAsync(Note note,
        CancellationToken ct = default,
        bool overwriteExternalChanges = false);

    Task<Note> CreateNoteAsync(string vaultPath, string title,
        IEnumerable<string>? tags = null,
        CancellationToken ct = default);

    Task DeleteNoteAsync(Note note,
        CancellationToken ct = default);

    Task<Note> DuplicateNoteAsync(Note source,
        CancellationToken ct = default);

    Task<Note> RenameNoteAsync(Note note, string newTitle,
        CancellationToken ct = default);

    IDisposable WatchVault(string vaultPath,
        Action<string> onChanged,
        Action<string> onDeleted,
        Action<string, string> onRenamed);
}
