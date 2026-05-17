using MarkableNote.Core.Models;

namespace MarkableNote.Core.Services.Interfaces;

public interface ISettingsService
{
    Task<AppSettings> LoadAsync(CancellationToken ct = default);

    Task SaveAsync(AppSettings settings, CancellationToken ct = default);

    string GetSettingsFilePath();
}
