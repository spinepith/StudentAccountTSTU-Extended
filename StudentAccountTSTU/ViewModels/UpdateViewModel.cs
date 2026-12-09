using System;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using StudentAccountTSTU.Models;
using StudentAccountTSTU.Services;
using StudentAccountTSTU.Services.Updates;
using StudentAccountTSTU.Services.Localization;

namespace StudentAccountTSTU.ViewModels;

internal partial class UpdateViewModel : ObservableObject {
    private readonly UpdateChecker _checker;
    private readonly UpdateStateStore _stateStore;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SkipUpdateCommand))]
    private UpdateAvailability? _availableUpdate;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasStatusMessage))]
    private string? _statusMessage;
    private string? _statusKey;
    private object?[] _statusArguments = Array.Empty<object?>();

    internal UpdateViewModel(UpdateChecker checker, UpdateStateStore stateStore) {
        _checker = checker;
        _stateStore = stateStore;
        if (LocalizationService.Current is { } localization)
            localization.PropertyChanged += (_, args) => {
                if (args.PropertyName != nameof(LocalizationService.Language)) return;
                OnPropertyChanged(nameof(UpdateBannerText));
                OnPropertyChanged(nameof(UpdateActionText));
                if (_statusKey is not null)
                    StatusMessage = localization.Format(_statusKey, _statusArguments);
            };
    }

    public bool HasUpdate => AvailableUpdate is not null;
    public bool CanSkipUpdate => AvailableUpdate is not null;
    public bool HasStatusMessage => !string.IsNullOrWhiteSpace(StatusMessage);
    public bool IsBrowser => OperatingSystem.IsBrowser();
    public string UpdateBannerText => AvailableUpdate is null ? string.Empty : LocalizationService.Current?.Format("update.available", AvailableUpdate.AvailableVersion)
        ?? $"Version {AvailableUpdate.AvailableVersion} is available";
    public string UpdateActionText => LocalizationService.Current?[IsBrowser ? "update.reload" : "update.download"]
        ?? (IsBrowser ? "RELOAD PAGE" : "DOWNLOAD UPDATE");
    public string? UpdateUrl => AvailableUpdate?.Asset?.DownloadUrl ?? AvailableUpdate?.Release.HtmlUrl;

    partial void OnAvailableUpdateChanged(UpdateAvailability? value) {
        OnPropertyChanged(nameof(HasUpdate));
        OnPropertyChanged(nameof(CanSkipUpdate));
        OnPropertyChanged(nameof(UpdateBannerText));
        OnPropertyChanged(nameof(UpdateUrl));
    }

    [RelayCommand]
    private async Task OpenUpdate() {
        if (IsBrowser) {
            BrowserUpdateInterop.ReloadPage();
            return;
        }
        if (!Uri.TryCreate(UpdateUrl, UriKind.Absolute, out var uri)) return;
        var topLevel = App.TopLevel;
        if (topLevel is not null)
            await topLevel.Launcher.LaunchUriAsync(uri);
    }

    [RelayCommand]
    internal async Task CheckForUpdates() => await CheckAsync(DateTimeOffset.UtcNow);

    internal async Task CheckOnStartupAsync(DateTimeOffset? now = null) {
        var state = await _stateStore.GetAsync();
        var checkTime = now ?? DateTimeOffset.UtcNow;
        if (!UpdateCheckPolicy.IsDue(state.LastCheckedAt, checkTime)) return;
        await CheckAsync(checkTime);
    }

    private async Task CheckAsync(DateTimeOffset now) {
        if (IsBusy) return;
        IsBusy = true;
        try {
            await _stateStore.SetLastCheckedAtAsync(now);
            var current = AppVersionProvider.ReadCurrent();
            var candidate = await _checker.CheckAsync(current);
            var state = await _stateStore.GetAsync();
            var skipped = candidate is not null && state.SkippedVersion == candidate.AvailableVersion.ToString();
            AvailableUpdate = skipped ? null : candidate;
            if (skipped)
                SetLocalizedStatus("update.skipped", candidate!.AvailableVersion);
            else if (AvailableUpdate is null)
                SetLocalizedStatus("update.latest");
            else
                SetLocalizedStatus("update.available", AvailableUpdate.AvailableVersion);
        }
        catch (ReleaseClientException exception) {
            SetLocalizedStatus(exception.Error switch {
                ReleaseClientError.RateLimited => "update.rateLimited",
                ReleaseClientError.Timeout => "update.timeout",
                ReleaseClientError.Network => "update.network",
                _ => "update.releasesError"
            });
        }
        catch (Exception) {
            SetLocalizedStatus("update.error");
        }
        finally {
            IsBusy = false;
            OnPropertyChanged(nameof(HasStatusMessage));
        }
    }

    [RelayCommand(CanExecute = nameof(CanSkipUpdate))]
    private async Task SkipUpdate() {
        if (AvailableUpdate is null) return;
        var skippedVersion = AvailableUpdate.AvailableVersion.ToString();
        await _stateStore.SetSkippedVersionAsync(skippedVersion);
        AvailableUpdate = null;
        SetLocalizedStatus("update.skipped", skippedVersion);
        OnPropertyChanged(nameof(HasStatusMessage));
    }

    private void SetLocalizedStatus(string key, params object?[] arguments) {
        _statusKey = key;
        _statusArguments = arguments;
        StatusMessage = LocalizationService.Current?.Format(key, arguments) ?? key;
    }
}
