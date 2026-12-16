using GameControllerForZwift.UI.WPF.Controls;
using GameControllerForZwift.UI.WPF.Tests.Screenshots;
using GameControllerForZwift.UI.WPF.Theme;
using GameControllerForZwift.UI.WPF.Views;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace GameControllerForZwift.UI.WPF.Tests.Views
{
    /// <summary>The layout of the Buttons page in a real window (docs/spec/screens/buttons.md, docs/spec/ux/style-system.md).</summary>
    [Collection(GameControllerForZwift.UnitTests.WpfWindows.Name)]
    public class ButtonsLayoutTests
    {
        /// <summary>Opens the real window at the desktop size on the Buttons tab, runs the test on its page, and restores the application.</summary>
        private static void OnDesktopButtonsPage(Action<ControllerSetupPage> test)
        {
            GameControllerForZwift.UnitTests.TestApplication.Run(() =>
            {
                Application app = Application.Current;
                ThemeMode originalMode = app.ThemeMode;
                var originalDictionaries = app.Resources.MergedDictionaries.ToList();
                try
                {
                    using var theme = new ThemeService();
                    theme.Apply(Appearance.Light);
                    using var harness = new ScreenCatalogTests.Harness(theme, true, 1, null);
                    ScreenCatalogTests.WindowSize desktop = ScreenCatalogTests.Sizes.Single(size => size.Name == "desktop");
                    harness.Open(desktop);
                    harness.Shell.SelectTab(ShellTab.Buttons);
                    harness.Pump();
                    Assert.True(
                        Math.Abs(harness.Window.ActualWidth - desktop.Width) < 1,
                        $"The test window is {harness.Window.ActualWidth} wide instead of {desktop.Width}.");
                    test(Descendants<ControllerSetupPage>(harness.Window).Single());
                }
                finally
                {
                    app.ThemeMode = originalMode;
                    app.Resources.MergedDictionaries.Clear();
                    foreach (ResourceDictionary dictionary in originalDictionaries)
                    {
                        app.Resources.MergedDictionaries.Add(dictionary);
                    }
                }
            });
        }

        private static IEnumerable<T> Descendants<T>(DependencyObject root) where T : DependencyObject
        {
            int count = System.Windows.Media.VisualTreeHelper.GetChildrenCount(root);
            for (int i = 0; i < count; i++)
            {
                DependencyObject child = System.Windows.Media.VisualTreeHelper.GetChild(root, i);
                if (child is T match)
                {
                    yield return match;
                }

                foreach (T inner in Descendants<T>(child))
                {
                    yield return inner;
                }
            }
        }

        [Fact]
        public void SCRBTN056_TheControllerColumnIsTheDrawingPlusTheCardPaddingAndGap()
        {
            OnDesktopButtonsPage(page =>
            {
                Assert.True(page.ActualWidth >= (double)page.FindResource("Size.Breakpoint.TwoColumn"), $"The page is {page.ActualWidth} wide, so it is not in two columns.");

                var column = Assert.IsType<ColumnDefinition>(page.FindName("ControllerColumn"));
                var padding = Assert.IsType<Thickness>(page.FindResource("Layout.CardPadding"));
                double expected = (double)page.FindResource("Size.DiagramWidth") + padding.Left + padding.Right + (double)page.FindResource("Layout.CardGap");

                Assert.Equal(GridUnitType.Pixel, column.Width.GridUnitType);
                Assert.Equal(expected, column.Width.Value, 0.01);
            });
        }

        [Fact]
        public void UXS022_TheControllerDrawingOnButtonsIsNotClipped()
        {
            OnDesktopButtonsPage(page =>
            {
                ControllerDiagramView diagram = Descendants<ControllerDiagramView>(page).Single();
                Assert.Equal("ButtonsControllerImage", System.Windows.Automation.AutomationProperties.GetAutomationId(diagram));

                IReadOnlyList<Clip> clips = ClippingCheck.Find(page);

                Assert.Empty(clips);
            });
        }

        [Fact]
        public void UXS021_TheCheckFindsADrawingWiderThanItsCard()
        {
            GameControllerForZwift.UnitTests.TestApplication.Run(() =>
            {
                // The old Buttons card: 288 px inside, and a 296 px drawing.
                var card = new Grid { Width = 288, Height = 300, Children = { new ControllerDiagramView { Width = 296, Height = 249, HorizontalAlignment = HorizontalAlignment.Center } } };
                var window = new Window { Content = card, Width = 600, Height = 500, ShowActivated = false, ShowInTaskbar = false };
                window.Show();
                window.Dispatcher.Invoke(DispatcherPriority.ApplicationIdle, () => { });
                try
                {
                    Clip clip = Assert.Single(ClippingCheck.Find(window));
                    Assert.Contains("ControllerDiagramView", clip.Element, StringComparison.Ordinal);
                    Assert.Equal(8, clip.Width, 0.5);
                    Assert.Equal(0, clip.Height);
                }
                finally
                {
                    window.Close();
                }
            });
        }

        [Fact]
        public void UXS021_TheCheckFindsTextWiderThanItsSpace()
        {
            GameControllerForZwift.UnitTests.TestApplication.Run(() =>
            {
                var label = new TextBlock { Text = "A label that is much wider than the space it was given", TextWrapping = TextWrapping.NoWrap };
                var window = new Window { Content = new Grid { Width = 60, Height = 40, Children = { label } }, Width = 600, Height = 500, ShowActivated = false, ShowInTaskbar = false };
                window.Show();
                window.Dispatcher.Invoke(DispatcherPriority.ApplicationIdle, () => { });
                try
                {
                    Clip clip = Assert.Single(ClippingCheck.Find(window));
                    Assert.StartsWith("TextBlock", clip.Element, StringComparison.Ordinal);
                    Assert.True(clip.Width > 0);
                }
                finally
                {
                    window.Close();
                }
            });
        }

        [Fact]
        public void UXS021_TheCheckPassesContentThatFits()
        {
            GameControllerForZwift.UnitTests.TestApplication.Run(() =>
            {
                var card = new Grid { Width = 400, Height = 300, Children = { new ControllerDiagramView { Width = 296, Height = 249, HorizontalAlignment = HorizontalAlignment.Center } } };
                var window = new Window { Content = card, Width = 600, Height = 500, ShowActivated = false, ShowInTaskbar = false };
                window.Show();
                window.Dispatcher.Invoke(DispatcherPriority.ApplicationIdle, () => { });
                try
                {
                    Assert.Empty(ClippingCheck.Find(window));
                }
                finally
                {
                    window.Close();
                }
            });
        }
    }
}
