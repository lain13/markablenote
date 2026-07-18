using MarkableNote.Models;
using Microsoft.Web.WebView2.Core;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;

namespace MarkableNote.Controls;

public partial class MarkdownPreviewControl : UserControl
{
    public event EventHandler<LinkActivatedEventArgs>? LinkActivated;
    public event EventHandler<TaskToggledEventArgs>? TaskToggled;
    public event EventHandler<ScrollRatioChangedEventArgs>? ScrollRatioChanged;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private bool _isWebViewInitialized;
    private string _pendingHtml = string.Empty;
    private string _pendingTheme = "dark";

    public MarkdownPreviewControl()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    public static readonly DependencyProperty HtmlProperty =
        DependencyProperty.Register(
            nameof(Html),
            typeof(string),
            typeof(MarkdownPreviewControl),
            new PropertyMetadata(string.Empty, OnHtmlChanged));

    public string Html
    {
        get => (string)GetValue(HtmlProperty);
        set => SetValue(HtmlProperty, value);
    }

    public static readonly DependencyProperty PreviewThemeProperty =
        DependencyProperty.Register(
            nameof(PreviewTheme),
            typeof(string),
            typeof(MarkdownPreviewControl),
            new PropertyMetadata("dark", OnPreviewThemeChanged));

    public string PreviewTheme
    {
        get => (string)GetValue(PreviewThemeProperty);
        set => SetValue(PreviewThemeProperty, value);
    }

    public static readonly DependencyProperty IsPreviewReadyProperty =
        DependencyProperty.Register(
            nameof(IsPreviewReady),
            typeof(bool),
            typeof(MarkdownPreviewControl),
            new FrameworkPropertyMetadata(
                false,
                FrameworkPropertyMetadataOptions.BindsTwoWayByDefault));

    public bool IsPreviewReady
    {
        get => (bool)GetValue(IsPreviewReadyProperty);
        set => SetValue(IsPreviewReadyProperty, value);
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (_isWebViewInitialized)
            return;

        _isWebViewInitialized = true;
        await InitializeWebViewAsync();
    }

    private static void OnHtmlChanged(
        DependencyObject d,
        DependencyPropertyChangedEventArgs e)
    {
        if (d is not MarkdownPreviewControl control)
            return;

        var html = e.NewValue as string ?? string.Empty;
        control._pendingHtml = html;
        _ = control.SetHtmlAsync(html);
    }

    private static void OnPreviewThemeChanged(
        DependencyObject d,
        DependencyPropertyChangedEventArgs e)
    {
        if (d is not MarkdownPreviewControl control)
            return;

        var theme = e.NewValue as string ?? "dark";
        control._pendingTheme = theme;
        _ = control.SetThemeAsync(theme);
    }

    private async Task InitializeWebViewAsync()
    {
        await PreviewWebView.EnsureCoreWebView2Async();

        PreviewWebView.CoreWebView2.WebMessageReceived += OnWebMessageReceived;

        var previewPath = Path.Combine(
            AppContext.BaseDirectory,
            "Assets",
            "webview",
            "preview.html");

        if (!File.Exists(previewPath))
        {
            MessageBox.Show(
                $"Preview host page not found:\n{previewPath}",
                "MarkableNote",
                MessageBoxButton.OK,
                MessageBoxImage.Error);

            return;
        }

        PreviewWebView.Source = new Uri(previewPath);
    }

    private void OnWebMessageReceived(
        object? sender,
        CoreWebView2WebMessageReceivedEventArgs e)
    {
        var json = e.WebMessageAsJson;

        WebViewMessage? message;
        try
        {
            message = JsonSerializer.Deserialize<WebViewMessage>(json, JsonOptions);
        }
        catch
        {
            return;
        }

        switch (message?.Type)
        {
            case "previewReady":
                HandlePreviewReady();
                break;
            case "linkActivated":
                var link = JsonSerializer.Deserialize<LinkActivatedMessage>(json, JsonOptions);
                if (link is not null)
                    LinkActivated?.Invoke(this, new LinkActivatedEventArgs(link.Target));
                break;
            case "taskToggled":
                var task = JsonSerializer.Deserialize<TaskToggledMessage>(json, JsonOptions);
                if (task is not null && task.Index >= 0)
                {
                    TaskToggled?.Invoke(
                        this,
                        new TaskToggledEventArgs(task.Index, task.IsChecked));
                }
                break;
            case "scrollChanged":
                var scroll = JsonSerializer.Deserialize<ScrollRatioMessage>(json, JsonOptions);
                if (scroll is not null)
                    ScrollRatioChanged?.Invoke(this, new ScrollRatioChangedEventArgs(scroll.Ratio));
                break;
            case "copyRequested":
                var copy = JsonSerializer.Deserialize<CopyRequestedMessage>(json, JsonOptions);
                if (copy is not null)
                {
                    try { System.Windows.Clipboard.SetText(copy.Text); }
                    catch { /* Clipboard may temporarily be owned by another process. */ }
                }
                break;
        }
    }

    private async void HandlePreviewReady()
    {
        SetCurrentValue(IsPreviewReadyProperty, true);

        await SetThemeAsync(_pendingTheme);
        await SetHtmlAsync(_pendingHtml);
    }

    public async Task SetHtmlAsync(string html)
    {
        if (PreviewWebView.CoreWebView2 is null)
            return;

        var json = JsonSerializer.Serialize(html ?? string.Empty);
        await PreviewWebView.ExecuteScriptAsync($"window.setHtml({json});");
    }

    public async Task SetThemeAsync(string theme)
    {
        if (PreviewWebView.CoreWebView2 is null)
            return;

        var safeTheme = string.IsNullOrWhiteSpace(theme) ? "dark" : theme;
        var json = JsonSerializer.Serialize(safeTheme);

        await PreviewWebView.ExecuteScriptAsync($"window.setTheme({json});");
    }

    public async Task SetScrollRatioAsync(double ratio)
    {
        if (PreviewWebView.CoreWebView2 is null)
            return;

        await PreviewWebView.ExecuteScriptAsync(
            $"window.setScrollRatio({Math.Clamp(ratio, 0, 1).ToString(System.Globalization.CultureInfo.InvariantCulture)});");
    }

    public async Task<bool> PrintToPdfAsync(string destinationPath)
    {
        if (PreviewWebView.CoreWebView2 is null || !IsPreviewReady)
            return false;

        return await PreviewWebView.CoreWebView2.PrintToPdfAsync(destinationPath);
    }
}
