using MarkableNote.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using System.Windows;

namespace MarkableNote;

public partial class App : Application
{
    private IServiceProvider? _serviceProvider;

    public static IServiceProvider Services =>
        ((App)Current)._serviceProvider!;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        var services = new ServiceCollection();
        services.AddMarkableNoteServices();
        _serviceProvider = services.BuildServiceProvider();

        var mainWindow = new Views.MainWindow
        {
            DataContext = _serviceProvider.GetRequiredService<MainViewModel>()
        };

        mainWindow.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        if (_serviceProvider is IDisposable disposable)
            disposable.Dispose();

        base.OnExit(e);
    }
}
