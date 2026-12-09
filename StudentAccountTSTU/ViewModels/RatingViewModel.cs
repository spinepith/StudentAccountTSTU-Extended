using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Microsoft.Extensions.DependencyInjection;

using StudentAccountTSTU.Models;
using StudentAccountTSTU.Services.Offline;
using StudentAccountTSTU.Services.Ratings;
using StudentAccountTSTU.Services.Storage;

using WebAccount.Models;


namespace StudentAccountTSTU.ViewModels;

internal partial class StudentRatingWrapper : ObservableObject {
    [ObservableProperty]
    private string? _position;

    [ObservableProperty]
    private string? _fio;

    [ObservableProperty]
    private string? _rating;

    [ObservableProperty]
    private string? _group;

    [ObservableProperty]
    private bool _isCurrentUser;
}

internal partial class RatingTableWrapper : ObservableObject {
    [ObservableProperty]
    private string? _name;

    [ObservableProperty]
    private List<string>? _headers;

    [ObservableProperty]
    private List<StudentRatingWrapper>? _students;
}

internal partial class RatingViewModel : ViewModelBase {
    private readonly GroupsViewModel _parentViewModel;

    private readonly WebAccount.WebAccount _webAccount;
    private readonly Dictionary<string, Task?> _activeLoadingTasks;
    private readonly string _groupName;

    [ObservableProperty]
    private RatingTableWrapper? _instituteRating;

    [ObservableProperty]
    private RatingTableWrapper? _groupRating;

    [ObservableProperty]
    private string? _currentGroup;

    [ObservableProperty]
    private string? _currentUserName;

    [ObservableProperty]
    private string? _lastUpdated;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(GetDataCommand))]
    private bool _isLoading;

    public RatingChartViewModel Chart { get; } = new();

    internal RatingViewModel(Dictionary<string, Task?> activeLoadingTasks, WebAccount.WebAccount webAccount, string groupName, GroupsViewModel parentViewModel) {
        _activeLoadingTasks = activeLoadingTasks;
        _webAccount = webAccount;
        _groupName = groupName;
        _parentViewModel = parentViewModel;

        CurrentGroup = _groupName;

        SubscribeAppModeChanges(GetDataCommand);
        _ = InitializeDataAsync();
    }

    [RelayCommand(CanExecute = nameof(CanUpdate))]
    private async Task GetData() {
        IsLoading = true;
        await InitializeWithCacheAsync(_activeLoadingTasks, $"Rating_{CurrentGroup}_Refresh", GetRatingDataAsync, LoadFromCacheAsync);
        IsLoading = false;
    }

    private async Task GetRatingDataAsync() {
        var ratingDirectory = Path.Combine("Data", "Ratings");
        var ratingPath = Path.Combine(ratingDirectory, $"{_groupName}.json");

        await FileStorage.RemoveFileAsync(ratingPath);
        InstituteRating = null;
        GroupRating = null;

        var ratingData = await _webAccount.GetRatingAsync(_groupName);
        if (ratingData is not null) {
            CurrentUserName ??= await _webAccount.GetUserNameAsync();
            await FileStorage.SaveAsync(ratingData, ratingPath);
            var offlineCache = App.Services?.GetService<IOfflineCache>();
            if (offlineCache is not null)
                await offlineCache.SetAsync(OfflineCacheSections.RatingForGroup(_groupName), ratingData);

            await SaveRatingSnapshotAsync(ratingData);

            InstituteRating = ConvertToWrappedRating("Рейтинг института", ratingData.Headers, ratingData.Institute);
            GroupRating = ConvertToWrappedRating("Рейтинг группы", ratingData.Headers, ratingData.Group);

            await UpdateLastModifiedDate(ratingPath);
        }
    }

    private async Task SaveRatingSnapshotAsync(Rating ratingData) {
        var historyStore = App.Services?.GetService<IRatingHistoryStore>();
        if (historyStore is null || string.IsNullOrWhiteSpace(CurrentUserName))
            return;

        var groupEntry = ratingData.Group?.FirstOrDefault(
            s => string.Equals(s.Fio, CurrentUserName, StringComparison.OrdinalIgnoreCase));
        var instituteEntry = ratingData.Institute?.FirstOrDefault(
            s => string.Equals(s.Fio, CurrentUserName, StringComparison.OrdinalIgnoreCase));

        int? groupRank = int.TryParse(groupEntry?.Position?.Trim(), out var gr) ? gr : null;
        int? instituteRank = int.TryParse(instituteEntry?.Position?.Trim(), out var ir) ? ir : null;

        if (!groupRank.HasValue && !instituteRank.HasValue)
            return;

        var snapshot = new RatingSnapshot(
            _groupName,
            groupRank,
            instituteRank,
            groupEntry?.Rating ?? instituteEntry?.Rating,
            DateTimeOffset.UtcNow);

        await historyStore.AddSnapshotAsync(snapshot);
        await LoadHistoryAsync();
    }

    private async Task LoadHistoryAsync() {
        var historyStore = App.Services?.GetService<IRatingHistoryStore>();
        if (historyStore is null)
            return;

        var history = await historyStore.GetHistoryAsync(_groupName);
        Chart.UpdateSnapshots(history);
    }

    private RatingTableWrapper? ConvertToWrappedRating(string name, List<string>? headers, List<Rating.Student>? students) {
        if (students is null || students.Count == 0)
            return null;

        return new RatingTableWrapper {
            Name = name,
            Headers = headers,
            Students = students.Select(
                student => new StudentRatingWrapper {
                    Position = student.Position,
                    Fio = student.Fio,
                    Rating = student.Rating,
                    Group = student.Group,
                    IsCurrentUser = string.Equals(student.Fio, CurrentUserName, System.StringComparison.OrdinalIgnoreCase)
                }
            ).ToList()
        };
    }

    private bool CanUpdate() => !IsLoading && IsOnlineMode();

    private async Task InitializeDataAsync() {
        IsLoading = true;
        if (App.Services?.GetService<AppModeService>()?.IsOffline != true)
            CurrentUserName = await _webAccount.GetUserNameAsync();
        await InitializeWithCacheAsync(_activeLoadingTasks, $"Rating_{CurrentGroup}_Init", LoadRatingAsync, LoadFromCacheAsync, $"Rating_{CurrentGroup}_Refresh");
        await LoadHistoryAsync();
        IsLoading = false;
    }

    private async Task LoadRatingAsync() {
        if (App.Services?.GetService<AppModeService>()?.IsOffline == true) {
            await LoadFromCacheAsync();
            if (InstituteRating is null && GroupRating is null && App.Services?.GetService<OfflinePortalClient>() is { } offlineClient) {
                var ratingData = await offlineClient.GetRatingAsync(_groupName);
                if (ratingData is not null) {
                    InstituteRating = ConvertToWrappedRating("Рейтинг института", ratingData.Headers, ratingData.Institute);
                    GroupRating = ConvertToWrappedRating("Рейтинг группы", ratingData.Headers, ratingData.Group);
                    var savedAt = await offlineClient.GetSavedAtAsync(OfflineCacheSections.RatingForGroup(_groupName));
                    if (savedAt.HasValue)
                        LastUpdated = StudentAccountTSTU.Services.Localization.LocalizationService.Current?.FormatUpdated(savedAt.Value.ToLocalTime()) ?? $"UPDATED {savedAt.Value.ToLocalTime():dd.MM.yyyy HH:mm}";
                }
            }
            return;
        }

        var path = Path.Combine("Data", "Ratings", $"{_groupName}.json");

        if (!await FileStorage.CheckExistsAsync(path))
            await GetRatingDataAsync();
        else
            await LoadFromCacheAsync();
    }

    private async Task LoadFromCacheAsync() {
        var path = Path.Combine("Data", "Ratings", $"{_groupName}.json");

        if (await FileStorage.CheckExistsAsync(path)) {
            var ratingData = await FileStorage.GetAsync<Rating>(path);
            if (ratingData is not null) {
                InstituteRating = ConvertToWrappedRating("Рейтинг института", ratingData.Headers, ratingData.Institute);
                GroupRating = ConvertToWrappedRating("Рейтинг группы", ratingData.Headers, ratingData.Group);
                await UpdateLastModifiedDate(path);
            }
        }
    }

    private async Task UpdateLastModifiedDate(string filePath) {
        var lastModified = await FileStorage.GetLastModifiedAsync(filePath);
        if (lastModified.HasValue)
            LastUpdated = StudentAccountTSTU.Services.Localization.LocalizationService.Current?.FormatUpdated(lastModified.Value) ?? $"UPDATED {lastModified.Value:dd.MM.yyyy HH:mm}";
        else
            LastUpdated = null;
    }

    [RelayCommand]
    private void BackToGroups() {
        _parentViewModel.BackToGroups();
    }
}
