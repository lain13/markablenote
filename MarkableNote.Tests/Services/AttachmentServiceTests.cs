using MarkableNote.Core.Services;

namespace MarkableNote.Tests.Services;

public sealed class AttachmentServiceTests
{
    [Fact]
    public async Task SaveAsync_WritesUniqueSanitizedFiles()
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            var service = new AttachmentService();
            var first = await service.SaveAsync(
                directory,
                "../image.png",
                new byte[] { 1, 2, 3 },
                TestContext.Current.CancellationToken);
            var second = await service.SaveAsync(
                directory,
                "image.png",
                new byte[] { 4, 5 },
                TestContext.Current.CancellationToken);

            Assert.Equal("image.png", first);
            Assert.Equal("image (1).png", second);
            Assert.Equal(
                new byte[] { 1, 2, 3 },
                await File.ReadAllBytesAsync(
                    Path.Combine(directory, first),
                    TestContext.Current.CancellationToken));
            Assert.Empty(Directory.EnumerateFiles(directory, "*.tmp"));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task SaveAsync_RejectsEmptyAttachment()
    {
        var directory = CreateTemporaryDirectory();
        try
        {
            await Assert.ThrowsAsync<ArgumentException>(() =>
                new AttachmentService().SaveAsync(
                    directory,
                    "empty.bin",
                    ReadOnlyMemory<byte>.Empty,
                    TestContext.Current.CancellationToken));
        }
        finally
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    private static string CreateTemporaryDirectory()
    {
        var path = Path.Combine(
            Path.GetTempPath(),
            "MarkableNoteTests",
            Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }
}
