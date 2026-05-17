using CommunityToolkit.Mvvm.Input;
using MarkableNote.ViewModels;

namespace MarkableNote.Tests.ViewModels;

public class CommandPaletteViewModelTests
{
    [Fact]
    public void Query_FiltersVisibleCommands()
    {
        var vm = new CommandPaletteViewModel();

        vm.SetCommands(
        [
            new CommandPaletteItemViewModel
            {
                Title = "Open Vault",
                Description = "Open folder",
                Command = new RelayCommand(() => { })
            },
            new CommandPaletteItemViewModel
            {
                Title = "Save Current Note",
                Description = "Save note",
                Command = new RelayCommand(() => { })
            }
        ]);

        vm.Query = "save";

        var item = Assert.Single(vm.VisibleCommands);
        Assert.Equal("Save Current Note", item.Title);
    }

    [Fact]
    public void MoveSelection_MovesSelectedCommand()
    {
        var vm = new CommandPaletteViewModel();

        vm.SetCommands(
        [
            new CommandPaletteItemViewModel
            {
                Title = "A",
                Command = new RelayCommand(() => { })
            },
            new CommandPaletteItemViewModel
            {
                Title = "B",
                Command = new RelayCommand(() => { })
            }
        ]);

        Assert.Equal("A", vm.SelectedCommand?.Title);

        vm.MoveSelection(1);

        Assert.Equal("B", vm.SelectedCommand?.Title);
    }
}
