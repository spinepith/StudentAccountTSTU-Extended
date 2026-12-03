using Avalonia;
using Avalonia.Styling;

using StudentAccountTSTU.Models;

namespace StudentAccountTSTU.Services;

internal sealed class ThemeService {
    public static ThemeVariant ToThemeVariant(ThemeMode mode) => mode switch {
        ThemeMode.Light  => ThemeVariant.Light,
        ThemeMode.Dark   => ThemeVariant.Dark,
        ThemeMode.System => ThemeVariant.Default,
        _                => ThemeVariant.Dark
    };

    public void ApplyTheme(ThemeMode mode) {
        if (Application.Current is { } app)
            app.RequestedThemeVariant = ToThemeVariant(mode);
    }
}
