using MarkableNote.Core.Services.Interfaces;

namespace MarkableNote.Tests.Helpers;

internal sealed class FakeRecycleBinService : IRecycleBinService
{
    public List<string> RecycledPaths { get; } = new();

    public bool DeleteFileOnSuccess { get; set; } = true;

    public Func<string, CancellationToken, Task>? Handler { get; set; }

    public Task MoveFileToRecycleBinAsync(
        string absoluteFilePath,
        CancellationToken ct = default)
    {
        RecycledPaths.Add(absoluteFilePath);

        if (Handler is not null)
            return Handler(absoluteFilePath, ct);

        ct.ThrowIfCancellationRequested();

        if (DeleteFileOnSuccess)
            File.Delete(absoluteFilePath);

        return Task.CompletedTask;
    }
}
