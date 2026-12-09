using System;
using System.Globalization;

using Avalonia.Data;
using Avalonia.Data.Converters;
using Avalonia.Markup.Xaml;

namespace StudentAccountTSTU.Services.Localization;

internal sealed class TranslateExtension : MarkupExtension {
    public string Key { get; set; } = string.Empty;

    public override object ProvideValue(IServiceProvider serviceProvider) {
        var localization = LocalizationService.Current;
        if (localization is null) return Key;

        return new Binding(nameof(LocalizationService.Language)) {
            Source = localization,
            Mode = BindingMode.OneWay,
            Converter = new LocalizationValueConverter(localization, Key)
        };
    }

    private sealed class LocalizationValueConverter(LocalizationService localization, string key) : IValueConverter {
        public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => localization[key];

        public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
            throw new NotSupportedException();
    }
}
