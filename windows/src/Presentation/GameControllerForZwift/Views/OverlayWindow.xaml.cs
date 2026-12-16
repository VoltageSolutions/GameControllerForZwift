using GameControllerForZwift.Core.Configurations;
using GameControllerForZwift.UI.WPF.Overlay;
using GameControllerForZwift.UI.WPF.ViewModels;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Threading;

namespace GameControllerForZwift.UI.WPF.Views
{
    /// <summary>
    /// The mini overlay: a small borderless always-on-top window that never takes focus (docs/spec/screens/overlay.md).
    /// It opens where the person left it, kept on a visible screen, and fades when nothing happens.
    /// </summary>
    public partial class OverlayWindow : Window, IOverlayWindow
    {
        private static readonly TimeSpan FadeCheckInterval = TimeSpan.FromSeconds(1);

        private readonly OverlayViewModel _viewModel;
        private readonly IAppSettingsStore _settings;
        private readonly DispatcherTimer _fadeTimer;

        public OverlayWindow(OverlayViewModel viewModel, IAppSettingsStore settings)
        {
            ArgumentNullException.ThrowIfNull(viewModel);
            ArgumentNullException.ThrowIfNull(settings);
            _viewModel = viewModel;
            _settings = settings;
            DataContext = viewModel;
            InitializeComponent();

            WindowStartupLocation = WindowStartupLocation.Manual;
            OverlayPosition place = Place();
            Left = place.Left;
            Top = place.Top;

            _fadeTimer = new DispatcherTimer { Interval = FadeCheckInterval };
            _fadeTimer.Tick += (_, _) => _viewModel.CheckFade();
            SourceInitialized += (_, _) => WindowStyles.MakeNonActivating(new WindowInteropHelper(this).Handle);
            Loaded += (_, _) =>
            {
                _viewModel.Wake();
                _fadeTimer.Start();
            };
        }

        public event EventHandler? WindowClosed;

        /// <summary>Where the overlay opens (SCR-OVL-012 to SCR-OVL-014).</summary>
        private OverlayPosition Place()
        {
            var screens = new List<Rect>
            {
                new(SystemParameters.VirtualScreenLeft, SystemParameters.VirtualScreenTop, SystemParameters.VirtualScreenWidth, SystemParameters.VirtualScreenHeight),
            };
            return OverlayPlacement.Resolve(
                _settings.GetOverlayPosition(), new Size(Width, MinHeight), screens, SystemParameters.WorkArea, (double)FindResource("Size.Overlay.Margin"));
        }

        public void Open() => Show();

        public void Dismiss() => Close();

        protected override void OnClosed(EventArgs e)
        {
            _fadeTimer.Stop();
            base.OnClosed(e);
            WindowClosed?.Invoke(this, EventArgs.Empty);
        }

        // The person drags the overlay by its body. The position is saved when the drag ends (SCR-OVL-012).
        private void FloatingPanel_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState != MouseButtonState.Pressed)
            {
                return;
            }

            DragMove();
            _settings.SetOverlayPosition(new OverlayPosition(Left, Top));
            e.Handled = true;
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e) => Close();
    }
}
