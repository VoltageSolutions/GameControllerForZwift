using System.Globalization;
using System.Windows.Data;

namespace GameControllerForZwift.UI.WPF.Converters
{
    /// <summary>Turns the zero-based index of an item into the number it shows in a <see cref="Controls.NumberedList"/>.</summary>
    public sealed class OneBasedNumberConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
            value is int index ? (index + 1).ToString(culture) : string.Empty;

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
