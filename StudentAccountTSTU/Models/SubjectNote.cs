using System;

namespace StudentAccountTSTU.Models;

internal sealed record SubjectNote(
    string SubjectKey,
    string Text,
    DateTimeOffset UpdatedAt);
