using MarkableNote.Models;
using Microsoft.Web.WebView2.Core;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;

namespace MarkableNote.Controls;

public partial class MonacoEditorControl : UserControl
{
    public event EventHandler<AttachmentReceivedEventArgs>? AttachmentReceived;
    public event EventHandler<ScrollRatioChangedEventArgs>? ScrollRatioChanged;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private bool _isWebViewInitialized;
    private bool _messageHandlerAttached;
    private bool _isApplyingContentFromHost;
    private bool _isUpdatingTextFromEditor;
    private CancellationTokenSource? _readyTimeoutCts;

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

    public static readonly DependencyProperty EditorFontSizeProperty =
        DependencyProperty.Register(
            nameof(EditorFontSize),
            typeof(double),
            typeof(MonacoEditorControl),
            new PropertyMetadata(14d, OnEditorFontSizeChanged));

    public double EditorFontSize
    {
        get => (double)GetValue(EditorFontSizeProperty);
        set => SetValue(EditorFontSizeProperty, value);
    }

    private static void OnEditorFontSizeChanged(
        DependencyObject d,
        DependencyPropertyChangedEventArgs e)
    {
        if (d is MonacoEditorControl control && e.NewValue is double size)
            _ = control.SetFontSizeAsync(size);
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
        SetCurrentValue(IsEditorReadyProperty, false);
        InitializationErrorPanel.Visibility = Visibility.Collapsed;
        EditorWebView.Visibility = Visibility.Visible;

        try
        {
            var editorPath = Path.Combine(
                AppContext.BaseDirectory,
                "Assets",
                "webview",
                "editor.html");
            var monacoLoaderPath = Path.Combine(
                AppContext.BaseDirectory,
                "Assets",
                "monaco",
                "vs",
                "loader.js");

            if (!File.Exists(editorPath))
                throw new FileNotFoundException("Editor host page is missing.", editorPath);

            if (!File.Exists(monacoLoaderPath))
                throw new FileNotFoundException(
                    "Monaco Editor assets are missing. Run npm run copy:monaco and rebuild.",
                    monacoLoaderPath);

            await EditorWebView.EnsureCoreWebView2Async();

            if (!_messageHandlerAttached)
            {
                EditorWebView.CoreWebView2.WebMessageReceived += OnWebMessageReceived;
                EditorWebView.NavigationCompleted += EditorWebView_OnNavigationCompleted;
                EditorWebView.CoreWebView2.ProcessFailed += CoreWebView2_OnProcessFailed;
                _messageHandlerAttached = true;
            }

            _readyTimeoutCts?.Cancel();
            _readyTimeoutCts?.Dispose();
            _readyTimeoutCts = new CancellationTokenSource();
            _ = WatchForReadyTimeoutAsync(_readyTimeoutCts.Token);

            EditorWebView.Source = new Uri(editorPath);
        }
        catch (Exception ex)
        {
            _isWebViewInitialized = false;
            ShowInitializationError(DescribeInitializationFailure(ex));
        }
    }

    private void EditorWebView_OnNavigationCompleted(
        object? sender,
        CoreWebView2NavigationCompletedEventArgs e)
    {
        if (!e.IsSuccess)
        {
            ShowInitializationError(
                $"The editor page failed to load ({e.WebErrorStatus}).");
        }
    }

    private void CoreWebView2_OnProcessFailed(
        object? sender,
        CoreWebView2ProcessFailedEventArgs e)
    {
        SetCurrentValue(IsEditorReadyProperty, false);
        _isWebViewInitialized = false;
        ShowInitializationError($"The WebView2 process stopped ({e.ProcessFailedKind}).");
    }

    private async Task WatchForReadyTimeoutAsync(CancellationToken ct)
    {
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(12), ct);
            if (!IsEditorReady)
            {
                ShowInitializationError(
                    "WebView2 loaded, but Monaco did not report that it was ready. " +
                    "Verify the bundled Monaco assets and retry.");
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            // The editor became ready or another initialization attempt started.
        }
    }

    private static string DescribeInitializationFailure(Exception ex)
    {
        if (ex is FileNotFoundException fileNotFound)
            return fileNotFound.Message + Environment.NewLine + fileNotFound.FileName;

        return "WebView2 could not be initialized. Ensure the Microsoft Edge " +
               $"WebView2 Runtime is installed, then retry.{Environment.NewLine}{ex.Message}";
    }

    private void ShowInitializationError(string message)
    {
        EditorWebView.Visibility = Visibility.Collapsed;
        InitializationErrorText.Text = message;
        InitializationErrorPanel.Visibility = Visibility.Visible;
    }

    private async void RetryInitialization_OnClick(object sender, RoutedEventArgs e)
    {
        _isWebViewInitialized = true;
        await InitializeWebViewAsync();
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

            case "attachmentReceived":
                HandleAttachmentReceived(json);
                break;

            case "scrollChanged":
                HandleScrollChanged(json);
                break;
        }
    }

    private async void HandleEditorReady()
    {
        _readyTimeoutCts?.Cancel();
        InitializationErrorPanel.Visibility = Visibility.Collapsed;
        SetCurrentValue(IsEditorReadyProperty, true);

        await SetThemeAsync(EditorTheme);
        await SetReadOnlyAsync(IsReadOnly);
        await SetFontSizeAsync(EditorFontSize);
        await SetContentAsync(Text);
        await LayoutEditorAsync();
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

    private void HandleAttachmentReceived(string json)
    {
        try
        {
            var message = JsonSerializer.Deserialize<AttachmentReceivedMessage>(json, JsonOptions);
            if (message is null || string.IsNullOrWhiteSpace(message.Data))
                return;

            var content = Convert.FromBase64String(message.Data);
            AttachmentReceived?.Invoke(
                this,
                new AttachmentReceivedEventArgs(
                    message.FileName,
                    message.ContentType,
                    content));
        }
        catch (FormatException)
        {
            // Ignore malformed browser messages.
        }
    }

    private void HandleScrollChanged(string json)
    {
        var message = JsonSerializer.Deserialize<ScrollRatioMessage>(json, JsonOptions);
        if (message is not null)
            ScrollRatioChanged?.Invoke(this, new ScrollRatioChangedEventArgs(message.Ratio));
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

    public async Task SetFontSizeAsync(double size)
    {
        if (EditorWebView.CoreWebView2 is null)
            return;

        var safeSize = Math.Clamp(size, 10, 40)
            .ToString(System.Globalization.CultureInfo.InvariantCulture);
        await EditorWebView.ExecuteScriptAsync($"window.setFontSize({safeSize});");
    }

    public async Task FocusEditorAsync()
    {
        if (EditorWebView.CoreWebView2 is null)
            return;

        await EditorWebView.ExecuteScriptAsync("window.focusEditor();");
    }

    public async Task LayoutEditorAsync()
    {
        if (EditorWebView.CoreWebView2 is null || !IsEditorReady)
            return;

        await EditorWebView.ExecuteScriptAsync("window.layoutEditor();");
    }

    public async Task InsertTextAsync(string text)
    {
        if (EditorWebView.CoreWebView2 is null)
            return;

        var json = JsonSerializer.Serialize(text ?? string.Empty);
        await EditorWebView.ExecuteScriptAsync($"window.insertText({json});");
    }

    public async Task SetScrollRatioAsync(double ratio)
    {
        if (EditorWebView.CoreWebView2 is null)
            return;

        await EditorWebView.ExecuteScriptAsync(
            $"window.setScrollRatio({Math.Clamp(ratio, 0, 1).ToString(System.Globalization.CultureInfo.InvariantCulture)});");
    }
}
