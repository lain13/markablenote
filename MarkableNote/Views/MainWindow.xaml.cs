using MarkableNote.Core.Models;
using MarkableNote.Controls;
using MarkableNote.ViewModels;
using MarkableNote.Services;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Threading;
using OpenFileDialog = Microsoft.Win32.OpenFileDialog;
using SaveFileDialog = Microsoft.Win32.SaveFileDialog;

namespace MarkableNote.Views;

public partial class MainWindow : Window
{
    private bool _isSynchronizingScroll;

    public MainWindow()
    {
        InitializeComponent();

        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        PreviewKeyDown += OnPreviewKeyDown;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel vm)
            return;

        vm.PropertyChanged += MainViewModel_OnPropertyChanged;
        vm.Editor.PropertyChanged += Editor_OnPropertyChanged;
        vm.CommandPalette.PropertyChanged += ModalOverlay_OnPropertyChanged;
        vm.QuickOpen.PropertyChanged += ModalOverlay_OnPropertyChanged;
        vm.Settings.PropertyChanged += Settings_OnPropertyChanged;
        ThemeManager.Apply(vm.Settings.Theme);
        ApplyPaneLayout(vm);

        if (vm.HasOpenWorkspace)
            SearchBox.Focus();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel vm)
            return;

        vm.PropertyChanged -= MainViewModel_OnPropertyChanged;
        vm.Editor.PropertyChanged -= Editor_OnPropertyChanged;
        vm.CommandPalette.PropertyChanged -= ModalOverlay_OnPropertyChanged;
        vm.QuickOpen.PropertyChanged -= ModalOverlay_OnPropertyChanged;
        vm.Settings.PropertyChanged -= Settings_OnPropertyChanged;
    }

    private void MainViewModel_OnPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (sender is not MainViewModel vm)
            return;

        if (e.PropertyName is nameof(MainViewModel.IsNavigationPaneVisible) or
            nameof(MainViewModel.IsNoteListPaneVisible) or
            nameof(MainViewModel.IsZenMode))
        {
            ApplyPaneLayout(vm);
        }
    }

    private void Settings_OnPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SettingsViewModel.Theme) &&
            DataContext is MainViewModel vm)
        {
            ThemeManager.Apply(vm.Settings.Theme);
        }
    }

    private async void Editor_OnPropertyChanged(
        object? sender,
        PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(EditorViewModel.LayoutMode) ||
            sender is not EditorViewModel editor ||
            !editor.ShowsEditor)
        {
            return;
        }

        // ColumnDefinition bindings are applied during the next layout pass.
        // Monaco was initialized while its Read-mode column had zero width, so
        // explicitly lay it out after the editor column becomes visible.
        await Dispatcher.InvokeAsync(() => { }, DispatcherPriority.Loaded);

        if (!editor.ShowsEditor)
            return;

        await EditorControl.LayoutEditorAsync();
        await EditorControl.FocusEditorAsync();
    }

    private async void ModalOverlay_OnPropertyChanged(
        object? sender,
        PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(CommandPaletteViewModel.IsOpen) ||
            DataContext is not MainViewModel vm ||
            vm.CommandPalette.IsOpen ||
            vm.QuickOpen.IsOpen ||
            !vm.Editor.ShowsEditor)
        {
            return;
        }

        // Restore Monaco after the overlay closes and its native WebView2 child
        // becomes visible again.
        await Dispatcher.InvokeAsync(() => { }, DispatcherPriority.Loaded);
        await EditorControl.LayoutEditorAsync();
        await EditorControl.FocusEditorAsync();
    }

    private void ApplyPaneLayout(MainViewModel vm)
    {
        if (!vm.IsNavigationPaneVisible && NavigationColumn.ActualWidth > 0)
            vm.Settings.SidebarWidth = NavigationColumn.ActualWidth;

        if (!vm.IsNoteListPaneVisible && NoteListColumn.ActualWidth > 0)
            vm.Settings.NoteListWidth = NoteListColumn.ActualWidth;

        NavigationColumn.Width = vm.IsNavigationPaneVisible && !vm.IsZenMode
            ? new GridLength(Math.Max(160, vm.Settings.SidebarWidth))
            : new GridLength(0);
        NavigationSplitterColumn.Width = vm.IsNavigationPaneVisible && !vm.IsZenMode
            ? new GridLength(5)
            : new GridLength(0);

        NoteListColumn.Width = vm.IsNoteListPaneVisible && !vm.IsZenMode
            ? new GridLength(Math.Max(220, vm.Settings.NoteListWidth))
            : new GridLength(0);
        NoteListSplitterColumn.Width = vm.IsNoteListPaneVisible && !vm.IsZenMode
            ? new GridLength(5)
            : new GridLength(0);
    }

    private void PaneSplitter_OnDragCompleted(object sender, DragCompletedEventArgs e)
    {
        if (DataContext is not MainViewModel vm)
            return;

        if (NavigationColumn.ActualWidth > 0)
            vm.Settings.SidebarWidth = NavigationColumn.ActualWidth;

        if (NoteListColumn.ActualWidth > 0)
            vm.Settings.NoteListWidth = NoteListColumn.ActualWidth;
    }

    private void ResetPanels_OnClick(object sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel vm)
            return;

        vm.Settings.SidebarWidth = 220;
        vm.Settings.NoteListWidth = 340;
        vm.IsNavigationPaneVisible = true;
        vm.IsNoteListPaneVisible = true;
        ApplyPaneLayout(vm);
    }

    private void Exit_OnClick(object sender, RoutedEventArgs e) =>
        Application.Current.Shutdown();

    private void About_OnClick(object sender, RoutedEventArgs e)
    {
        MessageBox.Show(
            this,
            "MarkableNote\n\nA local, Markdown-based notes application for Windows.",
            "About MarkableNote",
            MessageBoxButton.OK,
            MessageBoxImage.Information);
    }

    private void Settings_OnClick(object sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel vm) return;
        new Dialogs.SettingsDialog { Owner = this, DataContext = vm.Settings }.ShowDialog();
    }

    private void OpenRecoveryFolder_OnClick(object sender, RoutedEventArgs e) =>
        CrashRecoveryService.OpenRecoveryDirectory();

    private async void ImportMarkdown_OnClick(object sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel vm) return;
        var dialog = new OpenFileDialog
        {
            Title = "Import Markdown notes",
            Filter = "Markdown files (*.md)|*.md",
            Multiselect = true
        };
        if (dialog.ShowDialog(this) == true)
            await vm.ImportMarkdownAsync(dialog.FileNames);
    }

    private async void ExportMarkdown_OnClick(object sender, RoutedEventArgs e) =>
        await ExportCurrentNoteAsync(NoteExportFormat.Markdown, "Markdown file (*.md)|*.md", ".md");

    private async void ExportHtml_OnClick(object sender, RoutedEventArgs e) =>
        await ExportCurrentNoteAsync(NoteExportFormat.Html, "HTML file (*.html)|*.html", ".html");

    private async Task ExportCurrentNoteAsync(NoteExportFormat format, string filter, string extension)
    {
        if (DataContext is not MainViewModel vm || vm.Editor.CurrentNote is null) return;
        var dialog = new SaveFileDialog
        {
            Title = "Export note",
            Filter = filter,
            DefaultExt = extension,
            FileName = vm.Editor.CurrentNote.FileName + extension
        };
        if (dialog.ShowDialog(this) == true)
            await vm.ExportCurrentNoteAsync(dialog.FileName, format);
    }

    private async void ExportPdf_OnClick(object sender, RoutedEventArgs e)
    {
        if (DataContext is not MainViewModel vm || vm.Editor.CurrentNote is null) return;
        var dialog = new SaveFileDialog
        {
            Title = "Export note as PDF",
            Filter = "PDF file (*.pdf)|*.pdf",
            DefaultExt = ".pdf",
            FileName = vm.Editor.CurrentNote.FileName + ".pdf"
        };
        if (dialog.ShowDialog(this) != true) return;
        if (await PreviewControl.PrintToPdfAsync(dialog.FileName))
            vm.Editor.SetStatus($"Exported {System.IO.Path.GetFileName(dialog.FileName)}");
        else
            vm.Editor.SetStatus("PDF export is unavailable until preview is ready");
    }

    private void NotesListBox_OnSelectionChanged(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (DataContext is MainViewModel vm)
            vm.SetSelectedNotes(NotesListBox.SelectedItems.OfType<Note>());
    }

    private async void Editor_OnAttachmentReceived(
        object? sender,
        AttachmentReceivedEventArgs e)
    {
        if (DataContext is not MainViewModel vm)
            return;

        var markdown = await vm.ImportAttachmentAsync(
            e.FileName,
            e.ContentType,
            e.Content);
        if (!string.IsNullOrWhiteSpace(markdown))
            await EditorControl.InsertTextAsync(markdown);
    }

    private async void Preview_OnLinkActivated(
        object? sender,
        LinkActivatedEventArgs e)
    {
        if (DataContext is MainViewModel vm)
            await vm.ActivatePreviewLinkAsync(e.Target);
    }

    private async void Preview_OnTaskToggled(
        object? sender,
        TaskToggledEventArgs e)
    {
        if (DataContext is MainViewModel vm)
            await vm.SetTaskCheckedAsync(e.Index, e.IsChecked);
    }

    private async void Editor_OnScrollRatioChanged(
        object? sender,
        ScrollRatioChangedEventArgs e)
    {
        if (_isSynchronizingScroll ||
            DataContext is not MainViewModel { Editor.IsSplit: true })
        {
            return;
        }

        _isSynchronizingScroll = true;
        try { await PreviewControl.SetScrollRatioAsync(e.Ratio); }
        finally { _isSynchronizingScroll = false; }
    }

    private async void Preview_OnScrollRatioChanged(
        object? sender,
        ScrollRatioChangedEventArgs e)
    {
        if (_isSynchronizingScroll ||
            DataContext is not MainViewModel { Editor.IsSplit: true })
        {
            return;
        }

        _isSynchronizingScroll = true;
        try { await EditorControl.SetScrollRatioAsync(e.Ratio); }
        finally { _isSynchronizingScroll = false; }
    }

    private async void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (DataContext is not MainViewModel vm)
            return;

        // Command palette takes keyboard priority when open.
        if (vm.QuickOpen.IsOpen)
        {
            switch (e.Key)
            {
                case Key.Escape: vm.QuickOpen.Close(); e.Handled = true; return;
                case Key.Enter: await vm.AcceptQuickOpenAsync(); e.Handled = true; return;
                case Key.Down: vm.QuickOpen.MoveSelection(1); e.Handled = true; return;
                case Key.Up: vm.QuickOpen.MoveSelection(-1); e.Handled = true; return;
            }
        }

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
                    vm.OpenQuickOpen();
                    QuickOpenSearchBox.Focus();
                    QuickOpenSearchBox.SelectAll();
                    e.Handled = true;
                    break;

                case Key.E:
                    vm.ToggleEditMode();
                    e.Handled = true;
                    break;

                case Key.B:
                    vm.ToggleNavigationPane();
                    e.Handled = true;
                    break;
            }
        }
        else
        {
            switch (e.Key)
            {
                case Key.F11:
                    vm.ToggleZenMode();
                    e.Handled = true;
                    break;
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
