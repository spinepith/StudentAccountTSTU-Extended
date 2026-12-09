using StudentAccountTSTU.Services;
using WebAccount.Models;
using Xunit;

namespace StudentAccountTSTU.Tests;

public class ScheduleSearchRoomTypeTests {
    [Fact]
    public void Search_MatchesRoomAndLessonType() {
        var lesson = new Schedule.Lesson { Day = "пт", Pair = "14:20", Subject = "Физика", Room = "ауд. 305", Type = "Лекция" };
        var schedule = new Schedule { OddWeek = new[] { lesson } };
        Assert.Single(ScheduleSearchService.Search(schedule, "305"));
        Assert.Single(ScheduleSearchService.Search(schedule, "лекция"));
    }
}
