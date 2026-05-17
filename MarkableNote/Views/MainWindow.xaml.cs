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

        if ((Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
        {
            switch (e.Key)
            {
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
        else if (e.Key == Key.Escape && SearchBox.IsKeyboardFocusWithin)
        {
            if (!string.IsNullOrEmpty(vm.NoteList.SearchQuery))
            {
                vm.NoteList.ClearSearch();
                e.Handled = true;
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
