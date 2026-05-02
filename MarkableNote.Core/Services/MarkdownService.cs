using MarkableNote.Core.Services.Interfaces;
using Markdig;
using Markdig.Extensions.AutoIdentifiers;

namespace MarkableNote.Core.Services;

public sealed class MarkdownService : IMarkdownService
{
    private readonly MarkdownPipeline _pipeline;

    public MarkdownService()
    {
        _pipeline = new MarkdownPipelineBuilder()
            .UseAdvancedExtensions()
            .UseAutoIdentifiers(AutoIdentifierOptions.GitHub)
            .UseTaskLists()
            .UseEmojiAndSmiley()
            .UseYamlFrontMatter()
            .UsePreciseSourceLocation()
            .Build();
    }

    public string ToHtml(string markdown)
    {
        if (string.IsNullOrEmpty(markdown)) return string.Empty;
        return Markdown.ToHtml(markdown, _pipeline);
    }

    public string WrapInPreviewTemplate(string html, string theme = "dark")
    {
        return html;
    }
}
