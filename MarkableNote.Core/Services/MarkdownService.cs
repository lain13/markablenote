using MarkableNote.Core.Models;
using MarkableNote.Core.Services.Interfaces;
using Markdig;
using Markdig.Extensions.AutoIdentifiers;
using System.Net;
using System.Text.RegularExpressions;

namespace MarkableNote.Core.Services;

public sealed class MarkdownService : IMarkdownService
{
    private static readonly Regex WikiLinkPattern = new(
        @"(?<!!)\[\[(?<label>[^\]|]+)(?:\|(?<target>[^\]]+))?\]\]",
        RegexOptions.Compiled);
    private static readonly Regex AttachmentAttributePattern = new(
        @"(?<attribute>href|src)=(?<quote>[\""'])(?<url>@attachment/(?<path>[^\""']+))\k<quote>",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);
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
        return ToHtml(markdown, null);
    }

    public string ToHtml(string markdown, MarkdownRenderContext? context)
    {
        if (string.IsNullOrEmpty(markdown)) return string.Empty;

        var expanded = WikiLinkPattern.Replace(markdown, match =>
        {
            var label = match.Groups["label"].Value.Trim();
            var target = match.Groups["target"].Success
                ? match.Groups["target"].Value.Trim()
                : label.EndsWith(".md", StringComparison.OrdinalIgnoreCase)
                    ? label
                    : $"{label}.md";
            return $"[{label}](@note/{target})";
        });

        var html = Markdown.ToHtml(expanded, _pipeline);
        if (string.IsNullOrWhiteSpace(context?.AttachmentsPath))
            return html;

        return AttachmentAttributePattern.Replace(html, match =>
        {
            var relative = WebUtility.HtmlDecode(match.Groups["path"].Value);
            relative = Uri.UnescapeDataString(relative.Replace('/', Path.DirectorySeparatorChar));
            var root = Path.GetFullPath(context.AttachmentsPath);
            var resolved = Path.GetFullPath(Path.Combine(root, relative));
            var relativeCheck = Path.GetRelativePath(root, resolved);

            if (relativeCheck.Equals("..", StringComparison.Ordinal) ||
                relativeCheck.StartsWith(
                    $"..{Path.DirectorySeparatorChar}",
                    StringComparison.Ordinal) ||
                Path.IsPathRooted(relativeCheck))
            {
                return match.Value;
            }

            var uri = new Uri(resolved).AbsoluteUri;
            return $"{match.Groups["attribute"].Value}={match.Groups["quote"].Value}{uri}{match.Groups["quote"].Value}";
        });
    }

    public string WrapInPreviewTemplate(string html, string theme = "dark")
    {
        return html;
    }
}
