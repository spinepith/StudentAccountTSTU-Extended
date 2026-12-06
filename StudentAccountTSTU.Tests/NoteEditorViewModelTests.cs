using StudentAccountTSTU.Models;
using StudentAccountTSTU.Services.Notes;
using StudentAccountTSTU.Services.Storage;
using StudentAccountTSTU.ViewModels;
using Xunit;

namespace StudentAccountTSTU.Tests;

public class NoteEditorViewModelTests {
    [Fact]
    public async Task Typing_AutosavesDraftAfterDelay() {
        var dir = Path.Combine(Path.GetTempPath(), $"tstu-editor-{Guid.NewGuid():N}");
        try {
            var store = new KeyValueNotesStore(new FileKeyValueStorage(dir));
            var changedCount = 0;
            var vm = new NoteEditorViewModel(
                "Физика",
                store,
                onNotesChanged: () => {
                    changedCount++;
                    return Task.CompletedTask;
                },
                autosaveDelay: TimeSpan.FromMilliseconds(40));

            vm.Text = "Лаба 1";
            vm.Text = "Лаба 1 и 2";

            await Task.Delay(150);

            var saved = await store.GetNoteAsync("Физика");
            Assert.NotNull(saved);
            Assert.Equal("Лаба 1 и 2", saved.Text);
            Assert.True(changedCount >= 1);
            Assert.True(vm.HasNote);
        }
        finally {
            if (Directory.Exists(dir))
                Directory.Delete(dir, recursive: true);
        }
    }

    [Fact]
    public async Task DeleteConfirmation_CancelsAndDeletesCleanly() {
        var dir = Path.Combine(Path.GetTempPath(), $"tstu-editor-{Guid.NewGuid():N}");
        try {
            var store = new KeyValueNotesStore(new FileKeyValueStorage(dir));
            var existing = new SubjectNote("Математика", "Сдать расчётку", DateTimeOffset.UtcNow);
            await store.SaveNoteAsync(existing);

            var closed = false;
            var vm = new NoteEditorViewModel(
                "Математика",
                store,
                existing,
                onClosed: () => closed = true,
                autosaveDelay: TimeSpan.FromSeconds(5));

            vm.RequestDeleteCommand.Execute(null);
            Assert.True(vm.IsDeleteConfirmVisible);

            vm.CancelDeleteCommand.Execute(null);
            Assert.False(vm.IsDeleteConfirmVisible);
            Assert.NotNull(await store.GetNoteAsync("Математика"));

            vm.RequestDeleteCommand.Execute(null);
            await vm.ConfirmDeleteCommand.ExecuteAsync(null);

            Assert.True(closed);
            Assert.False(vm.HasNote);
            Assert.Null(await store.GetNoteAsync("Математика"));
        }
        finally {
            if (Directory.Exists(dir))
                Directory.Delete(dir, recursive: true);
        }
    }
}
