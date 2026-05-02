namespace MarkableNote.Core.Models;

public sealed class AppSettings
{
    public string VaultPath { get; set; } = string.Empty;
    public string Theme { get; set; } = "dark";
    public double FontSize { get; set; } = 14;
    public bool ShowMinimap { get; set; } = true;
    public bool ShowPreview { get; set; } = true;
    public double SidebarWidth { get; set; } = 220;
    public double PreviewWidth { get; set; } = 400;
    public string LastOpenedNoteId { get; set; } = string.Empty;
}
