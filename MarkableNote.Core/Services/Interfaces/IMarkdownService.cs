namespace MarkableNote.Core.Services.Interfaces;

using MarkableNote.Core.Models;

public interface IMarkdownService
{
    string ToHtml(string markdown);

    string ToHtml(string markdown, MarkdownRenderContext? context);

    string SetTaskChecked(string markdown, int taskIndex, bool isChecked);

    string WrapInPreviewTemplate(string html, string theme = "dark");
}
