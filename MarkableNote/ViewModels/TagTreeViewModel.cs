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
}
