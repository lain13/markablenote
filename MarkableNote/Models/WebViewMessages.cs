using System.Text.Json.Serialization;

namespace MarkableNote.Models;

internal class WebViewMessage
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = string.Empty;
}

internal sealed class EditorReadyMessage : WebViewMessage
{
}

internal sealed class PreviewReadyMessage : WebViewMessage
{
}

internal sealed class ContentChangedMessage : WebViewMessage
{
    [JsonPropertyName("content")]
    public string Content { get; set; } = string.Empty;
}

internal sealed class CursorMovedMessage : WebViewMessage
{
    [JsonPropertyName("line")]
    public int Line { get; set; }

    [JsonPropertyName("column")]
    public int Column { get; set; }
}
