using System.Text.Json;
using Avalonia.Styling;
using StudentAccountTSTU.Models;
using StudentAccountTSTU.Services;
using Xunit;

namespace StudentAccountTSTU.Tests;

public class ThemeServiceTests {
    [Theory]
    [InlineData(ThemeMode.Light, "Light")]
    [InlineData(ThemeMode.Dark, "Dark")]
    [InlineData(ThemeMode.System, "Default")]
    public void ToThemeVariant_MapsThemeModeCorrectly(ThemeMode mode, string expectedKey) {
        var variant = ThemeService.ToThemeVariant(mode);

        Assert.Equal(expectedKey, variant.Key.ToString());
    }

    [Fact]
    public void ToThemeVariant_FallsBackToDark_ForUnknownValue() {
        var variant = ThemeService.ToThemeVariant((ThemeMode)999);

        Assert.Equal(ThemeVariant.Dark, variant);
    }

    [Theory]
    [InlineData(ThemeMode.System)]
    [InlineData(ThemeMode.Light)]
    [InlineData(ThemeMode.Dark)]
    public void Settings_RoundTripsThemeModeInJson(ThemeMode mode) {
        var settings = new Settings { Theme = mode };

        var json = JsonSerializer.Serialize(settings);
        var restored = JsonSerializer.Deserialize<Settings>(json);

        Assert.NotNull(restored);
        Assert.Equal(mode, restored.Theme);
    }
}
