namespace GameControllerForZwift.UI.WPF.Overlay
{
    /// <summary>
    /// Keeps one mini overlay at a time. While it shows, the main window is minimized, and closing it brings the main
    /// window back (SCR-OVL-010, SCR-OVL-011).
    /// </summary>
    public sealed class OverlayService : IOverlayService
    {
        private readonly Func<IOverlayWindow> _createWindow;
        private IOverlayWindow? _window;

        public OverlayService(Func<IOverlayWindow> createWindow)
        {
            ArgumentNullException.ThrowIfNull(createWindow);
            _createWindow = createWindow;
        }

        /// <summary>The main window. Without one, opening and closing the overlay leaves the main window alone.</summary>
        public IShellWindow? Shell { get; set; }

        public bool IsShowing => _window is not null;

        public void Show()
        {
            if (_window is not null)
            {
                return;
            }

            IOverlayWindow window = _createWindow();
            _window = window;
            window.WindowClosed += OnWindowClosed;
            window.Open();
            Shell?.Minimize();
        }

        public void Close() => _window?.Dismiss();

        private void OnWindowClosed(object? sender, EventArgs e)
        {
            if (sender is IOverlayWindow window)
            {
                window.WindowClosed -= OnWindowClosed;
            }

            _window = null;
            Shell?.BringBack();
        }
    }
}
