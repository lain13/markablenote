using MarkableNote.Core.Helpers;
using MarkableNote.Core.Services;
using MarkableNote.Tests.Helpers;

namespace MarkableNote.Tests.Services;

public sealed class CreateNoteTests
{
    [Fact]
    public async Task CreateNoteAsync_CreatesFileOnDisk()
    {
        var service = new NoteService(new FakeRecycleBinService());
        var tempDir = Path.Combine(Path.GetTempPath(), $"MN_Test_{Guid.NewGuid():N}");

        try
        {
            Directory.CreateDirectory(tempDir);

            var note = await service.CreateNoteAsync(tempDir, "My First Note",
                ct: TestContext.Current.CancellationToken);

            Assert.True(File.Exists(note.FilePath));
            Assert.Equal("My First Note", note.Title);
            Assert.EndsWith(".md", note.FilePath);
        }
        finally
        {
            if (Directory.Exists(tempDir))
                Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public async Task CreateNoteAsync_WithTags_SavesTagsInFrontMatter()
    {
        var service = new NoteService(new FakeRecycleBinService());
        var tempDir = Path.Combine(Path.GetTempPath(), $"MN_Test_{Guid.NewGuid():N}");

        try
        {
            Directory.CreateDirectory(tempDir);

            var tags = new[] { "Dev/WPF", "Planning" };
            var note = await service.CreateNoteAsync(tempDir, "Tagged Note", tags,
                ct: TestContext.Current.CancellationToken);

            // Reload from disk and verify tags survived round-trip.
            var raw = await File.ReadAllTextAsync(note.FilePath,
                TestContext.Current.CancellationToken);
            var reloaded = FrontMatterParser.Parse(raw, note.FilePath);

            Assert.Equal("Tagged Note", reloaded.Title);
            Assert.Equal(2, reloaded.Tags.Count);
            Assert.Contains("Dev/WPF", reloaded.Tags);
            Assert.Contains("Planning", reloaded.Tags);
        }
        finally
        {
            if (Directory.Exists(tempDir))
                Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public async Task CreateNoteAsync_WithDuplicateTitle_CreatesUniqueFile()
    {
        var service = new NoteService(new FakeRecycleBinService());
        var tempDir = Path.Combine(Path.GetTempPath(), $"MN_Test_{Guid.NewGuid():N}");

        try
        {
            Directory.CreateDirectory(tempDir);

            var note1 = await service.CreateNoteAsync(tempDir, "Duplicate Title",
                ct: TestContext.Current.CancellationToken);
            var note2 = await service.CreateNoteAsync(tempDir, "Duplicate Title",
                ct: TestContext.Current.CancellationToken);

            Assert.True(File.Exists(note1.FilePath));
            Assert.True(File.Exists(note2.FilePath));
            Assert.NotEqual(note1.FilePath, note2.FilePath);
        }
        finally
        {
            if (Directory.Exists(tempDir))
                Directory.Delete(tempDir, recursive: true);
        }
    }
}
