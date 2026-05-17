using CommunityToolkit.Mvvm.ComponentModel;
using MarkableNote.Core.Models;
using MarkableNote.Core.Services.Interfaces;
using System.Collections.ObjectModel;

namespace MarkableNote.ViewModels;

public sealed partial class NoteListViewModel : ObservableObject
{
    private readonly ITagService _tagService;
    private readonly List<Note> _allNotes = new();

    public NoteListViewModel(ITagService tagService)
    {
        _tagService = tagService;
    }

    [ObservableProperty]
    private ObservableCollection<Note> _notes = new();

    [ObservableProperty]
    private Note? _selectedNote;

    [ObservableProperty]
    private string _searchQuery = string.Empty;

    public IReadOnlyList<Note> AllNotes => _allNotes;

    public void LoadNotes(IEnumerable<Note> notes)
    {
        _allNotes.Clear();
        _allNotes.AddRange(notes);

        ReplaceVisibleNotes(_allNotes);
    }

    public void ApplyTagFilter(Tag? selectedTag)
    {
        if (selectedTag is null ||
            selectedTag.FullPath.Equals(TagTreeViewModel.AllNotesPath, StringComparison.OrdinalIgnoreCase) ||
            selectedTag.FullPath.Equals(TagTreeViewModel.TagsRootPath, StringComparison.OrdinalIgnoreCase))
        {
            ReplaceVisibleNotes(_allNotes);
            return;
        }

        if (selectedTag.FullPath.Equals(TagTreeViewModel.FavoritesPath, StringComparison.OrdinalIgnoreCase))
        {
            ReplaceVisibleNotes(_allNotes.Where(n => n.IsFavorited));
            return;
        }

        var filtered = _tagService.GetNotesByTag(_allNotes, selectedTag.FullPath);
        ReplaceVisibleNotes(filtered);
    }

    private void ReplaceVisibleNotes(IEnumerable<Note> notes)
    {
        var previous = SelectedNote;
        var list = notes.ToList();

        Notes.Clear();

        foreach (var note in list)
            Notes.Add(note);

        SelectedNote = previous is not null && list.Contains(previous)
            ? previous
            : Notes.FirstOrDefault();
    }
}
