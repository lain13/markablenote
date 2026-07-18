using MarkableNote.Core.Services.Interfaces;

namespace MarkableNote.Core.Services;

public sealed class AttachmentService : IAttachmentService
{
    public const int MaximumAttachmentBytes = 25 * 1024 * 1024;

    public async Task<string> SaveAsync(
        string attachmentsPath,
        string fileName,
        ReadOnlyMemory<byte> content,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(attachmentsPath))
            throw new ArgumentException("An attachments directory is required.", nameof(attachmentsPath));

        if (content.Length == 0)
            throw new ArgumentException("The attachment is empty.", nameof(content));

        if (content.Length > MaximumAttachmentBytes)
            throw new InvalidDataException("Attachments larger than 25 MB are not supported.");

        var root = Path.GetFullPath(attachmentsPath);
        Directory.CreateDirectory(root);

        var safeName = SanitizeFileName(fileName);
        var targetPath = GetUniquePath(root, safeName);
        var tempPath = Path.Combine(root, $".{Path.GetFileName(targetPath)}.{Guid.NewGuid():N}.tmp");

        try
        {
            await using (var stream = new FileStream(
                             tempPath,
                             FileMode.CreateNew,
                             FileAccess.Write,
                             FileShare.None,
                             81920,
                             FileOptions.Asynchronous | FileOptions.WriteThrough))
            {
                await stream.WriteAsync(content, ct);
                await stream.FlushAsync(ct);
                stream.Flush(flushToDisk: true);
            }

            File.Move(tempPath, targetPath);
            return Path.GetFileName(targetPath);
        }
        finally
        {
            if (File.Exists(tempPath))
            {
                try { File.Delete(tempPath); }
                catch { /* Preserve the original failure. */ }
            }
        }
    }

    private static string SanitizeFileName(string fileName)
    {
        var name = Path.GetFileName(fileName);
        if (string.IsNullOrWhiteSpace(name))
            name = $"attachment-{DateTime.UtcNow:yyyyMMdd-HHmmss}.bin";

        name = string.Concat(name.Select(character =>
            Path.GetInvalidFileNameChars().Contains(character) ? '_' : character));

        return string.IsNullOrWhiteSpace(name) ? "attachment.bin" : name.Trim();
    }

    private static string GetUniquePath(string directory, string fileName)
    {
        var stem = Path.GetFileNameWithoutExtension(fileName);
        var extension = Path.GetExtension(fileName);
        var path = Path.Combine(directory, fileName);
        var suffix = 1;

        while (File.Exists(path))
            path = Path.Combine(directory, $"{stem} ({suffix++}){extension}");

        return path;
    }
}
