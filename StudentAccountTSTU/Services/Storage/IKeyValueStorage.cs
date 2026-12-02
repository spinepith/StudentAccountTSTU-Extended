using System.Threading.Tasks;

namespace StudentAccountTSTU.Services.Storage;

internal interface IKeyValueStorage {
    Task<string?> GetStringAsync(string key);
    Task SetStringAsync(string key, string value);
    Task RemoveAsync(string key);
}
