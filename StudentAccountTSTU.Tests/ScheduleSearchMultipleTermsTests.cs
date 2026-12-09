using StudentAccountTSTU.Services;
using WebAccount.Models;
using Xunit;

namespace StudentAccountTSTU.Tests;

public class ScheduleSearchMultipleTermsTests {
    [Fact]
    public void Search_MatchesEachDayFromMultiTermQuery() {
        var schedule = new Schedule {
            OddWeek = new[] {
                new Schedule.Lesson { Day = "ПН", Pair = "1", Subject = "Математика" },
                new Schedule.Lesson { Day = "ВТ", Pair = "2", Subject = "Физика" },
                new Schedule.Lesson { Day = "СР", Pair = "3", Subject = "История" }
            }
        };

        var results = ScheduleSearchService.Search(schedule, "ПН ВТ");

        Assert.Equal(2, results.Count);
        Assert.Equal(new[] { "ПН", "ВТ" }, results.Select(result => result.Lesson.Day));
    }
}
