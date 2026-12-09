using WebAccount.Models;
using StudentAccountTSTU.Services.Localization;

namespace StudentAccountTSTU.Models;

internal sealed record ScheduleSearchResult(Schedule.Lesson Lesson, int WeekNumber, string Query) {
    public string WeekLabel => LocalizationService.Current?.Format("schedule.week", WeekNumber)
        ?? $"Week {WeekNumber}";
}
