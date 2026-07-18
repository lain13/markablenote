using MarkableNote.Core.Models;
using System.Diagnostics;
using System.IO;
using System.Text;

namespace MarkableNote.Services;

internal static class CrashRecoveryService
{
    public static string RecoveryDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "MarkableNote",
        "Recovery");

    public static string Write(Exception exception, Note? note, string? markdown)
    {
        Directory.CreateDirectory(RecoveryDirectory);
        var timestamp = DateTimeOffset.Now.ToString("yyyyMMdd-HHmmss-fff");
        var logPath = Path.Combine(RecoveryDirectory, $"crash-{timestamp}.log");
        File.WriteAllText(logPath,
            $"MarkableNote crash at {DateTimeOffset.Now:O}{Environment.NewLine}" +
            $"Note: {note?.FilePath ?? "(none)"}{Environment.NewLine}{Environment.NewLine}{exception}",
            new UTF8Encoding(false));

        if (note is not null && markdown is not null)
        {
            var safeName = string.Concat(note.FileName.Select(character =>
                Path.GetInvalidFileNameChars().Contains(character) ? '_' : character));
            File.WriteAllText(
                Path.Combine(RecoveryDirectory, $"{safeName}-{timestamp}.md"),
                markdown,
                new UTF8Encoding(false));
        }

        return logPath;
    }

    public static void OpenRecoveryDirectory()
    {
        Directory.CreateDirectory(RecoveryDirectory);
        Process.Start(new ProcessStartInfo(RecoveryDirectory) { UseShellExecute = true });
    }
}
