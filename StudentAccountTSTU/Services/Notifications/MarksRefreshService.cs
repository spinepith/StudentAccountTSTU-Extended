using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using StudentAccountTSTU.Crypto;
using StudentAccountTSTU.Models;
using StudentAccountTSTU.Services.Offline;
using StudentAccountTSTU.Services.Localization;

namespace StudentAccountTSTU.Services.Notifications;

public sealed class MarksRefreshService {
    private readonly WebAccount.WebAccount _webAccount;
    private readonly Settings _settings;
    private readonly MarksChangeTracker _tracker;
    private readonly INotificationService _notificationService;
    private readonly AppModeService? _appModeService;
    private readonly SemaphoreSlim _checkLock = new(1, 1);

    private CancellationTokenSource? _timerCts;
    private Task? _timerTask;

    internal MarksRefreshService(
        WebAccount.WebAccount webAccount,
        Settings settings,
        MarksChangeTracker tracker,
        INotificationService notificationService,
        AppModeService? appModeService = null) {
        _webAccount = webAccount;
        _settings = settings;
        _tracker = tracker;
        _notificationService = notificationService;
        _appModeService = appModeService;
    }

    public static async Task RunBackgroundCheckAsync(
        INotificationService notificationService,
        CancellationToken ct = default) {
        var settings = Settings.Load();
        if (OperatingSystem.IsBrowser() || !settings.NotificationsEnabled)
            return;

        var storage = new Storage.FileKeyValueStorage();
        var snapshotStore = new KeyValueSnapshotStore(storage);
        var tracker = new MarksChangeTracker(snapshotStore, new MarksDiffService(), storage);
        var httpService = new HttpService();
        var webAccount = new WebAccount.WebAccount(httpService, settings.BaseURL);
        var service = new MarksRefreshService(webAccount, settings, tracker, notificationService);

        await service.CheckForUpdatesAsync(ct);
    }

    public async Task CheckForUpdatesAsync(CancellationToken ct = default) {
        if (OperatingSystem.IsBrowser() || !_settings.NotificationsEnabled || _appModeService?.IsOffline == true)
            return;

        if (!await _checkLock.WaitAsync(0, ct))
            return;

        try {
            var userName = await _webAccount.GetUserNameAsync();
            if (string.IsNullOrWhiteSpace(userName)) {
                if (string.IsNullOrWhiteSpace(_settings.DeviceId) ||
                    string.IsNullOrWhiteSpace(_settings.UserLogin) ||
                    string.IsNullOrWhiteSpace(_settings.UserPassword))
                    return;

                var login = CryptoService.Decrypt(_settings.UserLogin, _settings.DeviceId);
                var password = CryptoService.Decrypt(_settings.UserPassword, _settings.DeviceId);
                var result = await _webAccount.LoginAsync(login, password);
                if (!result.succes)
                    return;

                userName = await _webAccount.GetUserNameAsync();
                if (string.IsNullOrWhiteSpace(userName))
                    return;
            }

            var marks = await _webAccount.GetMarksAsync();
            if (marks?.LessonsMarks is null || marks.LessonsMarks.Count == 0)
                return;

            var changes = await _tracker.ProcessFetchedLessonsAsync(marks.LessonsMarks, userName, isPartialSubject: false);
            if (changes.Count > 0)
                await NotifyChangesAsync(changes);
        }
        catch {
            // Background refresh errors are non-fatal.
        }
        finally {
            _checkLock.Release();
        }
    }

    internal async Task NotifyChangesAsync(IReadOnlyList<MarkChange> changes) {
        if (OperatingSystem.IsBrowser() || !_settings.NotificationsEnabled || changes.Count == 0)
            return;

        var lines = changes.Take(3).Select(c => c.DisplayText).ToList();
        if (changes.Count > 3)
            lines.Add(LocalizationService.Current?.Format("notification.more", changes.Count - 3)
                ?? $"And {changes.Count - 3} more...");

        var title = changes.Count == 1
            ? LocalizationService.Current?["notification.oneMark"] ?? "Grade changed"
            : LocalizationService.Current?.Format("notification.manyMarks", changes.Count) ?? $"Grades changed ({changes.Count})";
        await _notificationService.ShowNotificationAsync(title, string.Join("\n", lines));
    }

    public void StartPeriodicRefresh(TimeSpan interval) {
        if (OperatingSystem.IsBrowser() || _timerCts is not null)
            return;

        _timerCts = new CancellationTokenSource();
        var ct = _timerCts.Token;

        _timerTask = Task.Run(async () => {
            using var timer = new PeriodicTimer(interval);
            try {
                while (await timer.WaitForNextTickAsync(ct)) {
                    await CheckForUpdatesAsync(ct);
                }
            }
            catch (OperationCanceledException) {
            }
        }, ct);
    }

    public void StopPeriodicRefresh() {
        if (_timerCts is null)
            return;

        _timerCts.Cancel();
        _timerCts.Dispose();
        _timerCts = null;
        _timerTask = null;
    }
}
