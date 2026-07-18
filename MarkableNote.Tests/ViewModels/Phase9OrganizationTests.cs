using MarkableNote.Core.Helpers;
using MarkableNote.Core.Models;
using MarkableNote.Core.Services;
using MarkableNote.Core.Services.Interfaces;
using MarkableNote.Services;
using MarkableNote.Tests.Helpers;
using MarkableNote.ViewModels;

namespace MarkableNote.Tests.ViewModels;

public sealed class Phase9OrganizationTests
{
    [Fact]
    public async Task OrganizationCommands_AreAvailableFromCommandPalette()
    {
        await using var fixture = await OrganizationFixture.CreateAsync();
        var titles = fixture.Main.CommandPalette.VisibleCommands
            .Select(command => command.Title)
            .ToHashSet(StringComparer.Ordinal);

        Assert.Contains("Toggle Favorite", titles);
        Assert.Contains("Toggle Pin", titles);
        Assert.Contains("Edit Tags", titles);
        Assert.Contains("Duplicate Note", titles);
    }

    [Fact]
    public async Task ToggleFavorite_PersistsUpdatesCountAndPreservesFilteredEditor()
    {
        await using var fixture = await OrganizationFixture.CreateAsync();

        await fixture.Main.ToggleFavoriteAsync();

        Assert.True(fixture.NoteA.IsFavorited);
        Assert.Equal(1, GetRootTag(fixture.Main, TagTreeViewModel.FavoritesPath).NoteCount);

        fixture.Main.TagTree.SelectedTag =
            GetRootTag(fixture.Main, TagTreeViewModel.FavoritesPath);
        Assert.Same(fixture.NoteA, Assert.Single(fixture.Main.NoteList.Notes));

        await fixture.Main.ToggleFavoriteAsync();

        Assert.False(fixture.NoteA.IsFavorited);
        Assert.Empty(fixture.Main.NoteList.Notes);
        Assert.Null(fixture.Main.NoteList.SelectedNote);
        Assert.Same(fixture.NoteA, fixture.Main.Editor.CurrentNote);
        Assert.Equal(0, GetRootTag(fixture.Main, TagTreeViewModel.FavoritesPath).NoteCount);

        await fixture.Main.ToggleFavoriteAsync();

        Assert.True(fixture.NoteA.IsFavorited);
        Assert.Same(fixture.NoteA, Assert.Single(fixture.Main.NoteList.Notes));
        Assert.Same(fixture.NoteA, fixture.Main.NoteList.SelectedNote);
        var reloaded = await fixture.NoteService.LoadNoteAsync(
            fixture.NoteA.FilePath,
            TestContext.Current.CancellationToken);
        Assert.True(reloaded.IsFavorited);
    }

    [Fact]
    public async Task ToggleFavorite_WhenFileChangedExternally_RestoresOldValue()
    {
        await using var fixture = await OrganizationFixture.CreateAsync();
        var oldModified = fixture.NoteA.Modified;
        var externalContent = "# External favorite conflict\n";
        await File.WriteAllTextAsync(
            fixture.NoteA.FilePath,
            externalContent,
            TestContext.Current.CancellationToken);

        await fixture.Main.ToggleFavoriteAsync();

        Assert.False(fixture.NoteA.IsFavorited);
        Assert.Equal(oldModified, fixture.NoteA.Modified);
        Assert.True(fixture.Main.Editor.HasExternalConflict);
        Assert.Equal(
            externalContent,
            await File.ReadAllTextAsync(
                fixture.NoteA.FilePath,
                TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task TogglePin_PersistsReordersAndPreservesSelection()
    {
        await using var fixture = await OrganizationFixture.CreateAsync();
        Assert.Same(fixture.NoteA, fixture.Main.NoteList.SelectedNote);

        await fixture.Main.TogglePinAsync();

        Assert.True(fixture.NoteA.IsPinned);
        Assert.Same(fixture.NoteA, fixture.Main.NoteList.Notes[0]);
        Assert.Same(fixture.NoteA, fixture.Main.NoteList.SelectedNote);
        Assert.Same(fixture.NoteA, fixture.Main.Editor.CurrentNote);

        var reloaded = await fixture.NoteService.LoadNoteAsync(
            fixture.NoteA.FilePath,
            TestContext.Current.CancellationToken);
        Assert.True(reloaded.IsPinned);
    }

    [Fact]
    public async Task EditTags_NormalizesPersistsPreservesUnknownFieldsAndRebuildsFilter()
    {
        await using var fixture = await OrganizationFixture.CreateAsync(withUnknownField: true);
        fixture.Main.TagTree.SelectedTag = FindTag(
            fixture.Main.TagTree.RootTags,
            "Work/ProjectA");
        fixture.Prompt.EditTagsAccepted = true;
        fixture.Prompt.TagsText =
            " NewTag, newtag, Work/ProjectB, , WORK/projectb ";
        fixture.Main.Editor.CurrentContent = "Draft saved with metadata";

        await fixture.Main.EditTagsAsync();

        Assert.Equal(["NewTag", "Work/ProjectB"], fixture.NoteA.Tags);
        Assert.Empty(fixture.Main.NoteList.Notes);
        Assert.Null(fixture.Main.NoteList.SelectedNote);
        Assert.Same(fixture.NoteA, fixture.Main.Editor.CurrentNote);
        Assert.Equal("Draft saved with metadata", fixture.Main.Editor.CurrentContent);
        Assert.NotNull(FindTag(fixture.Main.TagTree.RootTags, "Work/ProjectB"));

        var reloaded = await fixture.NoteService.LoadNoteAsync(
            fixture.NoteA.FilePath,
            TestContext.Current.CancellationToken);
        Assert.Equal(["NewTag", "Work/ProjectB"], reloaded.Tags);
        Assert.Equal("Draft saved with metadata", reloaded.Body);
        Assert.Equal("keep-me", reloaded.AdditionalFrontMatter["customField"]?.ToString());
    }

    [Fact]
    public async Task EditTags_WhenCanceled_DoesNotMutateMemoryOrDisk()
    {
        await using var fixture = await OrganizationFixture.CreateAsync();
        var original = await File.ReadAllTextAsync(
            fixture.NoteA.FilePath,
            TestContext.Current.CancellationToken);
        fixture.Prompt.EditTagsAccepted = false;
        fixture.Prompt.TagsText = "Should/Not/Appear";

        await fixture.Main.EditTagsAsync();

        Assert.Equal(["Work/ProjectA"], fixture.NoteA.Tags);
        Assert.Equal(
            original,
            await File.ReadAllTextAsync(
                fixture.NoteA.FilePath,
                TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task EditTags_WhenFileChangedExternally_RollsBackWithoutOverwrite()
    {
        await using var fixture = await OrganizationFixture.CreateAsync();
        var externalContent = "# External tag conflict\n";
        await File.WriteAllTextAsync(
            fixture.NoteA.FilePath,
            externalContent,
            TestContext.Current.CancellationToken);
        fixture.Prompt.EditTagsAccepted = true;
        fixture.Prompt.TagsText = "Changed";

        await fixture.Main.EditTagsAsync();

        Assert.Equal(["Work/ProjectA"], fixture.NoteA.Tags);
        Assert.True(fixture.Main.Editor.HasExternalConflict);
        Assert.Equal(
            externalContent,
            await File.ReadAllTextAsync(
                fixture.NoteA.FilePath,
                TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task DuplicateNote_WhenDirtyPromptIsCanceled_DoesNotCreateCopy()
    {
        await using var fixture = await OrganizationFixture.CreateAsync();
        fixture.Prompt.DuplicationChoice = DirtyNoteNavigationChoice.Cancel;
        fixture.Main.Editor.CurrentContent = "Unsaved duplicate content";
        var originalPaths = Directory.GetFiles(fixture.Directory, "*.md").ToHashSet();

        await fixture.Main.DuplicateNoteAsync();

        Assert.True(originalPaths.SetEquals(Directory.GetFiles(fixture.Directory, "*.md")));
        Assert.Same(fixture.NoteA, fixture.Main.Editor.CurrentNote);
        Assert.True(fixture.Main.Editor.IsDirty);
    }

    [Fact]
    public async Task DuplicateNote_WhenSourceChangedExternally_DoesNotCreateCopy()
    {
        await using var fixture = await OrganizationFixture.CreateAsync();
        var externalContent = "# External duplicate conflict\n";
        await File.WriteAllTextAsync(
            fixture.NoteA.FilePath,
            externalContent,
            TestContext.Current.CancellationToken);
        var originalPaths = Directory.GetFiles(fixture.Directory, "*.md").ToHashSet();

        await fixture.Main.DuplicateNoteAsync();

        Assert.True(originalPaths.SetEquals(Directory.GetFiles(fixture.Directory, "*.md")));
        Assert.True(fixture.Main.Editor.HasExternalConflict);
        Assert.Equal(
            externalContent,
            await File.ReadAllTextAsync(
                fixture.NoteA.FilePath,
                TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task DuplicateNote_CreatesAndOpensCleanOrganizationCopy()
    {
        await using var fixture = await OrganizationFixture.CreateAsync();
        fixture.NoteA.IsFavorited = true;
        fixture.NoteA.IsPinned = true;
        await fixture.NoteService.SaveNoteAsync(
            fixture.NoteA,
            TestContext.Current.CancellationToken);

        await fixture.Main.DuplicateNoteAsync();

        var duplicate = Assert.IsType<Note>(fixture.Main.Editor.CurrentNote);
        Assert.NotSame(fixture.NoteA, duplicate);
        Assert.Equal("Note A (Copy)", duplicate.Title);
        Assert.Equal(fixture.NoteA.Body, duplicate.Body);
        Assert.Equal(fixture.NoteA.Tags, duplicate.Tags);
        Assert.False(duplicate.IsFavorited);
        Assert.False(duplicate.IsPinned);
        Assert.True(File.Exists(duplicate.FilePath));
        Assert.Contains(duplicate, fixture.Main.NoteList.AllNotes);
    }

    private static Tag GetRootTag(MainViewModel main, string path) =>
        Assert.Single(main.TagTree.RootTags, tag =>
            tag.FullPath.Equals(path, StringComparison.OrdinalIgnoreCase));

    private static Tag? FindTag(IEnumerable<Tag> tags, string path)
    {
        foreach (var tag in tags)
        {
            if (tag.FullPath.Equals(path, StringComparison.OrdinalIgnoreCase))
                return tag;

            var child = FindTag(tag.Children, path);
            if (child is not null)
                return child;
        }

        return null;
    }

    private sealed class OrganizationFixture : IAsyncDisposable
    {
        private OrganizationFixture(
            string directory,
            NoteService noteService,
            MainViewModel main,
            OrganizationPromptService prompt,
            Note noteA,
            Note noteB)
        {
            Directory = directory;
            NoteService = noteService;
            Main = main;
            Prompt = prompt;
            NoteA = noteA;
            NoteB = noteB;
        }

        public string Directory { get; }
        public NoteService NoteService { get; }
        public MainViewModel Main { get; }
        public OrganizationPromptService Prompt { get; }
        public Note NoteA { get; }
        public Note NoteB { get; }

        public static async Task<OrganizationFixture> CreateAsync(
            bool withUnknownField = false)
        {
            var directory = Path.Combine(
                Path.GetTempPath(),
                "MarkableNoteTests",
                Guid.NewGuid().ToString("N"));
            System.IO.Directory.CreateDirectory(directory);

            var ct = TestContext.Current.CancellationToken;
            var noteService = new NoteService(new FakeRecycleBinService());
            Note noteA;

            if (withUnknownField)
            {
                var path = Path.Combine(directory, "Note A.md");
                var raw = """
                    ---
                    title: Note A
                    tags:
                    - Work/ProjectA
                    created: 2025-01-01T00:00:00Z
                    modified: 2025-01-01T00:00:00Z
                    customField: keep-me
                    ---

                    Original A
                    """;
                await File.WriteAllTextAsync(path, raw, ct);
                noteA = await noteService.LoadNoteAsync(path, ct);
            }
            else
            {
                noteA = await noteService.CreateNoteAsync(
                    directory,
                    "Note A",
                    ["Work/ProjectA"],
                    ct);
                noteA.Body = "Original A";
                await noteService.SaveNoteAsync(noteA, ct);
            }

            var noteB = await noteService.CreateNoteAsync(
                directory,
                "Note B",
                ["Other"],
                ct);
            noteB.Body = "Original B";
            await noteService.SaveNoteAsync(noteB, ct);

            var tagService = new TagService();
            var editor = new EditorViewModel(new MarkdownService())
            {
                IsAutosaveEnabled = false
            };
            var noteList = new NoteListViewModel(tagService, new SearchService());
            var tagTree = new TagTreeViewModel(tagService);
            var prompt = new OrganizationPromptService();

            editor.LoadNote(noteA);
            noteList.LoadNotes([noteA, noteB], noteA.FilePath);
            tagTree.LoadFromNotes(noteList.AllNotes);

            var main = new MainViewModel(
                editor,
                noteList,
                tagTree,
                new SettingsViewModel(),
                new CommandPaletteViewModel(),
                noteService,
                new StubSettingsService(),
                prompt);

            return new OrganizationFixture(
                directory,
                noteService,
                main,
                prompt,
                noteA,
                noteB);
        }

        public ValueTask DisposeAsync()
        {
            Main.DisposePhase6Resources();

            if (System.IO.Directory.Exists(Directory))
                System.IO.Directory.Delete(Directory, recursive: true);

            return ValueTask.CompletedTask;
        }
    }

    private sealed class OrganizationPromptService : IUserPromptService
    {
        public DirtyNoteNavigationChoice NavigationChoice { get; set; } =
            DirtyNoteNavigationChoice.Cancel;
        public DirtyNoteNavigationChoice DuplicationChoice { get; set; } =
            DirtyNoteNavigationChoice.Cancel;
        public ExternalConflictChoice ConflictChoice { get; set; } =
            ExternalConflictChoice.Cancel;
        public bool EditTagsAccepted { get; set; }
        public string TagsText { get; set; } = string.Empty;

        public DirtyNoteNavigationChoice ConfirmDirtyNoteNavigation(
            Note currentNote,
            Note? targetNote,
            bool canSave) => NavigationChoice;

        public ExternalConflictChoice ConfirmExternalConflict(Note currentNote) =>
            ConflictChoice;

        public DirtyNoteNavigationChoice ConfirmDirtyNoteDuplication(
            Note currentNote,
            bool canSave) => DuplicationChoice;

        public bool ConfirmMoveToRecycleBin(Note currentNote) => true;

        public DirtyNoteNavigationChoice ConfirmDirtyNoteDeletion(
            Note currentNote,
            bool canSave) => NavigationChoice;

        public bool TryEditTags(Note currentNote, out string tagsText)
        {
            tagsText = TagsText;
            return EditTagsAccepted;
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

public sealed class TagInputNormalizerTests
{
    [Fact]
    public void Normalize_TrimsDropsEmptyDeduplicatesAndPreservesNestedPaths()
    {
        var tags = TagInputNormalizer.Normalize(
            " Work/ProjectA, work/projecta, , Personal , PERSONAL, Work/ProjectB ");

        Assert.Equal(["Work/ProjectA", "Personal", "Work/ProjectB"], tags);
    }
}

public sealed class NoteListOrganizationTests
{
    [Fact]
    public void PinnedNotesSortFirstOnlyWhenSearchIsEmpty()
    {
        var pinned = new Note
        {
            FilePath = "pinned.md",
            Title = "Pinned",
            Body = "target",
            Modified = new DateTime(2025, 1, 1),
            IsPinned = true
        };
        var relevant = new Note
        {
            FilePath = "relevant.md",
            Title = "Target",
            Modified = new DateTime(2025, 1, 2)
        };
        var viewModel = new NoteListViewModel(new TagService(), new SearchService());

        viewModel.LoadNotes([relevant, pinned]);

        Assert.Same(pinned, viewModel.Notes[0]);

        viewModel.SearchQuery = "target";

        Assert.Same(relevant, viewModel.Notes[0]);
    }

    [Fact]
    public void UserTagNamedFavorites_DoesNotActivateFavoritesNavigationFilter()
    {
        var tagged = new Note
        {
            FilePath = "tagged.md",
            Title = "Tagged",
            Tags = [TagTreeViewModel.FavoritesPath]
        };
        var favorited = new Note
        {
            FilePath = "favorited.md",
            Title = "Favorited",
            Tags = ["Other"],
            IsFavorited = true
        };
        var tagService = new TagService();
        var userTag = Assert.Single(
            tagService.BuildTagTree([tagged, favorited]),
            tag => tag.FullPath == TagTreeViewModel.FavoritesPath);
        var viewModel = new NoteListViewModel(tagService, new SearchService());
        viewModel.LoadNotes([tagged, favorited]);

        viewModel.ApplyTagFilter(userTag);

        Assert.Same(tagged, Assert.Single(viewModel.Notes));
    }

    [Fact]
    public void ReloadingTagTree_PreservesUserTagThatMatchesNavigationName()
    {
        var note = new Note
        {
            FilePath = "tagged.md",
            Title = "Tagged",
            Tags = [TagTreeViewModel.FavoritesPath]
        };
        var viewModel = new TagTreeViewModel(new TagService());
        viewModel.LoadFromNotes([note]);
        var tagsRoot = Assert.Single(
            viewModel.RootTags,
            tag => tag.IsNavigationItem &&
                   tag.FullPath == TagTreeViewModel.TagsRootPath);
        viewModel.SelectedTag = Assert.Single(
            tagsRoot.Children,
            tag => tag.FullPath == TagTreeViewModel.FavoritesPath);

        viewModel.LoadFromNotes([note]);

        Assert.NotNull(viewModel.SelectedTag);
        Assert.False(viewModel.SelectedTag.IsNavigationItem);
        Assert.Equal(TagTreeViewModel.FavoritesPath, viewModel.SelectedTag.FullPath);
        Assert.False(viewModel.IsFavoritesSelected);
    }
}
