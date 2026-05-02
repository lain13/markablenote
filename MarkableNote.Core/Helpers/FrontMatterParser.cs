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

    public static Note Parse(string rawContent, string filePath)
    {
        var note = new Note { FilePath = filePath, RawContent = rawContent };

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
            return note;
        }

        var yamlBlock = string.Join('\n', lines[1..closingIndex]);
        note.Body = string.Join('\n', lines[(closingIndex + 1)..]).TrimStart('\n');

        try
        {
            var fm = _deserializer.Deserialize<FrontMatterDto>(yamlBlock)
                     ?? new FrontMatterDto();

            note.Title = fm.Title ?? Path.GetFileNameWithoutExtension(filePath);
            note.Tags = fm.Tags ?? new List<string>();
            note.Created = fm.Created ?? DateTime.UtcNow;
            note.Modified = fm.Modified ?? DateTime.UtcNow;
            note.IsFavorited = fm.Favorited ?? false;
            note.IsPinned = fm.Pinned ?? false;
        }
        catch
        {
            note.Title = Path.GetFileNameWithoutExtension(filePath);
            note.Body = rawContent;
        }

        return note;
    }

    public static string Serialize(Note note)
    {
        note.Modified = DateTime.UtcNow;

        var dto = new FrontMatterDto
        {
            Title = note.Title,
            Tags = note.Tags.Count > 0 ? note.Tags : null,
            Created = note.Created,
            Modified = note.Modified,
            Favorited = note.IsFavorited ? true : null,
            Pinned = note.IsPinned ? true : null,
        };

        var yaml = _serializer.Serialize(dto).TrimEnd();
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
