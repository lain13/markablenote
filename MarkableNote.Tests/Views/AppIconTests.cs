namespace MarkableNote.Tests.Views;

public sealed class AppIconTests
{
    [Fact]
    public void WindowsApplicationIcon_ContainsRequiredDisplaySizes()
    {
        var iconPath = Path.GetFullPath(Path.Combine(
            AppContext.BaseDirectory,
            "..",
            "..",
            "..",
            "..",
            "MarkableNote",
            "Assets",
            "Icons",
            "app.ico"));

        using var stream = File.OpenRead(iconPath);
        using var reader = new BinaryReader(stream);

        Assert.Equal(0, reader.ReadUInt16());
        Assert.Equal(1, reader.ReadUInt16());

        var imageCount = reader.ReadUInt16();
        var sizes = new HashSet<(int Width, int Height)>();

        for (var index = 0; index < imageCount; index++)
        {
            var width = reader.ReadByte();
            var height = reader.ReadByte();
            sizes.Add((width == 0 ? 256 : width, height == 0 ? 256 : height));
            stream.Position += 14;
        }

        Assert.Contains((16, 16), sizes);
        Assert.Contains((32, 32), sizes);
        Assert.Contains((48, 48), sizes);
        Assert.Contains((256, 256), sizes);
    }
}
