namespace MarkableNote.Core.Services.Interfaces;

public interface IRecycleBinService
{
    Task MoveFileToRecycleBinAsync(
        string absoluteFilePath,
        CancellationToken ct = default);
}
