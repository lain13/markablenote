using MarkableNote.Core.Models;

namespace MarkableNote.Core.Services.Interfaces;

public interface IImportExportService
{
    Task<IReadOnlyList<Note>> ImportMarkdownAsync(
        IEnumerable<string> sourcePaths,
        string notesPath,
        CancellationToken ct = default);

    Task ExportAsync(
        Note note,
        string destinationPath,
        NoteExportFormat format,
        MarkdownRenderContext? context = null,
        CancellationToken ct = default);
}
