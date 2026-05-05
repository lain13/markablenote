using MarkableNote.Core.Models;
using MarkableNote.ViewModels;
using System.Windows;
using System.Windows.Controls;

namespace MarkableNote.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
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
