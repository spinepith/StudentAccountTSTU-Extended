using System;
using System.ComponentModel;

using Avalonia;
using Avalonia.Styling;

using StudentAccountTSTU.Models;

namespace StudentAccountTSTU.Services;

internal sealed class ThemeService {
    private Settings? _settings;
    private bool _subscribedToApp;

    public event Action<ThemeVariant>? EffectiveThemeChanged;

    public ThemeVariant EffectiveTheme =>
        Application.Current?.ActualThemeVariant ?? ThemeVariant.Dark;

    public static ThemeVariant ToThemeVariant(ThemeMode mode) => mode switch {
        ThemeMode.Light  => ThemeVariant.Light,
        ThemeMode.Dark   => ThemeVariant.Dark,
        ThemeMode.System => ThemeVariant.Default,
        _                => ThemeVariant.Dark
    };

    public void Initialize(Settings settings) {
        if (_settings is not null)
            _settings.PropertyChanged -= OnSettingsPropertyChanged;

        _settings = settings;
        _settings.PropertyChanged += OnSettingsPropertyChanged;

        if (Application.Current is { } app && !_subscribedToApp) {
            app.ActualThemeVariantChanged += OnActualThemeVariantChanged;
            _subscribedToApp = true;
        }

        ApplyTheme(settings.Theme);
    }

    public void ApplyTheme(ThemeMode mode) {
        if (Application.Current is { } app) {
            app.RequestedThemeVariant = ToThemeVariant(mode);
            EffectiveThemeChanged?.Invoke(app.ActualThemeVariant);
        }
    }

    private void OnSettingsPropertyChanged(object? sender, PropertyChangedEventArgs e) {
        if (e.PropertyName == nameof(Settings.Theme) && _settings is not null)
            ApplyTheme(_settings.Theme);
    }

    private void OnActualThemeVariantChanged(object? sender, EventArgs e) {
        if (_settings?.Theme == ThemeMode.System && Application.Current is { } app)
            EffectiveThemeChanged?.Invoke(app.ActualThemeVariant);
    }
}
