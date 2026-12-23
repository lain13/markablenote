using MarkableNote.Core.Models;
using MarkableNote.Core.Services.Interfaces;
using Markdig;
using Markdig.Extensions.AutoIdentifiers;
using Markdig.Extensions.TaskLists;
using Markdig.Syntax;
using Markdig.Syntax.Inlines;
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
    private static readonly Regex TaskCheckboxHtmlPattern = new(
        @"<input(?<attributes>[^>]*\btype\s*=\s*[\""']checkbox[\""'][^>]*)>",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex DisabledHtmlAttributePattern = new(
        @"\s+disabled(?:\s*=\s*(?:[\""']disabled[\""']|disabled))?",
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

        var expanded = ExpandWikiLinks(markdown);
        var html = AddTaskCheckboxMetadata(Markdown.ToHtml(expanded, _pipeline));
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

    public string SetTaskChecked(string markdown, int taskIndex, bool isChecked)
    {
        if (string.IsNullOrEmpty(markdown) || taskIndex < 0)
            return markdown;

        var task = Markdown.Parse(markdown, _pipeline)
            .Descendants<TaskList>()
            .ElementAtOrDefault(taskIndex);

        if (task is null || task.Checked == isChecked)
            return markdown;

        var markerStart = task.Span.Start;
        if (markerStart < 0 || markerStart + 2 >= markdown.Length ||
            markdown[markerStart] != '[' || markdown[markerStart + 2] != ']')
        {
            return markdown;
        }

        var replacement = isChecked ? 'x' : ' ';
        return markdown[..(markerStart + 1)] +
               replacement +
               markdown[(markerStart + 2)..];
    }

    private string ExpandWikiLinks(string markdown)
    {
        // The preview refreshes on every edit, so only notes that contain
        // wiki links pay for the extra parse that locates code.
        if (!WikiLinkPattern.IsMatch(markdown))
            return markdown;

        var codeSpans = Markdown.Parse(markdown, _pipeline)
            .Descendants()
            .Where(node => node is CodeBlock or CodeInline)
            .Select(node => node.Span)
            .ToList();

        return WikiLinkPattern.Replace(markdown, match =>
        {
            if (codeSpans.Any(span =>
                    match.Index >= span.Start && match.Index <= span.End))
            {
                return match.Value;
            }

            var label = match.Groups["label"].Value.Trim();
            var target = match.Groups["target"].Success
                ? match.Groups["target"].Value.Trim()
                : label.EndsWith(".md", StringComparison.OrdinalIgnoreCase)
                    ? label
                    : $"{label}.md";

            // Markdown link targets cannot contain raw spaces. The host decodes
            // the target before it looks up the note.
            return $"[{label}](@note/{target.Replace(" ", "%20")})";
        });
    }

    private static string AddTaskCheckboxMetadata(string html)
    {
        var taskIndex = 0;
        return TaskCheckboxHtmlPattern.Replace(html, match =>
        {
            var attributes = match.Groups["attributes"].Value;
            attributes = DisabledHtmlAttributePattern.Replace(attributes, string.Empty);
            attributes = attributes.TrimEnd();

            if (attributes.EndsWith('/'))
                attributes = attributes[..^1].TrimEnd();

            return $"<input{attributes} data-task-index=\"{taskIndex++}\" aria-label=\"Toggle task\">";
        });
    }

    public string WrapInPreviewTemplate(string html, string theme = "dark")
    {
        return html;
    }
}
