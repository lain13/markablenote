using MarkableNote.Core.Helpers;
using MarkableNote.Core.Services;
using MarkableNote.Tests.Helpers;

namespace MarkableNote.Tests.Services;

public sealed class FileSystemWatcherHelperTests
{
    [Fact]
    public void PathEventDebouncer_SuppressesRapidDuplicatesPerPath()
    {
        var debouncer = new PathEventDebouncer(TimeSpan.FromMilliseconds(250));
        var start = new DateTimeOffset(2026, 7, 18, 0, 0, 0, TimeSpan.Zero);

        Assert.True(debouncer.ShouldProcess(@"changed:C:\Vault\Note.md", start));
        Assert.False(debouncer.ShouldProcess(
            @"CHANGED:c:\vault\note.md",
            start.AddMilliseconds(100)));
        Assert.True(debouncer.ShouldProcess(
            @"changed:C:\Vault\Other.md",
            start.AddMilliseconds(100)));
        Assert.True(debouncer.ShouldProcess(
            @"changed:C:\Vault\Note.md",
            start.AddMilliseconds(250)));
    }

    [Fact]
    public async Task WatchVault_ReportsMarkdownEventInsideOrdinaryDotPrefixedFolder()
    {
        var tempDir = Path.Combine(
            Path.GetTempPath(),
            "MarkableNoteTests",
            Guid.NewGuid().ToString("N"));
        var ordinaryHiddenDirectory = Path.Combine(
            tempDir,
            string.Concat(".", "trash"));
        Directory.CreateDirectory(ordinaryHiddenDirectory);

        try
        {
            var targetPath = Path.Combine(ordinaryHiddenDirectory, "Observed.md");
            var observedPath = new TaskCompletionSource<string>(
                TaskCreationOptions.RunContinuationsAsynchronously);
            var service = new NoteService(new FakeRecycleBinService());

            using var watcher = service.WatchVault(
                tempDir,
                onChanged: path =>
                {
                    if (path.Equals(targetPath, StringComparison.OrdinalIgnoreCase))
                        observedPath.TrySetResult(path);
                },
                onDeleted: _ => { },
                onRenamed: (_, _) => { });

            await File.WriteAllTextAsync(
                targetPath,
                "# Observed",
                TestContext.Current.CancellationToken);

            var actualPath = await observedPath.Task.WaitAsync(
                TimeSpan.FromSeconds(5),
                TestContext.Current.CancellationToken);

            Assert.Equal(targetPath, actualPath, ignoreCase: true);
        }
        finally
        {
            if (Directory.Exists(tempDir))
                Directory.Delete(tempDir, recursive: true);
        }
    }
}
