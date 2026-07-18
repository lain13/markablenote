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

internal sealed class AttachmentReceivedMessage : WebViewMessage
{
    [JsonPropertyName("fileName")]
    public string FileName { get; set; } = string.Empty;

    [JsonPropertyName("contentType")]
    public string ContentType { get; set; } = "application/octet-stream";

    [JsonPropertyName("data")]
    public string Data { get; set; } = string.Empty;
}

internal sealed class ScrollRatioMessage : WebViewMessage
{
    [JsonPropertyName("ratio")]
    public double Ratio { get; set; }
}

internal sealed class LinkActivatedMessage : WebViewMessage
{
    [JsonPropertyName("target")]
    public string Target { get; set; } = string.Empty;
}

internal sealed class TaskToggledMessage : WebViewMessage
{
    [JsonPropertyName("index")]
    public int Index { get; set; }

    [JsonPropertyName("isChecked")]
    public bool IsChecked { get; set; }
}

internal sealed class CopyRequestedMessage : WebViewMessage
{
    [JsonPropertyName("text")]
    public string Text { get; set; } = string.Empty;
}
