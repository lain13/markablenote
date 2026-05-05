using CommunityToolkit.Mvvm.ComponentModel;
using MarkableNote.Core.Models;

namespace MarkableNote.ViewModels;

public sealed partial class EditorViewModel : ObservableObject
{
    private bool _isLoadingContent;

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

    partial void OnCurrentContentChanged(string value)
    {
        if (_isLoadingContent)
            return;

        if (CurrentNote is not null)
            CurrentNote.Body = value;

        IsDirty = true;
    }

    public void LoadNote(Note? note)
    {
        CurrentNote = note;
        LoadContent(note?.Body ?? string.Empty);
    }

    public void LoadContent(string content)
    {
        _isLoadingContent = true;

        try
        {
            CurrentContent = content;
            CursorLine = 1;
            CursorColumn = 1;
            IsDirty = false;
        }
        finally
        {
            _isLoadingContent = false;
        }
    }
}
