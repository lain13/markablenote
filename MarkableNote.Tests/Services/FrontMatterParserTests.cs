using MarkableNote.Core.Helpers;
using MarkableNote.Core.Models;

namespace MarkableNote.Tests.Services;

public class FrontMatterParserTests
{
    [Fact]
    public void Parse_WithValidFrontMatter_ExtractsTitle()
    {
        var raw = """
            ---
            title: My Test Note
            tags: [Dev, Work]
            created: '2025-01-15T09:00:00.000Z'
            modified: '2025-03-22T14:30:00.000Z'
            ---

            # Hello World

            This is the body.
            """;

        var note = FrontMatterParser.Parse(raw, "C:\\Notes\\test.md");

        Assert.Equal("My Test Note", note.Title);
        Assert.Contains("Dev", note.Tags);
        Assert.Contains("Work", note.Tags);
        Assert.Equal("# Hello World\n\nThis is the body.",
            note.Body.Trim());
    }

    [Fact]
    public void Parse_WithNoFrontMatter_UseFileNameAsTitle()
    {
        var raw = "# Just a heading\n\nNo front matter here.";
        var note = FrontMatterParser.Parse(raw, "C:\\Notes\\quick-note.md");

        Assert.Equal("quick-note", note.Title);
        Assert.Empty(note.Tags);
    }

    [Fact]
    public void Serialize_ThenParse_IsRoundTrippable()
    {
        var original = new Note
        {
            FilePath = "C:\\Notes\\round-trip.md",
            Title = "Round Trip Test",
            Tags = ["Dev/CSharp", "Personal"],
            Body = "## Section\n\nContent here.",
            Created = new DateTime(2025, 6, 1, 12, 0, 0, DateTimeKind.Utc),
            IsFavorited = true,
        };

        var serialized = FrontMatterParser.Serialize(original);
        var parsed = FrontMatterParser.Parse(serialized, original.FilePath);

        Assert.Equal(original.Title, parsed.Title);
        Assert.Equal(original.Tags, parsed.Tags);
        Assert.Equal(original.Body.Trim(), parsed.Body.Trim());
        Assert.True(parsed.IsFavorited);
    }
}
