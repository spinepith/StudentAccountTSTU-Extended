using System.Collections.Generic;

using StudentAccountTSTU.Models;
using StudentAccountTSTU.Services.Localization;
using Xunit;

namespace StudentAccountTSTU.Tests;

public sealed class LocalizationServiceTests {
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
