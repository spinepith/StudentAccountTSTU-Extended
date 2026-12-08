using StudentAccountTSTU.Services;
using WebAccount.Models;
using Xunit;

namespace StudentAccountTSTU.Tests;

public class ScheduleSearchWeeksTests {
    [Fact]
    public void Search_FindsLessonsAcrossWeeksAndSortsByWeekDayAndTime() {
        var mondayLate = new Schedule.Lesson { Day = "пн", Pair = "10:00", Subject = "История" };
        var mondayEarly = new Schedule.Lesson { Day = "пн", Pair = "08:00", Subject = "История" };
        var schedule = new Schedule {
            OddWeek = new[] { mondayLate, new Schedule.Lesson { Day = "ср", Pair = "08:00", Subject = "История" } },
            EvenWeek = new[] { mondayEarly }
        };
        var results = ScheduleSearchService.Search(schedule, "ист");
        Assert.Equal(new[] { 1, 1, 2 }, results.Select(result => result.WeekNumber));
        Assert.Same(mondayLate, results[0].Lesson);
        Assert.Same(mondayEarly, results[2].Lesson);
    }
}
