using MarkableNote.Core.Models;

namespace MarkableNote.Core.Services.Interfaces;

public interface IWorkspaceService
{
    Task<WorkspaceDescriptor> OpenAsync(
        string rootPath,
        bool createIfMissing = true,
        CancellationToken ct = default);
}
