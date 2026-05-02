namespace MarkableNote.Core.Models;

public sealed class NoteMetadata
{
    public string Title { get; set; } = string.Empty;
    public List<string> Tags { get; set; } = new();
    public DateTime Created { get; set; } = DateTime.UtcNow;
    public DateTime Modified { get; set; } = DateTime.UtcNow;
    public bool IsFavorited { get; set; }
    public bool IsPinned { get; set; }
}
