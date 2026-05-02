using MarkableNote.Core.Models;
using MarkableNote.Core.Services.Interfaces;

namespace MarkableNote.Core.Services;

public sealed class TagService : ITagService
{
    public IReadOnlyList<Tag> BuildTagTree(IEnumerable<Note> notes)
    {
        var tagMap = new Dictionary<string, Tag>(StringComparer.OrdinalIgnoreCase);

        foreach (var note in notes)
        {
            foreach (var tagPath in note.Tags.Where(t => !string.IsNullOrWhiteSpace(t)))
            {
                var parts = tagPath.Split('/', StringSplitOptions.RemoveEmptyEntries);
                var currentPath = string.Empty;

                for (var i = 0; i < parts.Length; i++)
                {
                    currentPath = i == 0 ? parts[i] : $"{currentPath}/{parts[i]}";

                    if (!tagMap.ContainsKey(currentPath))
                    {
                        tagMap[currentPath] = new Tag { FullPath = currentPath };
                    }
                }

                if (tagMap.TryGetValue(tagPath, out var leaf))
                    leaf.NoteCount++;
            }
        }

        foreach (var tag in tagMap.Values)
        {
            if (tag.ParentPath is not null &&
                tagMap.TryGetValue(tag.ParentPath, out var parent) &&
                !parent.Children.Any(c => c.FullPath.Equals(tag.FullPath, StringComparison.OrdinalIgnoreCase)))
            {
                parent.Children.Add(tag);
            }
        }

        foreach (var tag in tagMap.Values)
        {
            tag.Children = tag.Children
                .OrderBy(t => t.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        return tagMap.Values
            .Where(t => t.ParentPath is null)
            .OrderBy(t => t.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public IReadOnlyList<Note> GetNotesByTag(IEnumerable<Note> notes, string tagPath)
    {
        if (string.IsNullOrWhiteSpace(tagPath))
            return Array.Empty<Note>();

        return notes
            .Where(note => note.Tags.Any(tag =>
                tag.Equals(tagPath, StringComparison.OrdinalIgnoreCase) ||
                tag.StartsWith(tagPath + "/", StringComparison.OrdinalIgnoreCase)))
            .ToList();
    }

    public async Task RenameTagAsync(IEnumerable<Note> notes, string oldTag, string newTag,
        INoteService noteService, CancellationToken ct = default)
    {
        foreach (var note in notes)
        {
            var changed = false;

            for (var i = 0; i < note.Tags.Count; i++)
            {
                var tag = note.Tags[i];

                if (tag.Equals(oldTag, StringComparison.OrdinalIgnoreCase))
                {
                    note.Tags[i] = newTag;
                    changed = true;
                }
                else if (tag.StartsWith(oldTag + "/", StringComparison.OrdinalIgnoreCase))
                {
                    note.Tags[i] = newTag + tag[oldTag.Length..];
                    changed = true;
                }
            }

            if (changed)
                await noteService.SaveNoteAsync(note, ct);
        }
    }
}
