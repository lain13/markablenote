using MarkableNote.Core.Models;
using MarkableNote.Core.Services.Interfaces;

namespace MarkableNote.Core.Services;

public sealed class WorkspaceService : IWorkspaceService
{
    public const string NotesDirectoryName = "notes";
    public const string AttachmentsDirectoryName = "attachments";

    public Task<WorkspaceDescriptor> OpenAsync(
        string rootPath,
        bool createIfMissing = true,
        CancellationToken ct = default)
    {
        ct.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(rootPath))
            throw new ArgumentException("A data directory path is required.", nameof(rootPath));

        var root = Path.GetFullPath(rootPath);
        if (!Directory.Exists(root))
        {
            if (!createIfMissing)
                throw new DirectoryNotFoundException($"Data directory not found: {root}");

            Directory.CreateDirectory(root);
        }

        var notesPath = Path.Combine(root, NotesDirectoryName);
        var attachmentsPath = Path.Combine(root, AttachmentsDirectoryName);
        var hasNotesDirectory = Directory.Exists(notesPath);

        // A directory that already contains Markdown is an older MarkableNote
        // vault. Keep using it in-place instead of silently moving user files.
        var hasLegacyNotes = !hasNotesDirectory && Directory
            .EnumerateFiles(root, "*.md", SearchOption.AllDirectories)
            .Any();

        if (hasLegacyNotes)
        {
            return Task.FromResult(new WorkspaceDescriptor(
                root,
                root,
                attachmentsPath,
                WorkspaceLayout.Legacy));
        }

        if (createIfMissing)
        {
            Directory.CreateDirectory(notesPath);
            Directory.CreateDirectory(attachmentsPath);
        }
        else if (!Directory.Exists(notesPath))
        {
            throw new DirectoryNotFoundException(
                $"Notable notes directory not found: {notesPath}");
        }

        return Task.FromResult(new WorkspaceDescriptor(
            root,
            notesPath,
            attachmentsPath,
            WorkspaceLayout.Notable));
    }
}
