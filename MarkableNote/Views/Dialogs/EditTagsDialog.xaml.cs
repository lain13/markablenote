using CommunityToolkit.Mvvm.ComponentModel;
using System.Windows;

namespace MarkableNote.Views.Dialogs;

public partial class EditTagsDialog : Window
{
    public EditTagsDialog(IEnumerable<string> tags)
    {
        InitializeComponent();

        DataContext = new EditTagsDialogViewModel
        {
            TagsText = string.Join(", ", tags)
        };

        Loaded += (_, _) =>
        {
            TagsTextBox.Focus();
            TagsTextBox.SelectAll();
        };
    }

    public string TagsText =>
        DataContext is EditTagsDialogViewModel vm
            ? vm.TagsText
            : string.Empty;

    private void SaveButton_OnClick(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
    }

    private sealed partial class EditTagsDialogViewModel : ObservableObject
    {
        [ObservableProperty] private string _tagsText = string.Empty;
    }
}
