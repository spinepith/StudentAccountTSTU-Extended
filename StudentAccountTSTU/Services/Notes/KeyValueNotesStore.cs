using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Tasks;

using StudentAccountTSTU.Models;
using StudentAccountTSTU.Services.Storage;

namespace StudentAccountTSTU.Services.Notes;

internal sealed class KeyValueNotesStore : INotesStore {
    private const string NotesKey = "subject_notes";
    private readonly IKeyValueStorage _storage;

    public KeyValueNotesStore(IKeyValueStorage storage) {
        _storage = storage;
    }

    public async Task<SubjectNote?> GetNoteAsync(string subjectKey) {
        if (string.IsNullOrWhiteSpace(subjectKey))
            return null;

        var normalized = NormalizeKey(subjectKey);
        var notes = await LoadAllAsync();
        return notes.TryGetValue(normalized, out var note) ? note : null;
    }

    public async Task<IReadOnlyDictionary<string, SubjectNote>> GetAllNotesAsync() {
        return await LoadAllAsync();
    }

    public async Task SaveNoteAsync(SubjectNote note) {
        if (string.IsNullOrWhiteSpace(note.SubjectKey))
            return;

        var normalized = NormalizeKey(note.SubjectKey);
        var notes = await LoadAllAsync();

        if (string.IsNullOrWhiteSpace(note.Text)) {
            if (notes.Remove(normalized))
                await SaveAllAsync(notes);
            return;
        }

        notes[normalized] = note with { SubjectKey = normalized };
        await SaveAllAsync(notes);
    }

    public async Task DeleteNoteAsync(string subjectKey) {
        if (string.IsNullOrWhiteSpace(subjectKey))
            return;

        var normalized = NormalizeKey(subjectKey);
        var notes = await LoadAllAsync();
        if (notes.Remove(normalized))
            await SaveAllAsync(notes);
    }

    public Task ClearAllAsync() => _storage.RemoveAsync(NotesKey);

    private async Task<Dictionary<string, SubjectNote>> LoadAllAsync() {
        var json = await _storage.GetStringAsync(NotesKey);
        if (string.IsNullOrWhiteSpace(json))
            return new Dictionary<string, SubjectNote>(StringComparer.OrdinalIgnoreCase);

        try {
            var loaded = JsonSerializer.Deserialize<Dictionary<string, SubjectNote>>(json);
            return loaded is not null
                ? new Dictionary<string, SubjectNote>(loaded, StringComparer.OrdinalIgnoreCase)
                : new Dictionary<string, SubjectNote>(StringComparer.OrdinalIgnoreCase);
        }
        catch {
            return new Dictionary<string, SubjectNote>(StringComparer.OrdinalIgnoreCase);
        }
    }

    private Task SaveAllAsync(Dictionary<string, SubjectNote> notes) {
        if (notes.Count == 0)
            return _storage.RemoveAsync(NotesKey);

        var json = JsonSerializer.Serialize(notes);
        return _storage.SetStringAsync(NotesKey, json);
    }

    private static string NormalizeKey(string subjectKey) => subjectKey.Trim();
}
