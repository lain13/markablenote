using MarkableNote.Core.Services;

namespace MarkableNote.Tests.Services;

public class MarkdownServiceTests
{
    [Fact]
    public void ToHtml_WithHeading_RendersHeading()
    {
        var service = new MarkdownService();

        var html = service.ToHtml("# Hello");

        Assert.Contains("<h1", html);
        Assert.Contains("Hello", html);
    }

    [Fact]
    public void ToHtml_WithYamlFrontMatter_DoesNotRenderFrontMatter()
    {
        var service = new MarkdownService();

        var html = service.ToHtml("""
            ---
            title: Test
            ---

            # Visible
            """);

        Assert.DoesNotContain("title: Test", html);
        Assert.Contains("Visible", html);
    }
}
