using System;
using System.Collections.Generic;
using System.Threading.Tasks;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Microsoft.Extensions.DependencyInjection;

using StudentAccountTSTU.Services;
using StudentAccountTSTU.Services.Notifications;
using StudentAccountTSTU.Services.Offline;
using StudentAccountTSTU.Services.Storage;
using StudentAccountTSTU.Stores;
using StudentAccountTSTU.ViewModels.SettingsViewModels;

using WebAccount.Interfaces;


namespace StudentAccountTSTU.ViewModels;

internal partial class MainViewModel : ViewModelBase {
    private readonly Settings _settings;

    private readonly Dictionary<string, Task?> _activeLoadingTasks = new();
    private readonly IHttpService _httpService;
    private readonly WebAccount.WebAccount _webAccount;
    private readonly MarksChangeTracker? _marksChangeTracker;
    private readonly AppModeService? _appModeService;
    private readonly UpdateViewModel _updateViewModel;


    [ObservableProperty]
    private ViewModelBase _currentPage;

    [ObservableProperty]
    private bool _isAuthenticated;

    [ObservableProperty]
    private int _currentPageIndex;

    public int UnseenMarksCount => _marksChangeTracker?.UnseenCount ?? 0;

    public bool IsOfflineMode => _appModeService?.IsOffline ?? false;

    public string OfflineBannerText => _appModeService?.OfflineBannerText ?? string.Empty;

    public Settings Settings => _settings;

    public UpdateViewModel Update => _updateViewModel;

    internal MainViewModel() {
        _settings = App.Services.GetRequiredService<Settings>();
        _updateViewModel = App.Services.GetRequiredService<UpdateViewModel>();
        _ = _updateViewModel.CheckOnStartupAsync();

        _httpService = App.Services.GetRequiredService<IHttpService>();
        _webAccount = App.Services.GetRequiredService<WebAccount.WebAccount>();
        App.Services.GetRequiredService<StudentProfileStore>();

        _marksChangeTracker = App.Services.GetService<MarksChangeTracker>();
        if (_marksChangeTracker is not null) {
            _marksChangeTracker.PropertyChanged += (_, e) => {
                if (e.PropertyName is nameof(MarksChangeTracker.UnseenCount) or nameof(MarksChangeTracker.HasUnseenChanges))
                    OnPropertyChanged(nameof(UnseenMarksCount));
            };
            _ = _marksChangeTracker.InitializeAsync();
        }

        _appModeService = App.Services.GetService<AppModeService>();
        if (_appModeService is not null) {
            _appModeService.PropertyChanged += (_, e) => {
                if (e.PropertyName is nameof(AppModeService.Mode) or nameof(AppModeService.IsOffline))
                    OnPropertyChanged(nameof(IsOfflineMode));
                if (e.PropertyName is nameof(AppModeService.CacheDate) or nameof(AppModeService.OfflineBannerText))
                    OnPropertyChanged(nameof(OfflineBannerText));
            };
        }
        _settings.PropertyChanged += (_, e) => {
            if (e.PropertyName == nameof(Settings.Language))
                OnPropertyChanged(nameof(OfflineBannerText));
        };

        CurrentPage = new LoginViewModel(this, _settings, _webAccount);
    }

    [RelayCommand]
    private async Task OnTabClicked(int index) {
        // ТАКОЙ ВАРИАНТ ИСПОЛЬЗУЕТСЯ, ПОТОМУ ЧТО СТРАНИЦЫ ВСЕГО ТРИ
        // КОГДА СТРАНИЦ СТАНЕТ БОЛЬШЕ, НУЖНО ИСПОЛЬЗОВАТЬ ДРУГОЙ ПОДХОД
        if (CurrentPageIndex == index) {
            if (CurrentPage is LessonsViewModel lessonsViewModel && lessonsViewModel.CurrentPage is not null) {
                lessonsViewModel.BackToLessons();
                return;
            }

            if (CurrentPage is GroupsViewModel groupsViewModel && groupsViewModel.CurrentPage is not null) {
                groupsViewModel.BackToGroups();
                return;
            }

            if (CurrentPage is HomeViewModel homeViewModel && homeViewModel.CurrentPage is not null) {
                await homeViewModel.BackToHome();
                return;
            }

            return;
        }

        CurrentPageIndex = index;
        NavigateToPage(index);
    }

    internal void Login() {
        App.Services?.GetService<AppModeService>()?.EnterOnline();
        IsAuthenticated = true;
        CurrentPageIndex = 0;
        NavigateToPage(CurrentPageIndex);

        if (OperatingSystem.IsWindows() || OperatingSystem.IsMacOS() || OperatingSystem.IsLinux())
            App.Services?.GetService<MarksRefreshService>()?.StartPeriodicRefresh(TimeSpan.FromMinutes(30));
    }

    internal async Task EnterOfflineModeAsync() {
        App.Services?.GetService<MarksRefreshService>()?.StopPeriodicRefresh();

        var offlineCache = App.Services?.GetService<IOfflineCache>();
        var latest = offlineCache is not null ? await offlineCache.GetLatestSavedAtAsync() : null;
        App.Services?.GetService<AppModeService>()?.EnterOffline(latest);

        IsAuthenticated = true;
        CurrentPageIndex = 0;
        NavigateToPage(CurrentPageIndex);
    }

    [RelayCommand]
    private void GoOnline() {
        _appModeService?.EnterOnline();
        IsAuthenticated = false;
        CurrentPageIndex = 0;
        CurrentPage = new LoginViewModel(this, _settings, _webAccount);
    }

    internal async Task Logout() {
        App.Services?.GetService<MarksRefreshService>()?.StopPeriodicRefresh();

        if (_httpService is HttpService httpService) {
            httpService.Cts.Cancel();
            httpService.Cts.Dispose();
            httpService.Cts = new System.Threading.CancellationTokenSource();
        }

        _appModeService?.EnterOnline();
        IsAuthenticated = false;
        CurrentPageIndex = 0;
        CurrentPage = new LoginViewModel(this, _settings, _webAccount);
        await FileStorage.RemoveDirectoryAsync("Data");
        var tracker = App.Services?.GetService<MarksChangeTracker>();
        if (tracker is not null)
            await tracker.ClearAllAsync();
        var offlineCache = App.Services?.GetService<IOfflineCache>();
        if (offlineCache is not null)
            await offlineCache.ClearAllAsync();
    }

    internal void NavigateToPage(int index) {
        if (!IsAuthenticated)
            return;

        CurrentPage = index switch {
            0 => new HomeViewModel(_activeLoadingTasks, _httpService, _webAccount, _settings, this),
            1 => new UserDataViewModel(_activeLoadingTasks, _httpService, _webAccount),
            2 => new LessonsViewModel(_activeLoadingTasks, _webAccount),
            3 => new ScheduleViewModel(_activeLoadingTasks, _webAccount, _settings),
            4 => new ReportCardViewModel(_activeLoadingTasks, _webAccount),
            5 => new GroupsViewModel(_activeLoadingTasks, _webAccount),
            _ => CurrentPage
        };
    }
}
