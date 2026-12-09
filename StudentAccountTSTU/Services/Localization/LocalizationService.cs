using System;
using System.ComponentModel;
using System.Globalization;

using Avalonia;
using Avalonia.Controls;

using StudentAccountTSTU.Models;

namespace StudentAccountTSTU.Services.Localization;

internal sealed class LocalizationService {
    private const string IndexerPropertyName = "Item[]";
    private readonly Settings _settings;

    internal static LocalizationService? Current { get; private set; }

    internal LocalizationService(Settings settings) => _settings = settings;

    public event PropertyChangedEventHandler? PropertyChanged;

    internal AppLanguage Language => _settings.Language ?? AppLanguage.Russian;

    internal string this[string key] => ResolveString(Language, key, FindResource);

    internal void Initialize() {
        Current = this;
        _settings.PropertyChanged += OnSettingsPropertyChanged;
        RaiseLanguageChanged();
    }

    internal void SetLanguage(AppLanguage language) => _settings.Language = language;

    internal string Format(string key, params object?[] arguments) =>
        string.Format(GetCulture(Language), this[key], arguments);

    internal static string ResolveString(
        AppLanguage language,
        string key,
        Func<string, object?> resourceLookup) {
        var localized = resourceLookup(GetResourceKey(language, key))?.ToString();
        if (!string.IsNullOrEmpty(localized)) return localized;

        var fallback = resourceLookup(GetResourceKey(AppLanguage.English, key))?.ToString();
        return string.IsNullOrEmpty(fallback) ? key : fallback;
    }

    internal static AppLanguage DetectSystemLanguage(string? cultureName) =>
        cultureName?.StartsWith("ru", StringComparison.OrdinalIgnoreCase) == true
            ? AppLanguage.Russian
            : AppLanguage.English;

    internal static CultureInfo GetCulture(AppLanguage language) =>
        language == AppLanguage.Russian ? CultureInfo.GetCultureInfo("ru-RU") : CultureInfo.GetCultureInfo("en-US");

    private static string GetResourceKey(AppLanguage language, string key) =>
        $"loc.{(language == AppLanguage.Russian ? "ru" : "en")}.{key}";

    private static object? FindResource(string key) {
        var application = Application.Current;
        return application is not null && application.TryFindResource(key, out var value) ? value : null;
    }

    private void OnSettingsPropertyChanged(object? sender, PropertyChangedEventArgs e) {
        if (e.PropertyName == nameof(Settings.Language))
            RaiseLanguageChanged();
    }

    private void RaiseLanguageChanged() {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Language)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(IndexerPropertyName));
    }
}
