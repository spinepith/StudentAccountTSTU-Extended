using System.Text.Json;
using System.Threading.Tasks;

using StudentAccountTSTU.Models;
using StudentAccountTSTU.Services.Storage;

namespace StudentAccountTSTU.Services.Notifications;

internal sealed class KeyValueSnapshotStore : ISnapshotStore {
    private const string SnapshotKey = "marks_snapshot";
    private readonly IKeyValueStorage _storage;

    public KeyValueSnapshotStore(IKeyValueStorage storage) {
        _storage = storage;
    }

    public async Task<MarksSnapshot?> GetLatestSnapshotAsync() {
        var json = await _storage.GetStringAsync(SnapshotKey);
        if (string.IsNullOrWhiteSpace(json))
            return null;

        try {
            return JsonSerializer.Deserialize<MarksSnapshot>(json);
        }
        catch {
            return null;
        }
    }

    public Task SaveSnapshotAsync(MarksSnapshot snapshot) {
        var json = JsonSerializer.Serialize(snapshot);
        return _storage.SetStringAsync(SnapshotKey, json);
    }

    public Task ClearAsync() {
        return _storage.RemoveAsync(SnapshotKey);
    }
}
