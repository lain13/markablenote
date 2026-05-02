using MarkableNote.Core.Models;

namespace MarkableNote.Core.Services.Interfaces;

public interface ITagService
{
    IReadOnlyList<Tag> BuildTagTree(IEnumerable<Note> notes);

    IReadOnlyList<Note> GetNotesByTag(IEnumerable<Note> notes, string tagPath);

    Task RenameTagAsync(IEnumerable<Note> notes, string oldTag, string newTag,
        INoteService noteService, CancellationToken ct = default);
}
