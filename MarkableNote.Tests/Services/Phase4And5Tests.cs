using MarkableNote.Core.Models;
using MarkableNote.Core.Services;
using MarkableNote.Tests.Helpers;
using MarkableNote.ViewModels;

namespace MarkableNote.Tests.Services;

public sealed class Phase4And5Tests
{
    [Fact]
    public void Search_FuzzyTitleMatch_RequiresEveryTerm()
    {
        var notes = new[]
        {
            new Note { Title = "Keyboard Shortcuts", Body = "reference" },
            new Note { Title = "Keyboard Settings", Body = "reference" }
        };

        var result = new SearchService().Search(notes, "kbs short");

        Assert.Single(result);
        Assert.Equal("Keyboard Shortcuts", result[0].Title);
    }

    [Fact]
    public void NoteList_SortMode_ChangesVisibleOrderingWhilePinsStayFirst()
    {
        var viewModel = new NoteListViewModel(new TagService(), new SearchService())
        {
            SortMode = NoteSortMode.TitleAscending
        };
        viewModel.LoadNotes([
            new Note { Title = "Zulu", FilePath = "z.md" },
            new Note { Title = "Alpha", FilePath = "a.md" },
            new Note { Title = "Pinned", FilePath = "p.md", IsPinned = true }
        ]);

        Assert.Equal(["Pinned", "Alpha", "Zulu"], viewModel.Notes.Select(note => note.Title));
    }

    [Fact]
    public void QuickOpen_FuzzyFiltersAndAcceptsSelection()
    {
        var quickOpen = new QuickOpenViewModel(new SearchService());
        var target = new Note { Title = "Project Roadmap", FilePath = "roadmap.md" };

        quickOpen.Open([target, new Note { Title = "Meeting", FilePath = "meeting.md" }]);
        quickOpen.Query = "prj map";

        Assert.Same(target, Assert.Single(quickOpen.VisibleNotes));
        Assert.Same(target, quickOpen.Accept());
        Assert.False(quickOpen.IsOpen);
    }

    [Fact]
    public async Task ImportAndExport_PreserveMarkdownAndProduceStandaloneHtml()
    {
        var ct = TestContext.Current.CancellationToken;
        var root = Path.Combine(Path.GetTempPath(), $"MarkableNote-phase45-{Guid.NewGuid():N}");
        var sourceDirectory = Path.Combine(root, "source");
        var notesDirectory = Path.Combine(root, "notes");
        Directory.CreateDirectory(sourceDirectory);
        Directory.CreateDirectory(notesDirectory);
        try
        {
            var source = Path.Combine(sourceDirectory, "example.md");
            await File.WriteAllTextAsync(source, "# Imported\n\n**content**", ct);
            var noteService = new NoteService(new FakeRecycleBinService());
            var service = new ImportExportService(noteService, new MarkdownService());

            var imported = await service.ImportMarkdownAsync([source], notesDirectory, ct);
            var markdownExport = Path.Combine(root, "export.md");
            var htmlExport = Path.Combine(root, "export.html");
            await service.ExportAsync(imported[0], markdownExport, NoteExportFormat.Markdown, ct: ct);
            await service.ExportAsync(imported[0], htmlExport, NoteExportFormat.Html, ct: ct);

            Assert.Equal(await File.ReadAllTextAsync(source, ct), await File.ReadAllTextAsync(markdownExport, ct));
            var html = await File.ReadAllTextAsync(htmlExport, ct);
            Assert.Contains("<!doctype html>", html, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("<strong>content</strong>", html);
        }
        finally
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }
    }
}
