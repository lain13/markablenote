using MarkableNote.Core.Helpers;
using MarkableNote.Core.Models;
using MarkableNote.Core.Services.Interfaces;
using System.Text;

namespace MarkableNote.Core.Services;

public sealed class NoteService : INoteService
{
    private static readonly UTF8Encoding Utf8WithoutBom = new(false);
    private static readonly TimeSpan WatcherDebounceInterval =
        TimeSpan.FromMilliseconds(250);
    private readonly IRecycleBinService _recycleBinService;

    public NoteService(IRecycleBinService recycleBinService)
    {
        _recycleBinService = recycleBinService;
    }

    public async Task<IReadOnlyList<Note>> LoadAllNotesAsync(
        string vaultPath, CancellationToken ct = default)
    {
        if (!Directory.Exists(vaultPath))
            throw new DirectoryNotFoundException($"Vault not found: {vaultPath}");

        ct.ThrowIfCancellationRequested();

        var files = Directory.GetFiles(vaultPath, "*.md",
                SearchOption.AllDirectories)
            .ToArray();

        var notes = new List<Note>(files.Length);
        foreach (var file in files)
        {
            ct.ThrowIfCancellationRequested();
            try
            {
                notes.Add(await LoadNoteAsync(file, ct));
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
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
        const int maxAttempts = 4;

        for (var attempt = 1; ; attempt++)
        {
            try
            {
                var raw = await File.ReadAllTextAsync(filePath, ct);
                return FrontMatterParser.Parse(raw, filePath);
            }
            catch (Exception ex) when (
                attempt < maxAttempts &&
                ex is IOException or UnauthorizedAccessException)
            {
                await Task.Delay(TimeSpan.FromMilliseconds(75 * attempt), ct);
            }
        }
    }

    public async Task SaveNoteAsync(
        Note note,
        CancellationToken ct = default,
        bool overwriteExternalChanges = false)
    {
        var targetPath = Path.GetFullPath(note.FilePath);
        var directory = Path.GetDirectoryName(targetPath)
            ?? throw new InvalidOperationException("Note directory not found.");

        if (!Directory.Exists(directory))
            throw new DirectoryNotFoundException($"Note directory not found: {directory}");

        await EnsureExpectedFileStateAsync(
            note,
            targetPath,
            overwriteExternalChanges,
            ct);

        var content = FrontMatterParser.Serialize(note);

        var tempPath = Path.Combine(
            directory,
            $".{Path.GetFileName(targetPath)}.{Guid.NewGuid():N}.tmp");

        try
        {
            var bytes = Utf8WithoutBom.GetBytes(content);

            await using (var stream = new FileStream(
                             tempPath,
                             FileMode.CreateNew,
                             FileAccess.Write,
                             FileShare.None,
                             4096,
                             FileOptions.Asynchronous | FileOptions.WriteThrough))
            {
                await stream.WriteAsync(bytes, ct);
                await stream.FlushAsync(ct);
                stream.Flush(flushToDisk: true);
            }

            ct.ThrowIfCancellationRequested();

            // Check again immediately before the atomic replacement. This closes
            // the watcher/autosave race without relying on watcher timing.
            await EnsureExpectedFileStateAsync(
                note,
                targetPath,
                overwriteExternalChanges,
                ct);

            if (File.Exists(targetPath))
            {
                try
                {
                    File.Replace(tempPath, targetPath, null, ignoreMetadataErrors: true);
                }
                catch (Exception ex) when (
                    ex is IOException or PlatformNotSupportedException)
                {
                    // Same-directory overwrite remains atomic on supported file systems.
                    File.Move(tempPath, targetPath, overwrite: true);
                }
            }
            else
            {
                File.Move(tempPath, targetPath);
            }

            note.RawContent = content;
            note.HasFileSnapshot = true;
        }
        finally
        {
            if (File.Exists(tempPath))
            {
                try
                {
                    File.Delete(tempPath);
                }
                catch
                {
                    // Do not hide the original save failure with cleanup failure.
                }
            }
        }
    }

    private static async Task EnsureExpectedFileStateAsync(
        Note note,
        string targetPath,
        bool overwriteExternalChanges,
        CancellationToken ct)
    {
        if (overwriteExternalChanges)
            return;

        if (!File.Exists(targetPath))
        {
            if (note.HasFileSnapshot)
            {
                throw new NoteConflictException(
                    "The note was deleted outside MarkableNote.",
                    targetPath);
            }

            return;
        }

        if (!note.HasFileSnapshot)
        {
            throw new NoteConflictException(
                "A note file was created at this path outside MarkableNote.",
                targetPath);
        }

        var currentContent = await File.ReadAllTextAsync(targetPath, ct);
        if (!currentContent.Equals(note.RawContent, StringComparison.Ordinal))
        {
            throw new NoteConflictException(
                "The note changed outside MarkableNote.",
                targetPath);
        }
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
        ArgumentNullException.ThrowIfNull(note);

        if (string.IsNullOrWhiteSpace(note.FilePath))
            throw new InvalidOperationException("Note has no file path.");

        var targetPath = Path.GetFullPath(note.FilePath);

        if (!note.HasFileSnapshot)
        {
            throw new NoteConflictException(
                "The note has no verified file snapshot.",
                targetPath);
        }

        await EnsureExpectedFileStateAsync(
            note,
            targetPath,
            overwriteExternalChanges: false,
            ct);

        ct.ThrowIfCancellationRequested();
        await _recycleBinService.MoveFileToRecycleBinAsync(targetPath, ct);
    }

    public async Task<Note> DuplicateNoteAsync(
        Note source, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(source.FilePath))
            throw new InvalidOperationException("Source note has no file path.");

        var sourcePath = Path.GetFullPath(source.FilePath);
        await EnsureExpectedFileStateAsync(
            source,
            sourcePath,
            overwriteExternalChanges: false,
            ct);

        var copyTitle = $"{source.Title} (Copy)";
        var directory = Path.GetDirectoryName(sourcePath)
            ?? throw new InvalidOperationException("Source note directory not found.");
        var now = DateTime.UtcNow;
        var copy = new Note
        {
            FilePath = GetUniqueFilePath(directory, ToSafeFileName(copyTitle)),
            Title = copyTitle,
            Tags = source.Tags.ToList(),
            Created = now,
            Modified = now,
            IsFavorited = false,
            IsPinned = false,
            Body = source.Body
        };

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
        var debouncer = new PathEventDebouncer(WatcherDebounceInterval);
        var watcher = new FileSystemWatcher(vaultPath, "*.md")
        {
            IncludeSubdirectories = true,
            NotifyFilter = NotifyFilters.LastWrite |
                           NotifyFilters.FileName |
                           NotifyFilters.CreationTime |
                           NotifyFilters.Size,
            EnableRaisingEvents = true
        };

        watcher.Changed += (_, e) =>
        {
            if (debouncer.ShouldProcess($"changed:{e.FullPath}"))
            {
                onChanged(e.FullPath);
            }
        };
        watcher.Created += (_, e) =>
        {
            if (debouncer.ShouldProcess($"changed:{e.FullPath}"))
            {
                onChanged(e.FullPath);
            }
        };
        watcher.Deleted += (_, e) =>
        {
            if (debouncer.ShouldProcess($"deleted:{e.FullPath}"))
            {
                onDeleted(e.FullPath);
            }
        };
        watcher.Renamed += (_, e) =>
        {
            if (debouncer.ShouldProcess($"renamed:{e.OldFullPath}|{e.FullPath}"))
            {
                onRenamed(e.OldFullPath, e.FullPath);
            }
        };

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
