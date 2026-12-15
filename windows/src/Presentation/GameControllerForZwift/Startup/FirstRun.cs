using GameControllerForZwift.Core.Configurations;
using GameControllerForZwift.UI.WPF.ViewModels.Setup;
using System.Windows;

namespace GameControllerForZwift.UI.WPF.Startup
{
    /// <summary>
    /// Decides between first run and the normal start, and ends first run (docs/spec/screens/setup.md).
    /// </summary>
    public sealed class FirstRun
    {
        private readonly IAppSettingsStore _settings;
        private readonly NetworkStartup _network;
        private readonly SetupFlowViewModel _flow;
        private readonly MainWindowViewModel _shell;
        private Window? _waitingFor;

        public FirstRun(IAppSettingsStore settings, NetworkStartup network, SetupFlowViewModel flow, MainWindowViewModel shell)
        {
            ArgumentNullException.ThrowIfNull(settings);
            ArgumentNullException.ThrowIfNull(network);
            ArgumentNullException.ThrowIfNull(flow);
            ArgumentNullException.ThrowIfNull(shell);
            _settings = settings;
            _network = network;
            _flow = flow;
            _shell = shell;
            _flow.Finished += OnFinished;
        }

        /// <summary>
        /// Call once the window is shown. After first run it starts the network side. Before that it shows first run,
        /// which waits for a minimized window to be opened (SCR-SETUP-039).
        /// </summary>
        public void Run(Window window)
        {
            ArgumentNullException.ThrowIfNull(window);
            if (_settings.GetFirstRunFinished())
            {
                _network.Start();
                return;
            }

            _shell.Setup = _flow;
            if (window.WindowState == WindowState.Minimized)
            {
                _waitingFor = window;
                window.StateChanged += OnWindowStateChanged;
                return;
            }

            _flow.Start();
        }

        /// <summary>Forgets that first run finished and shows it from the start.</summary>
        public void Restart()
        {
            _settings.SetFirstRunFinished(false);
            _shell.Setup = _flow;
            _flow.Start();
        }

        private void OnWindowStateChanged(object? sender, EventArgs e)
        {
            if (_waitingFor is null || _waitingFor.WindowState == WindowState.Minimized)
            {
                return;
            }

            _waitingFor.StateChanged -= OnWindowStateChanged;
            _waitingFor = null;
            _flow.Start();
        }

        private void OnFinished(object? sender, EventArgs e)
        {
            _settings.SetFirstRunFinished(true);
            _shell.Setup = null;

            // Lands on Ride with no history (UX-N-017).
            _shell.SelectTab(ShellTab.Ride);

            // The permission screen starts the network. A path that never showed it must not leave the app offline.
            _network.Start();
        }
    }
}
