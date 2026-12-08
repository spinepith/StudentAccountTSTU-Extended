using StudentAccountTSTU.Services;
using WebAccount.Models;
using Xunit;

namespace StudentAccountTSTU.Tests;

public class ScheduleSearchFieldBoundariesTests {
    [Fact]
    public void Search_DoesNotCombineSeparateLessonFields() {
        var lesson = new Schedule.Lesson { Day = "пн", Pair = "08:30", Subject = "Математика", Teacher = "Иванов" };
        Assert.Empty(ScheduleSearchService.Search(new Schedule { OddWeek = new[] { lesson } }, "математика иванов"));
    }
}
