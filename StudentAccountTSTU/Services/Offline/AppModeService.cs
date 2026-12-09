using System;

using CommunityToolkit.Mvvm.ComponentModel;
using StudentAccountTSTU.Services.Localization;

namespace StudentAccountTSTU.Services.Offline;

internal enum AppMode {
    Online,
    Offline
}

internal sealed partial class AppModeService : ObservableObject {
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsOffline))]
    private AppMode _mode = AppMode.Online;

    [ObservableProperty]
    private DateTimeOffset? _cacheDate;

    public AppModeService() {
        if (LocalizationService.Current is { } localization)
            localization.PropertyChanged += (_, args) => {
                if (args.PropertyName == nameof(LocalizationService.Language))
                    OnPropertyChanged(nameof(OfflineBannerText));
            };
    }

    public bool IsOffline => Mode == AppMode.Offline;

    public string OfflineBannerText => CacheDate.HasValue
        ? LocalizationService.Current?.Format("offline.savedAt", LocalizationService.Current.FormatDateTime(CacheDate.Value.ToLocalTime()))
            ?? $"Offline mode · data saved {CacheDate.Value.ToLocalTime():dd.MM.yyyy HH:mm}"
        : LocalizationService.Current?["offline.banner"] ?? "Offline mode";

    partial void OnCacheDateChanged(DateTimeOffset? value) {
        OnPropertyChanged(nameof(OfflineBannerText));
    }

    public void EnterOffline(DateTimeOffset? cacheDate) {
        CacheDate = cacheDate;
        Mode = AppMode.Offline;
    }

    public void EnterOnline() {
        Mode = AppMode.Online;
        CacheDate = null;
    }
}
