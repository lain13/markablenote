using MarkableNote.Core.Models;

namespace MarkableNote.Core.Services.Interfaces;

public interface ISearchService
{
    IReadOnlyList<Note> Search(IEnumerable<Note> notes, string query,
        int maxResults = 50);
}
