using MarkableNote.Core.Models;
using MarkableNote.Core.Services.Interfaces;

namespace MarkableNote.Core.Services;

public sealed class SearchService : ISearchService
{
    public IReadOnlyList<Note> Search(IEnumerable<Note> notes, string query,
        int maxResults = 50)
    {
        if (maxResults <= 0)
            return Array.Empty<Note>();

        if (string.IsNullOrWhiteSpace(query))
            return notes.Take(maxResults).ToList();

        return notes
            .Select(note => new
            {
                Note = note,
                Score = Score(note, query)
            })
            .Where(x => x.Score > 0)
            .OrderByDescending(x => x.Score)
            .ThenByDescending(x => x.Note.Modified)
            .Take(maxResults)
            .Select(x => x.Note)
            .ToList();
    }

    private static int Score(Note note, string query)
    {
        var score = 0;

        if (note.Title.Contains(query, StringComparison.OrdinalIgnoreCase))
            score += 100;

        if (note.Body.Contains(query, StringComparison.OrdinalIgnoreCase))
            score += 50;

        foreach (var tag in note.Tags)
        {
            if (tag.Contains(query, StringComparison.OrdinalIgnoreCase))
                score += 25;
        }

        return score;
    }
}
