using GameControllerForZwift.UI.WPF.Controls;
using GameControllerForZwift.UI.WPF.Views;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace GameControllerForZwift.UnitTests.Theme
{
    /// <summary>
    /// A change to a token reaches the components and the screens with no other change (UX-S-003).
    /// </summary>
    [Collection(WpfWindows.Name)]
    public class TokenPropagationTests
    {
        private static void Render(Window window) => window.Dispatcher.Invoke(DispatcherPriority.ApplicationIdle, () => { });

        private static double Gap(FrameworkElement above, FrameworkElement below) =>
            below.TranslatePoint(default, above).Y - above.ActualHeight;

        [Fact]
        public void UXS003_ATokenChangeReachesAComponentAndAScreen()
        {
            TestApplication.Run(() =>
            {
                var button = new Button { Content = "Save" };
                var page = new SupportPage();
                var panel = new Grid { ColumnDefinitions = { new ColumnDefinition { Width = GridLength.Auto }, new ColumnDefinition() } };
                Grid.SetColumn(page, 1);
                panel.Children.Add(button);
                panel.Children.Add(page);
                var window = new Window { Content = panel, Width = 700, Height = 800, ShowActivated = false, ShowInTaskbar = false, Left = -20000, Top = -20000 };
                window.Show();
                try
                {
                    Render(window);
                    var primary = (Button)page.FindName("KofiButton");
                    var star = (ActionRow)page.FindName("StarButton");
                    var share = (ActionRow)page.FindName("ShareButton");
                    Assert.NotEqual(90, button.ActualHeight);
                    Assert.NotEqual(96, primary.ActualHeight);
                    Assert.NotEqual(30, Gap(star, share));

                    // Only the tokens change, in the resources of this window.
                    window.Resources["Size.Button.Height"] = 90.0;
                    window.Resources["Size.Button.Primary.Height"] = 96.0;
                    window.Resources["Layout.RowGap"] = 30.0;
                    Render(window);

                    Assert.Equal(90, button.ActualHeight);
                    Assert.Equal(96, primary.ActualHeight);
                    Assert.Equal(30, Gap(star, share), 3);
                }
                finally
                {
                    window.Close();
                }
            });
        }
    }
}
