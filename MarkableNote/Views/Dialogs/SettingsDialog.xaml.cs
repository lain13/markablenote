using System.Windows;

namespace MarkableNote.Views.Dialogs;

public partial class SettingsDialog : Window
{
    public SettingsDialog() => InitializeComponent();

    private void Close_OnClick(object sender, RoutedEventArgs e) => Close();
}
