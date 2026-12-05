using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;

using StudentAccountTSTU.Models;

namespace StudentAccountTSTU.Controls;

internal sealed class RatingChartControl : Control {
    public static readonly StyledProperty<IReadOnlyList<RatingChartPoint>?> PointsProperty =
        AvaloniaProperty.Register<RatingChartControl, IReadOnlyList<RatingChartPoint>?>(nameof(Points));

    private Point[] _renderedCoords = Array.Empty<Point>();
    private int? _activeIndex;

    static RatingChartControl() {
        AffectsRender<RatingChartControl>(PointsProperty);
    }

    public IReadOnlyList<RatingChartPoint>? Points {
        get => GetValue(PointsProperty);
        set => SetValue(PointsProperty, value);
    }

    private SolidColorBrush ResolveAccentBrush() {
        if (Application.Current?.TryFindResource("AccentColor", ActualThemeVariant, out var res) == true && res is Color c)
            return new SolidColorBrush(c);
        return new SolidColorBrush(Color.Parse("#4DA1FF"));
    }

    private IBrush ResolveBrush(string key, IBrush fallback) {
        if (Application.Current?.TryFindResource(key, ActualThemeVariant, out var res) == true && res is IBrush b)
            return b;
        return fallback;
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e) {
        base.OnAttachedToVisualTree(e);
        ActualThemeVariantChanged += OnThemeChanged;
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e) {
        ActualThemeVariantChanged -= OnThemeChanged;
        base.OnDetachedFromVisualTree(e);
    }

    private void OnThemeChanged(object? sender, EventArgs e) => InvalidateVisual();

    public override void Render(DrawingContext context) {
        base.Render(context);

        var points = Points;
        if (Bounds.Width < 40 || Bounds.Height < 40)
            return;

        var labelBrush = ResolveBrush("SecondaryTextBrush", new SolidColorBrush(Color.FromArgb(160, 255, 255, 255)));
        var typeface = new Typeface(FontFamily.Default);

        if (points is null || points.Count < 2) {
            _renderedCoords = Array.Empty<Point>();
            var emptyText = new FormattedText(
                "Недостаточно данных для графика\n(нужно минимум 2 замера)",
                CultureInfo.CurrentCulture,
                FlowDirection.LeftToRight,
                typeface,
                12,
                labelBrush) {
                TextAlignment = TextAlignment.Center,
                MaxTextWidth = Math.Max(40, Bounds.Width - 24)
            };
            var ex = Math.Max(0, (Bounds.Width - emptyText.Width) / 2.0);
            var ey = Math.Max(0, (Bounds.Height - emptyText.Height) / 2.0);
            context.DrawText(emptyText, new Point(ex, ey));
            return;
        }

        var isNarrow = Bounds.Width < 360;
        var leftPad = isNarrow ? 28.0 : 36.0;
        var rightPad = isNarrow ? 10.0 : 16.0;
        var axisFontSize = isNarrow ? 9.0 : 10.0;
        var pointRadius = isNarrow ? 3.5 : 4.0;
        var maxLabels = isNarrow ? 3 : 5;

        var plotRect = new Rect(leftPad, 16, Math.Max(1, Bounds.Width - leftPad - rightPad), Math.Max(1, Bounds.Height - 44));
        var lineBrush = ResolveAccentBrush();
        var gridBrush = ResolveBrush("BorderSubtleBrush", new SolidColorBrush(Color.FromArgb(40, 255, 255, 255)));
        var gridPen = new Pen(gridBrush, 1);
        var linePen = new Pen(lineBrush, 2.5, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round);

        var minRank = points.Min(p => p.Rank);
        var maxRank = points.Max(p => p.Rank);

        // Inverted Y-axis: lowest rank number (e.g. #1) is at the top.
        var yLabels = minRank == maxRank
            ? new[] { minRank, minRank, minRank }
            : new[] { minRank, (int)Math.Round((minRank + maxRank) / 2.0), maxRank };

        for (int i = 0; i <= 2; i++) {
            double y = plotRect.Top + plotRect.Height * i / 2.0;
            context.DrawLine(gridPen, new Point(plotRect.Left, y), new Point(plotRect.Right, y));

            var text = new FormattedText($"#{yLabels[i]}", CultureInfo.CurrentCulture, FlowDirection.LeftToRight, typeface, axisFontSize, labelBrush);
            context.DrawText(text, new Point(2, y - text.Height / 2.0));
        }

        var coords = new Point[points.Count];
        for (int i = 0; i < points.Count; i++) {
            double x = plotRect.Left + (plotRect.Width * i / (points.Count - 1));
            double ratio = minRank == maxRank ? 0.5 : (points[i].Rank - minRank) / (double)(maxRank - minRank);
            double y = plotRect.Top + ratio * plotRect.Height;
            coords[i] = new Point(x, y);
        }
        _renderedCoords = coords;

        for (int i = 0; i < coords.Length - 1; i++)
            context.DrawLine(linePen, coords[i], coords[i + 1]);

        foreach (var pt in coords)
            context.DrawEllipse(lineBrush, null, pt, pointRadius, pointRadius);

        var lastCoord = coords[^1];
        var haloBrush = new SolidColorBrush(Color.FromArgb(64, lineBrush.Color.R, lineBrush.Color.G, lineBrush.Color.B));
        context.DrawEllipse(haloBrush, null, lastCoord, 9, 9);
        context.DrawEllipse(lineBrush, null, lastCoord, 5.5, 5.5);

        var currentRankLabel = new FormattedText(
            $"#{points[^1].Rank}",
            CultureInfo.CurrentCulture,
            FlowDirection.LeftToRight,
            new Typeface(FontFamily.Default, FontStyle.Normal, FontWeight.Bold),
            11,
            lineBrush);
        var rankX = Math.Max(plotRect.Left, lastCoord.X - currentRankLabel.Width - 8);
        var rankY = Math.Max(2, lastCoord.Y - currentRankLabel.Height - 4);
        context.DrawText(currentRankLabel, new Point(rankX, rankY));

        var step = Math.Max(1, (int)Math.Ceiling(points.Count / (double)maxLabels));
        for (int i = 0; i < points.Count; i += step) {
            var labelText = new FormattedText(points[i].DateLabel, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, typeface, axisFontSize, labelBrush);
            var lx = Math.Clamp(coords[i].X - labelText.Width / 2.0, plotRect.Left, Math.Max(plotRect.Left, plotRect.Right - labelText.Width));
            context.DrawText(labelText, new Point(lx, plotRect.Bottom + 6));
        }

        if (points.Count > 1 && (points.Count - 1) % step != 0) {
            var lastText = new FormattedText(points[^1].DateLabel, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, typeface, axisFontSize, labelBrush);
            var lx = Math.Max(plotRect.Left, plotRect.Right - lastText.Width);
            context.DrawText(lastText, new Point(lx, plotRect.Bottom + 6));
        }

        if (_activeIndex is int idx && idx >= 0 && idx < points.Count && idx < coords.Length) {
            var target = coords[idx];
            context.DrawEllipse(Brushes.White, new Pen(lineBrush, 2), target, 5.5, 5.5);

            var tipTextBrush = ResolveBrush("PrimaryTextBrush", Brushes.White);
            var tipText = new FormattedText(points[idx].TooltipText, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, typeface, 11, tipTextBrush);
            var padX = 8.0;
            var padY = 4.0;
            var boxW = tipText.Width + padX * 2;
            var boxH = tipText.Height + padY * 2;
            var boxX = Math.Clamp(target.X - boxW / 2.0, 4, Math.Max(4, Bounds.Width - boxW - 4));
            var boxY = target.Y - boxH - 10;
            if (boxY < 2)
                boxY = Math.Min(Bounds.Height - boxH - 2, target.Y + 10);

            var bgBrush = ResolveBrush("AppBackgroundBrush", new SolidColorBrush(Color.FromArgb(220, 24, 28, 36)));
            context.DrawRectangle(bgBrush, new Pen(lineBrush, 1), new RoundedRect(new Rect(boxX, boxY, boxW, boxH), 8));
            context.DrawText(tipText, new Point(boxX + padX, boxY + padY));
        }
    }

    protected override void OnPointerMoved(PointerEventArgs e) {
        base.OnPointerMoved(e);
        UpdateActiveIndex(e.GetPosition(this));
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e) {
        base.OnPointerPressed(e);
        UpdateActiveIndex(e.GetPosition(this));
    }

    protected override void OnPointerExited(PointerEventArgs e) {
        base.OnPointerExited(e);
        if (_activeIndex is not null) {
            _activeIndex = null;
            InvalidateVisual();
        }
    }

    private void UpdateActiveIndex(Point pointerPos) {
        if (_renderedCoords.Length == 0)
            return;

        int? nearest = null;
        double bestDistSq = 28 * 28;
        for (int i = 0; i < _renderedCoords.Length; i++) {
            var dx = _renderedCoords[i].X - pointerPos.X;
            var dy = _renderedCoords[i].Y - pointerPos.Y;
            var distSq = dx * dx + dy * dy;
            if (distSq <= bestDistSq) {
                bestDistSq = distSq;
                nearest = i;
            }
        }

        if (_activeIndex != nearest) {
            _activeIndex = nearest;
            InvalidateVisual();
        }
    }
}
