namespace MuscuTrack.Controls
{
    // A point of the chart: X between 0 (start of the period) and 1 (today), Y in kg
    public record ChartPoint(double X, double Y);

    // Line chart drawn by hand (GraphicsView): dashed grid, line, dots, last dot highlighted.
    public class LineChart : GraphicsView, IDrawable
    {
        public static readonly BindableProperty PointsProperty =
            BindableProperty.Create(nameof(Points), typeof(IReadOnlyList<ChartPoint>), typeof(LineChart), null,
                propertyChanged: (b, _, _) => ((LineChart)b).Invalidate());

        public static readonly BindableProperty LineColorProperty =
            BindableProperty.Create(nameof(LineColor), typeof(Color), typeof(LineChart), Colors.White,
                propertyChanged: (b, _, _) => ((LineChart)b).Invalidate());

        public static readonly BindableProperty GridColorProperty =
            BindableProperty.Create(nameof(GridColor), typeof(Color), typeof(LineChart), Colors.Gray,
                propertyChanged: (b, _, _) => ((LineChart)b).Invalidate());

        // Inside of the last dot (the page background)
        public static readonly BindableProperty HoleColorProperty =
            BindableProperty.Create(nameof(HoleColor), typeof(Color), typeof(LineChart), Colors.Black,
                propertyChanged: (b, _, _) => ((LineChart)b).Invalidate());

        public IReadOnlyList<ChartPoint>? Points { get => (IReadOnlyList<ChartPoint>?)GetValue(PointsProperty); set => SetValue(PointsProperty, value); }
        public Color LineColor { get => (Color)GetValue(LineColorProperty); set => SetValue(LineColorProperty, value); }
        public Color GridColor { get => (Color)GetValue(GridColorProperty); set => SetValue(GridColorProperty, value); }
        public Color HoleColor { get => (Color)GetValue(HoleColorProperty); set => SetValue(HoleColorProperty, value); }

        public LineChart()
        {
            Drawable = this;
        }

        public void Draw(ICanvas canvas, RectF rect)
        {
            const float margin = 8;   // room for the dots on the edges
            float top = rect.Top + rect.Height * 0.2f;
            float bottom = rect.Top + rect.Height * 0.8f;

            // Three dashed grid lines
            canvas.StrokeColor = GridColor;
            canvas.StrokeSize = 1;
            canvas.StrokeDashPattern = [4, 4];
            foreach (float y in new[] { top, (top + bottom) / 2, bottom })
                canvas.DrawLine(rect.Left, y, rect.Right, y);
            canvas.StrokeDashPattern = null;

            var points = Points;
            if (points is null || points.Count == 0)
                return;

            // Y scale: lowest value on the bottom line, highest on the top line
            double min = points.Min(p => p.Y), max = points.Max(p => p.Y);
            if (max - min < 0.001) { min -= 1; max += 1; }

            var screen = points.Select(p => new PointF(
                rect.Left + margin + (float)p.X * (rect.Width - 2 * margin),
                bottom - (float)((p.Y - min) / (max - min)) * (bottom - top))).ToList();

            // Line
            canvas.StrokeColor = LineColor;
            canvas.StrokeSize = 3;
            canvas.StrokeLineJoin = LineJoin.Round;
            canvas.StrokeLineCap = LineCap.Round;
            if (screen.Count > 1)
            {
                var path = new PathF(screen[0]);
                foreach (var p in screen.Skip(1))
                    path.LineTo(p);
                canvas.DrawPath(path);
            }

            // Dots, the last one bigger and hollow
            canvas.FillColor = LineColor;
            foreach (var p in screen.Take(screen.Count - 1))
                canvas.FillCircle(p, 3.5f);
            var last = screen[^1];
            canvas.FillColor = HoleColor;
            canvas.FillCircle(last, 6);
            canvas.DrawCircle(last, 6);
        }
    }
}
