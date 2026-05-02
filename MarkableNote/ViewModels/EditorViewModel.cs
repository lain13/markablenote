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
    [ObservableProperty] private bool _isEditorReady;
    [ObservableProperty] private bool _isReadOnly;
    [ObservableProperty] private string _editorTheme = "vs-dark";

    public void MarkEditorReady()
    {
        IsEditorReady = true;
    }

    public void UpdateContentFromEditor(string content)
    {
        CurrentContent = content;
        IsDirty = true;
    }

    public void UpdateCursorPosition(int line, int column)
    {
        CursorLine = line;
        CursorColumn = column;
    }

    public void LoadContent(string content)
    {
        CurrentContent = content;
        IsDirty = false;
    }
}
