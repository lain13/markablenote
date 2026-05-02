using CommunityToolkit.Mvvm.ComponentModel;
using MarkableNote.Core.Models;

namespace MarkableNote.ViewModels;

public sealed partial class EditorViewModel : ObservableObject
{
    [ObservableProperty] private Note? _currentNote;
    [ObservableProperty] private string _currentContent = string.Empty;
    [ObservableProperty] private string _previewHtml = string.Empty;
    [ObservableProperty] private bool _isPreviewVisible = true;
    [ObservableProperty] private bool _isDirty;
    [ObservableProperty] private int _cursorLine = 1;
    [ObservableProperty] private int _cursorColumn = 1;
}
