namespace MarkableNote.Tests.Views;

public sealed class Phase3WebAssetTests
{
    [Fact]
    public void Preview_BundlesOfflineRenderingLibraries()
    {
        var webview = GetWebViewDirectory();
        var expected = new[]
        {
            "vendor/katex/katex.min.js",
            "vendor/katex/katex.min.css",
            "vendor/katex/auto-render.min.js",
            "vendor/mermaid/mermaid.min.js",
            "vendor/highlight/highlight.min.js"
        };

        foreach (var relativePath in expected)
        {
            Assert.True(
                File.Exists(Path.Combine(webview, relativePath.Replace('/', Path.DirectorySeparatorChar))),
                $"Missing bundled preview asset: {relativePath}");
        }

        var html = File.ReadAllText(Path.Combine(webview, "preview.html"));
        foreach (var relativePath in expected.Where(path => !path.EndsWith(".css")))
            Assert.Contains(relativePath, html);
    }

    [Fact]
    public void EditorAndPreview_ExposeAttachmentLinkAndScrollMessages()
    {
        var webview = GetWebViewDirectory();
        var editor = File.ReadAllText(Path.Combine(webview, "editor.html"));
        var preview = File.ReadAllText(Path.Combine(webview, "preview.js"));

        Assert.Contains("attachmentReceived", editor);
        Assert.Contains("insertText", editor);
        Assert.Contains("scrollChanged", editor);
        Assert.Contains("linkActivated", preview);
        Assert.Contains("taskToggled", preview);
        Assert.Contains("data-task-index", preview);
        Assert.Contains("setScrollRatio", preview);
        Assert.Contains("renderMathInElement", preview);
        Assert.Contains("mermaid.run", preview);
        Assert.Contains("highlightElement", preview);
    }

    private static string GetWebViewDirectory() => Path.GetFullPath(Path.Combine(
        AppContext.BaseDirectory,
        "..",
        "..",
        "..",
        "..",
        "MarkableNote",
        "Assets",
        "webview"));
}
