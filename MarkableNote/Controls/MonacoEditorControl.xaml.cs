using MarkableNote.Models;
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
    private bool _isUpdatingTextFromEditor;

    public MonacoEditorControl()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    public static readonly DependencyProperty TextProperty =
        DependencyProperty.Register(
            nameof(Text),
            typeof(string),
            typeof(MonacoEditorControl),
            new FrameworkPropertyMetadata(
                string.Empty,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault,
                OnTextChanged));

    public string Text
    {
        get => (string)GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }

    public static readonly DependencyProperty EditorThemeProperty =
        DependencyProperty.Register(
            nameof(EditorTheme),
            typeof(string),
            typeof(MonacoEditorControl),
            new PropertyMetadata("vs-dark", OnEditorThemeChanged));

    public string EditorTheme
    {
        get => (string)GetValue(EditorThemeProperty);
        set => SetValue(EditorThemeProperty, value);
    }

    public static readonly DependencyProperty IsReadOnlyProperty =
        DependencyProperty.Register(
            nameof(IsReadOnly),
            typeof(bool),
            typeof(MonacoEditorControl),
            new PropertyMetadata(false, OnIsReadOnlyChanged));

    public bool IsReadOnly
    {
        get => (bool)GetValue(IsReadOnlyProperty);
        set => SetValue(IsReadOnlyProperty, value);
    }

    public static readonly DependencyProperty IsEditorReadyProperty =
        DependencyProperty.Register(
            nameof(IsEditorReady),
            typeof(bool),
            typeof(MonacoEditorControl),
            new FrameworkPropertyMetadata(
                false,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

    public bool IsEditorReady
    {
        get => (bool)GetValue(IsEditorReadyProperty);
        set => SetValue(IsEditorReadyProperty, value);
    }

    public static readonly DependencyProperty CursorLineProperty =
        DependencyProperty.Register(
            nameof(CursorLine),
            typeof(int),
            typeof(MonacoEditorControl),
            new FrameworkPropertyMetadata(
                1,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

    public int CursorLine
    {
        get => (int)GetValue(CursorLineProperty);
        set => SetValue(CursorLineProperty, value);
    }

    public static readonly DependencyProperty CursorColumnProperty =
        DependencyProperty.Register(
            nameof(CursorColumn),
            typeof(int),
            typeof(MonacoEditorControl),
            new FrameworkPropertyMetadata(
                1,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

    public int CursorColumn
    {
        get => (int)GetValue(CursorColumnProperty);
        set => SetValue(CursorColumnProperty, value);
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (_isWebViewInitialized)
            return;

        _isWebViewInitialized = true;
        await InitializeWebViewAsync();
    }

    private static void OnTextChanged(
        DependencyObject d,
        DependencyPropertyChangedEventArgs e)
    {
        if (d is not MonacoEditorControl control)
            return;

        if (control._isUpdatingTextFromEditor)
            return;

        var text = e.NewValue as string ?? string.Empty;
        _ = control.SetContentAsync(text);
    }

    private static void OnEditorThemeChanged(
        DependencyObject d,
        DependencyPropertyChangedEventArgs e)
    {
        if (d is not MonacoEditorControl control)
            return;

        var theme = e.NewValue as string ?? "vs-dark";
        _ = control.SetThemeAsync(theme);
    }

    private static void OnIsReadOnlyChanged(
        DependencyObject d,
        DependencyPropertyChangedEventArgs e)
    {
        if (d is not MonacoEditorControl control)
            return;

        var readOnly = e.NewValue is true;
        _ = control.SetReadOnlyAsync(readOnly);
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

    private void OnWebMessageReceived(
        object? sender,
        CoreWebView2WebMessageReceivedEventArgs e)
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
        SetCurrentValue(IsEditorReadyProperty, true);

        await SetThemeAsync(EditorTheme);
        await SetReadOnlyAsync(IsReadOnly);
        await SetContentAsync(Text);
        await FocusEditorAsync();
    }

    private void HandleContentChanged(string json)
    {
        if (_isApplyingContentFromHost)
            return;

        var message = JsonSerializer.Deserialize<ContentChangedMessage>(json, JsonOptions);
        if (message is null)
            return;

        _isUpdatingTextFromEditor = true;

        try
        {
            SetCurrentValue(TextProperty, message.Content);
        }
        finally
        {
            _isUpdatingTextFromEditor = false;
        }
    }

    private void HandleCursorMoved(string json)
    {
        var message = JsonSerializer.Deserialize<CursorMovedMessage>(json, JsonOptions);
        if (message is null)
            return;

        SetCurrentValue(CursorLineProperty, message.Line);
        SetCurrentValue(CursorColumnProperty, message.Column);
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
