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
            var titleScore = FuzzyScore(note.Title, term);
            if (titleScore > 0)
                score += 100 + titleScore;

            var fileScore = FuzzyScore(note.FileName, term);
            if (fileScore > 0)
                score += 70 + fileScore;

            if (note.Body.Contains(term, StringComparison.OrdinalIgnoreCase))
                score += 40;

            foreach (var tag in note.Tags)
            {
                var tagScore = FuzzyScore(tag, term);
                if (tagScore > 0)
                    score += 30 + tagScore;
            }

            if (titleScore <= 0 && fileScore <= 0 &&
                !note.Body.Contains(term, StringComparison.OrdinalIgnoreCase) &&
                !note.Tags.Any(tag => FuzzyScore(tag, term) > 0))
                return 0;
        }

        return score;
    }

    private static int FuzzyScore(string value, string term)
    {
        if (string.IsNullOrWhiteSpace(value) || string.IsNullOrWhiteSpace(term))
            return 0;

        var exact = value.IndexOf(term, StringComparison.OrdinalIgnoreCase);
        if (exact >= 0)
            return exact == 0 ? 50 : 35;

        var source = value.AsSpan();
        var needle = term.AsSpan();
        var sourceIndex = 0;
        var streak = 0;
        var bestStreak = 0;
        foreach (var character in needle)
        {
            var found = false;
            while (sourceIndex < source.Length)
            {
                if (char.ToUpperInvariant(source[sourceIndex]) == char.ToUpperInvariant(character))
                {
                    found = true;
                    streak++;
                    bestStreak = Math.Max(bestStreak, streak);
                    sourceIndex++;
                    break;
                }
                streak = 0;
                sourceIndex++;
            }
            if (!found)
                return 0;
        }

        return 10 + bestStreak;
    }
}
