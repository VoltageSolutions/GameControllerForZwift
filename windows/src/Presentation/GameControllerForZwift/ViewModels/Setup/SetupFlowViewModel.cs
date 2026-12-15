using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GameControllerForZwift.Core.Controller;
using GameControllerForZwift.UI.WPF.Dialogs;
using GameControllerForZwift.UI.WPF.Navigation;
using GameControllerForZwift.UI.WPF.Startup;
using System.ComponentModel;
using System.Diagnostics;
using System.Windows.Threading;

namespace GameControllerForZwift.UI.WPF.ViewModels.Setup
{
    /// <summary>
    /// First run: which screen shows, the history behind Back, and the controller presses (docs/spec/screens/setup.md).
    /// </summary>
    public sealed partial class SetupFlowViewModel : ObservableObject, IDisposable
    {
        /// <summary>How often the controllers are read for presses.</summary>
        private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(30);

        // Stick tilts are left out: a worn stick drifts past the deadzone and would count as a press.
        private static readonly ControllerInput[] PressInputs = Enum.GetValues<ControllerInput>()
            .Where(i => !i.ToString().Contains("Tilt", StringComparison.Ordinal))
            .ToArray();

        private readonly Stack<SetupStepViewModel> _history = new();
        private readonly Dictionary<IController, HashSet<ControllerInput>> _down = new(ReferenceEqualityComparer.Instance);
        private readonly Action<string> _openUri;
        private readonly IDialogService _dialogs;
        private readonly INavigationService _navigation;
        private DispatcherTimer? _timer;

        public SetupFlowViewModel(ControllerSetupViewModel controllers, ZwiftStatus zwiftStatus, NetworkStartup network,
            IDialogService dialogService, INavigationService navigationService, TimeProvider? timeProvider = null, Action<string>? openUri = null)
        {
            ArgumentNullException.ThrowIfNull(controllers);
            ArgumentNullException.ThrowIfNull(zwiftStatus);
            ArgumentNullException.ThrowIfNull(network);
            ArgumentNullException.ThrowIfNull(dialogService);
            ArgumentNullException.ThrowIfNull(navigationService);
            Controllers = controllers;
            Zwift = zwiftStatus;
            Network = network;
            _dialogs = dialogService;
            _navigation = navigationService;
            Time = timeProvider ?? TimeProvider.System;
            _openUri = openUri ?? OpenWithShell;
        }

        /// <summary>Raised when the rider finishes or skips first run.</summary>
        public event EventHandler? Finished;

        public ControllerSetupViewModel Controllers { get; }

        public ZwiftStatus Zwift { get; }

        public NetworkStartup Network { get; }

        public TimeProvider Time { get; }

        /// <summary>The screen that shows, or null before first run starts.</summary>
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(CanGoBack), nameof(StepNumber), nameof(ShowsSteps))]
        private SetupStepViewModel? _current;

        public bool CanGoBack => _history.Count > 0;

        public int StepNumber => Current?.StepNumber ?? 1;

        /// <summary>Gets a value indicating whether the step indicator shows. Welcome has none (SCR-SETUP-046).</summary>
        public bool ShowsSteps => StepNumber > 0;

        /// <summary>Shows Welcome, the first screen, and starts reading the controllers (SCR-SETUP-046).</summary>
        public void Start()
        {
            Reset();
            Current = new WelcomeStepViewModel(this);
            _timer ??= new DispatcherTimer(PollInterval, DispatcherPriority.Input, (_, _) => Poll(), Dispatcher.CurrentDispatcher);
            _timer.Start();
        }

        /// <summary>Reads every controller and hands new presses to the screen that shows.</summary>
        public void Poll()
        {
            foreach (IController controller in Controllers.Controllers.ToList())
            {
                ControllerData? data = controller.ReadData();
                if (data is null)
                {
                    continue;
                }

                HashSet<ControllerInput> now = PressInputs.Where(data.IsPressed).ToHashSet();

                // A button that is already held when a controller first shows up is not a press.
                if (_down.TryGetValue(controller, out HashSet<ControllerInput>? before))
                {
                    foreach (ControllerInput input in now.Except(before))
                    {
                        Current?.OnPress(controller, input);
                    }
                }

                _down[controller] = now;
            }

            Current?.Tick();
        }

        /// <summary>Shows the next screen, keeping this one for Back.</summary>
        internal void GoTo(SetupStepViewModel next)
        {
            if (Current is { } current)
            {
                _history.Push(current);
            }

            Current = next;
        }

        /// <summary>Returns to the previous screen (SCR-SETUP-041).</summary>
        [RelayCommand]
        public void Back()
        {
            if (_history.Count == 0)
            {
                return;
            }

            SetupStepViewModel previous = _history.Pop();
            Current?.Dispose();
            previous.Returned();
            Current = previous;
        }

        internal void Finish()
        {
            Reset();
            Current = null;
            Finished?.Invoke(this, EventArgs.Empty);
        }

        internal void OpenUri(string uri) => _openUri(uri);

        internal HelpViewModel CreateHelp() => new(_dialogs, _navigation, openConnections: Back);

        /// <summary>The short label of an input on the selected controller, such as RB or R1 (SCR-SETUP-025).</summary>
        internal string Chip(ControllerInput input) => ControllerButtonNames.ShortName(Controllers.ControllerKind, input);

        public void Dispose() => Reset();

        private void Reset()
        {
            _timer?.Stop();
            Current?.Dispose();
            while (_history.Count > 0)
            {
                _history.Pop().Dispose();
            }

            _down.Clear();
        }

        private static void OpenWithShell(string uri)
        {
            // A missing handler for the URI must not crash the app.
            try
            {
                using var process = Process.Start(new ProcessStartInfo(uri) { UseShellExecute = true });
            }
            catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
            {
                Debug.WriteLine($"Could not open {uri}: {ex.Message}");
            }
        }
    }
}
