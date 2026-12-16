using GameControllerForZwift.Core;
using GameControllerForZwift.Core.Configurations;
using GameControllerForZwift.Core.Controller;
using GameControllerForZwift.UI.WPF.Controls;
using GameControllerForZwift.UI.WPF.Navigation;
using GameControllerForZwift.UI.WPF.Overlay;
using GameControllerForZwift.UI.WPF.Tests.ViewModels;
using GameControllerForZwift.UI.WPF.ViewModels;
using GameControllerForZwift.UI.WPF.Views;
using NSubstitute;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Automation.Provider;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Threading;
using static GameControllerForZwift.UI.WPF.Tests.ViewModels.ConfigurationTestContext;

namespace GameControllerForZwift.UnitTests
{
    /// <summary>The mini overlay window (docs/spec/screens/overlay.md).</summary>
    [Collection(WpfWindows.Name)]
    public class OverlayWindowTests
    {
        private sealed class ManualTime : TimeProvider
        {
            private DateTimeOffset _now = new(2026, 9, 3, 7, 0, 0, TimeSpan.Zero);

            public override DateTimeOffset GetUtcNow() => _now;

            public void Advance(TimeSpan by) => _now += by;
        }

        private sealed class Fixture : IDisposable
        {
            private readonly ConfigurationTestContext _context = new();
            private readonly IZwiftConnection _connection = Substitute.For<IZwiftConnection>();
            private readonly ZwiftStatus _status;
            private readonly RideViewModel _ride;

            public Fixture(bool zwiftConnected = true)
            {
                _connection.IsZwiftConnected.Returns(zwiftConnected);
                _status = new ZwiftStatus(_connection);
                Setup = _context.CreateViewModel(Controller(Xbox));
                Setup.ButtonFunctionMappings.First(m => m.SelectedInput == ControllerInput.X).SelectedZwiftFunction = ZwiftFunction.ShiftUp;
                _ride = new RideViewModel(_status, Setup, _context.Settings, _context.Dialogs, Substitute.For<INavigationService>(),
                    new ConnectionsViewModel(_status, Setup, _ => { }), Time);
                ViewModel = new OverlayViewModel(_ride, Time);
            }

            public ManualTime Time { get; } = new();

            public ControllerSetupViewModel Setup { get; }

            public OverlayViewModel ViewModel { get; }

            public AppSettingsStore Settings => _context.Settings;

            public void RaiseZwift(bool connected) =>
                _connection.ConnectionChanged += Raise.Event<EventHandler<bool>>(_connection, connected);

            public void MapXTo(ZwiftFunction function) =>
                Setup.ButtonFunctionMappings.First(m => m.SelectedInput == ControllerInput.X).SelectedZwiftFunction = function;

            public void PressX()
            {
                Setup.CurrentControllerValues = new ControllerData { X = true };
                Setup.CurrentControllerValues = new ControllerData();
            }

            public void Dispose()
            {
                ViewModel.Dispose();
                _ride.Dispose();
                _status.Dispose();
                _context.Dispose();
            }
        }

        private static void WithOverlay(Action<OverlayWindow, Fixture> test, Action<Fixture>? arrange = null)
        {
            TestApplication.Run(() =>
            {
                using var fixture = new Fixture();
                arrange?.Invoke(fixture);
                var window = new OverlayWindow(fixture.ViewModel, fixture.Settings);
                window.Open();
                Pump(window);
                try
                {
                    test(window, fixture);
                }
                finally
                {
                    window.Dismiss();
                }
            });
        }

        private static void Pump(Window window)
        {
            for (int i = 0; i < 4; i++)
            {
                window.Dispatcher.Invoke(DispatcherPriority.ApplicationIdle, () => { });
            }
        }

        private static T Find<T>(OverlayWindow window, string name) where T : class => Assert.IsAssignableFrom<T>(window.FindName(name));

        [Fact]
        public void SCROVL001_SCROVL006_TheOverlayIsASmallBorderlessWindowAlwaysOnTop()
        {
            WithOverlay((window, _) =>
            {
                Assert.Equal(WindowStyle.None, window.WindowStyle);
                Assert.Equal(ResizeMode.NoResize, window.ResizeMode);
                Assert.False(window.ShowInTaskbar);
                Assert.True(window.Topmost);
                Assert.Equal((double)window.FindResource("Size.Overlay.Width"), window.Width);
                Assert.Equal((double)window.FindResource("Size.Overlay.Height"), window.MinHeight);
                Assert.Equal(SizeToContent.Height, window.SizeToContent);
            });
        }

        [Fact]
        public void SCROVL007_TheOverlayNeverTakesFocus()
        {
            WithOverlay((window, _) =>
            {
                Assert.False(window.ShowActivated);
                Assert.False(window.Focusable);
                Assert.True(WindowStyles.IsNonActivating(new WindowInteropHelper(window).Handle));
            });
        }

        [Fact]
        public void SCROVL019_SCROVL020_SCROVL021_SCROVL022_TheOverlayAndItsPartsHaveNames()
        {
            WithOverlay((window, fixture) =>
            {
                Assert.Equal("Mini overlay", AutomationProperties.GetName(window));
                Assert.Equal("OverlayWindow", AutomationProperties.GetAutomationId(window));
                Assert.Equal("Mini overlay", window.Title);

                fixture.PressX();
                Pump(window);
                Assert.StartsWith("Shift up, ", AutomationProperties.GetName(Find<DependencyObject>(window, "LastPressGroup")), StringComparison.Ordinal);
                Assert.Equal("OverlayLastPress", AutomationProperties.GetAutomationId(Find<DependencyObject>(window, "LastPressGroup")));

                Assert.Equal(AutomationLiveSetting.Polite, AutomationProperties.GetLiveSetting(Find<TextBlock>(window, "StatusLine")));
                Button close = Find<Button>(window, "CloseButton");
                Assert.Equal("Close mini overlay", AutomationProperties.GetName(close));
                Assert.Equal("OverlayCloseButton", AutomationProperties.GetAutomationId(close));
            });
        }

        [Fact]
        public void SCROVL002_TheOverlayShowsTheLastPressAsAChipAndTheFunction()
        {
            WithOverlay((window, fixture) =>
            {
                Assert.Equal("Nothing yet", Find<TextBlock>(window, "LastPressAction").Text);

                fixture.PressX();
                Pump(window);

                Assert.Equal("Shift up", Find<TextBlock>(window, "LastPressAction").Text);
            });
        }

        [Fact]
        public void SCROVL026_ALongFunctionNameWrapsAndTheOverlayGrowsTaller()
        {
            WithOverlay((window, fixture) =>
            {
                double width = window.ActualWidth;
                double oneLine = window.ActualHeight;
                fixture.MapXTo(ZwiftFunction.NavigateDown);
                fixture.PressX();
                fixture.RaiseZwift(false);
                Pump(window);

                var name = Find<TextBlock>(window, "LastPressAction");
                Rect slot = System.Windows.Controls.Primitives.LayoutInformation.GetLayoutSlot(name);
                Assert.Equal(TextWrapping.Wrap, name.TextWrapping);
                Assert.True(name.ActualWidth <= slot.Width + 0.5, $"The function name is {name.ActualWidth} wide in a {slot.Width} slot.");
                Assert.True(name.DesiredSize.Height <= slot.Height + 0.5, "The function name is cut off at the bottom.");
                Assert.Equal(width, window.ActualWidth);
                Assert.True(window.ActualHeight >= oneLine, "The overlay got shorter.");
            });
        }

        [Fact]
        public void SCROVL004_TheStatusLineShowsOnlyWhileThereIsAProblem()
        {
            WithOverlay((window, fixture) =>
            {
                Assert.Equal(string.Empty, Find<TextBlock>(window, "StatusLine").Text);
                Assert.Equal(Visibility.Collapsed, Find<StatusDot>(window, "StatusMark").Visibility);

                fixture.RaiseZwift(false);
                Pump(window);

                Assert.Equal("Zwift can't see your controller", Find<TextBlock>(window, "StatusLine").Text);
                Assert.Equal(Visibility.Visible, Find<StatusDot>(window, "StatusMark").Visibility);
                Assert.False(Find<StatusDot>(window, "StatusMark").IsOk);
            });
        }

        [Fact]
        public void SCROVL015_ThePanelFadesToTheFadedOpacityAndBackOnAPress()
        {
            WithOverlay((window, fixture) =>
            {
                Border panel = Find<Border>(window, "FloatingPanel");
                Assert.Equal(1.0, panel.Opacity);

                fixture.Time.Advance(OverlayViewModel.FadeDelay);
                fixture.ViewModel.CheckFade();
                Pump(window);
                Assert.Equal((double)window.FindResource("Opacity.Overlay.Faded"), panel.Opacity);

                fixture.PressX();
                Pump(window);
                Assert.Equal(1.0, panel.Opacity);
            });
        }

        [Fact]
        public void SCROVL012_TheOverlayOpensWhereItWasLeft()
        {
            WithOverlay(
                (window, _) =>
                {
                    Assert.Equal(SystemParameters.VirtualScreenLeft, window.Left);
                    Assert.Equal(SystemParameters.VirtualScreenTop, window.Top);
                },
                fixture => fixture.Settings.SetOverlayPosition(new OverlayPosition(SystemParameters.VirtualScreenLeft, SystemParameters.VirtualScreenTop)));
        }

        [Fact]
        public void SCROVL013_WithoutASavedPositionTheOverlayOpensAtTheTopRightOfTheWorkArea()
        {
            WithOverlay((window, _) =>
            {
                double margin = (double)window.FindResource("Size.Overlay.Margin");

                Assert.Equal(SystemParameters.WorkArea.Right - window.Width - margin, window.Left);
                Assert.Equal(SystemParameters.WorkArea.Top + margin, window.Top);
            });
        }

        [Fact]
        public void SCROVL014_ASavedPositionOffEveryScreenIsMovedOntoOne()
        {
            WithOverlay(
                (window, _) =>
                {
                    Assert.True(window.Left >= SystemParameters.VirtualScreenLeft);
                    Assert.True(window.Top >= SystemParameters.VirtualScreenTop);
                    Assert.True(window.Left + window.Width <= SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth);
                    Assert.True(window.Top + window.MinHeight <= SystemParameters.VirtualScreenTop + SystemParameters.VirtualScreenHeight);
                },
                fixture => fixture.Settings.SetOverlayPosition(new OverlayPosition(-90000, 90000)));
        }

        [Fact]
        public void SCROVL011_TheCloseButtonClosesTheOverlayAndRaisesWindowClosedOnce()
        {
            TestApplication.Run(() =>
            {
                using var fixture = new Fixture();
                var window = new OverlayWindow(fixture.ViewModel, fixture.Settings);
                int closed = 0;
                window.WindowClosed += (_, _) => closed++;
                window.Open();
                Pump(window);

                var invoke = (IInvokeProvider)new ButtonAutomationPeer(Find<Button>(window, "CloseButton")).GetPattern(PatternInterface.Invoke)!;
                invoke.Invoke();
                Pump(window);

                Assert.Equal(1, closed);
                Assert.False(window.IsVisible);
            });
        }

        [Fact]
        public void TheConstructorRefusesNulls()
        {
            TestApplication.Run(() =>
            {
                using var fixture = new Fixture();

                Assert.Throws<ArgumentNullException>(() => new OverlayWindow(null!, fixture.Settings));
                Assert.Throws<ArgumentNullException>(() => new OverlayWindow(fixture.ViewModel, null!));
            });
        }
    }
}
