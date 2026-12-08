using System;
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

        var offset = 0;
        while (offset < text.Length) {
            var comparableText = text.Replace('ё', 'е').Replace('Ё', 'Е');
            var comparableQuery = query.Replace('ё', 'е').Replace('Ё', 'Е');
            var match = comparableText.IndexOf(comparableQuery, offset, StringComparison.CurrentCultureIgnoreCase);
            if (match < 0) { Inlines?.Add(new Run(text[offset..])); break; }
            if (match > offset) Inlines?.Add(new Run(text[offset..match]));
            Inlines?.Add(new Run(text.Substring(match, comparableQuery.Length)) { FontWeight = FontWeight.Bold, Foreground = Brushes.DarkOrange });
            offset = match + query.Length;
        }
    }
}
