using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MarkableNote.Core.Helpers;
using MarkableNote.Core.Models;
using MarkableNote.Core.Services;
using MarkableNote.Core.Services.Interfaces;
using MarkableNote.Services;
using System.Collections.Concurrent;
using System.ComponentModel;
using System.IO;

namespace MarkableNote.ViewModels;

public sealed partial class MainViewModel : ObservableObject
{
    private readonly INoteService _noteService;
    private readonly ISettingsService _settingsService;
    private readonly IWorkspaceService _workspaceService;
    private readonly IAttachmentService _attachmentService;
    private readonly IImportExportService _importExportService;
    private readonly IUserPromptService _userPromptService;

    private WorkspaceDescriptor? _workspace;
    private IDisposable? _workspaceWatcher;
    private CancellationTokenSource? _autosaveCts;
    private readonly ConcurrentDictionary<string, DateTimeOffset> _internalSavePaths =
        new(StringComparer.OrdinalIgnoreCase);
    private readonly SemaphoreSlim _navigationGate = new(1, 1);
    private bool _isApplyingSelectedNote;

    [ObservableProperty] private string _title = "MarkableNote";
    [ObservableProperty] private bool _isLoading;
    [ObservableProperty] private bool _hasOpenWorkspace;
    [ObservableProperty] private bool _isNavigationPaneVisible = true;
    [ObservableProperty] private bool _isNoteListPaneVisible = true;
    [ObservableProperty] private bool _isZenMode;
    [ObservableProperty] private int _selectedNoteCount;

    private IReadOnlyList<Note> _selectedNotes = [];

    public bool IsWelcomeVisible => !HasOpenWorkspace && !IsLoading;

    public string WorkspaceLayoutLabel => _workspace?.Layout switch
    {
        WorkspaceLayout.Notable => "Notable data directory",
        WorkspaceLayout.Legacy => "Legacy folder",
        _ => "No data directory"
    };

    public string ThemeActionLabel =>
        Settings.Theme.Equals("light", StringComparison.OrdinalIgnoreCase)
            ? "Use Dark Theme"
            : "Use Light Theme";

    public MainViewModel(
        EditorViewModel editorViewModel,
        NoteListViewModel noteListViewModel,
        TagTreeViewModel tagTreeViewModel,
        SettingsViewModel settingsViewModel,
        CommandPaletteViewModel commandPaletteViewModel,
        INoteService noteService,
        ISettingsService settingsService,
        IUserPromptService userPromptService,
        IWorkspaceService? workspaceService = null,
        IAttachmentService? attachmentService = null,
        IImportExportService? importExportService = null)
    {
        Editor = editorViewModel;
        NoteList = noteListViewModel;
        TagTree = tagTreeViewModel;
        Settings = settingsViewModel;
        CommandPalette = commandPaletteViewModel;
        QuickOpen = new QuickOpenViewModel(new SearchService());
        _noteService = noteService;
        _settingsService = settingsService;
        _workspaceService = workspaceService ?? new WorkspaceService();
        _attachmentService = attachmentService ?? new AttachmentService();
        _importExportService = importExportService ?? new ImportExportService(noteService, new MarkdownService());
        _userPromptService = userPromptService;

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

    public QuickOpenViewModel QuickOpen { get; }

    public bool HasMultipleSelectedNotes => SelectedNoteCount > 1;

    public string FavoriteActionLabel =>
        Editor.CurrentNote?.IsFavorited == true ? "★ Fav" : "☆ Fav";

    public string PinActionLabel =>
        Editor.CurrentNote?.IsPinned == true ? "Unpin" : "Pin";

    [RelayCommand]
    public async Task InitializeAsync()
    {
        IsLoading = true;

        try
        {
            var settings = await _settingsService.LoadAsync();
            Settings.LoadFrom(settings);

            NoteList.SortMode = Settings.NoteSortMode;

            Editor.IsPreviewVisible = Settings.ShowPreview;
            Editor.EditorTheme = Settings.Theme == "light" ? "vs" : "vs-dark";

            if (!string.IsNullOrWhiteSpace(Settings.VaultPath) &&
                Directory.Exists(Settings.VaultPath))
            {
                await LoadWorkspaceAsync(Settings.VaultPath, Settings.LastOpenedNoteId);
            }
            else
            {
                ClearWorkspace("Choose a data directory to get started");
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
            Description = "Choose a Notable data directory",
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
        await LoadWorkspaceAsync(Settings.VaultPath, null);
        await SaveSettingsAsync();
    }

    [RelayCommand]
    public async Task OpenRecentDataDirectoryAsync(string? path)
    {
        if (string.IsNullOrWhiteSpace(path) || !Directory.Exists(path))
        {
            Editor.SetStatus("Recent data directory is no longer available");
            return;
        }
        await LoadWorkspaceAsync(path, null);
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
            Editor.SetStatus("The current note cannot be saved");
            return;
        }

        await SaveCurrentNoteWithConflictResolutionAsync("Saved");
    }

    public async Task SetTaskCheckedAsync(int taskIndex, bool isChecked)
    {
        if (Editor.CurrentNote is null || !Editor.CanSaveCurrentNote)
        {
            Editor.SetStatus("No writable note selected");
            Editor.RefreshPreview();
            return;
        }

        if (Editor.IsReadOnly)
        {
            Editor.SetStatus("Read-only mode: task was not changed");
            Editor.RefreshPreview();
            return;
        }

        if (Editor.HasExternalConflict)
        {
            Editor.SetStatus("External conflict: resolve it before changing tasks");
            Editor.RefreshPreview();
            return;
        }

        if (!Editor.TrySetTaskChecked(taskIndex, isChecked))
        {
            Editor.SetStatus("Task is no longer available");
            Editor.RefreshPreview();
            return;
        }

        await SaveCurrentNoteWithConflictResolutionAsync(
            isChecked ? "Task completed" : "Task reopened");
    }

    [RelayCommand]
    public async Task ToggleFavoriteAsync()
    {
        var note = GetCurrentRealNote("favorited or unfavorited");
        if (note is null)
            return;

        var oldValue = note.IsFavorited;
        var newValue = !oldValue;

        await PersistCurrentMetadataChangeAsync(
            note,
            apply: n => n.IsFavorited = newValue,
            rollback: n => n.IsFavorited = oldValue,
            successMessage: newValue ? "Added to favorites" : "Removed from favorites");
    }

    [RelayCommand]
    public async Task TogglePinAsync()
    {
        var note = GetCurrentRealNote("pinned or unpinned");
        if (note is null)
            return;

        var oldValue = note.IsPinned;
        var newValue = !oldValue;

        await PersistCurrentMetadataChangeAsync(
            note,
            apply: n => n.IsPinned = newValue,
            rollback: n => n.IsPinned = oldValue,
            successMessage: newValue ? "Pinned note" : "Unpinned note");
    }

    [RelayCommand]
    public async Task EditTagsAsync()
    {
        var note = GetCurrentRealNote("edited");
        if (note is null)
            return;

        if (!_userPromptService.TryEditTags(note, out var tagsText))
        {
            Editor.SetStatus("Tag edit canceled; file was not changed");
            return;
        }

        var oldTags = note.Tags.ToList();
        var newTags = TagInputNormalizer.Normalize(tagsText);

        if (oldTags.SequenceEqual(newTags, StringComparer.Ordinal))
        {
            Editor.SetStatus("Tags unchanged");
            return;
        }

        await PersistCurrentMetadataChangeAsync(
            note,
            apply: n => n.Tags = newTags,
            rollback: n => n.Tags = oldTags,
            successMessage: "Updated tags");
    }

    [RelayCommand]
    public async Task DuplicateNoteAsync()
    {
        var source = GetCurrentRealNote("duplicated");
        if (source is null)
            return;

        if (Editor.IsDirty)
        {
            var choice = _userPromptService.ConfirmDirtyNoteDuplication(
                source,
                Editor.CanSaveCurrentNote);

            if (!await ResolveDirtyCurrentNoteAsync(
                    source,
                    choice,
                    "Duplicate canceled; no copy was created"))
                return;

            source = Editor.CurrentNote!;
        }
        else if (Editor.HasExternalConflict)
        {
            var conflictResult = await SaveCurrentNoteWithConflictResolutionAsync("Saved");
            if (conflictResult is not SaveResolutionResult.Saved and
                not SaveResolutionResult.Reloaded)
            {
                return;
            }

            source = Editor.CurrentNote!;
        }

        Note? duplicate = null;

        try
        {
            duplicate = await _noteService.DuplicateNoteAsync(source);
            TrackInternalFileOperation(duplicate.FilePath);

            _isApplyingSelectedNote = true;
            try
            {
                NoteList.UpsertNote(duplicate);
                TagTree.LoadFromNotes(NoteList.AllNotes);

                if (!NoteList.Notes.Any(n =>
                        n.FilePath.Equals(
                            duplicate.FilePath,
                            StringComparison.OrdinalIgnoreCase)))
                {
                    TagTree.SelectAllNotes();
                    NoteList.ClearSearch();
                }
            }
            finally
            {
                _isApplyingSelectedNote = false;
            }

            if (await TryNavigateToNoteAsync(duplicate))
                Editor.SetStatus($"Duplicated: {duplicate.Title}");
        }
        catch (NoteConflictException)
        {
            Editor.MarkExternalConflict();
            Editor.SetStatus("Duplicate blocked because the source changed externally");
        }
        catch (Exception ex)
        {
            Editor.SetStatus($"Failed to duplicate note: {ex.Message}");
        }
        finally
        {
            if (duplicate is not null)
                ScheduleInternalFileOperationExpiry(duplicate.FilePath);
        }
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

        var noteToDelete = Editor.CurrentNote;

        if (!_userPromptService.ConfirmMoveToRecycleBin(noteToDelete))
        {
            Editor.SetStatus("Delete canceled; note was not moved");
            return;
        }

        _autosaveCts?.Cancel();

        if (Editor.IsDirty)
        {
            var choice = _userPromptService.ConfirmDirtyNoteDeletion(
                noteToDelete,
                Editor.CanSaveCurrentNote);

            if (choice == DirtyNoteNavigationChoice.Discard)
            {
                if (Editor.HasExternalConflict)
                {
                    Editor.SetStatus("Delete blocked because the note changed externally");
                    return;
                }
            }
            else if (!await ResolveDirtyCurrentNoteAsync(
                         noteToDelete,
                         choice,
                         "Delete canceled; unsaved changes kept"))
            {
                return;
            }

            if (Editor.CurrentNote is null)
                return;

            noteToDelete = Editor.CurrentNote;
        }

        if (Editor.HasExternalConflict)
        {
            Editor.SetStatus("Delete blocked because the note changed externally");
            return;
        }

        var title = noteToDelete.Title;
        var currentIndex = NoteList.Notes.IndexOf(noteToDelete);
        Note? nextSelection = null;

        if (currentIndex >= 0)
        {
            nextSelection = currentIndex + 1 < NoteList.Notes.Count
                ? NoteList.Notes[currentIndex + 1]
                : currentIndex > 0
                    ? NoteList.Notes[currentIndex - 1]
                    : null;
        }

        TrackInternalFileOperation(noteToDelete.FilePath);

        try
        {
            await _noteService.DeleteNoteAsync(noteToDelete);
        }
        catch (NoteConflictException)
        {
            Editor.MarkExternalConflict();
            Editor.SetStatus("Delete blocked because the note changed externally");
            return;
        }
        catch (Exception ex)
        {
            Editor.SetStatus(
                $"Could not move note to Windows Recycle Bin: {ex.Message}");
            return;
        }
        finally
        {
            ScheduleInternalFileOperationExpiry(noteToDelete.FilePath);
        }

        _isApplyingSelectedNote = true;
        try
        {
            NoteList.RemoveNote(noteToDelete, nextSelection?.FilePath);
        }
        finally
        {
            _isApplyingSelectedNote = false;
        }

        TagTree.LoadFromNotes(NoteList.AllNotes);
        Editor.LoadNote(NoteList.SelectedNote);
        Editor.SetStatus($"Moved to Windows Recycle Bin: {title}");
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
        TrackInternalFileOperation(oldPath);

        try
        {
            var renamed = await _noteService.RenameNoteAsync(Editor.CurrentNote, newTitle);

            TrackInternalFileOperation(renamed.FilePath);

            NoteList.UpsertNote(renamed, selectNote: true);
            TagTree.LoadFromNotes(NoteList.AllNotes);
            Editor.LoadNote(renamed);

            Editor.SetStatus($"Renamed to: {newTitle}");
        }
        finally
        {
            ScheduleInternalFileOperationExpiry(oldPath);

            if (Editor.CurrentNote is not null)
                ScheduleInternalFileOperationExpiry(Editor.CurrentNote.FilePath);
        }
    }

    [RelayCommand]
    public void OpenCommandPalette()
    {
        CommandPalette.Open();
    }

    [RelayCommand]
    public void OpenQuickOpen() => QuickOpen.Open(NoteList.AllNotes);

    public async Task AcceptQuickOpenAsync()
    {
        var note = QuickOpen.Accept();
        if (note is not null)
            await TryNavigateToNoteAsync(note);
    }

    public void SetSelectedNotes(IEnumerable<Note> notes)
    {
        _selectedNotes = notes.Distinct().ToList();
        SelectedNoteCount = _selectedNotes.Count;
    }

    partial void OnSelectedNoteCountChanged(int value) =>
        OnPropertyChanged(nameof(HasMultipleSelectedNotes));

    [RelayCommand]
    public async Task BulkToggleFavoriteAsync() =>
        await PersistBulkMetadataAsync(
            note => note.IsFavorited,
            (note, value) => note.IsFavorited = value,
            "favorites");

    [RelayCommand]
    public async Task BulkTogglePinAsync() =>
        await PersistBulkMetadataAsync(
            note => note.IsPinned,
            (note, value) => note.IsPinned = value,
            "pins");

    [RelayCommand]
    public async Task BulkEditTagsAsync()
    {
        if (_selectedNotes.Count < 2 ||
            !_userPromptService.TryEditTags(_selectedNotes[0], out var tagsText))
            return;

        var tags = TagInputNormalizer.Normalize(tagsText);
        foreach (var note in _selectedNotes)
        {
            note.Tags = tags.ToList();
            TrackInternalFileOperation(note.FilePath);
            await _noteService.SaveNoteAsync(note);
            ScheduleInternalFileOperationExpiry(note.FilePath);
        }
        RefreshOrganizationViews(Editor.CurrentNote?.FilePath);
        Editor.SetStatus($"Updated tags on {_selectedNotes.Count} notes");
    }

    [RelayCommand]
    public void ToggleZenMode() => IsZenMode = !IsZenMode;

    [RelayCommand]
    public void ToggleAlwaysOnTop() => Settings.AlwaysOnTop = !Settings.AlwaysOnTop;

    public async Task<IReadOnlyList<Note>> ImportMarkdownAsync(
        IEnumerable<string> paths,
        CancellationToken ct = default)
    {
        if (_workspace is null)
            return [];

        var imported = await _importExportService.ImportMarkdownAsync(paths, _workspace.NotesPath, ct);
        foreach (var note in imported)
            NoteList.UpsertNote(note, selectNote: true);
        TagTree.LoadFromNotes(NoteList.AllNotes);
        Editor.SetStatus($"Imported {imported.Count} Markdown note(s)");
        return imported;
    }

    public async Task ExportCurrentNoteAsync(
        string destinationPath,
        NoteExportFormat format,
        CancellationToken ct = default)
    {
        var note = Editor.CurrentNote ?? throw new InvalidOperationException("No note selected.");
        if (Editor.IsDirty)
            await SaveCurrentNoteAsync();
        var context = _workspace is null
            ? null
            : new MarkdownRenderContext(_workspace.NotesPath, _workspace.AttachmentsPath);
        await _importExportService.ExportAsync(note, destinationPath, format, context, ct);
        Editor.SetStatus($"Exported {Path.GetFileName(destinationPath)}");
    }

    [RelayCommand]
    public void ToggleReadOnly()
    {
        Editor.IsReadOnly = !Editor.IsReadOnly;
    }

    [RelayCommand]
    public void ToggleEditMode()
    {
        if (Editor.CurrentNote is null)
        {
            Editor.SetStatus("Select a note before entering edit mode");
            return;
        }

        Editor.LayoutMode = Editor.LayoutMode == EditorLayoutMode.Read
            ? EditorLayoutMode.Edit
            : EditorLayoutMode.Read;
    }

    [RelayCommand]
    public void ShowReader() => Editor.LayoutMode = EditorLayoutMode.Read;

    [RelayCommand]
    public void ShowEditor()
    {
        if (Editor.CurrentNote is not null)
            Editor.LayoutMode = EditorLayoutMode.Edit;
    }

    [RelayCommand]
    public void ShowSplitEditor()
    {
        if (Editor.CurrentNote is not null)
            Editor.LayoutMode = EditorLayoutMode.Split;
    }

    private async Task PersistBulkMetadataAsync(
        Func<Note, bool> read,
        Action<Note, bool> write,
        string label)
    {
        if (_selectedNotes.Count < 2)
            return;

        var newValue = !_selectedNotes.All(read);
        foreach (var note in _selectedNotes)
        {
            write(note, newValue);
            TrackInternalFileOperation(note.FilePath);
            await _noteService.SaveNoteAsync(note);
            ScheduleInternalFileOperationExpiry(note.FilePath);
        }
        RefreshOrganizationViews(Editor.CurrentNote?.FilePath);
        Editor.SetStatus($"Updated {label} on {_selectedNotes.Count} notes");
    }

    public async Task<string?> ImportAttachmentAsync(
        string fileName,
        string contentType,
        byte[] content,
        CancellationToken ct = default)
    {
        if (_workspace is null)
        {
            Editor.SetStatus("Open a data directory before adding attachments");
            return null;
        }

        try
        {
            var storedName = await _attachmentService.SaveAsync(
                _workspace.AttachmentsPath,
                fileName,
                content,
                ct);
            var target = $"@attachment/{Uri.EscapeDataString(storedName)}";
            var markdown = contentType.StartsWith("image/", StringComparison.OrdinalIgnoreCase)
                ? $"![{storedName}]({target})"
                : $"[{storedName}]({target})";
            Editor.SetStatus($"Added attachment: {storedName}");
            return markdown;
        }
        catch (Exception ex)
        {
            Editor.SetStatus($"Failed to add attachment: {ex.Message}");
            return null;
        }
    }

    public async Task ActivatePreviewLinkAsync(string target)
    {
        if (string.IsNullOrWhiteSpace(target))
            return;

        string decoded;
        try { decoded = Uri.UnescapeDataString(target); }
        catch (UriFormatException)
        {
            Editor.SetStatus("The link is malformed");
            return;
        }
        if (decoded.StartsWith("@note/", StringComparison.OrdinalIgnoreCase))
        {
            var noteTarget = decoded[6..].Replace('/', Path.DirectorySeparatorChar);
            var note = NoteList.AllNotes.FirstOrDefault(candidate =>
                candidate.FileName.Equals(Path.GetFileNameWithoutExtension(noteTarget), StringComparison.OrdinalIgnoreCase) ||
                Path.GetFileName(candidate.FilePath).Equals(Path.GetFileName(noteTarget), StringComparison.OrdinalIgnoreCase));
            if (note is null)
                Editor.SetStatus($"Linked note not found: {noteTarget}");
            else
                await TryNavigateToNoteAsync(note);
            return;
        }

        if (decoded.StartsWith("@tag/", StringComparison.OrdinalIgnoreCase))
        {
            if (!TagTree.SelectTag(decoded[5..]))
                Editor.SetStatus($"Tag not found: {decoded[5..]}");
            return;
        }

        if (decoded.StartsWith("@search/", StringComparison.OrdinalIgnoreCase))
        {
            NoteList.SearchQuery = decoded[8..];
            return;
        }

        if (Uri.TryCreate(target, UriKind.Absolute, out var uri) &&
            uri.Scheme is "http" or "https" or "file")
        {
            try
            {
                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(uri.AbsoluteUri)
                {
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                Editor.SetStatus($"Failed to open link: {ex.Message}");
            }
        }
    }

    [RelayCommand]
    public void ToggleNavigationPane() =>
        IsNavigationPaneVisible = !IsNavigationPaneVisible;

    [RelayCommand]
    public void ToggleNoteListPane() =>
        IsNoteListPaneVisible = !IsNoteListPaneVisible;

    [RelayCommand]
    public void ToggleTheme()
    {
        Settings.Theme = Settings.Theme.Equals(
            "light",
            StringComparison.OrdinalIgnoreCase)
            ? "dark"
            : "light";
        Editor.EditorTheme = Settings.Theme == "light" ? "vs" : "vs-dark";
        OnPropertyChanged(nameof(ThemeActionLabel));
    }

    [RelayCommand]
    public async Task CreateNewNoteAsync()
    {
        if (_workspace is null || !Directory.Exists(_workspace.NotesPath))
        {
            Editor.SetStatus("Open a data directory first to create notes");
            return;
        }

        var dialog = new Views.Dialogs.NewNoteDialog
        {
            Owner = Application.Current.MainWindow
        };

        if (dialog.ShowDialog() != true)
            return;

        var title = dialog.NoteTitle.Trim();
        var tags = dialog.Tags;
        string? createdPath = null;

        try
        {
            var note = await _noteService.CreateNoteAsync(
                _workspace.NotesPath, title, tags);
            createdPath = note.FilePath;

            TrackInternalFileOperation(note.FilePath);

            NoteList.UpsertNote(note);
            TagTree.LoadFromNotes(NoteList.AllNotes);

            if (await TryNavigateToNoteAsync(note))
                Editor.SetStatus($"Created: {title}");
            else
                Editor.SetStatus($"Created without opening: {title}");
        }
        catch (Exception ex)
        {
            Editor.SetStatus($"Failed to create note: {ex.Message}");
        }
        finally
        {
            if (createdPath is not null)
                ScheduleInternalFileOperationExpiry(createdPath);
        }
    }

    public async Task<bool> TryNavigateToNoteAsync(Note? targetNote)
    {
        await _navigationGate.WaitAsync();

        try
        {
            var currentNote = Editor.CurrentNote;

            if (ReferenceEquals(currentNote, targetNote))
            {
                SetSelectedNote(targetNote);
                return true;
            }

            _autosaveCts?.Cancel();

            if (currentNote is not null && Editor.IsDirty)
            {
                var choice = _userPromptService.ConfirmDirtyNoteNavigation(
                    currentNote,
                    targetNote,
                    Editor.CanSaveCurrentNote);

                if (!await ResolveDirtyCurrentNoteAsync(currentNote, choice))
                {
                    SetSelectedNote(Editor.CurrentNote);
                    return false;
                }
            }

            SetSelectedNote(targetNote);
            Editor.LoadNote(targetNote);

            if (targetNote is not null)
                Settings.LastOpenedNoteId = targetNote.FilePath;

            return true;
        }
        finally
        {
            _navigationGate.Release();
        }
    }

    public async Task SaveSettingsAsync()
    {
        Settings.ShowPreview = Editor.IsPreviewVisible;
        Settings.Theme = Editor.EditorTheme == "vs" ? "light" : "dark";
        Settings.LastOpenedNoteId = Editor.CurrentNote?.FilePath ?? Settings.LastOpenedNoteId;
        Settings.NoteSortMode = NoteList.SortMode;

        await _settingsService.SaveAsync(Settings.ToSettings());
    }

    private Note? GetCurrentRealNote(string action)
    {
        if (Editor.CurrentNote is null)
        {
            Editor.SetStatus("No note selected");
            return null;
        }

        if (!Editor.CanSaveCurrentNote)
        {
            Editor.SetStatus($"The current note cannot be {action}");
            return null;
        }

        return Editor.CurrentNote;
    }

    private async Task<bool> ResolveDirtyCurrentNoteAsync(
        Note currentNote,
        DirtyNoteNavigationChoice choice,
        string cancelMessage = "Navigation canceled; unsaved changes kept")
    {
        _autosaveCts?.Cancel();

        switch (choice)
        {
            case DirtyNoteNavigationChoice.Cancel:
                Editor.SetStatus(cancelMessage);
                ScheduleAutosave();
                return false;

            case DirtyNoteNavigationChoice.Save:
            {
                var result = await SaveCurrentNoteWithConflictResolutionAsync("Saved");
                if (result is SaveResolutionResult.Canceled or
                    SaveResolutionResult.Failed or
                    SaveResolutionResult.Blocked)
                {
                    ScheduleAutosave();
                    return false;
                }

                return true;
            }

            case DirtyNoteNavigationChoice.Discard:
                if (Editor.HasExternalConflict)
                    return await ReloadCurrentNoteAsync();

                if (ReferenceEquals(Editor.CurrentNote, currentNote))
                    Editor.DiscardChanges();

                return true;

            default:
                return false;
        }
    }

    private async Task<bool> PersistCurrentMetadataChangeAsync(
        Note note,
        Action<Note> apply,
        Action<Note> rollback,
        string successMessage)
    {
        var oldModified = note.Modified;

        apply(note);
        NotifyCurrentMetadataStateChanged();

        var result = await SaveCurrentNoteWithConflictResolutionAsync(successMessage);
        if (result == SaveResolutionResult.Saved)
            return true;

        rollback(note);
        note.Modified = oldModified;

        RefreshOrganizationViews(Editor.CurrentNote?.FilePath ?? note.FilePath);
        NotifyCurrentMetadataStateChanged();
        return false;
    }

    private void RefreshOrganizationViews(string? preferredFilePath = null)
    {
        _isApplyingSelectedNote = true;

        try
        {
            TagTree.LoadFromNotes(NoteList.AllNotes);
            NoteList.Refresh(preferredFilePath);
        }
        finally
        {
            _isApplyingSelectedNote = false;
        }
    }

    private void NotifyCurrentMetadataStateChanged()
    {
        OnPropertyChanged(nameof(FavoriteActionLabel));
        OnPropertyChanged(nameof(PinActionLabel));
    }

    public void DisposePhase6Resources()
    {
        _autosaveCts?.Cancel();
        _autosaveCts?.Dispose();
        _workspaceWatcher?.Dispose();
    }

    private async Task<SaveResolutionResult> SaveCurrentNoteWithConflictResolutionAsync(
        string successMessage,
        bool isAutosave = false)
    {
        if (Editor.CurrentNote is null || !Editor.CanSaveCurrentNote)
            return SaveResolutionResult.Blocked;

        var allowConflictOverwrite = false;

        if (Editor.HasExternalConflict)
        {
            if (isAutosave)
            {
                Editor.SetStatus("External conflict: autosave blocked. Save to resolve.");
                return SaveResolutionResult.Blocked;
            }

            switch (_userPromptService.ConfirmExternalConflict(Editor.CurrentNote))
            {
                case ExternalConflictChoice.Cancel:
                    Editor.SetStatus("Conflict unresolved; file was not saved");
                    return SaveResolutionResult.Canceled;

                case ExternalConflictChoice.Reload:
                    return await ReloadCurrentNoteAsync()
                        ? SaveResolutionResult.Reloaded
                        : SaveResolutionResult.Failed;

                case ExternalConflictChoice.Overwrite:
                    allowConflictOverwrite = true;
                    break;
            }
        }

        return await SaveCurrentNoteCoreAsync(
                successMessage,
                isAutosave,
                allowConflictOverwrite)
            ? SaveResolutionResult.Saved
            : SaveResolutionResult.Failed;
    }

    private async Task<bool> SaveCurrentNoteCoreAsync(
        string successMessage,
        bool isAutosave = false,
        bool allowConflictOverwrite = false)
    {
        var note = Editor.CurrentNote;

        if (note is null || !Editor.CanSaveCurrentNote)
            return false;

        if (Editor.HasExternalConflict && !allowConflictOverwrite)
        {
            Editor.SetStatus("External conflict: save blocked until explicitly resolved");
            return false;
        }

        if (allowConflictOverwrite)
            Editor.ClearExternalConflict();

        if (isAutosave)
            Editor.MarkAutosaving();

        note.Body = Editor.CurrentContent;
        var path = note.FilePath;

        TrackInternalFileOperation(path);

        try
        {
            await _noteService.SaveNoteAsync(
                note,
                overwriteExternalChanges: allowConflictOverwrite);

            if (ReferenceEquals(Editor.CurrentNote, note))
            {
                if (isAutosave)
                    Editor.MarkAutosaved();
                else
                    Editor.MarkSaved();

                Editor.SetStatus(successMessage);
            }

            Settings.LastOpenedNoteId = path;

            RefreshOrganizationViews(path);
            NotifyCurrentMetadataStateChanged();

            try
            {
                await SaveSettingsAsync();
            }
            catch (Exception ex)
            {
                Editor.SetStatus($"{successMessage}; settings update failed: {ex.Message}");
            }

            return true;
        }
        catch (NoteConflictException)
        {
            _autosaveCts?.Cancel();
            Editor.MarkExternalConflict();
            return false;
        }
        catch (Exception ex)
        {
            if (allowConflictOverwrite)
                Editor.MarkExternalConflict();

            Editor.MarkSaveFailed($"Save failed: {ex.Message}");
            return false;
        }
        finally
        {
            ScheduleInternalFileOperationExpiry(path);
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

        if (Editor.HasExternalConflict)
        {
            _autosaveCts?.Cancel();
            Editor.SetStatus("External conflict: autosave blocked. Save to resolve.");
            return;
        }

        _autosaveCts?.Cancel();
        _autosaveCts?.Dispose();

        _autosaveCts = new CancellationTokenSource();
        var token = _autosaveCts.Token;
        var notePath = Editor.CurrentNote?.FilePath;
        var dispatcher = System.Windows.Application.Current?.Dispatcher;

        if (dispatcher is null)
            return;

        _ = Task.Run(async () =>
        {
            try
            {
                await Task.Delay(1500, token);

                var operation = dispatcher.InvokeAsync(async () =>
                {
                    if (!token.IsCancellationRequested &&
                        Editor.IsDirty &&
                        Editor.CanSaveCurrentNote &&
                        !Editor.HasExternalConflict &&
                        Editor.CurrentNote?.FilePath.Equals(
                            notePath,
                            StringComparison.OrdinalIgnoreCase) == true)
                    {
                        await SaveCurrentNoteWithConflictResolutionAsync(
                            "Autosaved",
                            isAutosave: true);
                    }
                });

                await operation.Task.Unwrap();
            }
            catch (TaskCanceledException)
            {
                // Expected when autosave is canceled by a new edit or note switch.
            }
        }, token);
    }

    private async Task LoadWorkspaceAsync(string rootPath, string? preferredFilePath)
    {
        IsLoading = true;

        try
        {
            var workspace = await _workspaceService.OpenAsync(rootPath);
            var notes = await _noteService.LoadAllNotesAsync(workspace.NotesPath);

            _workspace = workspace;
            Editor.SetPreviewContext(workspace.NotesPath, workspace.AttachmentsPath);
            Settings.VaultPath = workspace.RootPath;
            var existingRecent = Settings.RecentDataDirectories.FirstOrDefault(path =>
                path.Equals(workspace.RootPath, StringComparison.OrdinalIgnoreCase));
            if (existingRecent is not null)
                Settings.RecentDataDirectories.Remove(existingRecent);
            Settings.RecentDataDirectories.Insert(0, workspace.RootPath);
            while (Settings.RecentDataDirectories.Count > 8)
                Settings.RecentDataDirectories.RemoveAt(Settings.RecentDataDirectories.Count - 1);
            NoteList.LoadNotes(notes, preferredFilePath);
            TagTree.LoadFromNotes(NoteList.AllNotes);
            HasOpenWorkspace = true;
            Title = $"MarkableNote — {Path.GetFileName(workspace.RootPath)}";
            OnPropertyChanged(nameof(WorkspaceLayoutLabel));
            Editor.SetStatus(
                $"Loaded {notes.Count} notes from {WorkspaceLayoutLabel.ToLowerInvariant()}");

            StartWorkspaceWatcher(workspace.NotesPath);
        }
        catch (Exception ex)
        {
            ClearWorkspace($"Failed to open data directory: {ex.Message}");
        }
        finally
        {
            IsLoading = false;
        }
    }

    private void ClearWorkspace(string statusMessage)
    {
        _workspaceWatcher?.Dispose();
        _workspaceWatcher = null;
        _workspace = null;
        Editor.SetPreviewContext(null, null);
        HasOpenWorkspace = false;
        Title = "MarkableNote";
        NoteList.LoadNotes([]);
        TagTree.LoadFromNotes(NoteList.AllNotes);
        Editor.LoadNote(null);
        Editor.SetStatus(statusMessage);
        OnPropertyChanged(nameof(WorkspaceLayoutLabel));
    }

    partial void OnHasOpenWorkspaceChanged(bool value) =>
        OnPropertyChanged(nameof(IsWelcomeVisible));

    partial void OnIsLoadingChanged(bool value) =>
        OnPropertyChanged(nameof(IsWelcomeVisible));

    private void StartWorkspaceWatcher(string notesPath)
    {
        _workspaceWatcher?.Dispose();

        if (string.IsNullOrWhiteSpace(notesPath) || !Directory.Exists(notesPath))
            return;

        _workspaceWatcher = _noteService.WatchVault(
            notesPath,
            onChanged: path => _ = HandleExternalChangedAsync(path),
            onDeleted: path => _ = HandleExternalDeletedAsync(path),
            onRenamed: (oldPath, newPath) => _ = HandleExternalRenamedAsync(oldPath, newPath));
    }

    private async Task HandleExternalChangedAsync(string path)
    {
        if (_internalSavePaths.ContainsKey(path))
        {
            return;
        }

        await RunOnUiThreadAsync(async () =>
        {
            if (!File.Exists(path))
                return;

            var current = Editor.CurrentNote;

            if (current is not null &&
                current.FilePath.Equals(path, StringComparison.OrdinalIgnoreCase) &&
                Editor.IsDirty)
            {
                _autosaveCts?.Cancel();
                Editor.MarkExternalConflict();
                return;
            }

            try
            {
                var note = await _noteService.LoadNoteAsync(path);

                _isApplyingSelectedNote = true;
                try
                {
                    NoteList.UpsertNote(note);
                }
                finally
                {
                    _isApplyingSelectedNote = false;
                }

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
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Editor.SetStatus("External note is temporarily unavailable");
            }
        });
    }

    private async Task HandleExternalDeletedAsync(string path)
    {
        if (_internalSavePaths.ContainsKey(path))
        {
            return;
        }

        await RunOnUiThreadAsync(() =>
        {
            if (Editor.CurrentNote is not null &&
                Editor.CurrentNote.FilePath.Equals(path, StringComparison.OrdinalIgnoreCase) &&
                Editor.IsDirty)
            {
                _autosaveCts?.Cancel();
                Editor.MarkExternalConflict();
                Editor.SetStatus("External deletion conflict: autosave blocked. Save to recreate.");
                return Task.CompletedTask;
            }

            _isApplyingSelectedNote = true;
            try
            {
                NoteList.RemoveNoteByPath(path);
            }
            finally
            {
                _isApplyingSelectedNote = false;
            }

            TagTree.LoadFromNotes(NoteList.AllNotes);

            if (Editor.CurrentNote is not null &&
                Editor.CurrentNote.FilePath.Equals(path, StringComparison.OrdinalIgnoreCase))
            {
                Editor.LoadNote(NoteList.SelectedNote);
            }

            Editor.SetStatus("External note removed");
            return Task.CompletedTask;
        });
    }

    private async Task HandleExternalRenamedAsync(string oldPath, string newPath)
    {
        if (_internalSavePaths.ContainsKey(oldPath) ||
            _internalSavePaths.ContainsKey(newPath))
        {
            return;
        }

        await RunOnUiThreadAsync(async () =>
        {
            if (Editor.CurrentNote is not null &&
                Editor.CurrentNote.FilePath.Equals(oldPath, StringComparison.OrdinalIgnoreCase) &&
                Editor.IsDirty)
            {
                _autosaveCts?.Cancel();
                Editor.MarkExternalConflict();
                Editor.SetStatus("External rename conflict: autosave blocked");
                return;
            }

            _isApplyingSelectedNote = true;
            try
            {
                NoteList.RemoveNoteByPath(oldPath);

                if (File.Exists(newPath))
                {
                    try
                    {
                        var note = await _noteService.LoadNoteAsync(newPath);
                        NoteList.UpsertNote(note);
                    }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                    {
                        Editor.SetStatus("Renamed note is temporarily unavailable");
                    }
                }
            }
            finally
            {
                _isApplyingSelectedNote = false;
            }

            TagTree.LoadFromNotes(NoteList.AllNotes);
            Editor.SetStatus("External note renamed");
        });
    }

    private async void OnNoteListPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(NoteListViewModel.SelectedNote) ||
            _isApplyingSelectedNote)
        {
            return;
        }

        try
        {
            await TryNavigateToNoteAsync(NoteList.SelectedNote);
        }
        catch (Exception ex)
        {
            SetSelectedNote(Editor.CurrentNote);
            Editor.SetStatus($"Could not change notes: {ex.Message}");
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

        if (e.PropertyName == nameof(SettingsViewModel.Theme))
        {
            Editor.EditorTheme = Settings.Theme == "light" ? "vs" : "vs-dark";
            OnPropertyChanged(nameof(ThemeActionLabel));
        }


        if (e.PropertyName == nameof(SettingsViewModel.NoteSortMode))
            NoteList.SortMode = Settings.NoteSortMode;
    }

    private void OnEditorPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(EditorViewModel.CurrentNote))
            NotifyCurrentMetadataStateChanged();

        if (e.PropertyName == nameof(EditorViewModel.IsDirty) ||
            e.PropertyName == nameof(EditorViewModel.CurrentContent))
        {
            ScheduleAutosave();
        }
    }

    private async Task<bool> ReloadCurrentNoteAsync()
    {
        var current = Editor.CurrentNote;

        if (current is null || !File.Exists(current.FilePath))
        {
            Editor.SetStatus("Cannot reload because the external file no longer exists");
            return false;
        }

        try
        {
            var reloaded = await _noteService.LoadNoteAsync(current.FilePath);

            _isApplyingSelectedNote = true;
            try
            {
                NoteList.UpsertNote(reloaded);
                NoteList.SelectedNote = NoteList.FindByPath(reloaded.FilePath) ?? reloaded;
            }
            finally
            {
                _isApplyingSelectedNote = false;
            }

            TagTree.LoadFromNotes(NoteList.AllNotes);
            Editor.LoadNote(reloaded);
            Editor.SetStatus("Reloaded external version; editor changes discarded");
            return true;
        }
        catch (Exception ex)
        {
            Editor.SetStatus($"Failed to reload external version: {ex.Message}");
            return false;
        }
    }

    private void SetSelectedNote(Note? note)
    {
        _isApplyingSelectedNote = true;

        try
        {
            NoteList.SelectedNote = note;
        }
        finally
        {
            _isApplyingSelectedNote = false;
        }
    }

    private void TrackInternalFileOperation(string path)
    {
        if (!string.IsNullOrWhiteSpace(path))
            _internalSavePaths[path] = DateTimeOffset.UtcNow;
    }

    private void ScheduleInternalFileOperationExpiry(string path)
    {
        if (!_internalSavePaths.TryGetValue(path, out var trackedAt))
            return;

        _ = ExpireInternalFileOperationAsync(path, trackedAt);
    }

    private async Task ExpireInternalFileOperationAsync(
        string path,
        DateTimeOffset trackedAt)
    {
        await Task.Delay(1000);

        if (_internalSavePaths.TryGetValue(path, out var currentTrackedAt) &&
            currentTrackedAt == trackedAt)
        {
            _internalSavePaths.TryRemove(path, out _);
        }
    }

    private static async Task RunOnUiThreadAsync(Func<Task> action)
    {
        var dispatcher = System.Windows.Application.Current?.Dispatcher;

        if (dispatcher is null || dispatcher.CheckAccess())
        {
            await action();
            return;
        }

        var operation = dispatcher.InvokeAsync(action);
        await operation.Task.Unwrap();
    }

    private enum SaveResolutionResult
    {
        Saved,
        Reloaded,
        Canceled,
        Failed,
        Blocked
    }

    private void ConfigureCommandPalette()
    {
        CommandPalette.SetCommands(
        [
            new CommandPaletteItemViewModel
            {
                Title = "New Note",
                Description = "Create a new Markdown note",
                Command = CreateNewNoteCommand
            },
            new CommandPaletteItemViewModel
            {
                Title = "Open Data Directory",
                Description = "Choose a Notable data directory",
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
                Title = "Toggle Favorite",
                Description = "Favorite or unfavorite the selected note",
                Command = ToggleFavoriteCommand
            },
            new CommandPaletteItemViewModel
            {
                Title = "Toggle Pin",
                Description = "Pin or unpin the selected note",
                Command = TogglePinCommand
            },
            new CommandPaletteItemViewModel
            {
                Title = "Edit Tags",
                Description = "Edit comma-separated tags for the selected note",
                Command = EditTagsCommand
            },
            new CommandPaletteItemViewModel
            {
                Title = "Duplicate Note",
                Description = "Create and open a copy of the selected note",
                Command = DuplicateNoteCommand
            },
            new CommandPaletteItemViewModel
            {
                Title = "Toggle Preview",
                Description = "Show or hide Markdown preview",
                Command = TogglePreviewCommand
            },
            new CommandPaletteItemViewModel
            {
                Title = "Toggle Read/Edit Mode",
                Description = "Switch between rendered reading and Markdown editing",
                Command = ToggleEditModeCommand
            },
            new CommandPaletteItemViewModel
            {
                Title = "Read Mode",
                Description = "Show the rendered note",
                Command = ShowReaderCommand
            },
            new CommandPaletteItemViewModel
            {
                Title = "Edit Mode",
                Description = "Edit Markdown in Monaco",
                Command = ShowEditorCommand
            },
            new CommandPaletteItemViewModel
            {
                Title = "Split Mode",
                Description = "Edit Markdown beside the rendered note",
                Command = ShowSplitEditorCommand
            },
            new CommandPaletteItemViewModel
            {
                Title = "Toggle Navigation Pane",
                Description = "Show or hide the navigation pane",
                Command = ToggleNavigationPaneCommand
            },
            new CommandPaletteItemViewModel
            {
                Title = "Toggle Note List",
                Description = "Show or hide the note list pane",
                Command = ToggleNoteListPaneCommand
            },
            new CommandPaletteItemViewModel
            {
                Title = "Toggle Theme",
                Description = "Switch between light and dark themes",
                Command = ToggleThemeCommand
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
                Description = "Move the selected note to the Windows Recycle Bin",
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
            },
            new CommandPaletteItemViewModel
            {
                Title = "Quick Open",
                Description = "Find and open a note by title, file name, tag, or content",
                Command = OpenQuickOpenCommand
            },
            new CommandPaletteItemViewModel
            {
                Title = "Toggle Zen Mode",
                Description = "Hide navigation, note list, menus, and status bar",
                Command = ToggleZenModeCommand
            },
            new CommandPaletteItemViewModel
            {
                Title = "Toggle Always on Top",
                Description = "Keep the MarkableNote window above other windows",
                Command = ToggleAlwaysOnTopCommand
            }
        ]);
    }

}
