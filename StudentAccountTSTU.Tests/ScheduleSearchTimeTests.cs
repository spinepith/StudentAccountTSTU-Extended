using StudentAccountTSTU.Services;
using WebAccount.Models;
using Xunit;

namespace StudentAccountTSTU.Tests;

public class ScheduleSearchTimeTests {
    [Fact]
    public void Search_MatchesLessonTime() {
        var lesson = new Schedule.Lesson { Day = "пт", Pair = "14:20", Subject = "Физика" };
        Assert.Single(ScheduleSearchService.Search(new Schedule { OddWeek = new[] { lesson } }, "14:20"));
    }
}
