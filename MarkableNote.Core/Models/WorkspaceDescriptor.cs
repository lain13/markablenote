namespace MarkableNote.Core.Models;

public enum WorkspaceLayout
{
    Notable,
    Legacy
}

public sealed record WorkspaceDescriptor(
    string RootPath,
    string NotesPath,
    string AttachmentsPath,
    WorkspaceLayout Layout);
