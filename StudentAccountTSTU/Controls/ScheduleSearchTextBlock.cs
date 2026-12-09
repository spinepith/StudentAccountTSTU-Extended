using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;

namespace StudentAccountTSTU.Controls;

internal sealed class ScheduleSearchTextBlock : TextBlock {
    public static readonly StyledProperty<string?> SourceTextProperty = AvaloniaProperty.Register<ScheduleSearchTextBlock, string?>(nameof(SourceText));
    public static readonly StyledProperty<string?> QueryProperty = AvaloniaProperty.Register<ScheduleSearchTextBlock, string?>(nameof(Query));

    public string? SourceText { get => GetValue(SourceTextProperty); set => SetValue(SourceTextProperty, value); }
    public string? Query { get => GetValue(QueryProperty); set => SetValue(QueryProperty, value); }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change) {
        base.OnPropertyChanged(change);
        if (change.Property == SourceTextProperty || change.Property == QueryProperty) UpdateRuns();
    }

    private void UpdateRuns() {
        Inlines?.Clear();
        var text = SourceText ?? string.Empty;
        var query = Query?.Trim();
        if (string.IsNullOrEmpty(query) || text.Length == 0) {
            Inlines?.Add(new Run(text));
            return;
        }

        var comparableText = text.Replace('ё', 'е').Replace('Ё', 'Е');
        var terms = query.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(term => term.Replace('ё', 'е').Replace('Ё', 'Е'))
            .ToArray();
        var offset = 0;
        while (offset < text.Length) {
            var match = -1;
            var matchedLength = 0;
            foreach (var term in terms) {
                var termMatch = comparableText.IndexOf(term, offset, StringComparison.CurrentCultureIgnoreCase);
                if (termMatch >= 0 && (match < 0 || termMatch < match)) {
                    match = termMatch;
                    matchedLength = term.Length;
                }
            }
            if (match < 0) { Inlines?.Add(new Run(text[offset..])); break; }
            if (match > offset) Inlines?.Add(new Run(text[offset..match]));
            Inlines?.Add(new Run(text.Substring(match, matchedLength)) { FontWeight = FontWeight.Bold, Foreground = Brushes.DarkOrange });
            offset = match + matchedLength;
        }
    }
}
