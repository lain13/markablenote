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
        TagTree.PropertyChanged += OnTagTreePropertyChanged;

        LoadPhase4SampleData();
    }

    public EditorViewModel Editor { get; }

    public NoteListViewModel NoteList { get; }

    public TagTreeViewModel TagTree { get; }

    private void OnNoteListPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(NoteListViewModel.SelectedNote))
            Editor.LoadNote(NoteList.SelectedNote);
    }

    private void OnTagTreePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(TagTreeViewModel.SelectedTag))
            NoteList.ApplyTagFilter(TagTree.SelectedTag);
    }

    private void LoadPhase4SampleData()
    {
        var now = DateTime.UtcNow;

        var notes = new List<Note>
        {
            new()
            {
                FilePath = Path.Combine("Samples", "welcome.md"),
                Title = "Welcome to MarkableNote",
                Tags = ["GettingStarted", "Planning/Phase4"],
                Created = now.AddDays(-3),
                Modified = now.AddDays(-1),
                IsFavorited = true,
                Body = """
                    # Welcome to MarkableNote

                    This is the Phase 4 feature shell.

                    ## Implemented in this phase

                    - Markdown preview
                    - Real tag tree
                    - Tag-based note filtering

                    ## Markdown examples

                    | Feature | Status |
                    |---|---|
                    | Monaco Editor | Done |
                    | Preview | Phase 4 |
                    | Tag Tree | Phase 4 |

                    - [x] Build app shell
                    - [x] Add Monaco
                    - [x] Add MVVM binding
                    - [ ] Persist real notes
                    """
            },
            new()
            {
                FilePath = Path.Combine("Samples", "monaco-bridge.md"),
                Title = "Monaco Bridge Test",
                Tags = ["Dev/WebView2", "Dev/Editor"],
                Created = now.AddDays(-2),
                Modified = now.AddHours(-12),
                Body = """
                    # Monaco Bridge Test

                    Select this note and edit the content.

                    Expected behavior:

                    1. The note body appears in Monaco.
                    2. Typing updates Markdown preview.
                    3. Cursor movement updates line and column.
                    4. The selected note body updates in memory.

                    ```csharp
                    public string Message => "Hello from MarkableNote";
                    ```
                    """
            },
            new()
            {
                FilePath = Path.Combine("Samples", "phase-roadmap.md"),
                Title = "Phase Roadmap",
                Tags = ["Planning", "Planning/Roadmap"],
                Created = now.AddDays(-1),
                Modified = now,
                Body = """
                    # Development Roadmap

                    1. Foundation
                    2. Monaco Editor + WebView2 bridge
                    3. 3-panel layout + MVVM binding
                    4. Markdown preview + tag tree
                    5. Search + shortcuts + dark theme + settings

                    > Phase 4 turns the shell into a usable reading/editing surface.
                    """
            },
            new()
            {
                FilePath = Path.Combine("Samples", "tags.md"),
                Title = "Tag Tree Behavior",
                Tags = ["Dev/Tags", "Planning/Phase4"],
                Created = now.AddHours(-20),
                Modified = now.AddHours(-2),
                Body = """
                    # Tag Tree Behavior

                    The left panel now uses actual note tags.

                    Expected behavior:

                    - Selecting **All Notes** shows every note.
                    - Selecting **Favorites** shows favorited notes.
                    - Selecting **Dev** shows notes tagged with `Dev/...`.
                    - Selecting **Planning/Phase4** shows only Phase 4 notes.
                    """
            }
        };

        NoteList.LoadNotes(notes);
        TagTree.LoadFromNotes(NoteList.AllNotes);
    }
}
