using System.Collections.Generic;
using System.Threading.Tasks;

using StudentAccountTSTU.Models;

namespace StudentAccountTSTU.Services.Ratings;

internal interface IRatingHistoryStore {
    Task<IReadOnlyList<RatingSnapshot>> GetHistoryAsync(string groupName);
    Task AddSnapshotAsync(RatingSnapshot snapshot);
    Task ClearAsync();
}
