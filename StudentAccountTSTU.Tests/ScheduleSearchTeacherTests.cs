using StudentAccountTSTU.Services;
using WebAccount.Models;
using Xunit;

namespace StudentAccountTSTU.Tests;

public class ScheduleSearchTeacherTests {
    [Fact]
    public void Search_MatchesTeacherName() {
        var lesson = new Schedule.Lesson { Day = "пт", Pair = "14:20", Subject = "Физика", Teacher = "Иванова Елена" };
        Assert.Single(ScheduleSearchService.Search(new Schedule { OddWeek = new[] { lesson } }, "иванова"));
    }
}
