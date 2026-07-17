namespace MarkableNote.Core.Services;

public sealed class NoteConflictException : IOException
{
    public NoteConflictException(string message, string filePath)
        : base(message)
    {
        FilePath = filePath;
    }

    public string FilePath { get; }
}
