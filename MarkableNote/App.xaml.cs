using MarkableNote.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using System.Windows;

namespace MarkableNote;

public partial class App : Application
{
    private IServiceProvider? _serviceProvider;

    public static IServiceProvider Services =>
        ((App)Current)._serviceProvider!;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += OnDispatcherUnhandledException;

        var services = new ServiceCollection();
        services.AddMarkableNoteServices();
        _serviceProvider = services.BuildServiceProvider();

        var mainViewModel = _serviceProvider.GetRequiredService<MainViewModel>();
        await mainViewModel.InitializeAsync();

        var mainWindow = new Views.MainWindow
        {
            DataContext = mainViewModel
        };

        mainWindow.Show();
    }

    private void OnDispatcherUnhandledException(
        object sender,
        System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
    {
        var vm = _serviceProvider?.GetService<MainViewModel>();
        string? logPath = null;
        try
        {
            logPath = MarkableNote.Services.CrashRecoveryService.Write(
                e.Exception,
                vm?.Editor.CurrentNote,
                vm?.Editor.CurrentContent);
        }
        catch
        {
            // Never replace the original exception with a recovery failure.
        }

        MessageBox.Show(
            $"MarkableNote encountered an unexpected error.\n\n" +
            (logPath is null ? "Recovery logging also failed." : $"Recovery data: {logPath}"),
            "MarkableNote",
            MessageBoxButton.OK,
            MessageBoxImage.Error);
    }

    protected override async void OnExit(ExitEventArgs e)
    {
        if (_serviceProvider is not null)
        {
            try
            {
                var mainViewModel = _serviceProvider.GetService<MainViewModel>();
                if (mainViewModel is not null)
                {
                    await mainViewModel.SaveSettingsAsync();
                    mainViewModel.DisposePhase6Resources();
                }
            }
            catch
            {
                // Do not block app exit because settings save failed.
            }
        }

        if (_serviceProvider is IDisposable disposable)
            disposable.Dispose();

        base.OnExit(e);
    }
}
