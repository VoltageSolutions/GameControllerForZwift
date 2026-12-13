using GameControllerForZwift.UI.WPF.Controls;
using GameControllerForZwift.UI.WPF.Tests.ViewModels.Setup;
using GameControllerForZwift.UI.WPF.ViewModels.Setup;
using GameControllerForZwift.UI.WPF.Views.Setup;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace GameControllerForZwift.UI.WPF.Tests.Views
{
    /// <summary>The first-run views bind to their view models (docs/spec/screens/setup.md).</summary>
    [Collection(GameControllerForZwift.UnitTests.WpfWindows.Name)]
    public class SetupViewTests
    {
        private static IEnumerable<T> Descendants<T>(DependencyObject root) where T : DependencyObject
        {
            for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
            {
                DependencyObject child = VisualTreeHelper.GetChild(root, i);
                if (child is T match)
                {
                    yield return match;
                }

                foreach (T nested in Descendants<T>(child))
                {
                    yield return nested;
                }
            }
        }

        private static FrameworkElement ById(DependencyObject root, string id) =>
            Descendants<FrameworkElement>(root).First(e => AutomationProperties.GetAutomationId(e) == id);

        private static void Pump(Window window)
        {
            for (int i = 0; i < 6; i++)
            {
                window.Dispatcher.Invoke(DispatcherPriority.ApplicationIdle, () => { });
            }
        }

        [Theory]
        [InlineData(1280)]
        [InlineData(400)]
        public void SCRSETUP031_SCRSETUP032_SCRSETUP033_EveryScreenShowsItsTitleAndTheSteps(double width)
        {
            GameControllerForZwift.UnitTests.TestApplication.Run(() =>
            {
                var pad = new PressableController();
                using var context = new SetupTestContext(pad, new PressableController("Second"));
                context.MapBumperToShiftUp();
                var view = new SetupView { DataContext = context.Flow };
                var window = new Window { Content = view, Width = width, Height = 800, Left = -20000, ShowActivated = false, ShowInTaskbar = false };
                window.Show();
                try
                {
                    void Check(int step)
                    {
                        Pump(window);
                        Assert.False(string.IsNullOrEmpty(((TextBlock)ById(view, "SetupPageTitle")).Text));
                        var indicator = (StepIndicator)ById(view, "SetupStepIndicator");
                        Assert.Equal($"Setup, step {step} of 2", UIElementAutomationPeer.CreatePeerForElement(indicator).GetName());
                    }

                    context.Flow.Start();
                    Pump(window);
                    Assert.False(string.IsNullOrEmpty(((TextBlock)ById(view, "SetupPageTitle")).Text));
                    Assert.Equal(Visibility.Collapsed, ById(view, "SetupStepIndicator").Visibility);
                    Assert.Equal(Visibility.Collapsed, ById(view, "SetupBackButton").Visibility);
                    ById(view, "SetupWordmark");
                    ById(view, "SetupGetStartedButton");
                    context.Step<WelcomeStepViewModel>().GetStartedCommand.Execute(null);
                    Check(1);
                    Assert.Equal(Visibility.Visible, ById(view, "SetupStepIndicator").Visibility);
                    context.Press(pad, d => d.A = true);
                    context.Step<ConnectStepViewModel>().PairBluetoothCommand.Execute(null);
                    Check(1);
                    context.Flow.Back();
                    context.Step<ConnectStepViewModel>().ContinueCommand.Execute(null);
                    Check(1);
                    context.Press(pad, d => d.A = true);
                    context.Step<ChooseStepViewModel>().ContinueCommand.Execute(null);
                    Check(2);
                    context.Step<NetworkStepViewModel>().ContinueCommand.Execute(null);
                    Check(2);
                    context.SetZwift(true);
                    Pump(window);
                    Assert.Equal("Zwift is connected", ((TextBlock)ById(view, "SetupZwiftStatus")).Text);
                    context.Step<PairZwiftStepViewModel>().HelpCommand.Execute(null);
                    Pump(window);
                    ById(view, "HelpPageTitle");
                    context.Flow.Back();
                    context.Step<PairZwiftStepViewModel>().ContinueCommand.Execute(null);
                    Check(2);
                    context.Press(pad, d => d.RightBumper = true);
                    Check(2);
                    context.Step<TryShiftStepViewModel>().NotYetCommand.Execute(null);
                    Check(2);
                }
                finally
                {
                    window.Close();
                }
            });
        }

        [Fact]
        public void SCRSETUP042_TheMainActionSitsAtTheStartAtItsOwnWidth()
        {
            GameControllerForZwift.UnitTests.TestApplication.Run(() =>
            {
                var pad = new PressableController();
                using var context = new SetupTestContext(pad);
                var view = new SetupView { DataContext = context.Flow };
                var window = new Window { Content = view, Width = 1280, Height = 800, Left = -20000, ShowActivated = false, ShowInTaskbar = false };
                window.Show();
                try
                {
                    context.StartAtConnect();
                    Pump(window);
                    var button = (Button)ById(view, "SetupContinueButton");
                    Assert.Equal(HorizontalAlignment.Left, button.HorizontalAlignment);
                    Assert.True(double.IsPositiveInfinity(button.MaxWidth));
                }
                finally
                {
                    window.Close();
                }
            });
        }

        [Fact]
        public void SCRSETUP043_SCRSETUP044_SCRSETUP045_ConnectShowsTheStateAndTheHint()
        {
            GameControllerForZwift.UnitTests.TestApplication.Run(() =>
            {
                var pad = new PressableController();
                using var context = new SetupTestContext();
                var view = new SetupView { DataContext = context.Flow };
                var window = new Window { Content = view, Width = 1280, Height = 800, Left = -20000, ShowActivated = false, ShowInTaskbar = false };
                window.Show();
                try
                {
                    context.StartAtConnect();
                    Pump(window);
                    Assert.Equal("Connect your controller", ((TextBlock)ById(view, "SetupPageTitle")).Text);
                    Assert.Equal(Visibility.Visible, ById(view, "SetupPairBluetoothButton").Visibility);
                    Assert.Equal(Visibility.Collapsed, ById(view, "SetupDifferentControllerLink").Visibility);
                    Assert.Equal(Visibility.Visible, ById(view, "SetupContinueHint").Visibility);
                    Assert.Equal("Press a button on your controller first.", AutomationProperties.GetHelpText(ById(view, "SetupContinueButton")));

                    context.Connect(pad);
                    Pump(window);
                    Assert.Equal("Let's check your controller", ((TextBlock)ById(view, "SetupPageTitle")).Text);
                    Assert.Equal(Visibility.Collapsed, ById(view, "SetupPairBluetoothButton").Visibility);
                    Assert.Equal(Visibility.Visible, ById(view, "SetupDifferentControllerLink").Visibility);

                    context.Press(pad, d => d.A = true);
                    Pump(window);
                    Assert.Equal(Visibility.Collapsed, ById(view, "SetupContinueHint").Visibility);
                    Assert.Empty(AutomationProperties.GetHelpText(ById(view, "SetupContinueButton")));
                }
                finally
                {
                    window.Close();
                }
            });
        }
    }
}
