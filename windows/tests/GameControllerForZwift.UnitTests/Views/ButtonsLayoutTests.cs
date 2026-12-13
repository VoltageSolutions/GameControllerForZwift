using GameControllerForZwift.UI.WPF.Tests.Screenshots;
using GameControllerForZwift.UI.WPF.Theme;
using GameControllerForZwift.UI.WPF.Views;
using System.Windows;
using System.Windows.Controls;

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
                    using var harness = new ScreenCatalogTests.Harness(theme, true, true, null);
                    harness.Open(ScreenCatalogTests.Sizes.Single(size => size.Name == "desktop"));
                    harness.Shell.SelectTab(ShellTab.Buttons);
                    harness.Pump();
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
        public void SCRBTN049_TheControllerColumnIsTheDrawingPlusTheCardPaddingAndGap()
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
    }
}
