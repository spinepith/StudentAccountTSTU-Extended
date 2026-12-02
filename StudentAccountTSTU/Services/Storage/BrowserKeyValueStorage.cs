using System.Threading.Tasks;

namespace StudentAccountTSTU.Services.Storage;

internal sealed class BrowserKeyValueStorage : IKeyValueStorage {
    private const string KeyPrefix = "kv:";

    public Task<string?> GetStringAsync(string key) {
        var value = BrowserStorage.GetLocalStorageItem(KeyPrefix + key);
        return Task.FromResult(string.IsNullOrEmpty(value) ? null : value);
    }

    public Task SetStringAsync(string key, string value) {
        BrowserStorage.SetLocalStorageItem(KeyPrefix + key, value);
        return Task.CompletedTask;
    }

    public Task RemoveAsync(string key) {
        BrowserStorage.RemoveLocalStorageItem(KeyPrefix + key);
        return Task.CompletedTask;
    }
}
