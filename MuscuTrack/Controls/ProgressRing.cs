namespace MuscuTrack.Controls
{
    // Circular progress drawn by hand: a GraphicsView that is its own IDrawable.
    // GraphicsView calls Draw() each time Invalidate() is called (like OnRender in WPF).
    public class ProgressRing : GraphicsView, IDrawable
    {
        public static readonly BindableProperty ProgressProperty =
            BindableProperty.Create(nameof(Progress), typeof(double), typeof(ProgressRing), 0.0,
                propertyChanged: (b, _, _) => ((ProgressRing)b).Invalidate());

        public static readonly BindableProperty ProgressColorProperty =
            BindableProperty.Create(nameof(ProgressColor), typeof(Color), typeof(ProgressRing), Colors.White,
                propertyChanged: (b, _, _) => ((ProgressRing)b).Invalidate());

        public static readonly BindableProperty TrackColorProperty =
            BindableProperty.Create(nameof(TrackColor), typeof(Color), typeof(ProgressRing), Colors.Gray,
                propertyChanged: (b, _, _) => ((ProgressRing)b).Invalidate());

        public static readonly BindableProperty FillColorProperty =
            BindableProperty.Create(nameof(FillColor), typeof(Color), typeof(ProgressRing), Colors.Transparent,
                propertyChanged: (b, _, _) => ((ProgressRing)b).Invalidate());

        public static readonly BindableProperty ThicknessProperty =
            BindableProperty.Create(nameof(Thickness), typeof(float), typeof(ProgressRing), 16f,
                propertyChanged: (b, _, _) => ((ProgressRing)b).Invalidate());

        // 0 = empty, 1 = full circle (more than 1 is drawn as full)
        public double Progress { get => (double)GetValue(ProgressProperty); set => SetValue(ProgressProperty, value); }
        public Color ProgressColor { get => (Color)GetValue(ProgressColorProperty); set => SetValue(ProgressColorProperty, value); }
        public Color TrackColor { get => (Color)GetValue(TrackColorProperty); set => SetValue(TrackColorProperty, value); }
        public Color FillColor { get => (Color)GetValue(FillColorProperty); set => SetValue(FillColorProperty, value); }
        public float Thickness { get => (float)GetValue(ThicknessProperty); set => SetValue(ThicknessProperty, value); }

        public ProgressRing()
        {
            Drawable = this;
        }

        public void Draw(ICanvas canvas, RectF dirtyRect)
        {
            float size = Math.Min(dirtyRect.Width, dirtyRect.Height);
            float radius = size / 2 - Thickness / 2;
            float cx = dirtyRect.Center.X;
            float cy = dirtyRect.Center.Y;

            // Disc and track
            canvas.FillColor = FillColor;
            canvas.FillCircle(cx, cy, radius);
            canvas.StrokeSize = Thickness;
            canvas.StrokeColor = TrackColor;
            canvas.DrawCircle(cx, cy, radius);

            double progress = Math.Clamp(Progress, 0, 1);
            if (progress <= 0)
                return;

            canvas.StrokeColor = ProgressColor;
            canvas.StrokeLineCap = LineCap.Round;
            if (progress >= 1)
            {
                canvas.DrawCircle(cx, cy, radius);
                return;
            }

            // Angles in degrees, counter-clockwise from 3 o'clock: start at the top (90)
            // and go clockwise.
            float end = 90 - (float)(360 * progress);
            canvas.DrawArc(cx - radius, cy - radius, radius * 2, radius * 2, 90, end, clockwise: true, closed: false);
        }
    }
}
