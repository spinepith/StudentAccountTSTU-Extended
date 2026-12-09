using System;

using Avalonia.Data;
using Avalonia.Markup.Xaml;

namespace StudentAccountTSTU.Services.Localization;

internal sealed class TranslateExtension : MarkupExtension {
    public string Key { get; set; } = string.Empty;

    public override object ProvideValue(IServiceProvider serviceProvider) {
        var localization = LocalizationService.Current;
        if (localization is null) return Key;

        return new Binding($"[{Key}]") {
            Source = localization,
            Mode = BindingMode.OneWay
        };
    }
}
