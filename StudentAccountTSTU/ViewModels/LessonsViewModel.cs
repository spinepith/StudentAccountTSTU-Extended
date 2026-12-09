using System;
using System.IO;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Collections.ObjectModel;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using Microsoft.Extensions.DependencyInjection;

using StudentAccountTSTU.Models;
using StudentAccountTSTU.Services.Notes;
using StudentAccountTSTU.Services.Notifications;
using StudentAccountTSTU.Services.Offline;
using StudentAccountTSTU.Services.Storage;
using StudentAccountTSTU.Services.Localization;


namespace StudentAccountTSTU.ViewModels;

internal partial class LessonListItem : ObservableObject {
    public string Name { get; }
    public string DisplayName => Name is "Все" ? LocalizationService.Current?["lessons.all"] ?? Name : Name;
    public bool CanHaveNote => Name is not "Все";

    [ObservableProperty]
    private bool _hasNote;

    [ObservableProperty]
    private string? _notePreview;

    public LessonListItem(string name, bool hasNote = false, string? notePreview = null) {
        Name = name;
        _hasNote = hasNote;
        _notePreview = notePreview;
        if (LocalizationService.Current is { } localization)
            localization.PropertyChanged += (_, e) => {
                if (e.PropertyName == "Item[]")
                    OnPropertyChanged(nameof(DisplayName));
            };
    }
}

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

    public ObservableCollection<LessonListItem> LessonItems { get; } = new();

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

    partial void OnLessonsChanged(List<string>? value) {
        LessonItems.Clear();
        if (value is null)
            return;

        foreach (var name in value)
            LessonItems.Add(new LessonListItem(name));

        _ = RefreshNoteIndicatorsAsync();
    }

    internal async Task RefreshNoteIndicatorsAsync() {
        var notesStore = App.Services?.GetService<INotesStore>();
        if (notesStore is null)
            return;

        var allNotes = await notesStore.GetAllNotesAsync();
        foreach (var item in LessonItems) {
            if (!item.CanHaveNote)
                continue;

            if (allNotes.TryGetValue(item.Name.Trim(), out var note) && !string.IsNullOrWhiteSpace(note.Text)) {
                item.HasNote = true;
                var firstLine = note.Text.Split('\n')[0].Trim();
                item.NotePreview = firstLine.Length > 40 ? firstLine[..40] + "…" : firstLine;
            }
            else {
                item.HasNote = false;
                item.NotePreview = null;
            }
        }
    }

    [RelayCommand]
    private async Task OpenNote(string subjectName) {
        if (string.IsNullOrWhiteSpace(subjectName) || subjectName is "Все")
            return;

        var notesStore = App.Services?.GetService<INotesStore>();
        if (notesStore is null)
            return;

        var existing = await notesStore.GetNoteAsync(subjectName);
        CurrentPage = new NoteEditorViewModel(
            subjectName,
            notesStore,
            existing,
            onNotesChanged: RefreshNoteIndicatorsAsync,
            onClosed: BackToLessons);
    }

    [RelayCommand]
    private void SelectLesson(string lessonName) {
        CurrentPage = new MarksViewModel(_activeLoadingTasks, _webAccount, lessonName, this);
    }

    internal void BackToLessons() {
        CurrentPage = null;
        _ = RefreshNoteIndicatorsAsync();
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
        await RefreshNoteIndicatorsAsync();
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
        await RefreshNoteIndicatorsAsync();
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
                        LastUpdated = StudentAccountTSTU.Services.Localization.LocalizationService.Current?.FormatUpdated(savedAt.Value.ToLocalTime()) ?? $"UPDATED {savedAt.Value.ToLocalTime():dd.MM.yyyy HH:mm}";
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
            LastUpdated = StudentAccountTSTU.Services.Localization.LocalizationService.Current?.FormatUpdated(lastModified.Value) ?? $"UPDATED {lastModified.Value:dd.MM.yyyy HH:mm}";
        else
            LastUpdated = null;
    }
}
