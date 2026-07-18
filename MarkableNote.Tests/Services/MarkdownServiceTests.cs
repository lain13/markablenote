using MarkableNote.Core.Services;
using MarkableNote.Core.Models;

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

    [Fact]
    public void ToHtml_WithWikiLinks_ProducesNotableNoteLinks()
    {
        var service = new MarkdownService();

        var html = service.ToHtml("See [[Example]] and [[Label|Other.md]].");

        Assert.Contains("@note/Example.md", html);
        Assert.Contains("@note/Other.md", html);
        Assert.Contains(">Label</a>", html);
    }

    [Fact]
    public void ToHtml_WithAttachmentContext_ResolvesSafeFileUri()
    {
        var root = Path.Combine(Path.GetTempPath(), "MarkableNote Attachments");
        var service = new MarkdownService();

        var html = service.ToHtml(
            "![Image](@attachment/my%20image.png)",
            new MarkdownRenderContext(AttachmentsPath: root));

        Assert.Contains("file:///", html);
        Assert.Contains("my%20image.png", html);
    }

    [Fact]
    public void ToHtml_PathTraversalAttachment_IsNotResolvedOutsideRoot()
    {
        var service = new MarkdownService();

        var html = service.ToHtml(
            "[Unsafe](@attachment/../secret.txt)",
            new MarkdownRenderContext(AttachmentsPath: Path.GetTempPath()));

        Assert.Contains("@attachment/../secret.txt", html);
        Assert.DoesNotContain("file:///", html);
    }

    [Fact]
    public void ToHtml_MermaidFence_KeepsLanguageMarkerForBrowserRenderer()
    {
        var html = new MarkdownService().ToHtml("""
            ```mermaid
            graph TD
              A --> B
            ```
            """);

        Assert.Contains("class=\"mermaid\"", html);
    }

    [Fact]
    public void ToHtml_TaskLists_AddsInteractiveTaskIndexes()
    {
        var html = new MarkdownService().ToHtml("- [ ] First\n- [x] Second");

        Assert.Contains("data-task-index=\"0\"", html);
        Assert.Contains("data-task-index=\"1\"", html);
        Assert.Contains("aria-label=\"Toggle task\"", html);
        Assert.DoesNotContain("disabled", html, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void SetTaskChecked_UpdatesOnlySelectedRenderedTask()
    {
        const string markdown = """
            - [ ] First

            ```text
            - [ ] Example only
            ```

            - [ ] Second
            """;

        var updated = new MarkdownService().SetTaskChecked(markdown, 1, true);

        Assert.Contains("- [ ] First", updated);
        Assert.Contains("- [ ] Example only", updated);
        Assert.Contains("- [x] Second", updated);
    }

    [Fact]
    public void SetTaskChecked_WithInvalidIndex_DoesNotChangeMarkdown()
    {
        const string markdown = "- [ ] Only";

        var updated = new MarkdownService().SetTaskChecked(markdown, 3, true);

        Assert.Equal(markdown, updated);
    }
}
