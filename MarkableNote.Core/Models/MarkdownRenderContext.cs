namespace MarkableNote.Core.Models;

public sealed record MarkdownRenderContext(
    string? NotesPath = null,
    string? AttachmentsPath = null);
