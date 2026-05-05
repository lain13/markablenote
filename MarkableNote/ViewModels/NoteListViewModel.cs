using CommunityToolkit.Mvvm.ComponentModel;
using MarkableNote.Core.Models;
using System.Collections.ObjectModel;

namespace MarkableNote.ViewModels;

public sealed partial class NoteListViewModel : ObservableObject
{
    [ObservableProperty]
    private ObservableCollection<Note> _notes = new();

    [ObservableProperty]
    private Note? _selectedNote;

    [ObservableProperty]
    private string _searchQuery = string.Empty;

    public void LoadNotes(IEnumerable<Note> notes)
    {
        Notes.Clear();

        foreach (var note in notes)
            Notes.Add(note);

        SelectedNote = Notes.FirstOrDefault();
    }
}
