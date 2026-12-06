using System.Collections.Generic;
using System.Threading.Tasks;

using StudentAccountTSTU.Models;

namespace StudentAccountTSTU.Services.Notes;

internal interface INotesStore {
    Task<SubjectNote?> GetNoteAsync(string subjectKey);
    Task<IReadOnlyDictionary<string, SubjectNote>> GetAllNotesAsync();
    Task SaveNoteAsync(SubjectNote note);
    Task DeleteNoteAsync(string subjectKey);
    Task ClearAllAsync();
}
