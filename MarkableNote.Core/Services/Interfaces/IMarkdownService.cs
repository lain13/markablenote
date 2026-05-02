namespace MarkableNote.Core.Services.Interfaces;

public interface IMarkdownService
{
    string ToHtml(string markdown);

    string WrapInPreviewTemplate(string html, string theme = "dark");
}
