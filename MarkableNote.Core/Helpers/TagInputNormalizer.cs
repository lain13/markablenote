namespace MarkableNote.Core.Helpers;

public static class TagInputNormalizer
{
    public static List<string> Normalize(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return [];

        var tags = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var entry in input.Split(','))
        {
            var tag = entry.Trim();

            if (tag.Length > 0 && seen.Add(tag))
                tags.Add(tag);
        }

        return tags;
    }
}
