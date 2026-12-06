using System;
using System.Threading.Tasks;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using StudentAccountTSTU.Models;
using StudentAccountTSTU.Services.Notes;

namespace StudentAccountTSTU.ViewModels;

internal partial class NoteEditorViewModel : ObservableObject {
    private readonly INotesStore _notesStore;
    private readonly Func<Task>? _onNotesChanged;
    private readonly Action? _onClosed;

    public string SubjectKey { get; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNote))]
    private string _text = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(UpdatedAtText))]
    private DateTimeOffset? _updatedAt;

    [ObservableProperty]
    private bool _isDeleteConfirmVisible;

    [ObservableProperty]
    private string? _statusText;

    public bool HasNote => !string.IsNullOrWhiteSpace(Text);

    public string UpdatedAtText => UpdatedAt.HasValue
        ? $"Обновлено {UpdatedAt.Value.ToLocalTime():dd.MM.yyyy HH:mm}"
        : "Новая заметка";

    public NoteEditorViewModel(
        string subjectKey,
        INotesStore notesStore,
        SubjectNote? existingNote = null,
        Func<Task>? onNotesChanged = null,
        Action? onClosed = null) {
        SubjectKey = subjectKey;
        _notesStore = notesStore;
        _onNotesChanged = onNotesChanged;
        _onClosed = onClosed;

        if (existingNote is not null) {
            _text = existingNote.Text;
            _updatedAt = existingNote.UpdatedAt;
        }
    }

    [RelayCommand]
    public async Task SaveAsync() {
        var now = DateTimeOffset.UtcNow;
        if (string.IsNullOrWhiteSpace(Text)) {
            await _notesStore.DeleteNoteAsync(SubjectKey);
            UpdatedAt = null;
        }
        else {
            await _notesStore.SaveNoteAsync(new SubjectNote(SubjectKey, Text.TrimEnd(), now));
            UpdatedAt = now;
        }

        StatusText = "Сохранено";
        if (_onNotesChanged is not null)
            await _onNotesChanged();
    }

    [RelayCommand]
    private async Task CloseAsync() {
        await SaveAsync();
        _onClosed?.Invoke();
    }
}
