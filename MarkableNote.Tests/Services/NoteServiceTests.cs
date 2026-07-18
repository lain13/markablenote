using MarkableNote.Core.Services;
using MarkableNote.Tests.Helpers;

namespace MarkableNote.Tests.Services;

public class NoteServiceTests
{
    [Fact]
    public async Task RenameNoteAsync_UpdatesTitleAndFilePath()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "MarkableNoteTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);

        try
        {
            var ct = TestContext.Current.CancellationToken;
            var service = new NoteService(new FakeRecycleBinService());
            var note = await service.CreateNoteAsync(tempDir, "Old Title", ct: ct);

            var renamed = await service.RenameNoteAsync(note, "New Title", ct);

            Assert.Equal("New Title", renamed.Title);
            Assert.EndsWith("New Title.md", renamed.FilePath);
            Assert.True(File.Exists(renamed.FilePath));
            Assert.False(File.Exists(Path.Combine(tempDir, "Old Title.md")));
        }
        finally
        {
            if (Directory.Exists(tempDir))
                Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public async Task DeleteNoteAsync_DelegatesNormalizedAbsolutePathToRecycleBin()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "MarkableNoteTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);

        try
        {
            var ct = TestContext.Current.CancellationToken;
            var recycleBin = new FakeRecycleBinService();
            var service = new NoteService(recycleBin);
            var note = await service.CreateNoteAsync(tempDir, "Delete Me", ct: ct);
            note.FilePath = Path.Combine(
                tempDir,
                ".",
                Path.GetFileName(note.FilePath));
            var expectedPath = Path.GetFullPath(note.FilePath);

            await service.DeleteNoteAsync(note, ct);

            Assert.False(File.Exists(note.FilePath));
            Assert.Equal(expectedPath, Assert.Single(recycleBin.RecycledPaths));

            var ordinaryHiddenDirectory = Path.Combine(
                tempDir,
                string.Concat(".", "trash"));
            Assert.False(Directory.Exists(ordinaryHiddenDirectory));
        }
        finally
        {
            if (Directory.Exists(tempDir))
                Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public async Task LoadAllNotesAsync_IncludesMarkdownInOrdinaryDotPrefixedFolder()
    {
        var tempDir = CreateTempDirectory();

        try
        {
            var ct = TestContext.Current.CancellationToken;
            var service = new NoteService(new FakeRecycleBinService());
            await service.CreateNoteAsync(tempDir, "Visible", ct: ct);

            var ordinaryHiddenDirectory = Path.Combine(
                tempDir,
                "Archive",
                string.Concat(".", "trash"),
                "Nested");
            Directory.CreateDirectory(ordinaryHiddenDirectory);
            await File.WriteAllTextAsync(
                Path.Combine(ordinaryHiddenDirectory, "Included.md"),
                "# Included",
                ct);

            var notes = await service.LoadAllNotesAsync(tempDir, ct);

            Assert.Equal(2, notes.Count);
            Assert.Contains(notes, note => note.Title == "Visible");
            Assert.Contains(notes, note => note.Title == "Included");
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public async Task LoadAllNotesAsync_WithCanceledToken_ThrowsForEmptyVault()
    {
        var tempDir = CreateTempDirectory();

        try
        {
            var service = new NoteService(new FakeRecycleBinService());
            using var cts = new CancellationTokenSource();
            cts.Cancel();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
                service.LoadAllNotesAsync(tempDir, cts.Token));
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public async Task DeleteNoteAsync_WhenFileChangedExternally_BlocksRecycleBinCall()
    {
        var tempDir = CreateTempDirectory();

        try
        {
            var ct = TestContext.Current.CancellationToken;
            var recycleBin = new FakeRecycleBinService();
            var service = new NoteService(recycleBin);
            var note = await service.CreateNoteAsync(tempDir, "Changed", ct: ct);
            var externalContent = "# External change\n";
            await File.WriteAllTextAsync(note.FilePath, externalContent, ct);

            await Assert.ThrowsAsync<NoteConflictException>(() =>
                service.DeleteNoteAsync(note, ct));

            Assert.Empty(recycleBin.RecycledPaths);
            Assert.Equal(externalContent, await File.ReadAllTextAsync(note.FilePath, ct));
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public async Task DeleteNoteAsync_WhenFileWasRemovedExternally_DoesNotReportSuccess()
    {
        var tempDir = CreateTempDirectory();

        try
        {
            var ct = TestContext.Current.CancellationToken;
            var recycleBin = new FakeRecycleBinService();
            var service = new NoteService(recycleBin);
            var note = await service.CreateNoteAsync(tempDir, "Removed", ct: ct);
            File.Delete(note.FilePath);

            await Assert.ThrowsAsync<NoteConflictException>(() =>
                service.DeleteNoteAsync(note, ct));

            Assert.Empty(recycleBin.RecycledPaths);
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public async Task SaveNoteAsync_WritesCompleteContentWithoutLeavingTempFiles()
    {
        var tempDir = CreateTempDirectory();

        try
        {
            var ct = TestContext.Current.CancellationToken;
            var service = new NoteService(new FakeRecycleBinService());
            var note = await service.CreateNoteAsync(tempDir, "Atomic", ct: ct);
            note.Body = "First line\n\nSecond line";

            await service.SaveNoteAsync(note, ct);

            var reloaded = await service.LoadNoteAsync(note.FilePath, ct);
            Assert.Equal(note.Body, reloaded.Body);
            Assert.Empty(Directory.GetFiles(tempDir, "*.tmp", SearchOption.AllDirectories));
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public async Task SaveNoteAsync_WithMalformedFrontMatter_LeavesOriginalFileUnchanged()
    {
        var tempDir = CreateTempDirectory();

        try
        {
            var ct = TestContext.Current.CancellationToken;
            var service = new NoteService(new FakeRecycleBinService());
            var path = Path.Combine(tempDir, "Broken.md");
            var original = "---\ntitle: [broken\n# body";
            await File.WriteAllTextAsync(path, original, ct);
            var note = await service.LoadNoteAsync(path, ct);

            await Assert.ThrowsAsync<InvalidDataException>(() =>
                service.SaveNoteAsync(note, ct));

            Assert.Equal(original, await File.ReadAllTextAsync(path, ct));
            Assert.Empty(Directory.GetFiles(tempDir, "*.tmp", SearchOption.AllDirectories));
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public async Task SaveNoteAsync_WhenFileChangedExternally_DoesNotOverwrite()
    {
        var tempDir = CreateTempDirectory();

        try
        {
            var ct = TestContext.Current.CancellationToken;
            var service = new NoteService(new FakeRecycleBinService());
            var note = await service.CreateNoteAsync(tempDir, "Conflict", ct: ct);
            note.Body = "Local edit";
            var externalContent = "# External edit\n";
            await File.WriteAllTextAsync(note.FilePath, externalContent, ct);

            await Assert.ThrowsAsync<NoteConflictException>(() =>
                service.SaveNoteAsync(note, ct));

            Assert.Equal(
                externalContent,
                await File.ReadAllTextAsync(note.FilePath, ct));
            Assert.Empty(Directory.GetFiles(tempDir, "*.tmp", SearchOption.AllDirectories));
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public async Task DuplicateNoteAsync_CreatesUniqueCleanCopyWithFreshTimestamps()
    {
        var tempDir = CreateTempDirectory();

        try
        {
            var ct = TestContext.Current.CancellationToken;
            var service = new NoteService(new FakeRecycleBinService());
            var source = await service.CreateNoteAsync(
                tempDir,
                "Source",
                ["Work/ProjectA", "Personal"],
                ct);
            source.Body = "Duplicate body";
            source.IsFavorited = true;
            source.IsPinned = true;
            await service.SaveNoteAsync(source, ct);
            var beforeDuplicate = DateTime.UtcNow;

            var first = await service.DuplicateNoteAsync(source, ct);
            var second = await service.DuplicateNoteAsync(source, ct);
            var afterDuplicate = DateTime.UtcNow;

            Assert.NotEqual(source.FilePath, first.FilePath);
            Assert.NotEqual(first.FilePath, second.FilePath);
            Assert.True(File.Exists(first.FilePath));
            Assert.True(File.Exists(second.FilePath));
            Assert.Equal("Source (Copy)", first.Title);
            Assert.Equal(source.Body, first.Body);
            Assert.Equal(source.Tags, first.Tags);
            Assert.InRange(first.Created, beforeDuplicate, afterDuplicate);
            Assert.True(first.Modified >= first.Created);
            Assert.False(first.IsFavorited);
            Assert.False(first.IsPinned);
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    private static string CreateTempDirectory()
    {
        var path = Path.Combine(
            Path.GetTempPath(),
            "MarkableNoteTests",
            Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }
}
