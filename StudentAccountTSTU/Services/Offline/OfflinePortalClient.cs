using System;
using System.Collections.Generic;
using System.Threading.Tasks;

using WebAccount.Models;

namespace StudentAccountTSTU.Services.Offline;

internal sealed class OfflinePortalClient {
    private readonly IOfflineCache _cache;

    public OfflinePortalClient(IOfflineCache cache) {
        _cache = cache;
    }

    public Task<UserData?> GetUserDataAsync() =>
        _cache.GetAsync<UserData>(OfflineCacheSections.UserData);

    public Task<List<string>?> GetLessonsAsync() =>
        _cache.GetAsync<List<string>>(OfflineCacheSections.Lessons);

    public async Task<List<Marks.Lesson>?> GetMarksAsync(string? lessonName = null) {
        if (string.IsNullOrWhiteSpace(lessonName) || lessonName is "Все")
            return await _cache.GetAsync<List<Marks.Lesson>>(OfflineCacheSections.MarksAll);

        var lesson = await _cache.GetAsync<Marks.Lesson>(OfflineCacheSections.MarksForLesson(lessonName));
        return lesson is not null ? new List<Marks.Lesson> { lesson } : null;
    }

    public Task<Schedule?> GetScheduleAsync() =>
        _cache.GetAsync<Schedule>(OfflineCacheSections.Schedule);

    public Task<ReportCard?> GetReportCardAsync() =>
        _cache.GetAsync<ReportCard>(OfflineCacheSections.ReportCard);

    public Task<List<string>?> GetGroupsAsync() =>
        _cache.GetAsync<List<string>>(OfflineCacheSections.Groups);

    public Task<Rating?> GetRatingAsync(string groupName) =>
        _cache.GetAsync<Rating>(OfflineCacheSections.RatingForGroup(groupName));

    public async Task<DateTimeOffset?> GetSavedAtAsync(string sectionName) {
        var section = await _cache.GetSectionAsync(sectionName);
        return section?.SavedAt;
    }
}
