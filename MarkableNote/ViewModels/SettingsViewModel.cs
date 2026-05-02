using CommunityToolkit.Mvvm.ComponentModel;

namespace MarkableNote.ViewModels;

public sealed partial class SettingsViewModel : ObservableObject
{
    [ObservableProperty] private string _vaultPath = string.Empty;
    [ObservableProperty] private string _theme = "dark";
    [ObservableProperty] private double _fontSize = 14;
}
