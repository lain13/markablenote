using MarkableNote.Core.Models;
using MarkableNote.Core.Services;
using MarkableNote.Core.Services.Interfaces;
using MarkableNote.Services;
using MarkableNote.Tests.Helpers;
using MarkableNote.ViewModels;

namespace MarkableNote.Tests.ViewModels;

public sealed class Phase3InteractionTests
{
    [Fact]
    public async Task ActivatePreviewLink_NavigatesToLinkedNote()
    {
        using var fixture = new MainFixture(new AppSettings());
        var first = new Note { FilePath = "First.md", Title = "First", Body = "A" };
        var second = new Note { FilePath = "Other.md", Title = "Other", Body = "B" };
        fixture.Main.NoteList.LoadNotes([first, second], first.FilePath);
        fixture.Main.Editor.LoadNote(first);

        await fixture.Main.ActivatePreviewLinkAsync("@note/Other.md");

        Assert.Same(second, fixture.Main.Editor.CurrentNote);
    }

    [Fact]
    public async Task ActivatePreviewLink_AppliesSearchAndNestedTag()
    {
        using var fixture = new MainFixture(new AppSettings());
        var note = new Note
        {
            FilePath = "Work.md",
            Title = "Work item",
            Tags = ["Projects/Alpha"]
        };
        fixture.Main.NoteList.LoadNotes([note]);
        fixture.Main.TagTree.LoadFromNotes([note]);

        await fixture.Main.ActivatePreviewLinkAsync("@tag/Projects/Alpha");
        Assert.Equal("Projects/Alpha", fixture.Main.TagTree.SelectedTag?.FullPath);

        await fixture.Main.ActivatePreviewLinkAsync("@search/Work");
        Assert.Equal("Work", fixture.Main.NoteList.SearchQuery);
    }

    [Fact]
    public async Task ImportAttachment_WritesToWorkspaceAndReturnsNotableMarkdown()
    {
        var root = CreateTemporaryDirectory();
        try
        {
            using var fixture = new MainFixture(new AppSettings { VaultPath = root });
            await fixture.Main.InitializeAsync();

            var markdown = await fixture.Main.ImportAttachmentAsync(
                "diagram.png",
                "image/png",
                new byte[] { 1, 2, 3 },
                TestContext.Current.CancellationToken);

            Assert.Equal("![diagram.png](@attachment/diagram.png)", markdown);
            Assert.True(File.Exists(Path.Combine(root, "attachments", "diagram.png")));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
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

    private sealed class MainFixture : IDisposable
    {
        public MainFixture(AppSettings settings)
        {
            var tags = new TagService();
            Main = new MainViewModel(
                new EditorViewModel(new MarkdownService()) { IsAutosaveEnabled = false },
                new NoteListViewModel(tags, new SearchService()),
                new TagTreeViewModel(tags),
                new SettingsViewModel(),
                new CommandPaletteViewModel(),
                new NoteService(new FakeRecycleBinService()),
                new MemorySettingsService(settings),
                new NoOpPromptService(),
                new WorkspaceService(),
                new AttachmentService());
        }

        public MainViewModel Main { get; }

        public void Dispose() => Main.DisposePhase6Resources();
    }

    private sealed class MemorySettingsService(AppSettings settings) : ISettingsService
    {
        public Task<AppSettings> LoadAsync(CancellationToken ct = default) => Task.FromResult(settings);
        public Task SaveAsync(AppSettings value, CancellationToken ct = default) => Task.CompletedTask;
        public string GetSettingsFilePath() => "settings.json";
    }

    private sealed class NoOpPromptService : IUserPromptService
    {
        public DirtyNoteNavigationChoice ConfirmDirtyNoteNavigation(Note currentNote, Note? targetNote, bool canSave) => DirtyNoteNavigationChoice.Cancel;
        public ExternalConflictChoice ConfirmExternalConflict(Note currentNote) => ExternalConflictChoice.Cancel;
        public DirtyNoteNavigationChoice ConfirmDirtyNoteDuplication(Note currentNote, bool canSave) => DirtyNoteNavigationChoice.Cancel;
        public bool ConfirmMoveToRecycleBin(Note currentNote) => false;
        public DirtyNoteNavigationChoice ConfirmDirtyNoteDeletion(Note currentNote, bool canSave) => DirtyNoteNavigationChoice.Cancel;
        public bool TryEditTags(Note currentNote, out string tagsText) { tagsText = string.Empty; return false; }
    }
}
