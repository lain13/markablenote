using CommunityToolkit.Mvvm.ComponentModel;
using MarkableNote.Core.Models;
using MarkableNote.Core.Services.Interfaces;
using System.Collections.ObjectModel;

namespace MarkableNote.ViewModels;

public sealed partial class NoteListViewModel : ObservableObject
{
    private readonly ITagService _tagService;
    private readonly ISearchService _searchService;
    private readonly List<Note> _allNotes = new();

    private Tag? _activeTag;

    public NoteListViewModel(
        ITagService tagService,
        ISearchService searchService)
    {
        _tagService = tagService;
        _searchService = searchService;
    }

    [ObservableProperty]
    private ObservableCollection<Note> _notes = new();

    [ObservableProperty]
    private Note? _selectedNote;

    [ObservableProperty]
    private string _searchQuery = string.Empty;

    [ObservableProperty]
    private NoteSortMode _sortMode = NoteSortMode.ModifiedDescending;

    public IReadOnlyList<NoteSortMode> SortModes { get; } = Enum.GetValues<NoteSortMode>();

    public IReadOnlyList<Note> AllNotes => _allNotes;

    public bool HasAnyNotes => _allNotes.Count > 0;

    public bool HasVisibleNotes => Notes.Count > 0;

    partial void OnSearchQueryChanged(string value)
    {
        ApplyCurrentFilter();
    }

    partial void OnSortModeChanged(NoteSortMode value) => ApplyCurrentFilter();

    public void LoadNotes(IEnumerable<Note> notes, string? preferredFilePath = null)
    {
        _allNotes.Clear();
        _allNotes.AddRange(notes);

        OnPropertyChanged(nameof(HasAnyNotes));

        ApplyCurrentFilter(preferredFilePath);
    }

    public void ApplyTagFilter(Tag? selectedTag)
    {
        _activeTag = selectedTag;
        ApplyCurrentFilter();
    }

    public void ClearSearch()
    {
        SearchQuery = string.Empty;
    }

    public void Refresh(string? preferredFilePath = null)
    {
        ApplyCurrentFilter(preferredFilePath ?? SelectedNote?.FilePath);
    }

    public void RemoveNote(Note note, string? preferredFilePath = null)
    {
        _allNotes.Remove(note);
        OnPropertyChanged(nameof(HasAnyNotes));
        ApplyCurrentFilter(preferredFilePath);
    }

    public void UpsertNote(Note note, bool selectNote = false)
    {
        var existingIndex = _allNotes.FindIndex(n =>
            n.FilePath.Equals(note.FilePath, StringComparison.OrdinalIgnoreCase));

        if (existingIndex >= 0)
            _allNotes[existingIndex] = note;
        else
            _allNotes.Add(note);

        OnPropertyChanged(nameof(HasAnyNotes));

        ApplyCurrentFilter(selectNote ? note.FilePath : SelectedNote?.FilePath);
    }

    public void RemoveNoteByPath(string filePath)
    {
        var existing = _allNotes.FirstOrDefault(n =>
            n.FilePath.Equals(filePath, StringComparison.OrdinalIgnoreCase));

        if (existing is not null)
            _allNotes.Remove(existing);

        OnPropertyChanged(nameof(HasAnyNotes));

        ApplyCurrentFilter();
    }

    public Note? FindByPath(string filePath)
    {
        return _allNotes.FirstOrDefault(n =>
            n.FilePath.Equals(filePath, StringComparison.OrdinalIgnoreCase));
    }

    private void ApplyCurrentFilter(string? preferredFilePath = null)
    {
        IEnumerable<Note> candidates = _allNotes;

        if (_activeTag is not null)
        {
            if (!_activeTag.IsNavigationItem)
            {
                candidates = _tagService.GetNotesByTag(candidates, _activeTag.FullPath);
            }
            else if (_activeTag.FullPath.Equals(
                         TagTreeViewModel.FavoritesPath,
                         StringComparison.OrdinalIgnoreCase))
            {
                candidates = candidates.Where(n => n.IsFavorited);
            }
            else if (_activeTag.FullPath.Equals(
                         TagTreeViewModel.UntaggedPath,
                         StringComparison.OrdinalIgnoreCase))
            {
                candidates = candidates.Where(n => n.Tags.Count == 0);
            }
        }

        var filtered = string.IsNullOrWhiteSpace(SearchQuery)
            ? Sort(candidates).ToList()
            : _searchService.Search(candidates, SearchQuery, 500).ToList();

        ReplaceVisibleNotes(filtered, preferredFilePath);
    }

    private IOrderedEnumerable<Note> Sort(IEnumerable<Note> notes)
    {
        var pinned = notes.OrderByDescending(n => n.IsPinned);
        return SortMode switch
        {
            NoteSortMode.ModifiedAscending => pinned.ThenBy(n => n.Modified),
            NoteSortMode.TitleAscending => pinned.ThenBy(n => n.Title, StringComparer.OrdinalIgnoreCase),
            NoteSortMode.TitleDescending => pinned.ThenByDescending(n => n.Title, StringComparer.OrdinalIgnoreCase),
            NoteSortMode.CreatedDescending => pinned.ThenByDescending(n => n.Created),
            _ => pinned.ThenByDescending(n => n.Modified)
        };
    }

    private void ReplaceVisibleNotes(IReadOnlyList<Note> notes, string? preferredFilePath = null)
    {
        var previous = SelectedNote;

        Notes.Clear();

        foreach (var note in notes)
            Notes.Add(note);

        OnPropertyChanged(nameof(HasVisibleNotes));

        if (!string.IsNullOrWhiteSpace(preferredFilePath))
        {
            SelectedNote = Notes.FirstOrDefault(n =>
                n.FilePath.Equals(preferredFilePath, StringComparison.OrdinalIgnoreCase));
        }
        else if (previous is not null && Notes.Any(n => ReferenceEquals(n, previous)))
        {
            SelectedNote = previous;
        }
        else
        {
            SelectedNote = Notes.FirstOrDefault();
        }
    }
}
