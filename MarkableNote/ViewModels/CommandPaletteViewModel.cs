using CommunityToolkit.Mvvm.ComponentModel;
using System.Collections.ObjectModel;

namespace MarkableNote.ViewModels;

public sealed partial class CommandPaletteViewModel : ObservableObject
{
    private readonly List<CommandPaletteItemViewModel> _allCommands = new();

    [ObservableProperty] private bool _isOpen;

    [ObservableProperty] private string _query = string.Empty;

    [ObservableProperty]
    private ObservableCollection<CommandPaletteItemViewModel> _visibleCommands = new();

    [ObservableProperty]
    private CommandPaletteItemViewModel? _selectedCommand;

    partial void OnQueryChanged(string value)
    {
        Refresh();
    }

    public void SetCommands(IEnumerable<CommandPaletteItemViewModel> commands)
    {
        _allCommands.Clear();
        _allCommands.AddRange(commands);

        Refresh();
    }

    public void Open()
    {
        Query = string.Empty;
        IsOpen = true;
        Refresh();
    }

    public void Close()
    {
        IsOpen = false;
        Query = string.Empty;
    }

    public void MoveSelection(int delta)
    {
        if (VisibleCommands.Count == 0)
            return;

        var currentIndex = SelectedCommand is null
            ? -1
            : VisibleCommands.IndexOf(SelectedCommand);

        var nextIndex = currentIndex + delta;

        if (nextIndex < 0)
            nextIndex = VisibleCommands.Count - 1;

        if (nextIndex >= VisibleCommands.Count)
            nextIndex = 0;

        SelectedCommand = VisibleCommands[nextIndex];
    }

    public void ExecuteSelected()
    {
        if (SelectedCommand?.Command?.CanExecute(null) == true)
        {
            SelectedCommand.Command.Execute(null);
            Close();
        }
    }

    private void Refresh()
    {
        var filtered = string.IsNullOrWhiteSpace(Query)
            ? _allCommands
            : _allCommands
                .Where(c =>
                    c.Title.Contains(Query, StringComparison.OrdinalIgnoreCase) ||
                    c.Description.Contains(Query, StringComparison.OrdinalIgnoreCase))
                .ToList();

        VisibleCommands.Clear();

        foreach (var command in filtered)
            VisibleCommands.Add(command);

        SelectedCommand = VisibleCommands.FirstOrDefault();
    }
}
