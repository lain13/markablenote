using CommunityToolkit.Mvvm.ComponentModel;

namespace MarkableNote.ViewModels;

public sealed partial class MainViewModel : ObservableObject
{
    [ObservableProperty] private string _title = "MarkableNote";
    [ObservableProperty] private bool _isLoading;

    public MainViewModel(EditorViewModel editorViewModel)
    {
        Editor = editorViewModel;

        Editor.LoadContent("""
            # MarkableNote

            Monaco Editor is now running inside WebView2.

            - C# → JavaScript bridge: ready
            - JavaScript → C# bridge: ready
            - Markdown language mode: enabled

            Edit this text to verify `contentChanged` messages.
            """);
    }

    public EditorViewModel Editor { get; }
}
