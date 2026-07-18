using MarkableNote.Core.Helpers;
using MarkableNote.Core.Models;
using MarkableNote.Core.Services;
using MarkableNote.Core.Services.Interfaces;
using MarkableNote.Services;
using MarkableNote.Tests.Helpers;
using MarkableNote.ViewModels;

namespace MarkableNote.Tests.ViewModels;

public sealed class MainViewModelDataSafetyTests
{
    [Fact]
    public async Task NavigateFromDirtyNote_WhenCanceled_KeepsNoteAndContent()
    {
        await using var fixture = await ViewModelFixture.CreateAsync();
        fixture.Prompt.NavigationChoice = DirtyNoteNavigationChoice.Cancel;
        fixture.Main.Editor.CurrentContent = "Unsaved editor content";

        var changed = await fixture.Main.TryNavigateToNoteAsync(fixture.NoteB);

        Assert.False(changed);
        Assert.Same(fixture.NoteA, fixture.Main.Editor.CurrentNote);
        Assert.Same(fixture.NoteA, fixture.Main.NoteList.SelectedNote);
        Assert.Equal("Unsaved editor content", fixture.Main.Editor.CurrentContent);
        Assert.True(fixture.Main.Editor.IsDirty);
    }

    [Fact]
    public async Task NavigateFromDirtyNote_WhenSaved_PersistsThenOpensTarget()
    {
        await using var fixture = await ViewModelFixture.CreateAsync();
        fixture.Prompt.NavigationChoice = DirtyNoteNavigationChoice.Save;
        fixture.Main.Editor.CurrentContent = "Saved before navigation";

        var changed = await fixture.Main.TryNavigateToNoteAsync(fixture.NoteB);

        var saved = await fixture.NoteService.LoadNoteAsync(
            fixture.NoteA.FilePath,
            TestContext.Current.CancellationToken);
        Assert.True(changed);
        Assert.Equal("Saved before navigation", saved.Body);
        Assert.Same(fixture.NoteB, fixture.Main.Editor.CurrentNote);
        Assert.False(fixture.Main.Editor.IsDirty);
    }

    [Fact]
    public async Task NavigateFromDirtyNote_WhenDiscarded_LeavesDiskAndMemoryUnchanged()
    {
        await using var fixture = await ViewModelFixture.CreateAsync();
        fixture.Prompt.NavigationChoice = DirtyNoteNavigationChoice.Discard;
        fixture.Main.Editor.CurrentContent = "Discard this edit";

        var changed = await fixture.Main.TryNavigateToNoteAsync(fixture.NoteB);

        var diskNote = await fixture.NoteService.LoadNoteAsync(
            fixture.NoteA.FilePath,
            TestContext.Current.CancellationToken);
        Assert.True(changed);
        Assert.Equal("Original A", diskNote.Body);
        Assert.Equal("Original A", fixture.NoteA.Body);
        Assert.Same(fixture.NoteB, fixture.Main.Editor.CurrentNote);
    }

    [Fact]
    public async Task SaveDuringConflict_WhenCanceled_DoesNotOverwriteExternalFile()
    {
        await using var fixture = await ViewModelFixture.CreateAsync();
        fixture.Prompt.ConflictChoice = ExternalConflictChoice.Cancel;
        fixture.Main.Editor.CurrentContent = "Local unsaved edit";
        await fixture.WriteExternalVersionAsync("External edit");
        fixture.Main.Editor.MarkExternalConflict();

        await fixture.Main.SaveCurrentNoteAsync();

        var diskNote = await fixture.NoteService.LoadNoteAsync(
            fixture.NoteA.FilePath,
            TestContext.Current.CancellationToken);
        Assert.Equal("External edit", diskNote.Body);
        Assert.Equal("Local unsaved edit", fixture.Main.Editor.CurrentContent);
        Assert.True(fixture.Main.Editor.IsDirty);
        Assert.True(fixture.Main.Editor.HasExternalConflict);
    }

    [Fact]
    public async Task Save_WhenWatcherHasNotMarkedConflict_ServiceCheckBlocksOverwrite()
    {
        await using var fixture = await ViewModelFixture.CreateAsync();
        fixture.Main.Editor.CurrentContent = "Local edit before late watcher event";
        await fixture.WriteExternalVersionAsync("External edit wins");

        await fixture.Main.SaveCurrentNoteAsync();

        var diskNote = await fixture.NoteService.LoadNoteAsync(
            fixture.NoteA.FilePath,
            TestContext.Current.CancellationToken);
        Assert.Equal("External edit wins", diskNote.Body);
        Assert.Equal(
            "Local edit before late watcher event",
            fixture.Main.Editor.CurrentContent);
        Assert.True(fixture.Main.Editor.IsDirty);
        Assert.True(fixture.Main.Editor.HasExternalConflict);
    }

    [Fact]
    public async Task SaveDuringConflict_WhenReloaded_DiscardsLocalAndLoadsExternalVersion()
    {
        await using var fixture = await ViewModelFixture.CreateAsync();
        fixture.Prompt.ConflictChoice = ExternalConflictChoice.Reload;
        fixture.Main.Editor.CurrentContent = "Local unsaved edit";
        await fixture.WriteExternalVersionAsync("External edit");
        fixture.Main.Editor.MarkExternalConflict();

        await fixture.Main.SaveCurrentNoteAsync();

        Assert.Equal("External edit", fixture.Main.Editor.CurrentContent);
        Assert.False(fixture.Main.Editor.IsDirty);
        Assert.False(fixture.Main.Editor.HasExternalConflict);
    }

    [Fact]
    public async Task SaveDuringConflict_WhenOverwriteConfirmed_ReplacesExternalVersion()
    {
        await using var fixture = await ViewModelFixture.CreateAsync();
        fixture.Prompt.ConflictChoice = ExternalConflictChoice.Overwrite;
        fixture.Main.Editor.CurrentContent = "Explicit local overwrite";
        await fixture.WriteExternalVersionAsync("External edit");
        fixture.Main.Editor.MarkExternalConflict();

        await fixture.Main.SaveCurrentNoteAsync();

        var diskNote = await fixture.NoteService.LoadNoteAsync(
            fixture.NoteA.FilePath,
            TestContext.Current.CancellationToken);
        Assert.Equal("Explicit local overwrite", diskNote.Body);
        Assert.False(fixture.Main.Editor.IsDirty);
        Assert.False(fixture.Main.Editor.HasExternalConflict);
    }

    [Fact]
    public async Task Delete_WhenConfirmationCanceled_DoesNotCallRecycleBin()
    {
        await using var fixture = await ViewModelFixture.CreateAsync();
        fixture.Prompt.DeleteConfirmed = false;

        await fixture.Main.DeleteCurrentNoteAsync();

        Assert.Empty(fixture.RecycleBin.RecycledPaths);
        Assert.True(File.Exists(fixture.NoteA.FilePath));
        Assert.Contains(fixture.NoteA, fixture.Main.NoteList.AllNotes);
        Assert.Same(fixture.NoteA, fixture.Main.NoteList.SelectedNote);
        Assert.Same(fixture.NoteA, fixture.Main.Editor.CurrentNote);
    }

    [Fact]
    public async Task DeleteDirtyNote_WhenCanceled_DoesNotCallRecycleBin()
    {
        await using var fixture = await ViewModelFixture.CreateAsync();
        fixture.Prompt.DeletionChoice = DirtyNoteNavigationChoice.Cancel;
        fixture.Main.Editor.CurrentContent = "Keep unsaved deletion content";

        await fixture.Main.DeleteCurrentNoteAsync();

        Assert.Empty(fixture.RecycleBin.RecycledPaths);
        Assert.Equal(
            "Keep unsaved deletion content",
            fixture.Main.Editor.CurrentContent);
        Assert.True(fixture.Main.Editor.IsDirty);
        Assert.Same(fixture.NoteA, fixture.Main.NoteList.SelectedNote);
        Assert.True(File.Exists(fixture.NoteA.FilePath));
    }

    [Fact]
    public async Task DeleteDirtyNote_WhenSaveFails_DoesNotContinueToRecycleBin()
    {
        await using var fixture = await ViewModelFixture.CreateAsync();
        fixture.Prompt.DeletionChoice = DirtyNoteNavigationChoice.Save;
        fixture.Main.Editor.CurrentContent = "Local edit that cannot be saved";
        await fixture.WriteExternalVersionAsync("External edit blocks save");

        await fixture.Main.DeleteCurrentNoteAsync();

        Assert.Empty(fixture.RecycleBin.RecycledPaths);
        Assert.Contains(fixture.NoteA, fixture.Main.NoteList.AllNotes);
        Assert.Same(fixture.NoteA, fixture.Main.Editor.CurrentNote);
        Assert.Equal(
            "Local edit that cannot be saved",
            fixture.Main.Editor.CurrentContent);
        Assert.True(fixture.Main.Editor.HasExternalConflict);
    }

    [Fact]
    public async Task Delete_WhenRecycleBinFails_PreservesDirtyEditorAndFileState()
    {
        await using var fixture = await ViewModelFixture.CreateAsync();
        fixture.Prompt.DeletionChoice = DirtyNoteNavigationChoice.Discard;
        fixture.Main.Editor.CurrentContent = "Unsaved content must survive failure";
        var diskContent = await File.ReadAllTextAsync(
            fixture.NoteA.FilePath,
            TestContext.Current.CancellationToken);
        fixture.RecycleBin.Handler = (_, _) =>
            Task.FromException(new IOException("unsupported location"));

        await fixture.Main.DeleteCurrentNoteAsync();

        Assert.Single(fixture.RecycleBin.RecycledPaths);
        Assert.Contains(fixture.NoteA, fixture.Main.NoteList.AllNotes);
        Assert.Same(fixture.NoteA, fixture.Main.NoteList.SelectedNote);
        Assert.Same(fixture.NoteA, fixture.Main.Editor.CurrentNote);
        Assert.Equal(
            "Unsaved content must survive failure",
            fixture.Main.Editor.CurrentContent);
        Assert.True(fixture.Main.Editor.IsDirty);
        Assert.Equal(
            diskContent,
            await File.ReadAllTextAsync(
                fixture.NoteA.FilePath,
                TestContext.Current.CancellationToken));
        Assert.Contains("unsupported location", fixture.Main.Editor.StatusMessage);
    }

    [Fact]
    public async Task Delete_RemovesNoteOnlyAfterRecycleSucceeds_AndSelectsAdjacentNote()
    {
        await using var fixture = await ViewModelFixture.CreateAsync();
        var notesBeforeDelete = fixture.Main.NoteList.Notes.ToList();
        var deletedIndex = notesBeforeDelete.IndexOf(fixture.NoteA);
        var expectedSelection = deletedIndex + 1 < notesBeforeDelete.Count
            ? notesBeforeDelete[deletedIndex + 1]
            : notesBeforeDelete[deletedIndex - 1];
        var entered = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(
            TaskCreationOptions.RunContinuationsAsynchronously);

        fixture.RecycleBin.Handler = async (path, ct) =>
        {
            entered.SetResult();
            await release.Task.WaitAsync(ct);
            File.Delete(path);
        };

        var deleteTask = fixture.Main.DeleteCurrentNoteAsync();
        await entered.Task.WaitAsync(
            TimeSpan.FromSeconds(5),
            TestContext.Current.CancellationToken);

        Assert.Contains(fixture.NoteA, fixture.Main.NoteList.AllNotes);
        Assert.Same(fixture.NoteA, fixture.Main.NoteList.SelectedNote);
        Assert.Same(fixture.NoteA, fixture.Main.Editor.CurrentNote);
        Assert.True(File.Exists(fixture.NoteA.FilePath));

        release.SetResult();
        await deleteTask;

        Assert.DoesNotContain(fixture.NoteA, fixture.Main.NoteList.AllNotes);
        Assert.Same(expectedSelection, fixture.Main.NoteList.SelectedNote);
        Assert.Same(expectedSelection, fixture.Main.Editor.CurrentNote);
        Assert.False(File.Exists(fixture.NoteA.FilePath));
    }

    private sealed class ViewModelFixture : IAsyncDisposable
    {
        private ViewModelFixture(
            string directory,
            NoteService noteService,
            MainViewModel main,
            StubPromptService prompt,
            FakeRecycleBinService recycleBin,
            Note noteA,
            Note noteB)
        {
            Directory = directory;
            NoteService = noteService;
            Main = main;
            Prompt = prompt;
            RecycleBin = recycleBin;
            NoteA = noteA;
            NoteB = noteB;
        }

        public string Directory { get; }
        public NoteService NoteService { get; }
        public MainViewModel Main { get; }
        public StubPromptService Prompt { get; }
        public FakeRecycleBinService RecycleBin { get; }
        public Note NoteA { get; }
        public Note NoteB { get; }

        public static async Task<ViewModelFixture> CreateAsync()
        {
            var directory = Path.Combine(
                Path.GetTempPath(),
                "MarkableNoteTests",
                Guid.NewGuid().ToString("N"));
            System.IO.Directory.CreateDirectory(directory);

            var recycleBin = new FakeRecycleBinService();
            var noteService = new NoteService(recycleBin);
            var ct = TestContext.Current.CancellationToken;
            var noteA = await noteService.CreateNoteAsync(directory, "Note A", ct: ct);
            noteA.Body = "Original A";
            await noteService.SaveNoteAsync(noteA, ct);
            var noteB = await noteService.CreateNoteAsync(directory, "Note B", ct: ct);
            noteB.Body = "Original B";
            await noteService.SaveNoteAsync(noteB, ct);

            var tagService = new TagService();
            var prompt = new StubPromptService();
            var editor = new EditorViewModel(new MarkdownService())
            {
                IsAutosaveEnabled = false
            };
            var noteList = new NoteListViewModel(tagService, new SearchService());
            var main = new MainViewModel(
                editor,
                noteList,
                new TagTreeViewModel(tagService),
                new SettingsViewModel(),
                new CommandPaletteViewModel(),
                noteService,
                new StubSettingsService(),
                prompt);

            editor.LoadNote(noteA);
            noteList.LoadNotes([noteA, noteB], noteA.FilePath);

            return new ViewModelFixture(
                directory,
                noteService,
                main,
                prompt,
                recycleBin,
                noteA,
                noteB);
        }

        public async Task WriteExternalVersionAsync(string body)
        {
            var external = new Note
            {
                FilePath = NoteA.FilePath,
                Title = NoteA.Title,
                Created = NoteA.Created,
                Body = body
            };
            var content = FrontMatterParser.Serialize(external);
            await File.WriteAllTextAsync(
                NoteA.FilePath,
                content,
                TestContext.Current.CancellationToken);
        }

        public ValueTask DisposeAsync()
        {
            Main.DisposePhase6Resources();

            if (System.IO.Directory.Exists(Directory))
                System.IO.Directory.Delete(Directory, recursive: true);

            return ValueTask.CompletedTask;
        }
    }

    private sealed class StubPromptService : IUserPromptService
    {
        public DirtyNoteNavigationChoice NavigationChoice { get; set; } =
            DirtyNoteNavigationChoice.Cancel;
        public ExternalConflictChoice ConflictChoice { get; set; } =
            ExternalConflictChoice.Cancel;
        public bool DeleteConfirmed { get; set; } = true;
        public DirtyNoteNavigationChoice DeletionChoice { get; set; } =
            DirtyNoteNavigationChoice.Cancel;

        public DirtyNoteNavigationChoice ConfirmDirtyNoteNavigation(
            Note currentNote,
            Note? targetNote,
            bool canSave) => NavigationChoice;

        public ExternalConflictChoice ConfirmExternalConflict(Note currentNote) =>
            ConflictChoice;

        public DirtyNoteNavigationChoice ConfirmDirtyNoteDuplication(
            Note currentNote,
            bool canSave) => NavigationChoice;

        public bool ConfirmMoveToRecycleBin(Note currentNote) => DeleteConfirmed;

        public DirtyNoteNavigationChoice ConfirmDirtyNoteDeletion(
            Note currentNote,
            bool canSave) => DeletionChoice;

        public bool TryEditTags(Note currentNote, out string tagsText)
        {
            tagsText = string.Empty;
            return false;
        }
    }

    private sealed class StubSettingsService : ISettingsService
    {
        public Task<AppSettings> LoadAsync(CancellationToken ct = default) =>
            Task.FromResult(new AppSettings());

        public Task SaveAsync(AppSettings settings, CancellationToken ct = default) =>
            Task.CompletedTask;

        public string GetSettingsFilePath() => "settings.json";
    }
}
