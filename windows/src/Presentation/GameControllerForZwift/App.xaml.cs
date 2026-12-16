using GameControllerForZwift.Core;
using GameControllerForZwift.Core.Configurations;
using GameControllerForZwift.Core.FileSystem;
using GameControllerForZwift.Core.Mapping;
using GameControllerForZwift.Gamepad.Mapping;
using GameControllerForZwift.Gamepad.SDL2;
using GameControllerForZwift.Network.DirectConnect;
using GameControllerForZwift.Network.Mdns;
using GameControllerForZwift.Network.Output;
using GameControllerForZwift.Network.ZwiftRide;
using GameControllerForZwift.UI.WPF;
using GameControllerForZwift.UI.WPF.Controls;
using GameControllerForZwift.UI.WPF.Dialogs;
using GameControllerForZwift.UI.WPF.Navigation;
using GameControllerForZwift.UI.WPF.Overlay;
using GameControllerForZwift.UI.WPF.Startup;
using GameControllerForZwift.UI.WPF.Theme;
using GameControllerForZwift.UI.WPF.ViewModels;
using GameControllerForZwift.UI.WPF.ViewModels.Setup;
using GameControllerForZwift.UI.WPF.Views;
using GameControllerForZwift.WPF.Logging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using System.IO;
using System.Windows;

namespace GameControllerForZwift
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        public IServiceProvider? ServiceProvider { get; private set; }

        // Held while the app runs, so a second start brings this window back instead (INST-041). One per process, like
        // the app itself.
        private SingleInstance? _singleInstance;

        protected override void OnStartup(StartupEventArgs e)
        {
            if (IsTestEnvironment())
            {
                return; // Skip startup logic during tests
            }

            base.OnStartup(e);

            // One copy per user and session (INST-041). A later copy asks this one to show its window, then ends.
            _singleInstance = SingleInstance.TryClaim(SingleInstance.NameForCurrentUser());
            if (_singleInstance is null)
            {
                Shutdown();
                return;
            }

            // Configure the service collection
            var serviceCollection = new ServiceCollection();
            ConfigureServices(serviceCollection);

            // Build the service provider
            ServiceProvider = serviceCollection.BuildServiceProvider();

            // Color tokens for the appearance, before the first frame (SCR-SET-001: Match Windows by default).
            string? savedAppearance = ServiceProvider.GetRequiredService<IAppSettingsStore>().GetAppearance();
            ServiceProvider.GetRequiredService<ThemeService>().Apply(
                Enum.TryParse(savedAppearance, out Appearance appearance) && Enum.IsDefined(appearance) ? appearance : Appearance.MatchWindows);

            // Show the main window
            var mainWindow = ServiceProvider.GetRequiredService<MainWindow>();
            if (StartupOptions.Parse(e.Args).StartMinimized)
            {
                // Started at sign-in: the window waits on the taskbar (INST-040).
                mainWindow.WindowState = WindowState.Minimized;
            }

            mainWindow.Show();
            _singleInstance.ListenForActivation(() => Dispatcher.InvokeAsync(mainWindow.BringBack));
            ServiceProvider.GetRequiredService<OverlayService>().Shell = mainWindow;

            // Refresh configuration lists when files change outside the app (CFG-006). Created here, on the UI thread, so
            // its notifications are posted back to this thread.
            ServiceProvider.GetRequiredService<ConfigurationFolderWatcher>().Start();

            // Lists controllers as they connect and disconnect (CTRL-002). Started here, on the UI thread, which owns SDL.
            ServiceProvider.GetRequiredService<ControllerSetupViewModel>().StartControllerDetection();

            // Follows the controller and Zwift so a ride starts and ends by itself, whichever tab is showing (SCR-RIDE-036).
            ServiceProvider.GetRequiredService<RideViewModel>().StartTimer();

            // Starts the Zwift Ride output, or shows first run, which starts it later (SCR-SETUP-038).
            ServiceProvider.GetRequiredService<FirstRun>().Run(mainWindow);
        }

        protected override void OnExit(ExitEventArgs e)
        {
            try
            {
                // Stop asking SDL for controllers before the input service shuts SDL down.
                ServiceProvider?.GetService<ControllerSetupViewModel>()?.StopControllerDetection();

                // A ride ends when the app closes, and it counts in the stats (SCR-RIDE-037).
                ServiceProvider?.GetService<RideViewModel>()?.EndRideForExit();

                if (ServiceProvider is IAsyncDisposable provider)
                {
                    // Disposes ZwiftRideOutputService (stops mDNS + Direct Connect server) among other singletons.
                    Task.Run(async () => await provider.DisposeAsync()).Wait(TimeSpan.FromSeconds(5));
                }
            }
            catch (Exception ex) when (ex is AggregateException or ObjectDisposedException or InvalidOperationException)
            {
                // Best effort on shutdown: nothing useful can be done (or logged, the logger may be disposed) at this point.
            }

            // Gives the name back, so the next start becomes the running copy.
            _singleInstance?.Dispose();
            _singleInstance = null;
            base.OnExit(e);
        }

        private static bool IsTestEnvironment()
        {
            return AppDomain.CurrentDomain.FriendlyName.Contains("testhost", StringComparison.OrdinalIgnoreCase);
        }

        private static void ConfigureServices(IServiceCollection services)
        {
            // Standard .NET Event Logging
            //services.AddLogging(configure =>
            //{
            //    configure.AddDebug();
            //    configure.AddEventLog();
            //});

            // Register custom event logging
            services.AddLogging(configure =>
            {
                //configure.ClearProviders(); // Optional: Removes default logging providers if you only want your custom one.
                configure.AddCustomEventLogProvider(); // Add your custom provider
                configure.SetMinimumLevel(LogLevel.Information);
                configure.AddFileLogger(AppDataPaths.LogsFolder);
                configure.AddFilter<FileLoggerProvider>("GameControllerForZwift.Network", LogLevel.Debug);
                // Logs when each controller removal is detected and how long SDL took to report it.
                configure.AddFilter<FileLoggerProvider>("GameControllerForZwift.Gamepad.SDL2.SDL2InputService", LogLevel.Debug);
            });

            services.AddSingleton<IFileService, FileService>();
            services.AddSingleton<IInputService, SDL2InputService>();

            // GameControllerForZwift.Network: the Zwift Ride output (Direct Connect server + mDNS advertisement).
            services.AddSingleton(DeviceIdentity.Default with { Name = "Voltage Gamepad" });
            services.AddSingleton<IZwiftRideLink>(provider =>
                new DirectConnectServer(provider.GetRequiredService<ILogger<DirectConnectServer>>()));
            services.AddSingleton(provider => new MdnsAdvertiser(provider.GetRequiredService<ILogger<MdnsAdvertiser>>()));
            services.AddSingleton<ZwiftRideOutputService>();
            services.AddSingleton<IOutputService>(provider => provider.GetRequiredService<ZwiftRideOutputService>());
            services.AddSingleton<IZwiftConnection>(provider => provider.GetRequiredService<ZwiftRideOutputService>());

            // Saved configurations (docs/spec/features/saved-configurations.md)
            services.AddSingleton(TimeProvider.System);
            services.AddSingleton<ControllerModelMatcher>();
            services.AddSingleton<IConfigurationStore>(provider => new ConfigurationStore(
                provider.GetRequiredService<IFileService>(),
                AppDataPaths.ConfigurationsFolder,
                provider.GetRequiredService<ILogger<ConfigurationStore>>(),
                provider.GetRequiredService<TimeProvider>()));
            services.AddSingleton<IAppSettingsStore>(provider => new AppSettingsStore(
                provider.GetRequiredService<IFileService>(),
                AppDataPaths.SettingsFile,
                provider.GetRequiredService<ILogger<AppSettingsStore>>()));
            services.AddSingleton(provider => new ConfigurationFolderWatcher(
                provider.GetRequiredService<IConfigurationStore>(),
                SynchronizationContext.Current ?? new System.Windows.Threading.DispatcherSynchronizationContext(Current.Dispatcher),
                TimeSpan.FromMilliseconds(400),
                provider.GetRequiredService<ILogger<ConfigurationFolderWatcher>>()));
            services.AddSingleton<IDialogService, DialogService>();

            services.AddSingleton<IControllerProfileService>(provider =>
            {
                var fileService = provider.GetRequiredService<IFileService>();
                string appDirectory = AppContext.BaseDirectory;
                string filePath = Path.Join(appDirectory, "defaultprofile.json");
                //string filePath = "./defaultprofile.json"; // Or fetch this from configuration
                return new ControllerProfileService(fileService, filePath);
            });


            // GameControllerForZwift.Logic
            services.AddSingleton<IDataIntegrator>(provider => new DataIntegrator(
                provider.GetRequiredService<IInputService>(),
                provider.GetRequiredService<IControllerProfileService>(),
                provider.GetRequiredService<IOutputService>()));


            services.AddSingleton<INavigationService, NavigationService>();
            services.AddSingleton<ThemeService>();
            services.AddSingleton<LayoutService>();

            // GameControllerForZwift.UI.WPF
            // ViewModels. The page view models are singletons on purpose: navigation resolves them from the container, so
            // their state (for example the selected controller) is kept when the user leaves a page and comes back.
            // Views are not registered: the ViewCache in MainWindow creates one view per page view model.
            services.AddSingleton<MainWindowViewModel>();

            // The mini overlay (docs/spec/screens/overlay.md). The service opens its window when asked, so the view model
            // and the window are not built until then.
            services.AddSingleton<OverlayViewModel>();
            services.AddSingleton(provider => new OverlayService(() =>
                new OverlayWindow(provider.GetRequiredService<OverlayViewModel>(), provider.GetRequiredService<IAppSettingsStore>())));
            services.AddSingleton<IOverlayService>(provider => provider.GetRequiredService<OverlayService>());
            services.AddSingleton<ZwiftStatus>();
            services.AddSingleton<RideViewModel>();
            services.AddSingleton<ConnectionsViewModel>();
            services.AddSingleton<StyleGalleryViewModel>();
            services.AddSingleton<CreditsViewModel>();
            services.AddSingleton(provider => new CreditsListViewModel(
                provider.GetRequiredService<IDialogService>(), Path.Join(AppContext.BaseDirectory, "ACKNOWLEDGEMENTS.md")));
            services.AddSingleton(provider => new LicenseViewModel(
                provider.GetRequiredService<IDialogService>(), Path.Join(AppContext.BaseDirectory, "LICENSE.md")));
            services.AddSingleton<SupportViewModel>();
            services.AddSingleton<ControllerSetupViewModel>();
            services.AddSingleton<SettingsViewModel>();
            services.AddSingleton(provider => new HelpViewModel(
                provider.GetRequiredService<IDialogService>(), provider.GetRequiredService<INavigationService>(),
                restartSetup: () => provider.GetRequiredService<FirstRun>().Restart()));
            services.AddTransient<ZwiftFunctionSelectorViewModel>();

            // First run (docs/spec/screens/setup.md) and the start of the network side.
            services.AddSingleton(provider =>
            {
                var output = provider.GetRequiredService<ZwiftRideOutputService>();
                return new NetworkStartup(() => output.StartAsync(), provider.GetRequiredService<ILogger<NetworkStartup>>());
            });
            services.AddSingleton(provider => new SetupFlowViewModel(
                provider.GetRequiredService<ControllerSetupViewModel>(), provider.GetRequiredService<ZwiftStatus>(),
                provider.GetRequiredService<NetworkStartup>(), provider.GetRequiredService<IDialogService>(),
                provider.GetRequiredService<INavigationService>(), provider.GetRequiredService<TimeProvider>()));
            services.AddSingleton<FirstRun>();

            // Register MainWindow with DI so it can receive MainWindowViewModel
            services.AddTransient<MainWindow>();
        }
    }

}
