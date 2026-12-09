using System;
using System.Globalization;
using Avalonia.Data.Converters;

namespace StudentAccountTSTU.Services.Localization;

internal sealed class WeekdayConverter : IValueConverter {
    public static WeekdayConverter Instance { get; } = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is string day && LocalizationService.Current is { } localization
            ? localization.TranslateWeekday(day)
            : value;

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
