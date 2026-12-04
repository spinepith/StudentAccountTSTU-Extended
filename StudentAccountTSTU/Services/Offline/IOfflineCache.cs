using System;
using System.Threading.Tasks;

using StudentAccountTSTU.Models;

namespace StudentAccountTSTU.Services.Offline;

internal static class OfflineCacheSections {
    public const string UserData   = "user_data";
    public const string Lessons    = "lessons";
    public const string MarksAll   = "marks_all";
    public const string Schedule   = "schedule";
    public const string ReportCard = "report_card";
    public const string Groups     = "groups";

    public static string MarksForLesson(string lessonName) => $"marks:{lessonName}";
    public static string RatingForGroup(string groupName)  => $"rating:{groupName}";
}

internal interface IOfflineCache {
    Task<CachedSection?> GetSectionAsync(string sectionName);
    Task<T?> GetAsync<T>(string sectionName);
    Task SetAsync<T>(string sectionName, T data, DateTimeOffset? savedAt = null);
    Task<bool> HasAnyAsync();
    Task<DateTimeOffset?> GetLatestSavedAtAsync();
    Task RemoveAsync(string sectionName);
    Task ClearAllAsync();
}
