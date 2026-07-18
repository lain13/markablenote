using CommunityToolkit.Mvvm.ComponentModel;
using MarkableNote.Core.Models;
using MarkableNote.Core.Services.Interfaces;
using System.Collections.ObjectModel;

namespace MarkableNote.ViewModels;

public sealed partial class QuickOpenViewModel : ObservableObject
{
    private readonly ISearchService _searchService;
    private IReadOnlyList<Note> _notes = [];

    public QuickOpenViewModel(ISearchService searchService) => _searchService = searchService;

    [ObservableProperty] private bool _isOpen;
    [ObservableProperty] private string _query = string.Empty;
    [ObservableProperty] private ObservableCollection<Note> _visibleNotes = new();
    [ObservableProperty] private Note? _selectedNote;

    partial void OnQueryChanged(string value) => Refresh();

    public void Open(IEnumerable<Note> notes)
    {
        _notes = notes.ToList();
        Query = string.Empty;
        IsOpen = true;
        Refresh();
    }

    public void Close() => IsOpen = false;

    public Note? Accept()
    {
        var note = SelectedNote;
        Close();
        return note;
    }

    public void MoveSelection(int delta)
    {
        if (VisibleNotes.Count == 0) return;
        var index = Math.Max(0, VisibleNotes.IndexOf(SelectedNote!));
        SelectedNote = VisibleNotes[(index + delta + VisibleNotes.Count) % VisibleNotes.Count];
    }

    private void Refresh()
    {
        var matches = _searchService.Search(_notes, Query, 100);
        VisibleNotes = new ObservableCollection<Note>(matches);
        SelectedNote = VisibleNotes.FirstOrDefault();
    }
}
