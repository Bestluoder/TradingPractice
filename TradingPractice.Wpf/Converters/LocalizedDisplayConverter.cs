using System;
using System.Globalization;
using System.Windows.Data;
using TradingPractice.Core.Models;
using TradingPractice.Wpf.Localization;

namespace TradingPractice.Wpf.Converters
{
    public sealed class LocalizedDisplayConverter : IMultiValueConverter
    {
        public object Convert(
            object[] values,
            Type targetType,
            object parameter,
            CultureInfo culture)
        {
            object value = values != null && values.Length > 0
                ? values[0]
                : null;
            string resourceKey = GetResourceKey(value);

            return resourceKey == null
                ? value?.ToString() ?? string.Empty
                : LocalizationManager.Current.GetString(resourceKey);
        }

        public object[] ConvertBack(
            object value,
            Type[] targetTypes,
            object parameter,
            CultureInfo culture)
        {
            throw new NotSupportedException();
        }

        private static string GetResourceKey(object value)
        {
            if (value is OrderSide)
            {
                return $"Enum_OrderSide_{value}";
            }

            if (value is OrderStatus)
            {
                return $"Enum_OrderStatus_{value}";
            }

            var culture = value as CultureInfo;

            if (culture != null)
            {
                return $"Language_{culture.Name}";
            }

            return null;
        }
    }
}
