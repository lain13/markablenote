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

    public IReadOnlyList<Note> AllNotes => _allNotes;

    partial void OnSearchQueryChanged(string value)
    {
        ApplyCurrentFilter();
    }

    public void LoadNotes(IEnumerable<Note> notes, string? preferredFilePath = null)
    {
        _allNotes.Clear();
        _allNotes.AddRange(notes);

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

    private void ApplyCurrentFilter(string? preferredFilePath = null)
    {
        IEnumerable<Note> candidates = _allNotes;

        if (_activeTag is not null)
        {
            if (_activeTag.FullPath.Equals(TagTreeViewModel.FavoritesPath, StringComparison.OrdinalIgnoreCase))
            {
                candidates = candidates.Where(n => n.IsFavorited);
            }
            else if (!_activeTag.FullPath.Equals(TagTreeViewModel.AllNotesPath, StringComparison.OrdinalIgnoreCase) &&
                     !_activeTag.FullPath.Equals(TagTreeViewModel.TagsRootPath, StringComparison.OrdinalIgnoreCase))
            {
                candidates = _tagService.GetNotesByTag(candidates, _activeTag.FullPath);
            }
        }

        var filtered = string.IsNullOrWhiteSpace(SearchQuery)
            ? candidates.OrderByDescending(n => n.Modified).ToList()
            : _searchService.Search(candidates, SearchQuery, 500).ToList();

        ReplaceVisibleNotes(filtered, preferredFilePath);
    }

    private void ReplaceVisibleNotes(IReadOnlyList<Note> notes, string? preferredFilePath = null)
    {
        var previous = SelectedNote;

        Notes.Clear();

        foreach (var note in notes)
            Notes.Add(note);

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
