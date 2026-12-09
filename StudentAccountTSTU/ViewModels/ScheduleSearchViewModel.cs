using System;
using System.Collections.ObjectModel;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using StudentAccountTSTU.Models;
using StudentAccountTSTU.Services;
using StudentAccountTSTU.Services.Localization;
using WebAccount.Models;

namespace StudentAccountTSTU.ViewModels;

internal partial class ScheduleSearchViewModel : ObservableObject {
    private CancellationTokenSource? _debounce;
    private Schedule? _schedule;
    private Task _searchTask = Task.CompletedTask;

    [ObservableProperty]
    private string _query = string.Empty;

    [ObservableProperty]
    private bool _isSearchMode;

    [ObservableProperty]
    private bool _hasNoResults;

    [ObservableProperty]
    private bool _hasSearchResults;

    public ObservableCollection<ScheduleSearchResult> Results { get; } = new();
    public string ResultsCountText => LocalizationService.Current?.Format("schedule.resultCount", Results.Count)
        ?? $"Lessons found: {Results.Count}";

    internal ScheduleSearchViewModel() {
        if (LocalizationService.Current is { } localization)
            localization.PropertyChanged += (_, _) => {
                OnPropertyChanged(nameof(ResultsCountText));
                if (!string.IsNullOrWhiteSpace(Query)) _searchTask = SearchAfterDelayAsync(Query);
            };
    }

    partial void OnQueryChanged(string value) {
        IsSearchMode = !string.IsNullOrWhiteSpace(value);
        _searchTask = SearchAfterDelayAsync(value);
    }

    internal void UpdateSchedule(Schedule? schedule) {
        _schedule = schedule;
        if (!string.IsNullOrWhiteSpace(Query)) _searchTask = SearchAfterDelayAsync(Query);
    }

    internal Task WaitForSearchAsync() => _searchTask;

    private async Task SearchAfterDelayAsync(string query) {
        _debounce?.Cancel();
        _debounce?.Dispose();
        var source = _debounce = new CancellationTokenSource();
        try {
            await Task.Delay(300, source.Token);
            var matches = ScheduleSearchService.Search(_schedule, query);
            Results.Clear();
            foreach (var result in matches) Results.Add(result);
            OnPropertyChanged(nameof(ResultsCountText));
            HasNoResults = !string.IsNullOrWhiteSpace(query) && Results.Count == 0;
            HasSearchResults = Results.Count > 0;
        }
        catch (OperationCanceledException) { }
    }

    [RelayCommand]
    private void Clear() => Query = string.Empty;
}
