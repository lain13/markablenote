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
}
