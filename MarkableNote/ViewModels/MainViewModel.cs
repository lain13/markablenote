using CommunityToolkit.Mvvm.ComponentModel;

namespace MarkableNote.ViewModels;

public sealed partial class MainViewModel : ObservableObject
{
    [ObservableProperty] private string _title = "MarkableNote";
    [ObservableProperty] private bool _isLoading;
}
