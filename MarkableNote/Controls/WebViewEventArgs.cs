namespace MarkableNote.Controls;

public sealed class AttachmentReceivedEventArgs(
    string fileName,
    string contentType,
    byte[] content) : EventArgs
{
    public string FileName { get; } = fileName;
    public string ContentType { get; } = contentType;
    public byte[] Content { get; } = content;
}

public sealed class ScrollRatioChangedEventArgs(double ratio) : EventArgs
{
    public double Ratio { get; } = Math.Clamp(ratio, 0, 1);
}

public sealed class LinkActivatedEventArgs(string target) : EventArgs
{
    public string Target { get; } = target;
}

public sealed class TaskToggledEventArgs(int index, bool isChecked) : EventArgs
{
    public int Index { get; } = index;
    public bool IsChecked { get; } = isChecked;
}
