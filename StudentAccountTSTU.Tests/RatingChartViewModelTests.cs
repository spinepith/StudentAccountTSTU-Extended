using StudentAccountTSTU.Models;
using StudentAccountTSTU.ViewModels;
using Xunit;

namespace StudentAccountTSTU.Tests;

public class RatingChartViewModelTests {
    private sealed class TestableRatingChartViewModel : RatingChartViewModel {
        private readonly DateTimeOffset _now;

        public TestableRatingChartViewModel(DateTimeOffset now) {
            _now = now;
        }

        protected override DateTimeOffset GetNow() => _now;
    }

    [Fact]
    public void UpdateSnapshots_FiltersBySelectedPeriod() {
        var now = new DateTimeOffset(2026, 12, 5, 12, 0, 0, TimeSpan.Zero);
        var vm = new TestableRatingChartViewModel(now);

        var snapshots = new List<RatingSnapshot> {
            new("ИСТ-41", 10, 40, "70", now.AddDays(-45)),
            new("ИСТ-41", 8, 35, "75", now.AddDays(-20)),
            new("ИСТ-41", 5, 22, "82", now.AddDays(-3)),
            new("ИСТ-41", 3, 15, "88", now.AddDays(-1))
        };

        vm.UpdateSnapshots(snapshots);
        Assert.Equal(4, vm.Points.Count);
        Assert.True(vm.HasEnoughData);

        vm.SelectPeriodCommand.Execute(RatingPeriod.Month);
        Assert.Equal(3, vm.Points.Count);

        vm.SelectPeriodCommand.Execute(RatingPeriod.Week);
        Assert.Equal(2, vm.Points.Count);
        Assert.Equal("3 место", vm.CurrentPlaceText);
        Assert.Equal("▲ +2", vm.DeltaText);
    }

    [Fact]
    public void ComputeDeltaText_HandlesDropUnchangedAndSinglePoint() {
        var now = new DateTimeOffset(2026, 12, 5, 12, 0, 0, TimeSpan.Zero);
        var vm = new TestableRatingChartViewModel(now);

        vm.UpdateSnapshots(new[] {
            new RatingSnapshot("ИСТ-41", 4, 20, "85", now.AddDays(-1))
        });

        Assert.False(vm.HasEnoughData);
        Assert.Null(vm.DeltaText);
        Assert.Equal("4 место", vm.CurrentPlaceText);

        var dropPoints = new[] {
            new RatingChartPoint(now.AddDays(-2), 3, "88", "03.12", ""),
            new RatingChartPoint(now.AddDays(-1), 6, "80", "04.12", "")
        };
        Assert.Equal("▼ -3", RatingChartViewModel.ComputeDeltaText(dropPoints));

        var samePoints = new[] {
            new RatingChartPoint(now.AddDays(-2), 5, "82", "03.12", ""),
            new RatingChartPoint(now.AddDays(-1), 5, "82", "04.12", "")
        };
        Assert.Equal("0", RatingChartViewModel.ComputeDeltaText(samePoints));
    }

    [Fact]
    public void SelectScope_SwitchesBetweenGroupAndInstituteRanks() {
        var now = new DateTimeOffset(2026, 12, 5, 12, 0, 0, TimeSpan.Zero);
        var vm = new TestableRatingChartViewModel(now);

        vm.UpdateSnapshots(new[] {
            new RatingSnapshot("ИСТ-41", 5, 25, "82", now.AddDays(-2)),
            new RatingSnapshot("ИСТ-41", 3, 19, "88", now.AddDays(-1))
        });

        Assert.True(vm.IsGroupScopeSelected);
        Assert.Equal("3 место", vm.CurrentPlaceText);
        Assert.Equal("▲ +2", vm.DeltaText);

        vm.SelectScopeCommand.Execute(RatingChartScope.Institute);
        Assert.True(vm.IsInstituteScopeSelected);
        Assert.Equal("19 место", vm.CurrentPlaceText);
        Assert.Equal("▲ +6", vm.DeltaText);
    }
}
