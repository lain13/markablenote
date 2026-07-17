using CommunityToolkit.Mvvm.ComponentModel;
using MarkableNote.Core.Models;
using MarkableNote.Core.Services.Interfaces;
using System.Collections.ObjectModel;

namespace MarkableNote.ViewModels;

public sealed partial class TagTreeViewModel : ObservableObject
{
    public const string AllNotesPath = "All Notes";
    public const string FavoritesPath = "Favorites";
    public const string TagsRootPath = "Tags";

    private readonly ITagService _tagService;

    public TagTreeViewModel(ITagService tagService)
    {
        _tagService = tagService;
    }

    [ObservableProperty]
    private ObservableCollection<Tag> _rootTags = new();

    [ObservableProperty]
    private Tag? _selectedTag;

    public void LoadFromNotes(IEnumerable<Note> notes)
    {
        var previousSelection = SelectedTag;
        var noteList = notes.ToList();
        var actualTagRoots = _tagService.BuildTagTree(noteList).ToList();

        RootTags.Clear();

        RootTags.Add(new Tag
        {
            FullPath = AllNotesPath,
            NoteCount = noteList.Count
        });

        RootTags.Add(new Tag
        {
            FullPath = FavoritesPath,
            NoteCount = noteList.Count(n => n.IsFavorited)
        });

        RootTags.Add(new Tag
        {
            FullPath = TagsRootPath,
            NoteCount = noteList.Count,
            Children = actualTagRoots
        });

        var matchingSelection = previousSelection is null
            ? null
            : FindByPath(RootTags, previousSelection.FullPath);

        // If an edit removes the final occurrence of the active tag, retain the
        // filter object until the user chooses another navigation item. This
        // keeps the result predictably empty instead of switching to All Notes.
        SelectedTag = matchingSelection ?? previousSelection ?? RootTags.FirstOrDefault();
    }

    public void SelectAllNotes()
    {
        SelectedTag = FindByPath(RootTags, AllNotesPath);
    }

    public bool IsAllNotesSelected =>
        SelectedTag?.FullPath.Equals(AllNotesPath, StringComparison.OrdinalIgnoreCase) == true;

    public bool IsFavoritesSelected =>
        SelectedTag?.FullPath.Equals(FavoritesPath, StringComparison.OrdinalIgnoreCase) == true;

    public bool IsTagsRootSelected =>
        SelectedTag?.FullPath.Equals(TagsRootPath, StringComparison.OrdinalIgnoreCase) == true;

    private static Tag? FindByPath(
        IEnumerable<Tag> tags,
        string fullPath)
    {
        foreach (var tag in tags)
        {
            if (tag.FullPath.Equals(fullPath, StringComparison.OrdinalIgnoreCase))
                return tag;

            var child = FindByPath(tag.Children, fullPath);
            if (child is not null)
                return child;
        }

        return null;
    }
}
