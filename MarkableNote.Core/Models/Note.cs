namespace MarkableNote.Core.Models;

public sealed class Note
{
    public string FilePath { get; set; } = string.Empty;
    public string FileName => Path.GetFileNameWithoutExtension(FilePath);

    public string Title { get; set; } = string.Empty;
    public List<string> Tags { get; set; } = new();
    public DateTime Created { get; set; } = DateTime.UtcNow;
    public DateTime Modified { get; set; } = DateTime.UtcNow;
    public bool IsFavorited { get; set; }
    public bool IsPinned { get; set; }

    public string RawContent { get; set; } = string.Empty;
    public bool HasFileSnapshot { get; set; }
    public string Body { get; set; } = string.Empty;
    public Dictionary<string, object?> AdditionalFrontMatter { get; set; } =
        new(StringComparer.OrdinalIgnoreCase);
    public bool HasMalformedFrontMatter { get; set; }

    public bool HasTag(string tag) =>
        Tags.Any(t => t.Equals(tag, StringComparison.OrdinalIgnoreCase));

    public bool MatchesSearch(string query) =>
        string.IsNullOrWhiteSpace(query) ||
        Title.Contains(query, StringComparison.OrdinalIgnoreCase) ||
        Body.Contains(query, StringComparison.OrdinalIgnoreCase);
}
