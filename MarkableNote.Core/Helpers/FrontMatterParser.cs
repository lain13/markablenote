using MarkableNote.Core.Models;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace MarkableNote.Core.Helpers;

public static class FrontMatterParser
{
    private static readonly IDeserializer _deserializer =
        new DeserializerBuilder()
            .WithNamingConvention(CamelCaseNamingConvention.Instance)
            .IgnoreUnmatchedProperties()
            .Build();

    private static readonly ISerializer _serializer =
        new SerializerBuilder()
            .WithNamingConvention(CamelCaseNamingConvention.Instance)
            .ConfigureDefaultValuesHandling(DefaultValuesHandling.OmitNull)
            .Build();

    private const string Delimiter = "---";
    private static readonly HashSet<string> KnownFields =
        new(StringComparer.OrdinalIgnoreCase)
        {
            "title",
            "tags",
            "created",
            "modified",
            "favorited",
            "pinned"
        };

    public static Note Parse(string rawContent, string filePath)
    {
        var note = new Note
        {
            FilePath = filePath,
            RawContent = rawContent,
            HasFileSnapshot = true
        };

        var lines = rawContent.ReplaceLineEndings("\n").Split('\n');

        if (lines.Length < 2 || lines[0].Trim() != Delimiter)
        {
            note.Title = Path.GetFileNameWithoutExtension(filePath);
            note.Body = rawContent;
            return note;
        }

        int closingIndex = -1;
        for (int i = 1; i < lines.Length; i++)
        {
            if (lines[i].Trim() == Delimiter)
            {
                closingIndex = i;
                break;
            }
        }

        if (closingIndex == -1)
        {
            note.Title = Path.GetFileNameWithoutExtension(filePath);
            note.Body = rawContent;
            note.HasMalformedFrontMatter = true;
            return note;
        }

        var yamlBlock = string.Join('\n', lines[1..closingIndex]);
        note.Body = string.Join('\n', lines[(closingIndex + 1)..]);

        // A single newline separates front matter from the body. Any further
        // leading blank lines are part of the note and must survive a save.
        if (note.Body.StartsWith('\n'))
            note.Body = note.Body[1..];

        try
        {
            var fm = _deserializer.Deserialize<FrontMatterDto>(yamlBlock)
                     ?? new FrontMatterDto();
            var allFields = _deserializer
                .Deserialize<Dictionary<string, object?>>(yamlBlock)
                ?? new Dictionary<string, object?>();

            note.Title = fm.Title ?? Path.GetFileNameWithoutExtension(filePath);
            note.Tags = fm.Tags ?? new List<string>();
            note.Created = fm.Created ?? DateTime.UtcNow;
            note.Modified = fm.Modified ?? DateTime.UtcNow;
            note.IsFavorited = fm.Favorited ?? false;
            note.IsPinned = fm.Pinned ?? false;

            foreach (var field in allFields)
            {
                if (!KnownFields.Contains(field.Key))
                    note.AdditionalFrontMatter[field.Key] = field.Value;
            }
        }
        catch
        {
            note.Title = Path.GetFileNameWithoutExtension(filePath);
            note.Body = rawContent;
            note.AdditionalFrontMatter.Clear();
            note.HasMalformedFrontMatter = true;
        }

        return note;
    }

    public static string Serialize(Note note)
    {
        if (note.HasMalformedFrontMatter)
        {
            throw new InvalidDataException(
                "Cannot save the note because its YAML front matter is malformed.");
        }

        note.Modified = DateTime.UtcNow;

        var fields = new Dictionary<string, object?>
        {
            ["title"] = note.Title,
            ["created"] = note.Created,
            ["modified"] = note.Modified
        };

        if (note.Tags.Count > 0)
            fields["tags"] = note.Tags;

        if (note.IsFavorited)
            fields["favorited"] = true;

        if (note.IsPinned)
            fields["pinned"] = true;

        foreach (var field in note.AdditionalFrontMatter)
        {
            if (!KnownFields.Contains(field.Key))
                fields[field.Key] = field.Value;
        }

        var yaml = _serializer.Serialize(fields).TrimEnd();
        return $"{Delimiter}\n{yaml}\n{Delimiter}\n\n{note.Body}";
    }

    private sealed class FrontMatterDto
    {
        public string? Title { get; set; }
        public List<string>? Tags { get; set; }
        public DateTime? Created { get; set; }
        public DateTime? Modified { get; set; }
        public bool? Favorited { get; set; }
        public bool? Pinned { get; set; }
    }
}
