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
        var editorHost = File.ReadAllText(Path.Combine(webview, "editor.html"));
        var editor = File.ReadAllText(Path.Combine(webview, "editor.js"));
        var preview = File.ReadAllText(Path.Combine(webview, "preview.js"));

        Assert.Contains("src=\"editor-config.js\"", editorHost);
        Assert.Contains("src=\"editor.js\"", editorHost);
        Assert.Contains("attachmentReceived", editor);
        Assert.Contains("insertText", editor);
        Assert.Contains("scrollChanged", editor);
        Assert.Contains("layoutEditor", editor);
        Assert.Contains("linkActivated", preview);
        Assert.Contains("taskToggled", preview);
        Assert.Contains("data-task-index", preview);
        Assert.Contains("setScrollRatio", preview);
        Assert.Contains("renderMathInElement", preview);
        Assert.Contains("mermaid.run", preview);
        Assert.Contains("highlightElement", preview);
    }

    [Fact]
    public void Editor_CspLoadsInitializationFromExternalScripts()
    {
        var webview = GetWebViewDirectory();
        var html = File.ReadAllText(Path.Combine(webview, "editor.html"));

        Assert.True(File.Exists(Path.Combine(webview, "editor-config.js")));
        Assert.True(File.Exists(Path.Combine(webview, "editor.js")));
        Assert.DoesNotContain("<script>", html, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("script-src 'self' 'unsafe-eval'", html);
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
