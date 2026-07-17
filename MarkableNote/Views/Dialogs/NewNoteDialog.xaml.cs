using CommunityToolkit.Mvvm.ComponentModel;
using System.Windows;

namespace MarkableNote.Views.Dialogs;

public partial class NewNoteDialog : Window
{
    public NewNoteDialog()
    {
        InitializeComponent();

        DataContext = new NewNoteDialogViewModel();

        Loaded += (_, _) =>
        {
            TitleTextBox.Focus();
            TitleTextBox.SelectAll();
        };
    }

    public string NoteTitle =>
        DataContext is NewNoteDialogViewModel vm
            ? vm.Title
            : string.Empty;

    public List<string> Tags =>
        DataContext is NewNoteDialogViewModel vm
            ? vm.TagsText
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Where(t => !string.IsNullOrWhiteSpace(t))
                .ToList()
            : [];

    private void CreateButton_OnClick(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(NoteTitle))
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

    private sealed partial class NewNoteDialogViewModel : ObservableObject
    {
        [ObservableProperty] private string _title = string.Empty;
        [ObservableProperty] private string _tagsText = string.Empty;
    }
}
