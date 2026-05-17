using CommunityToolkit.Mvvm.ComponentModel;
using System.Windows;

namespace MarkableNote.Views.Dialogs;

public partial class RenameNoteDialog : Window
{
    public RenameNoteDialog(string currentTitle)
    {
        InitializeComponent();

        var viewModel = new RenameNoteDialogViewModel
        {
            NewTitle = currentTitle
        };

        DataContext = viewModel;

        Loaded += (_, _) =>
        {
            TitleTextBox.Focus();
            TitleTextBox.SelectAll();
        };
    }

    public string NewTitle =>
        DataContext is RenameNoteDialogViewModel vm
            ? vm.NewTitle
            : string.Empty;

    private void RenameButton_OnClick(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(NewTitle))
        {
            MessageBox.Show(
                "Title cannot be empty.",
                "MarkableNote",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);

            return;
        }

        DialogResult = true;
    }

    private sealed partial class RenameNoteDialogViewModel : ObservableObject
    {
        [ObservableProperty] private string _newTitle = string.Empty;
    }
}
