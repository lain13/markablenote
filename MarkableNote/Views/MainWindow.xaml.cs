using MarkableNote.Core.Models;
using MarkableNote.ViewModels;
using System.Windows;
using System.Windows.Input;

namespace MarkableNote.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        Loaded += OnLoaded;
        PreviewKeyDown += OnPreviewKeyDown;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        SearchBox.Focus();
    }

    private async void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (DataContext is not MainViewModel vm)
            return;

        // Command palette takes keyboard priority when open.
        if (vm.CommandPalette.IsOpen)
        {
            switch (e.Key)
            {
                case Key.Escape:
                    vm.CommandPalette.Close();
                    e.Handled = true;
                    return;

                case Key.Enter:
                    vm.CommandPalette.ExecuteSelected();
                    e.Handled = true;
                    return;

                case Key.Down:
                    vm.CommandPalette.MoveSelection(1);
                    e.Handled = true;
                    return;

                case Key.Up:
                    vm.CommandPalette.MoveSelection(-1);
                    e.Handled = true;
                    return;
            }
        }

        // Ctrl+Shift+P: open command palette (must be checked before Ctrl+P).
        if ((Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control &&
            (Keyboard.Modifiers & ModifierKeys.Shift) == ModifierKeys.Shift &&
            e.Key == Key.P)
        {
            vm.OpenCommandPalette();
            CommandPaletteSearchBox.Focus();
            CommandPaletteSearchBox.SelectAll();
            e.Handled = true;
            return;
        }

        if ((Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
        {
            switch (e.Key)
            {
                case Key.N:
                    await vm.CreateNewNoteAsync();
                    e.Handled = true;
                    break;

                case Key.F:
                    SearchBox.Focus();
                    SearchBox.SelectAll();
                    e.Handled = true;
                    break;

                case Key.S:
                    await vm.SaveCurrentNoteAsync();
                    e.Handled = true;
                    break;

                case Key.O:
                    await vm.ChooseVaultAsync();
                    e.Handled = true;
                    break;

                case Key.P:
                    vm.TogglePreview();
                    e.Handled = true;
                    break;
            }
        }
        else
        {
            switch (e.Key)
            {
                case Key.F2:
                    await vm.RenameCurrentNoteAsync();
                    e.Handled = true;
                    break;

                case Key.Delete:
                    await vm.DeleteCurrentNoteAsync();
                    e.Handled = true;
                    break;

                case Key.Escape when SearchBox.IsKeyboardFocusWithin:
                    if (!string.IsNullOrEmpty(vm.NoteList.SearchQuery))
                    {
                        vm.NoteList.ClearSearch();
                        e.Handled = true;
                    }
                    break;
            }
        }
    }

    private void TagTree_OnSelectedItemChanged(
        object sender,
        RoutedPropertyChangedEventArgs<object> e)
    {
        if (DataContext is not MainViewModel vm)
            return;

        if (e.NewValue is Tag selectedTag)
            vm.TagTree.SelectedTag = selectedTag;
    }
}
