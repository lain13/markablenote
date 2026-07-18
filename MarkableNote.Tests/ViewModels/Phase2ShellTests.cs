using MarkableNote.Core.Models;
using MarkableNote.Core.Services;
using MarkableNote.ViewModels;

namespace MarkableNote.Tests.ViewModels;

public sealed class Phase2ShellTests
{
    [Fact]
    public void Editor_DefaultsToRenderedReadingMode()
    {
        var editor = new EditorViewModel(new MarkdownService());

        Assert.True(editor.IsReading);
        Assert.False(editor.IsEditing);

        editor.LayoutMode = EditorLayoutMode.Edit;

        Assert.False(editor.IsReading);
    }

    [Fact]
    public void Editor_SplitMode_ShowsEditorAndPreview()
    {
        var editor = new EditorViewModel(new MarkdownService())
        {
            LayoutMode = EditorLayoutMode.Split
        };

        Assert.True(editor.IsSplit);
        Assert.True(editor.ShowsEditor);
        Assert.True(editor.ShowsPreview);
        Assert.False(editor.IsReading);
        Assert.False(editor.IsEditing);
    }

    [Fact]
    public void UntaggedNavigation_FiltersOnlyNotesWithoutTags()
    {
        var tags = new TagService();
        var viewModel = new NoteListViewModel(tags, new SearchService());
        var untagged = new Note { FilePath = "untagged.md", Title = "Untagged" };
        var tagged = new Note
        {
            FilePath = "tagged.md",
            Title = "Tagged",
            Tags = ["Work"]
        };
        viewModel.LoadNotes([untagged, tagged]);

        viewModel.ApplyTagFilter(new Tag
        {
            FullPath = TagTreeViewModel.UntaggedPath,
            IsNavigationItem = true
        });

        Assert.Equal(untagged, Assert.Single(viewModel.Notes));
    }

    [Fact]
    public void TagTree_ContainsUntaggedCount()
    {
        var viewModel = new TagTreeViewModel(new TagService());
        viewModel.LoadFromNotes(
        [
            new Note { FilePath = "a.md", Title = "A" },
            new Note { FilePath = "b.md", Title = "B", Tags = ["Work"] }
        ]);

        var item = Assert.Single(
            viewModel.RootTags,
            tag => tag.FullPath == TagTreeViewModel.UntaggedPath);
        Assert.Equal(1, item.NoteCount);
    }
}
