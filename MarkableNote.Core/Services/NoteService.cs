using MarkableNote.Core.Helpers;
using MarkableNote.Core.Models;
using MarkableNote.Core.Services.Interfaces;

namespace MarkableNote.Core.Services;

public sealed class NoteService : INoteService
{
    private const string TrashFolder = ".trash";

    public async Task<IReadOnlyList<Note>> LoadAllNotesAsync(
        string vaultPath, CancellationToken ct = default)
    {
        if (!Directory.Exists(vaultPath))
            throw new DirectoryNotFoundException($"Vault not found: {vaultPath}");

        var files = Directory.GetFiles(vaultPath, "*.md",
                SearchOption.AllDirectories)
            .Where(f => !f.Contains(Path.DirectorySeparatorChar + TrashFolder +
                                    Path.DirectorySeparatorChar))
            .ToArray();

        var notes = new List<Note>(files.Length);
        foreach (var file in files)
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                notes.Add(await LoadNoteAsync(file, ct));
            }
            catch
            {
                // Skip unreadable or malformed files in Phase 1.
            }
        }

        return notes.AsReadOnly();
    }

    public async Task<Note> LoadNoteAsync(
        string filePath, CancellationToken ct = default)
    {
        var raw = await File.ReadAllTextAsync(filePath, ct);
        return FrontMatterParser.Parse(raw, filePath);
    }

    public async Task SaveNoteAsync(Note note, CancellationToken ct = default)
    {
        var content = FrontMatterParser.Serialize(note);
        note.RawContent = content;
        await File.WriteAllTextAsync(note.FilePath, content, ct);
    }

    public async Task<Note> CreateNoteAsync(
        string vaultPath, string title,
        IEnumerable<string>? tags = null,
        CancellationToken ct = default)
    {
        Directory.CreateDirectory(vaultPath);

        var safeName = ToSafeFileName(title);
        var filePath = GetUniqueFilePath(vaultPath, safeName);

        var note = new Note
        {
            FilePath = filePath,
            Title = title,
            Tags = tags?.ToList() ?? new List<string>(),
            Created = DateTime.UtcNow,
            Modified = DateTime.UtcNow,
            Body = string.Empty,
        };

        await SaveNoteAsync(note, ct);
        return note;
    }

    public async Task DeleteNoteAsync(Note note, CancellationToken ct = default)
    {
        var trashPath = Path.Combine(
            Path.GetDirectoryName(note.FilePath)!, TrashFolder);

        Directory.CreateDirectory(trashPath);

        var dest = Path.Combine(trashPath, Path.GetFileName(note.FilePath));

        if (File.Exists(dest))
            dest = Path.Combine(trashPath,
                $"{Path.GetFileNameWithoutExtension(note.FilePath)}" +
                $"_{DateTime.UtcNow:yyyyMMddHHmmss}.md");

        await Task.Run(() => File.Move(note.FilePath, dest), ct);
    }

    public async Task<Note> DuplicateNoteAsync(
        Note source, CancellationToken ct = default)
    {
        var copyTitle = $"{source.Title} (Copy)";
        var copy = await CreateNoteAsync(
            Path.GetDirectoryName(source.FilePath)!,
            copyTitle,
            source.Tags,
            ct);

        copy.Body = source.Body;
        await SaveNoteAsync(copy, ct);
        return copy;
    }

    public async Task<Note> RenameNoteAsync(
        Note note,
        string newTitle,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(newTitle))
            throw new ArgumentException("New title cannot be empty.", nameof(newTitle));

        if (string.IsNullOrWhiteSpace(note.FilePath))
            throw new InvalidOperationException("Note has no file path.");

        if (!File.Exists(note.FilePath))
            throw new FileNotFoundException("Note file not found.", note.FilePath);

        var directory = Path.GetDirectoryName(note.FilePath)
            ?? throw new InvalidOperationException("Note directory not found.");

        var safeName = ToSafeFileName(newTitle);
        var currentPath = note.FilePath;
        var targetPath = Path.Combine(directory, $"{safeName}.md");

        if (!currentPath.Equals(targetPath, StringComparison.OrdinalIgnoreCase))
        {
            targetPath = File.Exists(targetPath)
                ? GetUniqueFilePath(directory, safeName)
                : targetPath;

            await Task.Run(() => File.Move(currentPath, targetPath), ct);
            note.FilePath = targetPath;
        }

        note.Title = newTitle;
        await SaveNoteAsync(note, ct);

        return note;
    }

    public IDisposable WatchVault(string vaultPath,
        Action<string> onChanged,
        Action<string> onDeleted,
        Action<string, string> onRenamed)
    {
        var watcher = new FileSystemWatcher(vaultPath, "*.md")
        {
            IncludeSubdirectories = true,
            NotifyFilter = NotifyFilters.LastWrite |
                           NotifyFilters.FileName |
                           NotifyFilters.CreationTime |
                           NotifyFilters.Size,
            EnableRaisingEvents = true
        };

        watcher.Changed += (_, e) => onChanged(e.FullPath);
        watcher.Created += (_, e) => onChanged(e.FullPath);
        watcher.Deleted += (_, e) => onDeleted(e.FullPath);
        watcher.Renamed += (_, e) => onRenamed(e.OldFullPath, e.FullPath);

        return watcher;
    }

    private static string ToSafeFileName(string title)
    {
        var safeName = string.Concat(title.Select(c =>
            Path.GetInvalidFileNameChars().Contains(c) ? '_' : c));

        return string.IsNullOrWhiteSpace(safeName)
            ? "Untitled"
            : safeName.Trim();
    }

    private static string GetUniqueFilePath(string directory, string baseName)
    {
        var filePath = Path.Combine(directory, $"{baseName}.md");

        var counter = 1;
        while (File.Exists(filePath))
        {
            filePath = Path.Combine(directory, $"{baseName} ({counter++}).md");
        }

        return filePath;
    }
}
