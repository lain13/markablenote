using MarkableNote.Core.Models;
using MarkableNote.Core.Services;

namespace MarkableNote.Tests.Services;

public class SearchServiceTests
{
    [Fact]
    public void Search_WithTitleMatch_ReturnsNote()
    {
        var service = new SearchService();

        var notes = new[]
        {
            new Note { Title = "Alpha Note", Body = "Nothing here" },
            new Note { Title = "Beta Note", Body = "Nothing here" }
        };

        var result = service.Search(notes, "Alpha");

        var note = Assert.Single(result);
        Assert.Equal("Alpha Note", note.Title);
    }

    [Fact]
    public void Search_WithTagMatch_ReturnsNote()
    {
        var service = new SearchService();

        var notes = new[]
        {
            new Note { Title = "A", Tags = ["Dev/WebView2"] },
            new Note { Title = "B", Tags = ["Planning"] }
        };

        var result = service.Search(notes, "WebView2");

        var note = Assert.Single(result);
        Assert.Equal("A", note.Title);
    }

    [Fact]
    public void Search_WithEmptyQuery_ReturnsRecentNotesFirst()
    {
        var service = new SearchService();

        var older = new Note
        {
            Title = "Older",
            Modified = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc)
        };

        var newer = new Note
        {
            Title = "Newer",
            Modified = new DateTime(2025, 2, 1, 0, 0, 0, DateTimeKind.Utc)
        };

        var result = service.Search([older, newer], string.Empty);

        Assert.Equal("Newer", result[0].Title);
    }
}
