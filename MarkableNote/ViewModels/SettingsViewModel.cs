using CommunityToolkit.Mvvm.ComponentModel;
using MarkableNote.Core.Models;

namespace MarkableNote.ViewModels;

public sealed partial class SettingsViewModel : ObservableObject
{
    [ObservableProperty] private string _vaultPath = string.Empty;
    [ObservableProperty] private string _theme = "dark";
    [ObservableProperty] private double _fontSize = 14;
    [ObservableProperty] private bool _showPreview = true;
    [ObservableProperty] private double _sidebarWidth = 220;
    [ObservableProperty] private double _noteListWidth = 320;
    [ObservableProperty] private double _previewWidth = 480;
    [ObservableProperty] private string _lastOpenedNoteId = string.Empty;

    public void LoadFrom(AppSettings settings)
    {
        VaultPath = settings.VaultPath;
        Theme = settings.Theme;
        FontSize = settings.FontSize;
        ShowPreview = settings.ShowPreview;
        SidebarWidth = settings.SidebarWidth;
        NoteListWidth = settings.NoteListWidth;
        PreviewWidth = settings.PreviewWidth;
        LastOpenedNoteId = settings.LastOpenedNoteId;
    }

    public AppSettings ToSettings()
    {
        return new AppSettings
        {
            VaultPath = VaultPath,
            Theme = Theme,
            FontSize = FontSize,
            ShowPreview = ShowPreview,
            SidebarWidth = SidebarWidth,
            NoteListWidth = NoteListWidth,
            PreviewWidth = PreviewWidth,
            LastOpenedNoteId = LastOpenedNoteId
        };
    }
}
