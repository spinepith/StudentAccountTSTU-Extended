using StudentAccountTSTU.ViewModels;
using WebAccount.Models;
using Xunit;

namespace StudentAccountTSTU.Tests;

public class ScheduleSearchViewModelTests {
    [Fact]
    public async Task Search_DebouncesAndClearsResults() {
        var viewModel = new ScheduleSearchViewModel();
        viewModel.UpdateSchedule(new Schedule { OddWeek = new[] { new Schedule.Lesson { Day = "пн", Pair = "08:30", Subject = "Алгоритмы" } } });
        viewModel.Query = "Ал";
        viewModel.Query = "Алгоритмы";
        await viewModel.WaitForSearchAsync();
        Assert.Single(viewModel.Results);
        Assert.True(viewModel.IsSearchMode);
        viewModel.ClearCommand.Execute(null);
        await viewModel.WaitForSearchAsync();
        Assert.Empty(viewModel.Results);
        Assert.False(viewModel.IsSearchMode);
        Assert.False(viewModel.HasNoResults);
    }
}
