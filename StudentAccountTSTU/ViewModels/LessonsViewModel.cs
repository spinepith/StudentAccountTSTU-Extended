using System.IO;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Collections.ObjectModel;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Microsoft.Extensions.DependencyInjection;

using StudentAccountTSTU.Models;
using StudentAccountTSTU.Services.Notifications;
using StudentAccountTSTU.Services.Offline;
using StudentAccountTSTU.Services.Storage;


namespace StudentAccountTSTU.ViewModels;

internal partial class LessonsViewModel : ViewModelBase {
    private readonly WebAccount.WebAccount _webAccount;
    private readonly Dictionary<string, Task?> _activeLoadingTasks;
    private readonly MarksChangeTracker? _changeTracker;

    public ObservableCollection<MarkChange>? UnseenChanges => _changeTracker?.UnseenChanges;
    public bool HasUnseenChanges => _changeTracker?.HasUnseenChanges ?? false;

    [ObservableProperty]
    private ViewModelBase? _currentPage;

    [ObservableProperty]
    private List<string>? _lessons;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(GetDataCommand))]
    private bool _isLoading;

    [ObservableProperty]
    private string? _lastUpdated;

    internal LessonsViewModel(Dictionary<string, Task?> activeLoadingTasks, WebAccount.WebAccount webAccount) {
        _activeLoadingTasks = activeLoadingTasks;
        _webAccount = webAccount;
        SubscribeAppModeChanges(GetDataCommand);
        _changeTracker = App.Services?.GetService<MarksChangeTracker>();
        if (_changeTracker is not null) {
            _changeTracker.PropertyChanged += (_, e) => {
                if (e.PropertyName is nameof(MarksChangeTracker.HasUnseenChanges) or nameof(MarksChangeTracker.UnseenCount))
                    OnPropertyChanged(nameof(HasUnseenChanges));
            };
        }

        _ = InitializeDataAsync();
    }

    [RelayCommand]
    private void SelectLesson(string lessonName) {
        CurrentPage = new MarksViewModel(_activeLoadingTasks, _webAccount, lessonName, this);
    }

    internal void BackToLessons() {
        CurrentPage = null;
    }

    [RelayCommand]
    private async Task MarkChangesAsSeen() {
        if (_changeTracker is not null)
            await _changeTracker.MarkAsSeenAsync();
    }

    [RelayCommand(CanExecute = nameof(CanUpdate))]
    private async Task GetData() {
        IsLoading = true;
        await InitializeWithCacheAsync(_activeLoadingTasks, "Lessons_Refresh", GetLessonsDataAsync, LoadFromCacheAsync);
        IsLoading = false;
    }

    private async Task GetLessonsDataAsync() {
        var lessonsPath = Path.Combine("Data", "Lessons.json");
        await FileStorage.RemoveFileAsync(lessonsPath);
        await FileStorage.RemoveDirectoryAsync(Path.Combine("Data", "Marks"));

        Lessons = null;

        var lessons = await _webAccount.GetLessonsAsync();
        if (lessons is not null) {
            Lessons = lessons;
            await FileStorage.SaveAsync(Lessons, lessonsPath);
            var offlineCache = App.Services?.GetService<IOfflineCache>();
            if (offlineCache is not null)
                await offlineCache.SetAsync(OfflineCacheSections.Lessons, lessons);
            await UpdateLastModifiedDate(lessonsPath);
        }
    }

    private bool CanUpdate() => !IsLoading && IsOnlineMode();

    private async Task InitializeDataAsync() {
        IsLoading = true;
        await InitializeWithCacheAsync(_activeLoadingTasks, "Lessons_Init", LoadLessonsAsync, LoadFromCacheAsync, "Lessons_Refresh");
        IsLoading = false;
    }

    private async Task LoadLessonsAsync() {
        if (App.Services?.GetService<AppModeService>()?.IsOffline == true) {
            await LoadFromCacheAsync();
            if (Lessons is null && App.Services?.GetService<OfflinePortalClient>() is { } offlineClient) {
                var offlineLessons = await offlineClient.GetLessonsAsync();
                if (offlineLessons is not null) {
                    offlineLessons.Add("Все");
                    Lessons = offlineLessons;
                    var savedAt = await offlineClient.GetSavedAtAsync(OfflineCacheSections.Lessons);
                    if (savedAt.HasValue)
                        LastUpdated = $"ОБНОВЛЕНО {savedAt.Value.ToLocalTime():dd.MM.yyyy HH:mm}";
                }
            }
            return;
        }

        var path = Path.Combine("Data", "Lessons.json");

        if (!await FileStorage.CheckExistsAsync(path))
            await GetLessonsDataAsync();
        else
            await LoadFromCacheAsync();
    }

    private async Task LoadFromCacheAsync() {
        var path = Path.Combine("Data", "Lessons.json");

        if (await FileStorage.CheckExistsAsync(path)) {
            var allLessonsButton = await FileStorage.GetAsync<List<string>>(path);
            allLessonsButton?.Add("Все");
            Lessons = allLessonsButton;
            await UpdateLastModifiedDate(path);
        }
    }

    private async Task UpdateLastModifiedDate(string filePath) {
        var lastModified = await FileStorage.GetLastModifiedAsync(filePath);
        if (lastModified.HasValue)
            LastUpdated = $"ОБНОВЛЕНО {lastModified.Value:dd.MM.yyyy HH:mm}";
        else
            LastUpdated = null;
    }
}
