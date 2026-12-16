namespace GameControllerForZwift.UI.WPF.Overlay
{
    /// <summary>Opens and closes the mini overlay (docs/spec/screens/overlay.md).</summary>
    public interface IOverlayService
    {
        /// <summary>True while the overlay shows.</summary>
        bool IsShowing { get; }

        /// <summary>Opens the overlay and minimizes the main window. It does nothing while the overlay shows (SCR-OVL-010).</summary>
        void Show();

        /// <summary>Closes the overlay, which brings the main window back (SCR-OVL-011).</summary>
        void Close();
    }

    /// <summary>The window the overlay service opens.</summary>
    public interface IOverlayWindow
    {
        /// <summary>Raised once the window has closed, whoever closed it.</summary>
        event EventHandler? WindowClosed;

        /// <summary>Shows the window without taking focus.</summary>
        void Open();

        /// <summary>Closes the window.</summary>
        void Dismiss();
    }

    /// <summary>The main window, as the overlay service moves it out of the way and back.</summary>
    public interface IShellWindow
    {
        /// <summary>Minimizes the window to the taskbar.</summary>
        void Minimize();

        /// <summary>Restores the window and brings it to the front.</summary>
        void BringBack();
    }
}
