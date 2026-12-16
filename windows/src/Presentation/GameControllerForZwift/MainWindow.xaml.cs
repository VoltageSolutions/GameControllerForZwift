using GameControllerForZwift.UI.WPF.Localization;
using GameControllerForZwift.UI.WPF.Navigation;
using GameControllerForZwift.UI.WPF.Overlay;
using GameControllerForZwift.UI.WPF.Theme;
using GameControllerForZwift.UI.WPF.ViewModels;
using GameControllerForZwift.UI.WPF.Views;
using Microsoft.Extensions.DependencyInjection;
using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Shell;
using System.Windows.Threading;

namespace GameControllerForZwift.UI.WPF
{
    /// <summary>
    /// The window shell. It shows the view of the current page, places the tabs for the window width, and moves focus
    /// into and out of the More menu.
    /// </summary>
    public partial class MainWindow : Window, IShellWindow
    {
        // The window opens at a desktop size and does not go below a phone's.

        public MainWindowViewModel ViewModel { get; }
        private readonly IServiceProvider _serviceProvider;
        private readonly LayoutService _layout;

        // One view per page view model, created on first navigation and reused afterwards.
        private readonly ViewCache _viewCache = new(new Dictionary<Type, Func<FrameworkElement>>
        {
            [typeof(RideViewModel)] = () => new RidePage(),
            [typeof(ControllerSetupViewModel)] = () => new ControllerSetupPage(),
            [typeof(ConnectionsViewModel)] = () => new ConnectionsPage(),
            [typeof(CreditsViewModel)] = () => new CreditsPage(),
            [typeof(CreditsListViewModel)] = () => new DocumentPage(),
            [typeof(LicenseViewModel)] = () => new DocumentPage(),
            [typeof(SettingsViewModel)] = () => new SettingsPage(),
            [typeof(HelpViewModel)] = () => new HelpPage(),
            [typeof(SupportViewModel)] = () => new SupportPage(),
            [typeof(StyleGalleryViewModel)] = () => new StyleGalleryPage(),
        });

        // Pages that have not been visited yet are built and laid out while the app is idle, one per idle turn, so the
        // first visit is instant. The document pages are the slow ones: they convert markdown into a FlowDocument.
        private static readonly Type[] _pagesToPrepare =
        [
            typeof(ControllerSetupViewModel), typeof(ConnectionsViewModel), typeof(CreditsViewModel), typeof(SettingsViewModel), typeof(SupportViewModel),
        ];
        private int _nextPageToPrepare;
        private bool _isClosed;

        public MainWindow(MainWindowViewModel mainWindowViewModel, IServiceProvider serviceProvider)
        {
            ViewModel = mainWindowViewModel;
            _serviceProvider = serviceProvider;
            _layout = serviceProvider.GetService<LayoutService>() ?? new LayoutService();
            DataContext = this;
            Width = (double)FindResource("Size.Window.InitialWidth");
            Height = (double)FindResource("Size.Window.InitialHeight");
            MinWidth = (double)FindResource("Size.Window.MinWidth");
            MinHeight = (double)FindResource("Size.Window.MinHeight");

            InitializeComponent();
            _layout.Apply(ViewModel.NavLayout);

            ViewModel.PropertyChanged += ViewModel_PropertyChanged;
            ViewModel.NavigateToStartPage();
            ShowCurrentView();
            ContentRendered += (_, _) => Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, PrepareNextPage);
            SizeChanged += (_, e) => ViewModel.UpdateLayoutForWidth(e.NewSize.Width);

            WindowChrome.SetWindowChrome(
                this,
                new WindowChrome
                {
                    CaptionHeight = (double)FindResource("Size.Caption.Height"),
                    CornerRadius = default,
                    GlassFrameThickness = new Thickness(-1),
                    // Works around how Windows draws a borderless window; this is not a style choice.
                    ResizeBorderThickness = ResizeMode == ResizeMode.NoResize ? default : new Thickness(4),
                    // The window paints its own background, so the app draws the caption buttons.
                    UseAeroCaptionButtons = false,
                });

            StateChanged += MainWindow_StateChanged;
        }

        private void MainWindow_StateChanged(object? sender, EventArgs e)
        {
            // Works around how Windows draws a borderless window; this is not a style choice.
            MainGrid.Margin = WindowState == WindowState.Maximized ? new Thickness(8) : default;
            MaximizeIcon.Text = WindowState == WindowState.Maximized ? "" : "";
            System.Windows.Automation.AutomationProperties.SetName(MaximizeButton, Localizer.Get(WindowState == WindowState.Maximized ? "CaptionRestore" : "CaptionMaximize"));
        }

        /// <summary>
        /// Shows a sheet above the navigation and the More button, over the whole content area (UX-N-013). The element
        /// leaves its page while it shows, so the page gives it back with <see cref="HideOverlay"/>.
        /// </summary>
        public void ShowOverlay(FrameworkElement overlay)
        {
            ArgumentNullException.ThrowIfNull(overlay);
            OverlayHost.Children.Add(overlay);
        }

        /// <summary>Takes a sheet out of the overlay layer.</summary>
        public void HideOverlay(FrameworkElement overlay)
        {
            ArgumentNullException.ThrowIfNull(overlay);
            OverlayHost.Children.Remove(overlay);
        }

        /// <summary>
        /// Shows the window in front of other windows, restoring it when it is minimized. A second start of the app
        /// calls this (INST-041).
        /// </summary>
        public void BringBack()
        {
            // A window that has closed cannot show again. This happens when the app quits while the overlay shows.
            if (_isClosed)
            {
                return;
            }

            if (WindowState == WindowState.Minimized)
            {
                WindowState = WindowState.Normal;
            }

            if (!IsVisible)
            {
                Show();
            }

            Activate();
        }

        /// <summary>Minimizes the window to the taskbar. The mini overlay does this while it shows (SCR-OVL-010).</summary>
        public void Minimize() => WindowState = WindowState.Minimized;

        protected override void OnClosed(EventArgs e)
        {
            _isClosed = true;
            base.OnClosed(e);
        }

        private void MinimizeWindow(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

        private void MaximizeWindow(object sender, RoutedEventArgs e) =>
            WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

        private void CloseWindow(object sender, RoutedEventArgs e) => Application.Current.Shutdown();

        private void MenuScrim_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            ViewModel.CloseMoreMenuCommand.Execute(null);
            e.Handled = true;
        }

        private void ViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            switch (e.PropertyName)
            {
                case nameof(MainWindowViewModel.CurrentViewModel):
                    ShowCurrentView();
                    break;
                case nameof(MainWindowViewModel.IsMoreMenuOpen):
                    MoveFocusForMenu(ViewModel.IsMoreMenuOpen);
                    break;
                case nameof(MainWindowViewModel.NavLayout):
                    // The size class is chosen here, once, from the navigation layout (UX-S-004, UX-S-005).
                    _layout.Apply(ViewModel.NavLayout);
                    break;
            }
        }

        // Opening the menu moves focus to its first item. Closing it returns focus to the More button when focus was in
        // the menu, so keyboard users stay where they were.
        private void MoveFocusForMenu(bool isOpen)
        {
            if (isOpen)
            {
                Dispatcher.BeginInvoke(DispatcherPriority.Input, () => MenuSettingsItem.Focus());
            }
            else if (MoreMenu.IsKeyboardFocusWithin || MoreButton.IsKeyboardFocused)
            {
                MoreButton.Focus();
            }
        }

        private void PrepareNextPage()
        {
            if (_nextPageToPrepare >= _pagesToPrepare.Length)
            {
                return;
            }

            object viewModel = _serviceProvider.GetRequiredService(_pagesToPrepare[_nextPageToPrepare++]);
            if (_viewCache.GetView(viewModel) is FrameworkElement view && view.Parent is null)
            {
                var size = new Size(RootContent.ActualWidth, RootContent.ActualHeight);
                view.Measure(size);
                view.Arrange(new Rect(size));
                view.UpdateLayout();
            }

            Dispatcher.BeginInvoke(DispatcherPriority.ApplicationIdle, PrepareNextPage);
        }

        private void ShowCurrentView()
        {
            RootContent.Content = _viewCache.GetView(ViewModel.CurrentViewModel);
        }

        protected override void OnPreviewKeyDown(KeyEventArgs e)
        {
            if (e.Key == Key.Escape && ViewModel.IsMoreMenuOpen)
            {
                ViewModel.CloseMoreMenuCommand.Execute(null);
                e.Handled = true;
            }
            else if (IsBackKeyGesture(e.Key, e.SystemKey, Keyboard.Modifiers) && TryGoBack())
            {
                e.Handled = true;
            }

            base.OnPreviewKeyDown(e);
        }

        /// <summary>
        /// True for Alt+Left. With Alt held, WPF reports the key as <see cref="Key.System"/> and the real key as the
        /// system key.
        /// </summary>
        public static bool IsBackKeyGesture(Key key, Key systemKey, ModifierKeys modifiers)
        {
            return key == Key.System && systemKey == Key.Left && modifiers == ModifierKeys.Alt;
        }

        protected override void OnPreviewMouseDown(MouseButtonEventArgs e)
        {
            // The mouse back button is Back.
            if (e.ChangedButton == MouseButton.XButton1 && TryGoBack())
            {
                e.Handled = true;
            }

            base.OnPreviewMouseDown(e);
        }

        private bool TryGoBack()
        {
            if (!ViewModel.BackCommand.CanExecute(null))
            {
                return false;
            }

            ViewModel.BackCommand.Execute(null);
            return true;
        }
    }
}
