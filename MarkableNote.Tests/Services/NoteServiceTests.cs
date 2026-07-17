using MarkableNote.Core.Services;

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
            var service = new NoteService();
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
    public async Task DeleteNoteAsync_MovesNoteToTrash()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "MarkableNoteTests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);

        try
        {
            var ct = TestContext.Current.CancellationToken;
            var service = new NoteService();
            var note = await service.CreateNoteAsync(tempDir, "Delete Me", ct: ct);

            await service.DeleteNoteAsync(note, ct);

            Assert.False(File.Exists(note.FilePath));

            var trashFile = Path.Combine(tempDir, ".trash", "Delete Me.md");
            Assert.True(File.Exists(trashFile));
        }
        finally
        {
            if (Directory.Exists(tempDir))
                Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public async Task LoadAllNotesAsync_ExcludesNestedTrashFoldersCaseInsensitively()
    {
        var tempDir = CreateTempDirectory();

        try
        {
            var ct = TestContext.Current.CancellationToken;
            var service = new NoteService();
            await service.CreateNoteAsync(tempDir, "Visible", ct: ct);

            var nestedTrash = Path.Combine(tempDir, "Archive", ".TRASH", "Nested");
            Directory.CreateDirectory(nestedTrash);
            await File.WriteAllTextAsync(
                Path.Combine(nestedTrash, "Hidden.md"),
                "# Hidden",
                ct);

            var notes = await service.LoadAllNotesAsync(tempDir, ct);

            var note = Assert.Single(notes);
            Assert.Equal("Visible", note.Title);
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
            var service = new NoteService();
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
            var service = new NoteService();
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
            var service = new NoteService();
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
            var service = new NoteService();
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
