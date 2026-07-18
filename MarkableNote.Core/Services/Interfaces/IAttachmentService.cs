namespace MarkableNote.Core.Services.Interfaces;

public interface IAttachmentService
{
    Task<string> SaveAsync(
        string attachmentsPath,
        string fileName,
        ReadOnlyMemory<byte> content,
        CancellationToken ct = default);
}
