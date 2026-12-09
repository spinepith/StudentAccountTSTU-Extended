using WebAccount.Models;

namespace StudentAccountTSTU.Models;

internal sealed record ScheduleSearchResult(Schedule.Lesson Lesson, int WeekNumber, string Query);
