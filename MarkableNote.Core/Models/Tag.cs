namespace MarkableNote.Core.Models;

public sealed class Tag
{
    public string FullPath { get; set; } = string.Empty;
    public string Name => FullPath.Split('/').Last();

    public string? ParentPath => FullPath.Contains('/')
        ? FullPath[..FullPath.LastIndexOf('/')]
        : null;

    public List<Tag> Children { get; set; } = new();
    public int NoteCount { get; set; }
    public bool IsNavigationItem { get; set; }

    public bool IsNotebook => FullPath.StartsWith("Notebooks/",
        StringComparison.OrdinalIgnoreCase);

    public bool IsTemplate => FullPath.StartsWith("Templates/",
        StringComparison.OrdinalIgnoreCase);
}
