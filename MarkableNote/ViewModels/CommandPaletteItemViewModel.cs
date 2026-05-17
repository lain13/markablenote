using CommunityToolkit.Mvvm.ComponentModel;
using System.Windows.Input;

namespace MarkableNote.ViewModels;

public sealed partial class CommandPaletteItemViewModel : ObservableObject
{
    public string Title { get; init; } = string.Empty;

    public string Description { get; init; } = string.Empty;

    public ICommand? Command { get; init; }
}
