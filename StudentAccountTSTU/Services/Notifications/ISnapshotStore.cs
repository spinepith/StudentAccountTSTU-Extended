using System.Threading.Tasks;

using StudentAccountTSTU.Models;

namespace StudentAccountTSTU.Services.Notifications;

internal interface ISnapshotStore {
    Task<MarksSnapshot?> GetLatestSnapshotAsync();
    Task SaveSnapshotAsync(MarksSnapshot snapshot);
    Task ClearAsync();
}
