#nullable disable
using System;
using System.Collections.Generic;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Shapes;
using Windows.Foundation;

namespace AuroraDM;

// Draws the download progress chart on a Canvas: downloaded bytes against time.
public static class ProgressChart
{
    private static void AddLabel(Canvas canvas, string text, double left, double top, double width, TextAlignment align, SolidColorBrush brush)
    {
        TextBlock tb = new TextBlock
        {
            Text = text,
            FontSize = 10.5,
            Foreground = brush,
            Width = width,
            TextAlignment = align,
        };
        Canvas.SetLeft(tb, left);
        Canvas.SetTop(tb, top);
        canvas.Children.Add(tb);
    }

    public static void Draw(Canvas canvas, IList<ProgressSample> samples,
        SolidColorBrush lineBrush, SolidColorBrush gridBrush, SolidColorBrush textBrush, SolidColorBrush fillBrush)
    {
        canvas.Children.Clear();
        double w = double.IsNaN(canvas.Width) ? canvas.ActualWidth : canvas.Width;
        double h = double.IsNaN(canvas.Height) ? canvas.ActualHeight : canvas.Height;
        if (w <= 0 || h <= 0) return;

        const double left = 52, right = 10, top = 10, bottom = 22;
        double x0 = left, x1 = w - right, y0 = top, y1 = h - bottom;

        // Three horizontal grid lines: 0%, 50% and 100% of the chart range.
        for (int i = 0; i <= 2; i++)
        {
            double y = y0 + (y1 - y0) * i / 2.0;
            canvas.Children.Add(new Line
            {
                X1 = x0, Y1 = y, X2 = x1, Y2 = y,
                Stroke = gridBrush,
                StrokeThickness = 1,
                Opacity = 0.35,
            });
        }

        if (samples == null || samples.Count < 2)
        {
            TextBlock empty = new TextBlock
            {
                Text = "No progress data yet",
                FontSize = 11.5,
                Foreground = textBrush,
                Width = w,
                TextAlignment = TextAlignment.Center,
            };
            Canvas.SetLeft(empty, 0);
            Canvas.SetTop(empty, (y0 + y1) / 2 - 8);
            canvas.Children.Add(empty);
            return;
        }

        long maxBytes = 0;
        long firstTicks = samples[0].Ticks;
        long lastTicks = samples[samples.Count - 1].Ticks;
        foreach (ProgressSample s in samples)
        {
            if (s.Bytes > maxBytes) maxBytes = s.Bytes;
        }
        if (maxBytes <= 0) maxBytes = 1;
        double span = Math.Max(1, lastTicks - firstTicks);

        double X(long ticks) => x0 + (ticks - firstTicks) * (x1 - x0) / span;
        double Y(long bytes) => y1 - Math.Max(0, Math.Min(maxBytes, bytes)) * (y1 - y0) / maxBytes;

        AddLabel(canvas, DownloadEngine.FormatSize(maxBytes), 0, y0 - 7, left - 6, TextAlignment.Right, textBrush);
        AddLabel(canvas, DownloadEngine.FormatSize(maxBytes / 2), 0, (y0 + y1) / 2 - 7, left - 6, TextAlignment.Right, textBrush);
        AddLabel(canvas, "0", 0, y1 - 7, left - 6, TextAlignment.Right, textBrush);

        Polygon area = new Polygon { Fill = fillBrush, Opacity = 0.35 };
        Polyline line = new Polyline
        {
            Stroke = lineBrush,
            StrokeThickness = 2,
            StrokeLineJoin = PenLineJoin.Round,
        };
        area.Points.Add(new Point(x0, y1));
        foreach (ProgressSample s in samples)
        {
            Point p = new Point(X(s.Ticks), Y(s.Bytes));
            area.Points.Add(p);
            line.Points.Add(p);
        }
        double lastX = X(lastTicks);
        double lastY = Y(samples[samples.Count - 1].Bytes);
        area.Points.Add(new Point(lastX, y1));
        canvas.Children.Add(area);
        canvas.Children.Add(line);

        Ellipse dot = new Ellipse { Width = 7, Height = 7, Fill = lineBrush };
        Canvas.SetLeft(dot, lastX - 3.5);
        Canvas.SetTop(dot, lastY - 3.5);
        canvas.Children.Add(dot);

        AddLabel(canvas, "0s", x0, y1 + 5, x1 - x0, TextAlignment.Left, textBrush);
        long secs = (long)Math.Max(1, Math.Round(span / 10000000.0));
        AddLabel(canvas, Ui.Eta(secs), x0, y1 + 5, x1 - x0, TextAlignment.Right, textBrush);
    }
}
