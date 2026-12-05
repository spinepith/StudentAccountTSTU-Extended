using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

using StudentAccountTSTU.Models;

namespace StudentAccountTSTU.Controls;

internal sealed class RatingChartControl : Control {
    public static readonly StyledProperty<IReadOnlyList<RatingChartPoint>?> PointsProperty =
        AvaloniaProperty.Register<RatingChartControl, IReadOnlyList<RatingChartPoint>?>(nameof(Points));

    static RatingChartControl() {
        AffectsRender<RatingChartControl>(PointsProperty);
    }

    public IReadOnlyList<RatingChartPoint>? Points {
        get => GetValue(PointsProperty);
        set => SetValue(PointsProperty, value);
    }

    public override void Render(DrawingContext context) {
        base.Render(context);

        var points = Points;
        if (points is null || points.Count < 2 || Bounds.Width < 40 || Bounds.Height < 40)
            return;

        var plotRect = new Rect(36, 16, Math.Max(1, Bounds.Width - 52), Math.Max(1, Bounds.Height - 44));
        var lineBrush = new SolidColorBrush(Color.Parse("#4DA1FF"));
        var gridPen = new Pen(new SolidColorBrush(Color.FromArgb(40, 255, 255, 255)), 1);
        var linePen = new Pen(lineBrush, 2.5, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round);

        var minRank = points.Min(p => p.Rank);
        var maxRank = points.Max(p => p.Rank);
        var labelBrush = new SolidColorBrush(Color.FromArgb(160, 255, 255, 255));
        var typeface = new Typeface(FontFamily.Default);

        // Inverted Y-axis: lowest rank number (e.g. #1) is at the top.
        var yLabels = minRank == maxRank
            ? new[] { minRank, minRank, minRank }
            : new[] { minRank, (int)Math.Round((minRank + maxRank) / 2.0), maxRank };

        for (int i = 0; i <= 2; i++) {
            double y = plotRect.Top + plotRect.Height * i / 2.0;
            context.DrawLine(gridPen, new Point(plotRect.Left, y), new Point(plotRect.Right, y));

            var text = new FormattedText($"#{yLabels[i]}", CultureInfo.CurrentCulture, FlowDirection.LeftToRight, typeface, 10, labelBrush);
            context.DrawText(text, new Point(4, y - text.Height / 2.0));
        }

        var coords = new Point[points.Count];
        for (int i = 0; i < points.Count; i++) {
            double x = plotRect.Left + (plotRect.Width * i / (points.Count - 1));
            double ratio = minRank == maxRank ? 0.5 : (points[i].Rank - minRank) / (double)(maxRank - minRank);
            double y = plotRect.Top + ratio * plotRect.Height;
            coords[i] = new Point(x, y);
        }

        for (int i = 0; i < coords.Length - 1; i++)
            context.DrawLine(linePen, coords[i], coords[i + 1]);

        foreach (var pt in coords)
            context.DrawEllipse(lineBrush, null, pt, 4, 4);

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

        var maxLabels = 5;
        var step = Math.Max(1, (int)Math.Ceiling(points.Count / (double)maxLabels));
        for (int i = 0; i < points.Count; i += step) {
            var labelText = new FormattedText(points[i].DateLabel, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, typeface, 10, labelBrush);
            var lx = Math.Clamp(coords[i].X - labelText.Width / 2.0, plotRect.Left, Math.Max(plotRect.Left, plotRect.Right - labelText.Width));
            context.DrawText(labelText, new Point(lx, plotRect.Bottom + 6));
        }

        if (points.Count > 1 && (points.Count - 1) % step != 0) {
            var lastText = new FormattedText(points[^1].DateLabel, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, typeface, 10, labelBrush);
            var lx = Math.Max(plotRect.Left, plotRect.Right - lastText.Width);
            context.DrawText(lastText, new Point(lx, plotRect.Bottom + 6));
        }
    }
}
