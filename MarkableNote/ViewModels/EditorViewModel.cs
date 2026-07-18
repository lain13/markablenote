using CommunityToolkit.Mvvm.ComponentModel;
using MarkableNote.Core.Models;
using MarkableNote.Core.Services.Interfaces;

namespace MarkableNote.ViewModels;

public sealed partial class EditorViewModel : ObservableObject
{
    private readonly IMarkdownService _markdownService;
    private bool _isLoadingContent;
    private string _lastPersistedContent = string.Empty;

    public EditorViewModel(IMarkdownService markdownService)
    {
        _markdownService = markdownService;
    }

    [ObservableProperty] private Note? _currentNote;
    [ObservableProperty] private string _currentContent = string.Empty;
    [ObservableProperty] private string _previewHtml = string.Empty;
    [ObservableProperty] private bool _isPreviewVisible = true;
    [ObservableProperty] private bool _isEditing;
    [ObservableProperty] private bool _isPreviewReady;
    [ObservableProperty] private bool _isDirty;
    [ObservableProperty] private int _cursorLine = 1;
    [ObservableProperty] private int _cursorColumn = 1;
    [ObservableProperty] private bool _isEditorReady;
    [ObservableProperty] private bool _isReadOnly;
    [ObservableProperty] private string _editorTheme = "vs-dark";
    [ObservableProperty] private string _previewTheme = "dark";
    [ObservableProperty] private string _statusMessage = string.Empty;
    [ObservableProperty] private bool _isAutosaveEnabled = true;
    [ObservableProperty] private bool _isAutosaving;
    [ObservableProperty] private DateTime? _lastSavedAt;
    [ObservableProperty] private bool _hasExternalConflict;

    public bool CanSaveCurrentNote =>
        CurrentNote is not null &&
        !string.IsNullOrWhiteSpace(CurrentNote.FilePath);

    public bool IsReading => !IsEditing;

    public bool HasCurrentNote => CurrentNote is not null;

    partial void OnCurrentNoteChanged(Note? value) =>
        OnPropertyChanged(nameof(HasCurrentNote));

    partial void OnIsEditingChanged(bool value) =>
        OnPropertyChanged(nameof(IsReading));

    partial void OnCurrentContentChanged(string value)
    {
        RefreshPreview(value);

        if (_isLoadingContent)
            return;

        if (CurrentNote is not null)
            CurrentNote.Body = value;

        IsDirty = true;
    }

    partial void OnEditorThemeChanged(string value)
    {
        PreviewTheme = value.Equals("vs", StringComparison.OrdinalIgnoreCase)
            ? "light"
            : "dark";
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
            _lastPersistedContent = content;
            RefreshPreview(content);
            CursorLine = 1;
            CursorColumn = 1;
            IsDirty = false;
            HasExternalConflict = false;
            StatusMessage = string.Empty;
        }
        finally
        {
            _isLoadingContent = false;
        }
    }

    public void MarkSaved()
    {
        _lastPersistedContent = CurrentContent;
        IsAutosaving = false;
        IsDirty = false;
        HasExternalConflict = false;
        LastSavedAt = DateTime.Now;
        StatusMessage = "Saved";
    }

    public void SetStatus(string message)
    {
        StatusMessage = message;
    }

    public void MarkAutosaving()
    {
        IsAutosaving = true;
        StatusMessage = "Autosaving...";
    }

    public void MarkAutosaved()
    {
        _lastPersistedContent = CurrentContent;
        IsAutosaving = false;
        IsDirty = false;
        HasExternalConflict = false;
        LastSavedAt = DateTime.Now;
        StatusMessage = "Autosaved";
    }

    public void MarkSaveFailed(string message)
    {
        IsAutosaving = false;
        StatusMessage = message;
    }

    public void MarkExternalConflict()
    {
        IsAutosaving = false;
        HasExternalConflict = true;
        StatusMessage = "External conflict: autosave blocked. Save to resolve.";
    }

    public void ClearExternalConflict()
    {
        HasExternalConflict = false;
    }

    public void DiscardChanges()
    {
        if (CurrentNote is not null)
            CurrentNote.Body = _lastPersistedContent;

        LoadContent(_lastPersistedContent);
        StatusMessage = "Changes discarded";
    }

    public void RefreshPreview()
    {
        RefreshPreview(CurrentContent);
    }

    private void RefreshPreview(string markdown)
    {
        PreviewHtml = _markdownService.ToHtml(markdown);
    }
}
