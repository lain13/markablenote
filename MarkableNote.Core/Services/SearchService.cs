using MarkableNote.Core.Models;
using MarkableNote.Core.Services.Interfaces;

namespace MarkableNote.Core.Services;

public sealed class SearchService : ISearchService
{
    public IReadOnlyList<Note> Search(IEnumerable<Note> notes, string query,
        int maxResults = 50)
    {
        var noteList = notes.ToList();

        if (maxResults <= 0)
            return Array.Empty<Note>();

        if (string.IsNullOrWhiteSpace(query))
            return noteList
                .OrderByDescending(n => n.Modified)
                .Take(maxResults)
                .ToList();

        var terms = query.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        return noteList
            .Select(note => new
            {
                Note = note,
                Score = Score(note, terms)
            })
            .Where(x => x.Score > 0)
            .OrderByDescending(x => x.Score)
            .ThenByDescending(x => x.Note.Modified)
            .Take(maxResults)
            .Select(x => x.Note)
            .ToList();
    }

    private static int Score(Note note, IReadOnlyList<string> terms)
    {
        var score = 0;

        foreach (var term in terms)
        {
            if (note.Title.Contains(term, StringComparison.OrdinalIgnoreCase))
                score += 100;

            if (note.FileName.Contains(term, StringComparison.OrdinalIgnoreCase))
                score += 70;

            if (note.Body.Contains(term, StringComparison.OrdinalIgnoreCase))
                score += 40;

            foreach (var tag in note.Tags)
            {
                if (tag.Contains(term, StringComparison.OrdinalIgnoreCase))
                    score += 30;
            }
        }

        return score;
    }
}
