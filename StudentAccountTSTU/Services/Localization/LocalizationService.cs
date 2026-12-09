using System;
using System.ComponentModel;
using System.Globalization;

using Avalonia;
using Avalonia.Controls;

using StudentAccountTSTU.Models;

namespace StudentAccountTSTU.Services.Localization;

public sealed class LocalizationService : INotifyPropertyChanged {
    private const string IndexerPropertyName = "Item[]";
    private readonly Settings _settings;

    internal static LocalizationService? Current { get; private set; }

    internal LocalizationService(Settings settings) => _settings = settings;

    public event PropertyChangedEventHandler? PropertyChanged;

    public AppLanguage Language => _settings.Language ?? AppLanguage.Russian;

    public string this[string key] => ResolveString(Language, key, FindResource);

    internal void Initialize() {
        Current = this;
        if (_settings.Language is null)
            _settings.Language = DetectSystemLanguage(CultureInfo.CurrentUICulture.Name);
        _settings.PropertyChanged += OnSettingsPropertyChanged;
        RaiseLanguageChanged();
    }

    internal void SetLanguage(AppLanguage language) => _settings.Language = language;

    internal string Format(string key, params object?[] arguments) =>
        string.Format(GetCulture(Language), this[key], arguments);

    internal string FormatUpdated(DateTime value) =>
        Format("common.updated", FormatDateTime(value));

    internal string FormatUpdated(DateTimeOffset value) =>
        FormatUpdated(value.DateTime);

    internal string FormatDateTime(DateTime value) =>
        FormatDateTime(value, Language);

    internal string FormatDateTime(DateTimeOffset value) =>
        FormatDateTime(value.DateTime);

    internal string TranslateWeekday(string value) {
        var key = value.Trim().ToLowerInvariant() switch {
            "нечетная" or "нечётная" => "schedule.oddWeek",
            "четная" or "чётная" => "schedule.evenWeek",
            "пн" or "понедельник" or "mon" or "monday" => "weekday.monday",
            "вт" or "вторник" or "tue" or "tuesday" => "weekday.tuesday",
            "ср" or "среда" or "wed" or "wednesday" => "weekday.wednesday",
            "чт" or "четверг" or "thu" or "thursday" => "weekday.thursday",
            "пт" or "пятница" or "fri" or "friday" => "weekday.friday",
            "сб" or "суббота" or "sat" or "saturday" => "weekday.saturday",
            "вс" or "воскресенье" or "sun" or "sunday" => "weekday.sunday",
            _ => null
        };

        return key is null ? value : this[key];
    }

    internal static string FormatDateTime(DateTime value, AppLanguage language) =>
        value.ToString(language == AppLanguage.Russian ? "dd.MM.yyyy HH:mm" : "MMM d, yyyy h:mm tt", GetCulture(language));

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
