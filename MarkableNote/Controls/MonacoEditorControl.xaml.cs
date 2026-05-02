using MarkableNote.Models;
using MarkableNote.ViewModels;
using Microsoft.Web.WebView2.Core;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;

namespace MarkableNote.Controls;

public partial class MonacoEditorControl : UserControl
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private bool _isWebViewInitialized;
    private bool _isApplyingContentFromHost;

    public MonacoEditorControl()
    {
        InitializeComponent();

        Loaded += OnLoaded;
        DataContextChanged += OnDataContextChanged;
    }

    private EditorViewModel? ViewModel => DataContext as EditorViewModel;

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (_isWebViewInitialized)
            return;

        _isWebViewInitialized = true;

        await InitializeWebViewAsync();
    }

    private async void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (ViewModel is not null && _isWebViewInitialized)
        {
            await SetContentAsync(ViewModel.CurrentContent);
        }
    }

    private async Task InitializeWebViewAsync()
    {
        await EditorWebView.EnsureCoreWebView2Async();

        EditorWebView.CoreWebView2.WebMessageReceived += OnWebMessageReceived;

        var editorPath = Path.Combine(
            AppContext.BaseDirectory,
            "Assets",
            "webview",
            "editor.html");

        if (!File.Exists(editorPath))
        {
            MessageBox.Show(
                $"Editor host page not found:\n{editorPath}",
                "MarkableNote",
                MessageBoxButton.OK,
                MessageBoxImage.Error);

            return;
        }

        EditorWebView.Source = new Uri(editorPath);
    }

    private void OnWebMessageReceived(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        var json = e.WebMessageAsJson;

        WebViewMessage? baseMessage;
        try
        {
            baseMessage = JsonSerializer.Deserialize<WebViewMessage>(json, JsonOptions);
        }
        catch
        {
            return;
        }

        if (baseMessage is null || string.IsNullOrWhiteSpace(baseMessage.Type))
            return;

        switch (baseMessage.Type)
        {
            case "editorReady":
                HandleEditorReady();
                break;

            case "contentChanged":
                HandleContentChanged(json);
                break;

            case "cursorMoved":
                HandleCursorMoved(json);
                break;
        }
    }

    private async void HandleEditorReady()
    {
        ViewModel?.MarkEditorReady();

        if (ViewModel is not null)
        {
            await SetThemeAsync(ViewModel.EditorTheme);
            await SetReadOnlyAsync(ViewModel.IsReadOnly);
            await SetContentAsync(ViewModel.CurrentContent);
            await FocusEditorAsync();
        }
    }

    private void HandleContentChanged(string json)
    {
        if (_isApplyingContentFromHost)
            return;

        var message = JsonSerializer.Deserialize<ContentChangedMessage>(json, JsonOptions);
        if (message is null)
            return;

        ViewModel?.UpdateContentFromEditor(message.Content);
    }

    private void HandleCursorMoved(string json)
    {
        var message = JsonSerializer.Deserialize<CursorMovedMessage>(json, JsonOptions);
        if (message is null)
            return;

        ViewModel?.UpdateCursorPosition(message.Line, message.Column);
    }

    public async Task SetContentAsync(string markdown)
    {
        if (EditorWebView.CoreWebView2 is null)
            return;

        _isApplyingContentFromHost = true;

        try
        {
            var json = JsonSerializer.Serialize(markdown ?? string.Empty);
            await EditorWebView.ExecuteScriptAsync($"window.setContent({json});");
        }
        finally
        {
            _isApplyingContentFromHost = false;
        }
    }

    public async Task<string> GetContentAsync()
    {
        if (EditorWebView.CoreWebView2 is null)
            return string.Empty;

        var result = await EditorWebView.ExecuteScriptAsync("window.getContent();");

        try
        {
            return JsonSerializer.Deserialize<string>(result) ?? string.Empty;
        }
        catch
        {
            return string.Empty;
        }
    }

    public async Task SetThemeAsync(string theme)
    {
        if (EditorWebView.CoreWebView2 is null)
            return;

        var safeTheme = string.IsNullOrWhiteSpace(theme) ? "vs-dark" : theme;
        var json = JsonSerializer.Serialize(safeTheme);

        await EditorWebView.ExecuteScriptAsync($"window.setTheme({json});");
    }

    public async Task SetReadOnlyAsync(bool readOnly)
    {
        if (EditorWebView.CoreWebView2 is null)
            return;

        var value = readOnly ? "true" : "false";
        await EditorWebView.ExecuteScriptAsync($"window.setReadOnly({value});");
    }

    public async Task FocusEditorAsync()
    {
        if (EditorWebView.CoreWebView2 is null)
            return;

        await EditorWebView.ExecuteScriptAsync("window.focusEditor();");
    }
}
