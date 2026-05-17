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

    private IDisposable? _vaultWatcher;
    private CancellationTokenSource? _autosaveCts;
    private readonly HashSet<string> _internalSavePaths = new(StringComparer.OrdinalIgnoreCase);

    [ObservableProperty] private string _title = "MarkableNote";
    [ObservableProperty] private bool _isLoading;

    public MainViewModel(
        EditorViewModel editorViewModel,
        NoteListViewModel noteListViewModel,
        TagTreeViewModel tagTreeViewModel,
        SettingsViewModel settingsViewModel,
        CommandPaletteViewModel commandPaletteViewModel,
        INoteService noteService,
        ISettingsService settingsService)
    {
        Editor = editorViewModel;
        NoteList = noteListViewModel;
        TagTree = tagTreeViewModel;
        Settings = settingsViewModel;
        CommandPalette = commandPaletteViewModel;
        _noteService = noteService;
        _settingsService = settingsService;

        NoteList.PropertyChanged += OnNoteListPropertyChanged;
        TagTree.PropertyChanged += OnTagTreePropertyChanged;
        Settings.PropertyChanged += OnSettingsPropertyChanged;
        Editor.PropertyChanged += OnEditorPropertyChanged;

        ConfigureCommandPalette();
    }

    public EditorViewModel Editor { get; }

    public NoteListViewModel NoteList { get; }

    public TagTreeViewModel TagTree { get; }

    public SettingsViewModel Settings { get; }

    public CommandPaletteViewModel CommandPalette { get; }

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

        if (!Editor.CanSaveCurrentNote)
        {
            Editor.SetStatus("Sample note is not saved to disk");
            return;
        }

        await SaveCurrentNoteCoreAsync("Saved");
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

    [RelayCommand]
    public async Task DeleteCurrentNoteAsync()
    {
        if (Editor.CurrentNote is null)
        {
            Editor.SetStatus("No note selected");
            return;
        }

        if (!Editor.CanSaveCurrentNote)
        {
            Editor.SetStatus("Sample note cannot be deleted");
            return;
        }

        var title = Editor.CurrentNote.Title;

        var confirm = System.Windows.MessageBox.Show(
            $"Move '{title}' to trash?",
            "Delete Note",
            System.Windows.MessageBoxButton.YesNo,
            System.Windows.MessageBoxImage.Warning);

        if (confirm != System.Windows.MessageBoxResult.Yes)
            return;

        var noteToDelete = Editor.CurrentNote;

        _internalSavePaths.Add(noteToDelete.FilePath);

        try
        {
            await _noteService.DeleteNoteAsync(noteToDelete);

            NoteList.RemoveNote(noteToDelete);
            TagTree.LoadFromNotes(NoteList.AllNotes);
            Editor.LoadNote(NoteList.SelectedNote);

            Editor.SetStatus($"Moved to trash: {title}");
        }
        finally
        {
            _ = Task.Delay(1000).ContinueWith(_ =>
            {
                _internalSavePaths.Remove(noteToDelete.FilePath);
            });
        }
    }

    [RelayCommand]
    public async Task RenameCurrentNoteAsync()
    {
        if (Editor.CurrentNote is null)
        {
            Editor.SetStatus("No note selected");
            return;
        }

        if (!Editor.CanSaveCurrentNote)
        {
            Editor.SetStatus("Sample note cannot be renamed");
            return;
        }

        var dialog = new Views.Dialogs.RenameNoteDialog(Editor.CurrentNote.Title)
        {
            Owner = System.Windows.Application.Current.MainWindow
        };

        if (dialog.ShowDialog() != true)
            return;

        var newTitle = dialog.NewTitle.Trim();

        if (newTitle.Equals(Editor.CurrentNote.Title, StringComparison.Ordinal))
            return;

        var oldPath = Editor.CurrentNote.FilePath;
        _internalSavePaths.Add(oldPath);

        try
        {
            var renamed = await _noteService.RenameNoteAsync(Editor.CurrentNote, newTitle);

            _internalSavePaths.Add(renamed.FilePath);

            NoteList.UpsertNote(renamed);
            TagTree.LoadFromNotes(NoteList.AllNotes);
            Editor.LoadNote(renamed);

            Editor.SetStatus($"Renamed to: {newTitle}");
        }
        finally
        {
            _ = Task.Delay(1000).ContinueWith(_ =>
            {
                _internalSavePaths.Remove(oldPath);
                _internalSavePaths.Remove(Editor.CurrentNote?.FilePath ?? string.Empty);
            });
        }
    }

    [RelayCommand]
    public void OpenCommandPalette()
    {
        CommandPalette.Open();
    }

    [RelayCommand]
    public void ToggleReadOnly()
    {
        Editor.IsReadOnly = !Editor.IsReadOnly;
    }

    public async Task SaveSettingsAsync()
    {
        Settings.ShowPreview = Editor.IsPreviewVisible;
        Settings.Theme = Editor.EditorTheme == "vs" ? "light" : "dark";
        Settings.LastOpenedNoteId = Editor.CurrentNote?.FilePath ?? Settings.LastOpenedNoteId;

        await _settingsService.SaveAsync(Settings.ToSettings());
    }

    public void DisposePhase6Resources()
    {
        _autosaveCts?.Cancel();
        _autosaveCts?.Dispose();
        _vaultWatcher?.Dispose();
    }

    private async Task SaveCurrentNoteCoreAsync(string successMessage, bool isAutosave = false)
    {
        if (Editor.CurrentNote is null || !Editor.CanSaveCurrentNote)
            return;

        if (isAutosave)
            Editor.MarkAutosaving();

        Editor.CurrentNote.Body = Editor.CurrentContent;

        _internalSavePaths.Add(Editor.CurrentNote.FilePath);

        try
        {
            await _noteService.SaveNoteAsync(Editor.CurrentNote);

            if (isAutosave)
                Editor.MarkAutosaved();
            else
                Editor.MarkSaved();

            Editor.SetStatus(successMessage);

            Settings.LastOpenedNoteId = Editor.CurrentNote.FilePath;
            await SaveSettingsAsync();

            NoteList.Refresh();
            TagTree.LoadFromNotes(NoteList.AllNotes);
        }
        catch (Exception ex)
        {
            Editor.MarkSaveFailed($"Save failed: {ex.Message}");
        }
        finally
        {
            _ = Task.Delay(1000).ContinueWith(_ =>
            {
                _internalSavePaths.Remove(Editor.CurrentNote?.FilePath ?? string.Empty);
            });
        }
    }

    private void ScheduleAutosave()
    {
        if (!Editor.IsAutosaveEnabled)
            return;

        if (!Editor.IsDirty)
            return;

        if (!Editor.CanSaveCurrentNote)
            return;

        _autosaveCts?.Cancel();
        _autosaveCts?.Dispose();

        _autosaveCts = new CancellationTokenSource();
        var token = _autosaveCts.Token;

        _ = Task.Run(async () =>
        {
            try
            {
                await Task.Delay(1500, token);

                await System.Windows.Application.Current.Dispatcher.InvokeAsync(async () =>
                {
                    if (!token.IsCancellationRequested &&
                        Editor.IsDirty &&
                        Editor.CanSaveCurrentNote)
                    {
                        await SaveCurrentNoteCoreAsync("Autosaved", isAutosave: true);
                    }
                });
            }
            catch (TaskCanceledException)
            {
                // Expected when autosave is canceled by a new edit or note switch.
            }
        }, token);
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

            StartVaultWatcher(vaultPath);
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

    private void StartVaultWatcher(string vaultPath)
    {
        _vaultWatcher?.Dispose();

        if (string.IsNullOrWhiteSpace(vaultPath) || !Directory.Exists(vaultPath))
            return;

        _vaultWatcher = _noteService.WatchVault(
            vaultPath,
            onChanged: path => _ = HandleExternalChangedAsync(path),
            onDeleted: path => _ = HandleExternalDeletedAsync(path),
            onRenamed: (oldPath, newPath) => _ = HandleExternalRenamedAsync(oldPath, newPath));
    }

    private async Task HandleExternalChangedAsync(string path)
    {
        if (_internalSavePaths.Contains(path))
            return;

        await System.Windows.Application.Current.Dispatcher.InvokeAsync(async () =>
        {
            if (!File.Exists(path))
                return;

            var current = Editor.CurrentNote;

            if (current is not null &&
                current.FilePath.Equals(path, StringComparison.OrdinalIgnoreCase) &&
                Editor.IsDirty)
            {
                Editor.MarkExternalConflict();
                return;
            }

            try
            {
                var note = await _noteService.LoadNoteAsync(path);
                NoteList.UpsertNote(note);
                TagTree.LoadFromNotes(NoteList.AllNotes);

                if (current is not null &&
                    current.FilePath.Equals(path, StringComparison.OrdinalIgnoreCase))
                {
                    Editor.LoadNote(note);
                    Editor.SetStatus("Reloaded external change");
                }
                else
                {
                    Editor.SetStatus("External note updated");
                }
            }
            catch
            {
                // Ignore transient file locks.
            }
        });
    }

    private async Task HandleExternalDeletedAsync(string path)
    {
        if (_internalSavePaths.Contains(path))
            return;

        await System.Windows.Application.Current.Dispatcher.InvokeAsync(() =>
        {
            NoteList.RemoveNoteByPath(path);
            TagTree.LoadFromNotes(NoteList.AllNotes);

            if (Editor.CurrentNote is not null &&
                Editor.CurrentNote.FilePath.Equals(path, StringComparison.OrdinalIgnoreCase))
            {
                Editor.LoadNote(NoteList.SelectedNote);
            }

            Editor.SetStatus("External note removed");
        });
    }

    private async Task HandleExternalRenamedAsync(string oldPath, string newPath)
    {
        if (_internalSavePaths.Contains(oldPath) || _internalSavePaths.Contains(newPath))
            return;

        await System.Windows.Application.Current.Dispatcher.InvokeAsync(async () =>
        {
            NoteList.RemoveNoteByPath(oldPath);

            if (File.Exists(newPath))
            {
                try
                {
                    var note = await _noteService.LoadNoteAsync(newPath);
                    NoteList.UpsertNote(note);
                }
                catch
                {
                    // Ignore transient file locks.
                }
            }

            TagTree.LoadFromNotes(NoteList.AllNotes);
            Editor.SetStatus("External note renamed");
        });
    }

    private void OnNoteListPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(NoteListViewModel.SelectedNote))
        {
            _autosaveCts?.Cancel();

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

    private void OnEditorPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(EditorViewModel.IsDirty) ||
            e.PropertyName == nameof(EditorViewModel.CurrentContent))
        {
            ScheduleAutosave();
        }
    }

    private void ConfigureCommandPalette()
    {
        CommandPalette.SetCommands(
        [
            new CommandPaletteItemViewModel
            {
                Title = "Open Vault",
                Description = "Choose a folder containing Markdown notes",
                Command = ChooseVaultCommand
            },
            new CommandPaletteItemViewModel
            {
                Title = "Save Current Note",
                Description = "Manually save the selected note",
                Command = SaveCurrentNoteCommand
            },
            new CommandPaletteItemViewModel
            {
                Title = "Toggle Preview",
                Description = "Show or hide Markdown preview",
                Command = TogglePreviewCommand
            },
            new CommandPaletteItemViewModel
            {
                Title = "Rename Current Note",
                Description = "Rename the selected note",
                Command = RenameCurrentNoteCommand
            },
            new CommandPaletteItemViewModel
            {
                Title = "Delete Current Note",
                Description = "Move the selected note to trash",
                Command = DeleteCurrentNoteCommand
            },
            new CommandPaletteItemViewModel
            {
                Title = "Focus Search",
                Description = "Focus the note search box",
                Command = FocusSearchCommand
            },
            new CommandPaletteItemViewModel
            {
                Title = "Clear Search",
                Description = "Clear the search query",
                Command = ClearSearchCommand
            },
            new CommandPaletteItemViewModel
            {
                Title = "Toggle Read Only",
                Description = "Toggle editor read-only mode",
                Command = ToggleReadOnlyCommand
            }
        ]);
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
