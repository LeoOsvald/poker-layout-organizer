using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using PokerLayoutPro.Configuration;
using PokerLayoutPro.Core;
using PokerLayoutPro.Providers;
using PokerLayoutPro.Services;
using PokerLayoutPro.ViewModels;
using PokerLayoutPro.Views;

namespace PokerLayoutPro;

public partial class App : Application
{
    private ServiceProvider? _serviceProvider;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        DispatcherUnhandledException += (_, args) =>
        {
            _serviceProvider?.GetService<IFileLogger>()?.Error("Exceção não tratada na UI.", args.Exception);
            args.Handled = true;
        };

        var services = new ServiceCollection();
        ConfigureServices(services);
        _serviceProvider = services.BuildServiceProvider();

        var viewModel = _serviceProvider.GetRequiredService<MainViewModel>();
        var window = new MainWindow { DataContext = viewModel };
        MainWindow = window;
        window.Closed += (_, _) =>
        {
            viewModel.Dispose();
            _serviceProvider.Dispose();
        };

        window.Show();
        await viewModel.InitializeAsync();
        viewModel.StartScanner();
    }

    private static void ConfigureServices(IServiceCollection services)
    {
        var portable = File.Exists(Path.Combine(AppContext.BaseDirectory, "portable.flag"));
        services.AddSingleton(new AppPaths(portable));
        services.AddSingleton<IFileLogger>(provider => new FileLogger(provider.GetRequiredService<AppPaths>().RootDirectory));
        services.AddSingleton<ISettingsStore, JsonSettingsStore>();
        services.AddSingleton<ILayoutRepository, JsonLayoutRepository>();
        services.AddSingleton<IMonitorService, MonitorService>();
        services.AddSingleton<IWindowOrganizer, WindowOrganizer>();
        services.AddSingleton<IAutomaticWindowOrganizer, AutomaticWindowOrganizer>();
        services.AddSingleton<IWindowScanner, WindowScanner>();
        services.AddSingleton<IWindowProvider, PokerStarsProvider>();
        services.AddSingleton<IWindowProvider, GGPokerProvider>();
        services.AddSingleton<IWindowProvider, WptGlobalProvider>();
        services.AddSingleton<IWindowProvider, WpnProvider>();
        services.AddSingleton<IWindowProvider, PartyPokerProvider>();
        services.AddSingleton<IWindowProvider, Poker888Provider>();
        services.AddSingleton<IWindowProvider, WinamaxProvider>();
        services.AddSingleton<IWindowProvider, UnibetProvider>();
        services.AddSingleton<IWindowProvider, IgnitionProvider>();
        services.AddSingleton<IWindowProvider, CoinPokerProvider>();
        services.AddSingleton<IWindowProvider, GenericPokerProvider>();
        services.AddSingleton<MainViewModel>();
    }
}
