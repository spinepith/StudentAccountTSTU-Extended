using StudentAccountTSTU.Services;
using WebAccount.Models;
using Xunit;

namespace StudentAccountTSTU.Tests;

public class ScheduleSearchNormalizationTests {
    [Fact]
    public void Search_NormalizesYoSpacesAndEmptyQuery() {
        var schedule = new Schedule { OddWeek = new[] { new Schedule.Lesson { Day = "пн", Pair = "08:30", Subject = "Теория текста" } } };
        Assert.Single(ScheduleSearchService.Search(schedule, "  ТЕОРИЯ   ТЁКСТА "));
        Assert.Empty(ScheduleSearchService.Search(schedule, "  "));
    }
}
