using MarkableNote.Core.Helpers;
using MarkableNote.Core.Models;
using MarkableNote.Core.Services;
using MarkableNote.ViewModels;

namespace MarkableNote.Tests.Services;

public sealed class FileSystemWatcherHelperTests
{
    [Theory]
    [InlineData(@"C:\Vault\.trash\Note.md")]
    [InlineData(@"C:\Vault\Archive\.TRASH\Nested\Note.md")]
    [InlineData("C:/Vault/.Trash/Note.md")]
    public void IsInsideTrash_WithTrashSegment_ReturnsTrue(string path)
    {
        Assert.True(FileSystemWatcherHelper.IsInsideTrash(path));
    }

    [Theory]
    [InlineData(@"C:\Vault\Note.md")]
    [InlineData(@"C:\Vault\.trash-can\Note.md")]
    public void IsInsideTrash_WithoutExactTrashSegment_ReturnsFalse(string path)
    {
        Assert.False(FileSystemWatcherHelper.IsInsideTrash(path));
    }

    [Fact]
    public void PathEventDebouncer_SuppressesRapidDuplicatesPerPath()
    {
        var debouncer = new PathEventDebouncer(TimeSpan.FromMilliseconds(250));
        var start = new DateTimeOffset(2026, 7, 18, 0, 0, 0, TimeSpan.Zero);

        Assert.True(debouncer.ShouldProcess(@"changed:C:\Vault\Note.md", start));
        Assert.False(debouncer.ShouldProcess(
            @"CHANGED:c:\vault\note.md",
            start.AddMilliseconds(100)));
        Assert.True(debouncer.ShouldProcess(
            @"changed:C:\Vault\Other.md",
            start.AddMilliseconds(100)));
        Assert.True(debouncer.ShouldProcess(
            @"changed:C:\Vault\Note.md",
            start.AddMilliseconds(250)));
    }

    [Fact]
    public void NoteListUpsert_IgnoresTrashPath()
    {
        var noteList = new NoteListViewModel(new TagService(), new SearchService());
        var trashed = new Note
        {
            FilePath = @"C:\Vault\.TRASH\Hidden.md",
            Title = "Hidden"
        };

        noteList.UpsertNote(trashed);

        Assert.Empty(noteList.AllNotes);
        Assert.Empty(noteList.Notes);
    }
}
