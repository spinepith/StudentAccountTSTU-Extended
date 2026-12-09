using System;
using System.Threading;
using System.Threading.Tasks;

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

using StudentAccountTSTU.Models;
using StudentAccountTSTU.Services.Notes;
using StudentAccountTSTU.Services.Localization;

namespace StudentAccountTSTU.ViewModels;

internal partial class NoteEditorViewModel : ViewModelBase {
    private readonly INotesStore _notesStore;
    private readonly Func<Task>? _onNotesChanged;
    private readonly Action? _onClosed;
    private readonly TimeSpan _autosaveDelay;
    private CancellationTokenSource? _autosaveCts;
    private bool _suppressAutosave;
    private string? _statusKey;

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
        ? LocalizationService.Current?.Format("notes.updated", LocalizationService.Current.FormatDateTime(UpdatedAt.Value.ToLocalTime())) ?? "Updated"
        : LocalizationService.Current?["notes.new"] ?? "New note";

    public NoteEditorViewModel(
        string subjectKey,
        INotesStore notesStore,
        SubjectNote? existingNote = null,
        Func<Task>? onNotesChanged = null,
        Action? onClosed = null,
        TimeSpan? autosaveDelay = null) {
        SubjectKey = subjectKey;
        _notesStore = notesStore;
        _onNotesChanged = onNotesChanged;
        _onClosed = onClosed;
        _autosaveDelay = autosaveDelay ?? TimeSpan.FromMilliseconds(400);
        if (LocalizationService.Current is { } localization)
            localization.PropertyChanged += (_, args) => {
                if (args.PropertyName != nameof(LocalizationService.Language)) return;
                OnPropertyChanged(nameof(UpdatedAtText));
                if (_statusKey is not null) StatusText = localization[_statusKey];
            };

        if (existingNote is not null) {
            _text = existingNote.Text;
            _updatedAt = existingNote.UpdatedAt;
        }
    }

    partial void OnTextChanged(string value) {
        if (_suppressAutosave)
            return;

        _autosaveCts?.Cancel();
        _autosaveCts?.Dispose();
        _autosaveCts = new CancellationTokenSource();
        var ct = _autosaveCts.Token;

        SetLocalizedStatus("notes.saving");
        _ = AutosaveAfterDelayAsync(ct);
    }

    private async Task AutosaveAfterDelayAsync(CancellationToken ct) {
        try {
            await Task.Delay(_autosaveDelay, ct);
            if (!ct.IsCancellationRequested)
                await SaveAsync();
        }
        catch (OperationCanceledException) {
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

        SetLocalizedStatus("notes.saved");
        if (_onNotesChanged is not null)
            await _onNotesChanged();
    }

    [RelayCommand]
    private void RequestDelete() => IsDeleteConfirmVisible = true;

    [RelayCommand]
    private void CancelDelete() => IsDeleteConfirmVisible = false;

    [RelayCommand]
    private async Task ConfirmDeleteAsync() {
        _autosaveCts?.Cancel();
        _autosaveCts?.Dispose();
        _autosaveCts = null;

        _suppressAutosave = true;
        try {
            Text = string.Empty;
        }
        finally {
            _suppressAutosave = false;
        }

        await _notesStore.DeleteNoteAsync(SubjectKey);
        UpdatedAt = null;
        IsDeleteConfirmVisible = false;

        if (_onNotesChanged is not null)
            await _onNotesChanged();

        _onClosed?.Invoke();
    }

    [RelayCommand]
    private async Task CloseAsync() {
        _autosaveCts?.Cancel();
        _autosaveCts?.Dispose();
        _autosaveCts = null;

        await SaveAsync();
        _onClosed?.Invoke();
    }

    private void SetLocalizedStatus(string key) {
        _statusKey = key;
        StatusText = LocalizationService.Current?[key] ?? key;
    }
}
