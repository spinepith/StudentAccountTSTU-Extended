using System.Collections.Generic;

using StudentAccountTSTU.Models;
using StudentAccountTSTU.Services.Localization;
using Xunit;

namespace StudentAccountTSTU.Tests;

public sealed class LocalizationServiceTests {
    [Theory]
    [InlineData("ru-RU", AppLanguage.Russian)]
    [InlineData("ru", AppLanguage.Russian)]
    [InlineData("en-US", AppLanguage.English)]
    [InlineData(null, AppLanguage.English)]
    public void DetectSystemLanguageSelectsRussianOnlyForRussianCultures(string? culture, AppLanguage expected) {
        Assert.Equal(expected, LocalizationService.DetectSystemLanguage(culture));
    }

    [Fact]
    public void FormatDateTimeUsesRussianDateFormat() {
        var date = new DateTime(2026, 12, 10, 13, 5, 0);

        var result = LocalizationService.FormatDateTime(date, AppLanguage.Russian);

        Assert.Equal("10.12.2026 13:05", result);
    }

    [Fact]
    public void FormatDateTimeUsesEnglishDateFormat() {
        var date = new DateTime(2026, 12, 10, 13, 5, 0);

        var result = LocalizationService.FormatDateTime(date, AppLanguage.English);

        Assert.Equal("Dec 10, 2026 1:05 PM", result);
    }

    [Fact]
    public void ResolveStringReturnsRequestedLanguage() {
        var resources = new Dictionary<string, object> {
            ["loc.ru.common.back"] = "НАЗАД",
            ["loc.en.common.back"] = "BACK"
        };

        var result = LocalizationService.ResolveString(
            AppLanguage.Russian,
            "common.back",
            key => resources.TryGetValue(key, out var value) ? value : null);

        Assert.Equal("НАЗАД", result);
    }

    [Fact]
    public void ResolveStringFallsBackToEnglishWhenTranslationIsMissing() {
        var resources = new Dictionary<string, object> {
            ["loc.en.common.back"] = "BACK"
        };

        var result = LocalizationService.ResolveString(
            AppLanguage.Russian,
            "common.back",
            key => resources.TryGetValue(key, out var value) ? value : null);

        Assert.Equal("BACK", result);
    }

    [Fact]
    public void ResolveStringReturnsKeyWhenNoTranslationExists() {
        var result = LocalizationService.ResolveString(AppLanguage.English, "missing.key", _ => null);

        Assert.Equal("missing.key", result);
    }
}
