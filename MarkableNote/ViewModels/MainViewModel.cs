using CommunityToolkit.Mvvm.ComponentModel;
using MarkableNote.Core.Models;
using System.ComponentModel;
using System.IO;

namespace MarkableNote.ViewModels;

public sealed partial class MainViewModel : ObservableObject
{
    [ObservableProperty] private string _title = "MarkableNote";
    [ObservableProperty] private bool _isLoading;

    public MainViewModel(
        EditorViewModel editorViewModel,
        NoteListViewModel noteListViewModel,
        TagTreeViewModel tagTreeViewModel)
    {
        Editor = editorViewModel;
        NoteList = noteListViewModel;
        TagTree = tagTreeViewModel;

        NoteList.PropertyChanged += OnNoteListPropertyChanged;

        LoadPhase3SampleData();
    }

    public EditorViewModel Editor { get; }

    public NoteListViewModel NoteList { get; }

    public TagTreeViewModel TagTree { get; }

    private void OnNoteListPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(NoteListViewModel.SelectedNote))
        {
            Editor.LoadNote(NoteList.SelectedNote);
        }
    }

    private void LoadPhase3SampleData()
    {
        TagTree.LoadPlaceholderTree();

        var now = DateTime.UtcNow;

        var notes = new List<Note>
        {
            new()
            {
                FilePath = Path.Combine("Samples", "welcome.md"),
                Title = "Welcome to MarkableNote",
                Tags = ["GettingStarted"],
                Created = now.AddDays(-3),
                Modified = now.AddDays(-1),
                Body = """
                    # Welcome to MarkableNote

                    This is the Phase 3 UI shell.

                    Current phase:

                    - 3-panel layout
                    - MVVM binding
                    - Monaco editor binding

                    Not implemented yet:

                    - Markdown preview
                    - Real tag tree
                    - Search
                    - Settings persistence
                    """
            },
            new()
            {
                FilePath = Path.Combine("Samples", "monaco-bridge.md"),
                Title = "Monaco Bridge Test",
                Tags = ["Dev/WebView2"],
                Created = now.AddDays(-2),
                Modified = now.AddHours(-12),
                Body = """
                    # Monaco Bridge Test

                    Select this note and edit the content.

                    Expected behavior:

                    1. The note body appears in Monaco.
                    2. Typing marks the editor dirty.
                    3. Cursor movement updates line and column.
                    4. The selected note body updates in memory.
                    """
            },
            new()
            {
                FilePath = Path.Combine("Samples", "phase-roadmap.md"),
                Title = "Phase Roadmap",
                Tags = ["Planning"],
                Created = now.AddDays(-1),
                Modified = now,
                Body = """
                    # Development Roadmap

                    1. Foundation
                    2. Monaco Editor + WebView2 bridge
                    3. 3-panel layout + MVVM binding
                    4. Markdown preview + tag tree
                    5. Search + shortcuts + dark theme + settings
                    """
            }
        };

        NoteList.LoadNotes(notes);
    }
}
