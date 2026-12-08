using StudentAccountTSTU.Services;
using WebAccount.Models;
using Xunit;

namespace StudentAccountTSTU.Tests;

public class ScheduleSearchPairOrderingTests {
    [Fact]
    public void Search_SortsPairValuesByClockTime() {
        var earlier = new Schedule.Lesson { Day = "вт", Pair = "2 пара · 08:00", Subject = "Физика" };
        var later = new Schedule.Lesson { Day = "вт", Pair = "1 пара · 10:00", Subject = "Физика" };
        var schedule = new Schedule { OddWeek = new[] { later, earlier } };

        var results = ScheduleSearchService.Search(schedule, "физика");

        Assert.Same(earlier, results[0].Lesson);
        Assert.Same(later, results[1].Lesson);
    }
}
