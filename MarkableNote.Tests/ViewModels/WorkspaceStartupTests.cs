using MarkableNote.Core.Models;
using MarkableNote.Core.Services;
using MarkableNote.Core.Services.Interfaces;
using MarkableNote.Services;
using MarkableNote.Tests.Helpers;
using MarkableNote.ViewModels;

namespace MarkableNote.Tests.ViewModels;

public sealed class WorkspaceStartupTests
{
    [Fact]
    public async Task InitializeAsync_WithoutConfiguredDirectory_ShowsWelcomeWithoutSamples()
    {
        using var fixture = new MainFixture(new AppSettings());

        await fixture.Main.InitializeAsync();

        Assert.True(fixture.Main.IsWelcomeVisible);
        Assert.False(fixture.Main.HasOpenWorkspace);
        Assert.Empty(fixture.Main.NoteList.AllNotes);
        Assert.Null(fixture.Main.Editor.CurrentNote);
        Assert.Equal("Choose a data directory to get started", fixture.Main.Editor.StatusMessage);
    }

    [Fact]
    public async Task InitializeAsync_WithEmptyDirectory_CreatesAndOpensNotableLayout()
    {
        var root = CreateTemporaryDirectory();
        try
        {
            using var fixture = new MainFixture(new AppSettings { VaultPath = root });

            await fixture.Main.InitializeAsync();

            Assert.True(fixture.Main.HasOpenWorkspace);
            Assert.False(fixture.Main.IsWelcomeVisible);
            Assert.Equal("Notable data directory", fixture.Main.WorkspaceLayoutLabel);
            Assert.True(Directory.Exists(Path.Combine(root, "notes")));
            Assert.True(Directory.Exists(Path.Combine(root, "attachments")));
            Assert.Empty(fixture.Main.NoteList.AllNotes);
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
            var editor = new EditorViewModel(new MarkdownService())
            {
                IsAutosaveEnabled = false
            };
            Main = new MainViewModel(
                editor,
                new NoteListViewModel(tags, new SearchService()),
                new TagTreeViewModel(tags),
                new SettingsViewModel(),
                new CommandPaletteViewModel(),
                new NoteService(new FakeRecycleBinService()),
                new MemorySettingsService(settings),
                new NoOpPromptService(),
                new WorkspaceService());
        }

        public MainViewModel Main { get; }

        public void Dispose() => Main.DisposePhase6Resources();
    }

    private sealed class MemorySettingsService(AppSettings settings) : ISettingsService
    {
        public Task<AppSettings> LoadAsync(CancellationToken ct = default) =>
            Task.FromResult(settings);

        public Task SaveAsync(AppSettings value, CancellationToken ct = default) =>
            Task.CompletedTask;

        public string GetSettingsFilePath() => "settings.json";
    }

    private sealed class NoOpPromptService : IUserPromptService
    {
        public DirtyNoteNavigationChoice ConfirmDirtyNoteNavigation(
            Note currentNote, Note? targetNote, bool canSave) =>
            DirtyNoteNavigationChoice.Cancel;

        public ExternalConflictChoice ConfirmExternalConflict(Note currentNote) =>
            ExternalConflictChoice.Cancel;

        public DirtyNoteNavigationChoice ConfirmDirtyNoteDuplication(
            Note currentNote, bool canSave) => DirtyNoteNavigationChoice.Cancel;

        public bool ConfirmMoveToRecycleBin(Note currentNote) => false;

        public DirtyNoteNavigationChoice ConfirmDirtyNoteDeletion(
            Note currentNote, bool canSave) => DirtyNoteNavigationChoice.Cancel;

        public bool TryEditTags(Note currentNote, out string tagsText)
        {
            tagsText = string.Empty;
            return false;
        }
    }
}
