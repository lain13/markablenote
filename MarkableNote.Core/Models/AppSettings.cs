namespace MarkableNote.Core.Models;

public sealed class AppSettings
{
    public string VaultPath { get; set; } = string.Empty;

    public string Theme { get; set; } = "dark";

    public double FontSize { get; set; } = 14;

    public bool ShowMinimap { get; set; } = true;

    public bool ShowPreview { get; set; } = true;

    public double SidebarWidth { get; set; } = 220;

    public double NoteListWidth { get; set; } = 320;

    public double PreviewWidth { get; set; } = 480;

    public string LastOpenedNoteId { get; set; } = string.Empty;

    public List<string> RecentDataDirectories { get; set; } = new();

    public NoteSortMode NoteSortMode { get; set; } = NoteSortMode.ModifiedDescending;

    public bool AlwaysOnTop { get; set; }
}
