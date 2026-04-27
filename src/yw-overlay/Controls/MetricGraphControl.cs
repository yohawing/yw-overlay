using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using FlowDirection = System.Windows.FlowDirection;

namespace YwOverlay.Controls;

public sealed class MetricSeries
{
    public string Label { get; set; } = string.Empty;
    public Brush Brush { get; set; } = Brushes.White;
    public IReadOnlyList<double> History { get; set; } = Array.Empty<double>();
}

public class MetricGraphControl : FrameworkElement
{
    private static readonly Typeface s_typeface = new("Segoe UI");
    private static readonly Pen s_gridPen;

    static MetricGraphControl()
    {
        var gridBrush = new SolidColorBrush(Color.FromArgb(0x30, 0x80, 0x80, 0x80));
        gridBrush.Freeze();
        s_gridPen = new Pen(gridBrush, 0.5) { DashStyle = DashStyles.Dot };
        s_gridPen.Freeze();
    }

    public IReadOnlyList<MetricSeries> Series { get; set; } = Array.Empty<MetricSeries>();

    /// <summary>ラベルを並べる列数 (1 or 2)。2 列にするとラベル領域を半分の高さに圧縮できる。</summary>
    public int LabelColumns { get; set; } = 1;

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth;
        double h = ActualHeight;
        if (w <= 0 || h <= 0 || Series.Count == 0) return;

        const double lineHeight = 11;
        int cols = Math.Max(1, LabelColumns);
        int rows = (Series.Count + cols - 1) / cols;
        double textBlockHeight = rows * lineHeight;
        double colWidth = (w - 2) / cols;

        for (int i = 0; i < Series.Count; i++)
        {
            int col = i % cols;
            int row = i / cols;
            var s = Series[i];
            var ft = MakeText(s.Label, 9, s.Brush, FontWeights.Bold);
            dc.DrawText(ft, new Point(1 + col * colWidth, row * lineHeight - 1));
        }

        double graphTop = textBlockHeight + 1;
        double graphHeight = h - graphTop - 1;
        double graphWidth = w - 2;
        double graphLeft = 1;
        if (graphHeight <= 0) return;

        double midY = graphTop + graphHeight * 0.5;
        dc.DrawLine(s_gridPen, new Point(graphLeft, midY), new Point(graphLeft + graphWidth, midY));

        foreach (var s in Series)
        {
            var pen = new Pen(s.Brush, 1);
            pen.Freeze();
            DrawGraph(dc, s.History, pen, graphLeft, graphTop, graphWidth, graphHeight);
        }
    }

    private static void DrawGraph(DrawingContext dc, IReadOnlyList<double> data, Pen pen,
        double left, double top, double width, double height)
    {
        if (data.Count < 2) return;

        var geometry = new StreamGeometry();
        using (var ctx = geometry.Open())
        {
            double step = width / 59.0;
            int startIndex = Math.Max(0, data.Count - 60);
            int offset = 60 - (data.Count - startIndex);

            for (int i = startIndex; i < data.Count; i++)
            {
                double x = left + (i - startIndex + offset) * step;
                double y = top + height * (1.0 - Math.Clamp(data[i], 0, 100) / 100.0);

                if (i == startIndex)
                    ctx.BeginFigure(new Point(x, y), false, false);
                else
                    ctx.LineTo(new Point(x, y), true, true);
            }
        }
        geometry.Freeze();
        dc.DrawGeometry(null, pen, geometry);
    }

    private static FormattedText MakeText(string text, double size, Brush brush, FontWeight? weight = null)
    {
        var ft = new FormattedText(
            text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
            s_typeface, size, brush, 96);
        if (weight.HasValue)
            ft.SetFontWeight(weight.Value);
        return ft;
    }
}
