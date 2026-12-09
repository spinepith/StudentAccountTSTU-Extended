using System;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.Extensions.DependencyInjection;
using StudentAccountTSTU.Models;
using StudentAccountTSTU.Services;
using StudentAccountTSTU.Services.Updates;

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

    internal UpdateViewModel(UpdateChecker checker, UpdateStateStore stateStore) {
        _checker = checker;
        _stateStore = stateStore;
    }

    public bool HasUpdate => AvailableUpdate is not null;
    public bool CanSkipUpdate => AvailableUpdate is not null;
    public bool HasStatusMessage => !string.IsNullOrWhiteSpace(StatusMessage);
    public bool IsBrowser => OperatingSystem.IsBrowser();
    public string UpdateBannerText => AvailableUpdate is null ? string.Empty : $"Доступна версия {AvailableUpdate.AvailableVersion}";
    public string UpdateActionText => IsBrowser ? "ОБНОВИТЬ СТРАНИЦУ" : "СКАЧАТЬ ОБНОВЛЕНИЕ";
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
            StatusMessage = skipped
                ? $"Версия {candidate!.AvailableVersion} пропущена"
                : AvailableUpdate is null ? "Установлена последняя версия" : UpdateBannerText;
        }
        catch (ReleaseClientException exception) {
            StatusMessage = exception.Error switch {
                ReleaseClientError.RateLimited => "GitHub временно ограничил число запросов. Попробуйте позже.",
                ReleaseClientError.Timeout => "Не удалось проверить обновления: превышено время ожидания.",
                ReleaseClientError.Network => "Не удалось подключиться к GitHub.",
                _ => "Не удалось получить список выпусков."
            };
        }
        catch (Exception) {
            StatusMessage = "Не удалось проверить обновления.";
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
        StatusMessage = $"Версия {skippedVersion} пропущена";
        OnPropertyChanged(nameof(HasStatusMessage));
    }
}
