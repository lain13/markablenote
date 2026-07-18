using MarkableNote.Core.Helpers;
using MarkableNote.Core.Models;
using MarkableNote.Core.Services;
using MarkableNote.Tests.Helpers;

namespace MarkableNote.Tests.Services;

public sealed class WorkspaceServiceTests
{
    [Fact]
    public async Task OpenAsync_EmptyDirectory_CreatesNotableLayout()
    {
        using var directory = new TemporaryDirectory();
        var service = new WorkspaceService();

        var workspace = await service.OpenAsync(
            directory.Path,
            ct: TestContext.Current.CancellationToken);

        Assert.Equal(WorkspaceLayout.Notable, workspace.Layout);
        Assert.Equal(Path.Combine(directory.Path, "notes"), workspace.NotesPath);
        Assert.Equal(
            Path.Combine(directory.Path, "attachments"),
            workspace.AttachmentsPath);
        Assert.True(Directory.Exists(workspace.NotesPath));
        Assert.True(Directory.Exists(workspace.AttachmentsPath));
    }

    [Fact]
    public async Task OpenAsync_NotableDirectory_CompletesMissingAttachmentsFolder()
    {
        using var directory = new TemporaryDirectory();
        Directory.CreateDirectory(Path.Combine(directory.Path, "notes"));
        var service = new WorkspaceService();

        var workspace = await service.OpenAsync(
            directory.Path,
            ct: TestContext.Current.CancellationToken);

        Assert.Equal(WorkspaceLayout.Notable, workspace.Layout);
        Assert.True(Directory.Exists(workspace.AttachmentsPath));
    }

    [Fact]
    public async Task OpenAsync_LegacyFolder_UsesFilesInPlaceWithoutMigratingThem()
    {
        using var directory = new TemporaryDirectory();
        var nested = Path.Combine(directory.Path, "nested");
        Directory.CreateDirectory(nested);
        var notePath = Path.Combine(nested, "legacy.md");
        await File.WriteAllTextAsync(
            notePath,
            "# Legacy",
            TestContext.Current.CancellationToken);
        var service = new WorkspaceService();

        var workspace = await service.OpenAsync(
            directory.Path,
            ct: TestContext.Current.CancellationToken);

        Assert.Equal(WorkspaceLayout.Legacy, workspace.Layout);
        Assert.Equal(directory.Path, workspace.NotesPath);
        Assert.True(File.Exists(notePath));
        Assert.False(Directory.Exists(Path.Combine(directory.Path, "notes")));
    }

    [Fact]
    public async Task OpenAsync_LegacyFolderWithAttachments_RemainsLegacy()
    {
        using var directory = new TemporaryDirectory();
        Directory.CreateDirectory(Path.Combine(directory.Path, "attachments"));
        await File.WriteAllTextAsync(
            Path.Combine(directory.Path, "legacy.md"),
            "# Legacy",
            TestContext.Current.CancellationToken);
        var service = new WorkspaceService();

        var workspace = await service.OpenAsync(
            directory.Path,
            ct: TestContext.Current.CancellationToken);

        Assert.Equal(WorkspaceLayout.Legacy, workspace.Layout);
        Assert.Equal(directory.Path, workspace.NotesPath);
    }

    [Fact]
    public async Task NotableFixture_LoadAndSave_PreservesMetadataAndSpecialLinks()
    {
        using var directory = new TemporaryDirectory();
        var notesPath = Path.Combine(directory.Path, "notes");
        var attachmentsPath = Path.Combine(directory.Path, "attachments");
        Directory.CreateDirectory(notesPath);
        Directory.CreateDirectory(attachmentsPath);

        var fixturePath = Path.Combine(
            AppContext.BaseDirectory,
            "TestData",
            "Notable",
            "notes",
            "Welcome.md");
        var targetPath = Path.Combine(notesPath, "Welcome.md");
        File.Copy(fixturePath, targetPath);

        var workspace = await new WorkspaceService().OpenAsync(
            directory.Path,
            ct: TestContext.Current.CancellationToken);
        var noteService = new NoteService(new FakeRecycleBinService());
        var notes = await noteService.LoadAllNotesAsync(
            workspace.NotesPath,
            TestContext.Current.CancellationToken);

        var note = Assert.Single(notes);
        Assert.Equal("Welcome to Notable compatibility", note.Title);
        Assert.Equal(["Getting Started", "Notebooks/Work"], note.Tags);
        Assert.True(note.IsFavorited);
        Assert.True(note.IsPinned);
        Assert.Contains("@attachment/example.png", note.Body);
        Assert.Contains("@note/Another.md", note.Body);
        Assert.True(note.AdditionalFrontMatter.ContainsKey("customField"));

        await noteService.SaveNoteAsync(
            note,
            TestContext.Current.CancellationToken);
        var reparsed = FrontMatterParser.Parse(
            await File.ReadAllTextAsync(
                targetPath,
                TestContext.Current.CancellationToken),
            targetPath);

        Assert.Equal(note.Tags, reparsed.Tags);
        Assert.Contains("@tag/Notebooks/Work", reparsed.Body);
        Assert.True(reparsed.AdditionalFrontMatter.ContainsKey("customField"));
    }

    private sealed class TemporaryDirectory : IDisposable
    {
        public TemporaryDirectory()
        {
            Path = System.IO.Path.Combine(
                System.IO.Path.GetTempPath(),
                "MarkableNoteTests",
                Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(Path);
        }

        public string Path { get; }

        public void Dispose()
        {
            if (Directory.Exists(Path))
                Directory.Delete(Path, recursive: true);
        }
    }
}
