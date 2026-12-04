using System;

using CommunityToolkit.Mvvm.ComponentModel;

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

    public bool IsOffline => Mode == AppMode.Offline;

    public string OfflineBannerText => CacheDate.HasValue
        ? $"Офлайн-режим · данные от {CacheDate.Value.ToLocalTime():dd.MM.yyyy HH:mm}"
        : "Офлайн-режим";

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
