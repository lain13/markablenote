using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MarkableNote.Core.Models;
using MarkableNote.Core.Services.Interfaces;
using System.ComponentModel;
using System.IO;

namespace MarkableNote.ViewModels;

public sealed partial class MainViewModel : ObservableObject
{
    private readonly INoteService _noteService;
    private readonly ISettingsService _settingsService;

    [ObservableProperty] private string _title = "MarkableNote";
    [ObservableProperty] private bool _isLoading;

    public MainViewModel(
        EditorViewModel editorViewModel,
        NoteListViewModel noteListViewModel,
        TagTreeViewModel tagTreeViewModel,
        SettingsViewModel settingsViewModel,
        INoteService noteService,
        ISettingsService settingsService)
    {
        Editor = editorViewModel;
        NoteList = noteListViewModel;
        TagTree = tagTreeViewModel;
        Settings = settingsViewModel;
        _noteService = noteService;
        _settingsService = settingsService;

        NoteList.PropertyChanged += OnNoteListPropertyChanged;
        TagTree.PropertyChanged += OnTagTreePropertyChanged;
        Settings.PropertyChanged += OnSettingsPropertyChanged;
    }

    public EditorViewModel Editor { get; }

    public NoteListViewModel NoteList { get; }

    public TagTreeViewModel TagTree { get; }

    public SettingsViewModel Settings { get; }

    [RelayCommand]
    public async Task InitializeAsync()
    {
        IsLoading = true;

        try
        {
            var settings = await _settingsService.LoadAsync();
            Settings.LoadFrom(settings);

            Editor.IsPreviewVisible = Settings.ShowPreview;
            Editor.EditorTheme = Settings.Theme == "light" ? "vs" : "vs-dark";

            if (!string.IsNullOrWhiteSpace(Settings.VaultPath) &&
                Directory.Exists(Settings.VaultPath))
            {
                await LoadVaultAsync(Settings.VaultPath, Settings.LastOpenedNoteId);
            }
            else
            {
                LoadPhase5SampleData();
            }
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    public async Task ChooseVaultAsync()
    {
        using var dialog = new System.Windows.Forms.FolderBrowserDialog
        {
            Description = "Choose MarkableNote vault folder",
            UseDescriptionForTitle = true,
            ShowNewFolderButton = true,
            SelectedPath = Directory.Exists(Settings.VaultPath)
                ? Settings.VaultPath
                : Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
        };

        var result = dialog.ShowDialog();

        if (result != System.Windows.Forms.DialogResult.OK ||
            string.IsNullOrWhiteSpace(dialog.SelectedPath))
        {
            return;
        }

        Settings.VaultPath = dialog.SelectedPath;
        await LoadVaultAsync(Settings.VaultPath, null);
        await SaveSettingsAsync();
    }

    [RelayCommand]
    public async Task SaveCurrentNoteAsync()
    {
        if (Editor.CurrentNote is null)
        {
            Editor.SetStatus("No note selected");
            return;
        }

        if (string.IsNullOrWhiteSpace(Editor.CurrentNote.FilePath) ||
            Editor.CurrentNote.FilePath.StartsWith("Samples", StringComparison.OrdinalIgnoreCase))
        {
            Editor.SetStatus("Sample note is not saved to disk");
            return;
        }

        Editor.CurrentNote.Body = Editor.CurrentContent;

        await _noteService.SaveNoteAsync(Editor.CurrentNote);
        Editor.MarkSaved();

        Settings.LastOpenedNoteId = Editor.CurrentNote.FilePath;
        await SaveSettingsAsync();
    }

    [RelayCommand]
    public void TogglePreview()
    {
        Editor.IsPreviewVisible = !Editor.IsPreviewVisible;
        Settings.ShowPreview = Editor.IsPreviewVisible;
    }

    [RelayCommand]
    public void FocusSearch()
    {
        // Handled in MainWindow code-behind because focus is a view concern.
    }

    [RelayCommand]
    public void ClearSearch()
    {
        NoteList.ClearSearch();
    }

    public async Task SaveSettingsAsync()
    {
        Settings.ShowPreview = Editor.IsPreviewVisible;
        Settings.Theme = Editor.EditorTheme == "vs" ? "light" : "dark";
        Settings.LastOpenedNoteId = Editor.CurrentNote?.FilePath ?? Settings.LastOpenedNoteId;

        await _settingsService.SaveAsync(Settings.ToSettings());
    }

    private async Task LoadVaultAsync(string vaultPath, string? preferredFilePath)
    {
        IsLoading = true;

        try
        {
            var notes = await _noteService.LoadAllNotesAsync(vaultPath);
            NoteList.LoadNotes(notes, preferredFilePath);
            TagTree.LoadFromNotes(NoteList.AllNotes);
            Editor.SetStatus($"Loaded {notes.Count} notes");
        }
        catch (Exception ex)
        {
            Editor.SetStatus($"Failed to load vault: {ex.Message}");
            LoadPhase5SampleData();
        }
        finally
        {
            IsLoading = false;
        }
    }

    private void OnNoteListPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(NoteListViewModel.SelectedNote))
        {
            Editor.LoadNote(NoteList.SelectedNote);

            if (NoteList.SelectedNote is not null)
                Settings.LastOpenedNoteId = NoteList.SelectedNote.FilePath;
        }
    }

    private void OnTagTreePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(TagTreeViewModel.SelectedTag))
            NoteList.ApplyTagFilter(TagTree.SelectedTag);
    }

    private void OnSettingsPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SettingsViewModel.ShowPreview))
            Editor.IsPreviewVisible = Settings.ShowPreview;
    }

    private void LoadPhase5SampleData()
    {
        var now = DateTime.UtcNow;

        var notes = new List<Note>
        {
            new()
            {
                FilePath = Path.Combine("Samples", "welcome.md"),
                Title = "Welcome to MarkableNote",
                Tags = ["GettingStarted", "Planning/Phase5"],
                Created = now.AddDays(-3),
                Modified = now.AddDays(-1),
                IsFavorited = true,
                Body = """
                    # Welcome to MarkableNote

                    Phase 5 adds:

                    - Search
                    - Keyboard shortcuts
                    - Dark theme polish
                    - Settings persistence
                    - Vault loading
                    - Manual save

                    Excluded until Phase 6:

                    - Delete
                    - Autosave
                    - Rename
                    - File watcher
                    - Command palette
                    """
            },
            new()
            {
                FilePath = Path.Combine("Samples", "search.md"),
                Title = "Search Behavior",
                Tags = ["Feature/Search", "Planning/Phase5"],
                Created = now.AddDays(-2),
                Modified = now.AddHours(-12),
                Body = """
                    # Search Behavior

                    Search should match:

                    - Title
                    - Body
                    - Tags
                    - File name

                    Search combines with selected tag filtering.
                    """
            },
            new()
            {
                FilePath = Path.Combine("Samples", "shortcuts.md"),
                Title = "Keyboard Shortcuts",
                Tags = ["Feature/Shortcuts"],
                Created = now.AddDays(-1),
                Modified = now,
                Body = """
                    # Keyboard Shortcuts

                    - Ctrl+F: focus search
                    - Ctrl+S: manual save
                    - Ctrl+O: choose vault
                    - Ctrl+P: toggle preview
                    - Esc: clear search
                    """
            },
            new()
            {
                FilePath = Path.Combine("Samples", "settings.md"),
                Title = "Settings Persistence",
                Tags = ["Feature/Settings"],
                Created = now.AddHours(-20),
                Modified = now.AddHours(-2),
                Body = """
                    # Settings Persistence

                    Settings are saved under AppData.

                    Persisted values:

                    - Vault path
                    - Theme
                    - Preview visibility
                    - Panel widths
                    - Last opened note
                    """
            }
        };

        NoteList.LoadNotes(notes);
        TagTree.LoadFromNotes(NoteList.AllNotes);
        Editor.SetStatus("Using sample notes");
    }
}
