using System.Windows.Controls;

namespace GameControllerForZwift.UI.WPF.Controls
{
    /// <summary>
    /// The NumberedList component: a list of steps, each in a numbered badge with its text beside it. The control draws
    /// the numbers, so they are not part of the strings (SCR-SETUP-050). Its style is in Resources/Components.xaml.
    /// </summary>
    public class NumberedList : ItemsControl
    {
        static NumberedList()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(NumberedList), new System.Windows.FrameworkPropertyMetadata(typeof(NumberedList)));
        }

        /// <summary>Creates the list. Every item gets its own index, which the template turns into its number.</summary>
        public NumberedList()
        {
            AlternationCount = int.MaxValue;
        }
    }
}
