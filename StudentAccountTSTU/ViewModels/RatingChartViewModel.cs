using System;
using System.Collections.Generic;
using System.Linq;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using StudentAccountTSTU.Models;
using StudentAccountTSTU.Services.Localization;

namespace StudentAccountTSTU.ViewModels;

internal enum RatingChartScope {
    Group,
    Institute
}

internal partial class RatingChartViewModel : ObservableObject {
    private IReadOnlyList<RatingSnapshot> _allSnapshots = Array.Empty<RatingSnapshot>();

    internal RatingChartViewModel() {
        if (LocalizationService.Current is { } localization)
            localization.PropertyChanged += (_, args) => {
                if (args.PropertyName == nameof(LocalizationService.Language))
                    RebuildPoints();
            };
    }

    [ObservableProperty]
    private IReadOnlyList<RatingChartPoint> _points = Array.Empty<RatingChartPoint>();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsWeekSelected))]
    [NotifyPropertyChangedFor(nameof(IsMonthSelected))]
    [NotifyPropertyChangedFor(nameof(IsAllTimeSelected))]
    private RatingPeriod _selectedPeriod = RatingPeriod.AllTime;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsGroupScopeSelected))]
    [NotifyPropertyChangedFor(nameof(IsInstituteScopeSelected))]
    private RatingChartScope _selectedScope = RatingChartScope.Group;

    [ObservableProperty]
    private bool _hasEnoughData;

    [ObservableProperty]
    private string? _currentPlaceText;

    [ObservableProperty]
    private string? _deltaText;

    public bool IsWeekSelected => SelectedPeriod == RatingPeriod.Week;
    public bool IsMonthSelected => SelectedPeriod == RatingPeriod.Month;
    public bool IsAllTimeSelected => SelectedPeriod == RatingPeriod.AllTime;
    public bool IsGroupScopeSelected => SelectedScope == RatingChartScope.Group;
    public bool IsInstituteScopeSelected => SelectedScope == RatingChartScope.Institute;

    partial void OnSelectedPeriodChanged(RatingPeriod value) {
        RebuildPoints();
    }

    partial void OnSelectedScopeChanged(RatingChartScope value) {
        RebuildPoints();
    }

    [RelayCommand]
    private void SelectPeriod(RatingPeriod period) {
        SelectedPeriod = period;
    }

    [RelayCommand]
    private void SelectScope(RatingChartScope scope) {
        SelectedScope = scope;
    }

    public void UpdateSnapshots(IReadOnlyList<RatingSnapshot> snapshots) {
        _allSnapshots = snapshots;
        RebuildPoints();
    }

    protected virtual DateTimeOffset GetNow() => DateTimeOffset.UtcNow;

    private void RebuildPoints() {
        int? GetRank(RatingSnapshot s) => SelectedScope == RatingChartScope.Institute ? s.InstituteRank : s.GroupRank;

        var filtered = FilterSnapshots(_allSnapshots, SelectedPeriod, GetNow())
            .Where(s => GetRank(s).HasValue)
            .OrderBy(s => s.SavedAt)
            .ToList();

        var sameDayOnly = filtered.Count > 1 &&
            filtered.Select(s => s.SavedAt.ToLocalTime().Date).Distinct().Count() == 1;
        var localization = LocalizationService.Current;
        var language = localization?.Language ?? AppLanguage.Russian;
        var culture = LocalizationService.GetCulture(language);

        Points = filtered.Select(s => {
            var local = s.SavedAt.ToLocalTime();
            var rank = GetRank(s)!.Value;
            var scorePart = string.IsNullOrWhiteSpace(s.Score)
                ? string.Empty
                : localization?.Format("rating.scoreSuffix", s.Score) ?? $" · {s.Score}";
            var dateLabel = sameDayOnly
                ? local.ToString(language == AppLanguage.Russian ? "HH:mm" : "h:mm tt", culture)
                : local.ToString(language == AppLanguage.Russian ? "dd.MM" : "MMM d", culture);
            var placeText = localization?.Format("rating.place", rank) ?? $"Place: {rank}";
            return new RatingChartPoint(
                s.SavedAt,
                rank,
                s.Score,
                dateLabel,
                $"{localization?.FormatDateTime(local) ?? local.ToString("g", culture)}: {placeText}{scorePart}");
        }).ToList();

        HasEnoughData = Points.Count >= 2;
        CurrentPlaceText = Points.Count > 0
            ? localization?.Format("rating.place", Points[^1].Rank) ?? $"Place: {Points[^1].Rank}"
            : null;
        DeltaText = ComputeDeltaText(Points);
    }

    internal static IEnumerable<RatingSnapshot> FilterSnapshots(
        IReadOnlyList<RatingSnapshot> snapshots,
        RatingPeriod period,
        DateTimeOffset now) {
        return period switch {
            RatingPeriod.Week  => snapshots.Where(s => s.SavedAt >= now.AddDays(-7)),
            RatingPeriod.Month => snapshots.Where(s => s.SavedAt >= now.AddDays(-30)),
            _                  => snapshots
        };
    }

    internal static string? ComputeDeltaText(IReadOnlyList<RatingChartPoint> points) {
        if (points.Count < 2)
            return null;

        var previous = points[^2].Rank;
        var current = points[^1].Rank;
        var delta = previous - current;

        return delta switch {
            > 0 => $"▲ +{delta}",
            < 0 => $"▼ {delta}",
            _   => "0"
        };
    }
}
