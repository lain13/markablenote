using MarkableNote.Core.Models;
using MarkableNote.Core.Services;

namespace MarkableNote.Tests.Services;

public class TagServiceTests
{
    [Fact]
    public void BuildTagTree_WithNestedTags_CreatesHierarchy()
    {
        var service = new TagService();

        var notes = new[]
        {
            new Note { Title = "A", Tags = ["Dev/WebView2"] },
            new Note { Title = "B", Tags = ["Dev/WPF"] },
            new Note { Title = "C", Tags = ["Planning"] }
        };

        var roots = service.BuildTagTree(notes);

        var dev = Assert.Single(roots, t => t.FullPath == "Dev");
        Assert.Equal(2, dev.Children.Count);
        Assert.Contains(dev.Children, t => t.FullPath == "Dev/WebView2");
        Assert.Contains(dev.Children, t => t.FullPath == "Dev/WPF");

        Assert.Contains(roots, t => t.FullPath == "Planning");
    }

    [Fact]
    public void GetNotesByTag_WithParentTag_ReturnsNestedMatches()
    {
        var service = new TagService();

        var notes = new[]
        {
            new Note { Title = "A", Tags = ["Dev/WebView2"] },
            new Note { Title = "B", Tags = ["Dev/WPF"] },
            new Note { Title = "C", Tags = ["Planning"] }
        };

        var result = service.GetNotesByTag(notes, "Dev");

        Assert.Equal(2, result.Count);
        Assert.Contains(result, n => n.Title == "A");
        Assert.Contains(result, n => n.Title == "B");
    }

    [Fact]
    public void BuildTagTree_ParentCountCountsEachMatchingNoteOnce()
    {
        var service = new TagService();

        var notes = new[]
        {
            new Note { Title = "A", Tags = ["Dev/WebView2", "Dev/WPF"] },
            new Note { Title = "B", Tags = ["Dev/WebView2"] },
            new Note { Title = "C", Tags = ["Planning"] }
        };

        var roots = service.BuildTagTree(notes);

        var dev = Assert.Single(roots, tag => tag.FullPath == "Dev");
        Assert.Equal(2, dev.NoteCount);
        Assert.Equal(
            2,
            Assert.Single(dev.Children, tag => tag.FullPath == "Dev/WebView2").NoteCount);
        Assert.Equal(
            1,
            Assert.Single(dev.Children, tag => tag.FullPath == "Dev/WPF").NoteCount);
    }
}
