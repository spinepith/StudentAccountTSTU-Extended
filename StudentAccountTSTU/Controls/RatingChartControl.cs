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

        for (int i = 0; i <= 2; i++) {
            double y = plotRect.Top + plotRect.Height * i / 2.0;
            context.DrawLine(gridPen, new Point(plotRect.Left, y), new Point(plotRect.Right, y));
        }

        var minRank = points.Min(p => p.Rank);
        var maxRank = points.Max(p => p.Rank);
        var span = Math.Max(1, maxRank - minRank);

        var coords = new Point[points.Count];
        for (int i = 0; i < points.Count; i++) {
            double x = plotRect.Left + (plotRect.Width * i / (points.Count - 1));
            double ratio = (points[i].Rank - minRank) / (double)span;
            double y = plotRect.Top + ratio * plotRect.Height;
            coords[i] = new Point(x, y);
        }

        for (int i = 0; i < coords.Length - 1; i++)
            context.DrawLine(linePen, coords[i], coords[i + 1]);

        foreach (var pt in coords)
            context.DrawEllipse(lineBrush, null, pt, 4, 4);
    }
}
