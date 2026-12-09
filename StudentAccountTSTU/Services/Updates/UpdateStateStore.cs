using System;
using System.Text.Json;
using System.Threading.Tasks;
using StudentAccountTSTU.Models;
using StudentAccountTSTU.Services.Storage;

namespace StudentAccountTSTU.Services.Updates;

internal sealed class UpdateStateStore(IKeyValueStorage storage) {
    private const string Key = "update_checker:state";

    internal async Task<UpdateState> GetAsync() {
        var value = await storage.GetStringAsync(Key);
        if (string.IsNullOrWhiteSpace(value)) return new UpdateState();
        try { return JsonSerializer.Deserialize<UpdateState>(value) ?? new UpdateState(); }
        catch (JsonException) { return new UpdateState(); }
    }

    internal async Task SetLastCheckedAtAsync(DateTimeOffset value) {
        var state = await GetAsync();
        await SaveAsync(state with { LastCheckedAt = value });
    }

    internal async Task SetSkippedVersionAsync(string? value) {
        var state = await GetAsync();
        await SaveAsync(state with { SkippedVersion = value });
    }

    private Task SaveAsync(UpdateState state) => storage.SetStringAsync(Key, JsonSerializer.Serialize(state));
}
