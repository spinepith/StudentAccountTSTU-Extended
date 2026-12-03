using System;
using System.IO;
using System.Threading.Tasks;

namespace StudentAccountTSTU.Services.Storage;

internal sealed class FileKeyValueStorage : IKeyValueStorage {
    private readonly string _baseDirectory;

    public FileKeyValueStorage()
        : this(GetDefaultDirectory()) {
    }

    internal FileKeyValueStorage(string baseDirectory) {
        _baseDirectory = baseDirectory;
    }

    private static string GetDefaultDirectory() {
        var root = OperatingSystem.IsAndroid() || OperatingSystem.IsIOS()
            ? Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "StudentAccountTSTU");
        return Path.Combine(root, "KeyValue");
    }

    public async Task<string?> GetStringAsync(string key) {
        var path = GetPath(key);
        if (!File.Exists(path))
            return null;

        try {
            return await File.ReadAllTextAsync(path);
        }
        catch {
            return null;
        }
    }

    public async Task SetStringAsync(string key, string value) {
        var path = GetPath(key);
        var directory = Path.GetDirectoryName(path);
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        await File.WriteAllTextAsync(path, value);
    }

    public Task RemoveAsync(string key) {
        var path = GetPath(key);
        if (File.Exists(path))
            File.Delete(path);
        return Task.CompletedTask;
    }

    private string GetPath(string key) {
        var safeKey = Convert.ToHexString(System.Text.Encoding.UTF8.GetBytes(key));
        return Path.Combine(_baseDirectory, $"{safeKey}.dat");
    }
}
