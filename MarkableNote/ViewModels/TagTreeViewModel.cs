using CommunityToolkit.Mvvm.ComponentModel;
using MarkableNote.Core.Models;
using System.Collections.ObjectModel;

namespace MarkableNote.ViewModels;

public sealed partial class TagTreeViewModel : ObservableObject
{
    [ObservableProperty]
    private ObservableCollection<Tag> _rootTags = new();

    [ObservableProperty]
    private Tag? _selectedTag;

    public void LoadPlaceholderTree()
    {
        RootTags.Clear();

        RootTags.Add(new Tag
        {
            FullPath = "All Notes",
            NoteCount = 0
        });

        RootTags.Add(new Tag
        {
            FullPath = "Favorites",
            NoteCount = 0
        });

        RootTags.Add(new Tag
        {
            FullPath = "Tags",
            NoteCount = 0,
            Children =
            [
                new Tag { FullPath = "Tags/Phase 4 Placeholder" }
            ]
        });
    }
}
