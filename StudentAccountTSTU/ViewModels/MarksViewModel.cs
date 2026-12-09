using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Microsoft.Extensions.DependencyInjection;

using StudentAccountTSTU.Models;
using StudentAccountTSTU.Services.Notifications;
using StudentAccountTSTU.Services.Offline;
using StudentAccountTSTU.Services.Storage;

using WebAccount.Models;


namespace StudentAccountTSTU.ViewModels;

internal partial class StudentMarkWrapper : ObservableObject {
    [ObservableProperty]
    private string? _name;

    [ObservableProperty]
    private List<string>? _marks;

    [ObservableProperty]
    private bool _isCurrentUser;

    [ObservableProperty]
    private string? _currentMark;
}

internal partial class LessonMarkWrapper : ObservableObject {
    [ObservableProperty]
    private string? _name;

    [ObservableProperty]
    private List<string>? _headers;

    [ObservableProperty]
    private List<StudentMarkWrapper>? _students;
}

internal partial class MarksViewModel : ViewModelBase {
    private readonly LessonsViewModel _parentViewModel;

    private readonly WebAccount.WebAccount _webAccount;
    private readonly Dictionary<string, Task?> _activeLoadingTasks;
    private readonly string _lessonName;

    [ObservableProperty]
    private List<LessonMarkWrapper>? _marks;

    [ObservableProperty]
    private string? _currentLesson;

    [ObservableProperty]
    private string? _currentUserName;

    [ObservableProperty]
    private string? _lastUpdated;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(GetDataCommand))]
    private bool _isLoading;

    internal MarksViewModel(Dictionary<string, Task?> activeLoadingTasks, WebAccount.WebAccount webAccount, string lessonName, LessonsViewModel parentViewModel) {
        _activeLoadingTasks = activeLoadingTasks;
        _webAccount = webAccount;
        _lessonName = lessonName;
        _parentViewModel = parentViewModel;

        CurrentLesson = _lessonName;

        SubscribeAppModeChanges(GetDataCommand);
        _ = InitializeDataAsync();
    }

    [RelayCommand(CanExecute = nameof(CanUpdate))]
    private async Task GetData() {
        IsLoading = true;
        await InitializeWithCacheAsync(_activeLoadingTasks, $"Marks_{CurrentLesson}_Refresh", GetMarksDataAsync, LoadFromCacheAsync);
        IsLoading = false;
    }

    private async Task GetMarksDataAsync() {
        var marksDirectory = Path.Combine("Data", "Marks");
        Marks = null;

        List<Marks.Lesson>? lessonsData;
        if (_lessonName is "Все") {
            await FileStorage.RemoveDirectoryAsync(marksDirectory);

            lessonsData = (await _webAccount.GetMarksAsync())?.LessonsMarks;
            if (lessonsData is not null)
                foreach (var lessonData in lessonsData)
                    await FileStorage.SaveAsync(lessonData, Path.Combine(marksDirectory, $"{lessonData.Name}.json"));
        }
        else {
            await FileStorage.RemoveFileAsync(Path.Combine(marksDirectory, $"{_lessonName}.json"));
            var marksData = await _webAccount.GetMarksAsync(_lessonName);
            if (marksData?.LessonsMarks is not null && marksData.LessonsMarks.Count > 0) {
                await FileStorage.SaveAsync(marksData.LessonsMarks[0], Path.Combine(marksDirectory, $"{_lessonName}.json"));
                lessonsData = marksData.LessonsMarks;
            }
            else
                lessonsData = null;
        }

        if (lessonsData is not null) {
            CurrentUserName ??= await _webAccount.GetUserNameAsync();
            await SaveMarksSnapshotAsync(lessonsData);
            await SaveMarksToOfflineCacheAsync(lessonsData);

            Marks = ConvertToWrappedMarks(lessonsData);
            if (_lessonName is not "Все") {
                var filePath = Path.Combine(marksDirectory, $"{_lessonName}.json");
                await UpdateLastModifiedDate(filePath);
            }
        }
    }

    private async Task SaveMarksSnapshotAsync(List<Marks.Lesson> lessonsData) {
        var tracker = App.Services?.GetService<MarksChangeTracker>();
        if (tracker is not null) {
            var changes = await tracker.ProcessFetchedLessonsAsync(lessonsData, CurrentUserName, isPartialSubject: _lessonName is not "Все");
            if (changes.Count > 0) {
                var refreshService = App.Services?.GetService<MarksRefreshService>();
                if (refreshService is not null)
                    await refreshService.NotifyChangesAsync(changes);
            }
            return;
        }

        var snapshotStore = App.Services?.GetService<ISnapshotStore>();
        if (snapshotStore is null)
            return;

        var fetchedSnapshot = MarksSnapshot.FromLessons(lessonsData, CurrentUserName);
        if (fetchedSnapshot.Subjects.Count == 0)
            return;

        if (_lessonName is not "Все") {
            var existing = await snapshotStore.GetLatestSnapshotAsync();
            if (existing is not null)
                fetchedSnapshot = existing.MergeWith(fetchedSnapshot);
        }

        await snapshotStore.SaveSnapshotAsync(fetchedSnapshot);
    }

    private async Task SaveMarksToOfflineCacheAsync(List<Marks.Lesson> lessonsData) {
        var offlineCache = App.Services?.GetService<IOfflineCache>();
        if (offlineCache is null)
            return;

        if (_lessonName is "Все") {
            await offlineCache.SetAsync(OfflineCacheSections.MarksAll, lessonsData);
            foreach (var lessonData in lessonsData) {
                if (!string.IsNullOrWhiteSpace(lessonData.Name))
                    await offlineCache.SetAsync(OfflineCacheSections.MarksForLesson(lessonData.Name), lessonData);
            }
        }
        else if (lessonsData.Count > 0) {
            await offlineCache.SetAsync(OfflineCacheSections.MarksForLesson(_lessonName), lessonsData[0]);
        }
    }

    private List<LessonMarkWrapper> ConvertToWrappedMarks(List<Marks.Lesson> lessons) {
        var result = new List<LessonMarkWrapper>();

        foreach (var lesson in lessons) {
            var wrappedLesson = new LessonMarkWrapper {
                Name = lesson.Name,
                Headers = lesson.Headers,
                Students = lesson.Students?.Select(
                    student => new StudentMarkWrapper {
                        Name = student.Name,
                        Marks = student.Marks,
                        IsCurrentUser = string.Equals(student.Name, CurrentUserName, System.StringComparison.OrdinalIgnoreCase),
                        CurrentMark = student.Marks is not null && student.Marks.Count >= 3 ? student.Marks[student.Marks.Count - 3] : null
                    }
                ).ToList()
            };
            result.Add(wrappedLesson);
        }

        return result;
    }

    private bool CanUpdate() => !IsLoading && IsOnlineMode();

    private async Task InitializeDataAsync() {
        IsLoading = true;
        if (App.Services?.GetService<AppModeService>()?.IsOffline != true)
            CurrentUserName = await _webAccount.GetUserNameAsync();
        await InitializeWithCacheAsync(_activeLoadingTasks, $"Marks_{CurrentLesson}_Init", LoadMarksAsync, LoadFromCacheAsync, $"Marks_{CurrentLesson}_Refresh");
        IsLoading = false;
    }

    private async Task LoadMarksAsync() {
        if (App.Services?.GetService<AppModeService>()?.IsOffline == true) {
            await LoadFromCacheAsync();
            if (Marks is null && App.Services?.GetService<OfflinePortalClient>() is { } offlineClient) {
                var offlineMarks = await offlineClient.GetMarksAsync(_lessonName);
                if (offlineMarks is not null)
                    Marks = ConvertToWrappedMarks(offlineMarks);
            }
            return;
        }

        if (_lessonName is "Все") {
            var marksDirectory = Path.Combine("Data", "Marks");
            var lessonsPath = Path.Combine("Data", "Lessons.json");

            if (await FileStorage.CheckExistsAsync(lessonsPath)) {
                var lessons = await FileStorage.GetAsync<List<string>>(lessonsPath);
                if (lessons is not null) {
                    bool allExist = true;
                    foreach (var lesson in lessons) {
                        if (!await FileStorage.CheckExistsAsync(Path.Combine(marksDirectory, $"{lesson}.json"))) {
                            allExist = false;
                            break;
                        }
                    }

                    if (allExist)
                        await LoadFromCacheAsync();
                    else
                        await GetMarksDataAsync();
                }
                else
                    await GetMarksDataAsync();
            }
            else
                await GetMarksDataAsync();
        }
        else {
            var path = Path.Combine("Data", "Marks", $"{_lessonName}.json");
            if (!await FileStorage.CheckExistsAsync(path))
                await GetMarksDataAsync();
            else
                await LoadFromCacheAsync();
        }
    }

    private async Task LoadFromCacheAsync() {
        if (_lessonName is "Все") {
            var marksDirectory = Path.Combine("Data", "Marks");
            var lessonsPath = Path.Combine("Data", "Lessons.json");

            if (await FileStorage.CheckExistsAsync(lessonsPath)) {
                var lessons = await FileStorage.GetAsync<List<string>>(lessonsPath);
                if (lessons is not null) {
                    var marksData = new List<Marks.Lesson>();
                    foreach (var lesson in lessons) {
                        var lessonData = await FileStorage.GetAsync<Marks.Lesson>(Path.Combine(marksDirectory, $"{lesson}.json"));
                        if (lessonData is not null)
                            marksData.Add(lessonData);
                    }
                    Marks = ConvertToWrappedMarks(marksData);
                }
            }
        }
        else {
            var path = Path.Combine("Data", "Marks", $"{_lessonName}.json");
            if (await FileStorage.CheckExistsAsync(path)) {
                var lessonData = await FileStorage.GetAsync<Marks.Lesson>(path);
                if (lessonData is not null) {
                    Marks = ConvertToWrappedMarks(new List<Marks.Lesson> { lessonData });
                    await UpdateLastModifiedDate(path);
                }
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
    private void BackToLessons() {
        _parentViewModel.BackToLessons();
    }
}
