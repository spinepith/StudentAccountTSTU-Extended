using StudentAccountTSTU.Services;
using WebAccount.Models;
using Xunit;

namespace StudentAccountTSTU.Tests;

public class ScheduleSearchMatchingTests {
    [Fact]
    public void Search_MatchesPartialTextWithoutCaseSensitivity() {
        var schedule = new Schedule { OddWeek = new[] { new Schedule.Lesson { Day = "пн", Pair = "08:30", Subject = "Алгоритмы" } } };
        Assert.Single(ScheduleSearchService.Search(schedule, "ГОРИТ"));
    }
}
