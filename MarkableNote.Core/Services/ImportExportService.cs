using MarkableNote.Core.Models;
using MarkableNote.Core.Services.Interfaces;
using System.Net;
using System.Text;

namespace MarkableNote.Core.Services;

public sealed class ImportExportService : IImportExportService
{
    private static readonly UTF8Encoding Utf8WithoutBom = new(false);
    private readonly INoteService _noteService;
    private readonly IMarkdownService _markdownService;

    public ImportExportService(INoteService noteService, IMarkdownService markdownService)
    {
        _noteService = noteService;
        _markdownService = markdownService;
    }

    public async Task<IReadOnlyList<Note>> ImportMarkdownAsync(
        IEnumerable<string> sourcePaths,
        string notesPath,
        CancellationToken ct = default)
    {
        Directory.CreateDirectory(notesPath);
        var imported = new List<Note>();

        foreach (var sourcePath in sourcePaths.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            ct.ThrowIfCancellationRequested();
            if (!File.Exists(sourcePath) ||
                !Path.GetExtension(sourcePath).Equals(".md", StringComparison.OrdinalIgnoreCase))
                continue;

            var target = GetUniquePath(notesPath, Path.GetFileName(sourcePath));
            await using (var source = new FileStream(sourcePath, FileMode.Open, FileAccess.Read, FileShare.Read, 81920, true))
            await using (var destination = new FileStream(target, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, true))
                await source.CopyToAsync(destination, ct);

            imported.Add(await _noteService.LoadNoteAsync(target, ct));
        }

        return imported;
    }

    public async Task ExportAsync(
        Note note,
        string destinationPath,
        NoteExportFormat format,
        MarkdownRenderContext? context = null,
        CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(destinationPath);
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(destinationPath))!);

        if (format == NoteExportFormat.Markdown)
        {
            var content = File.Exists(note.FilePath)
                ? await File.ReadAllTextAsync(note.FilePath, ct)
                : note.RawContent;
            await File.WriteAllTextAsync(destinationPath, content, Utf8WithoutBom, ct);
            return;
        }

        var body = _markdownService.ToHtml(note.Body, context);
        var title = WebUtility.HtmlEncode(note.Title);
        var document = $$"""
            <!doctype html>
            <html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1">
            <title>{{title}}</title><style>
            body{max-width:900px;margin:48px auto;padding:0 28px;font:16px/1.65 system-ui,sans-serif;color:#24292f}
            img{max-width:100%}pre{overflow:auto;padding:16px;background:#f6f8fa;border-radius:6px}code{font-family:Consolas,monospace}
            blockquote{border-left:4px solid #d0d7de;margin-left:0;padding-left:16px;color:#57606a}table{border-collapse:collapse}td,th{border:1px solid #d0d7de;padding:6px 12px}
            </style></head><body><h1>{{title}}</h1>{{body}}</body></html>
            """;
        await File.WriteAllTextAsync(destinationPath, document, Utf8WithoutBom, ct);
    }

    private static string GetUniquePath(string directory, string fileName)
    {
        var stem = Path.GetFileNameWithoutExtension(fileName);
        var extension = Path.GetExtension(fileName);
        var candidate = Path.Combine(directory, fileName);
        for (var suffix = 2; File.Exists(candidate); suffix++)
            candidate = Path.Combine(directory, $"{stem} ({suffix}){extension}");
        return candidate;
    }
}
