using MarkableNote.Core.Models;
using MarkableNote.Core.Services;
using System.Text.Json;

namespace MarkableNote.Tests.Services;

public class SettingsServiceTests
{
    [Fact]
    public void AppSettings_CanSerializeAndDeserialize()
    {
        var settings = new AppSettings
        {
            VaultPath = "C:\\Notes",
            Theme = "dark",
            ShowPreview = true,
            SidebarWidth = 220,
            NoteListWidth = 320,
            PreviewWidth = 480,
            LastOpenedNoteId = "C:\\Notes\\a.md"
        };

        var json = JsonSerializer.Serialize(settings);
        var restored = JsonSerializer.Deserialize<AppSettings>(json);

        Assert.NotNull(restored);
        Assert.Equal(settings.VaultPath, restored.VaultPath);
        Assert.Equal(settings.Theme, restored.Theme);
        Assert.Equal(settings.ShowPreview, restored.ShowPreview);
        Assert.Equal(settings.SidebarWidth, restored.SidebarWidth);
        Assert.Equal(settings.NoteListWidth, restored.NoteListWidth);
        Assert.Equal(settings.PreviewWidth, restored.PreviewWidth);
        Assert.Equal(settings.LastOpenedNoteId, restored.LastOpenedNoteId);
    }

    [Fact]
    public async Task LoadAsync_WithCanceledToken_Throws()
    {
        var service = new SettingsService();
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            service.LoadAsync(cts.Token));
    }
}
