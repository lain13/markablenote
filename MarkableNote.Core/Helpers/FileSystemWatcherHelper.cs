namespace MarkableNote.Core.Helpers;

public static class FileSystemWatcherHelper
{
    public const string TrashFolderName = ".trash";

    public static bool IsInsideTrash(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return false;

        return path
            .Split(
                [Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar],
                StringSplitOptions.RemoveEmptyEntries)
            .Any(segment => segment.Equals(
                TrashFolderName,
                StringComparison.OrdinalIgnoreCase));
    }
}

public sealed class PathEventDebouncer
{
    private readonly TimeSpan _interval;
    private readonly Dictionary<string, DateTimeOffset> _lastEvents =
        new(StringComparer.OrdinalIgnoreCase);
    private readonly object _syncRoot = new();

    public PathEventDebouncer(TimeSpan interval)
    {
        if (interval < TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(interval));

        _interval = interval;
    }

    public bool ShouldProcess(string path, DateTimeOffset? now = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        var timestamp = now ?? DateTimeOffset.UtcNow;

        lock (_syncRoot)
        {
            if (_lastEvents.TryGetValue(path, out var previous) &&
                timestamp - previous < _interval)
            {
                return false;
            }

            _lastEvents[path] = timestamp;

            if (_lastEvents.Count > 1024)
            {
                var expiration = timestamp - _interval - _interval;
                foreach (var expiredPath in _lastEvents
                             .Where(pair => pair.Value < expiration)
                             .Select(pair => pair.Key)
                             .ToArray())
                {
                    _lastEvents.Remove(expiredPath);
                }
            }

            return true;
        }
    }
}
