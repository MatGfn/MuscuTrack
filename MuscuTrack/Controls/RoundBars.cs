namespace MuscuTrack.Controls
{
    // One bar per round of a circuit: full = round done, partly filled = round in progress.
    // Same idea as ProgressRing: a GraphicsView that draws itself.
    public class RoundBars : GraphicsView, IDrawable
    {
        public static readonly BindableProperty RoundsProperty =
            BindableProperty.Create(nameof(Rounds), typeof(int), typeof(RoundBars), 1,
                propertyChanged: (b, _, _) => ((RoundBars)b).Invalidate());

        // Rounds done, with a fraction: 2.25 = two rounds done and a quarter of the third
        public static readonly BindableProperty ValueProperty =
            BindableProperty.Create(nameof(Value), typeof(double), typeof(RoundBars), 0.0,
                propertyChanged: (b, _, _) => ((RoundBars)b).Invalidate());

        public static readonly BindableProperty ProgressColorProperty =
            BindableProperty.Create(nameof(ProgressColor), typeof(Color), typeof(RoundBars), Colors.White,
                propertyChanged: (b, _, _) => ((RoundBars)b).Invalidate());

        public static readonly BindableProperty TrackColorProperty =
            BindableProperty.Create(nameof(TrackColor), typeof(Color), typeof(RoundBars), Colors.Gray,
                propertyChanged: (b, _, _) => ((RoundBars)b).Invalidate());

        public int Rounds { get => (int)GetValue(RoundsProperty); set => SetValue(RoundsProperty, value); }
        public double Value { get => (double)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
        public Color ProgressColor { get => (Color)GetValue(ProgressColorProperty); set => SetValue(ProgressColorProperty, value); }
        public Color TrackColor { get => (Color)GetValue(TrackColorProperty); set => SetValue(TrackColorProperty, value); }

        public RoundBars()
        {
            Drawable = this;
            HeightRequest = 8;
        }

        public void Draw(ICanvas canvas, RectF dirtyRect)
        {
            int rounds = Math.Max(1, Rounds);
            const float gap = 6;
            float height = dirtyRect.Height;
            float width = (dirtyRect.Width - gap * (rounds - 1)) / rounds;
            float radius = height / 2;

            for (int i = 0; i < rounds; i++)
            {
                float x = i * (width + gap);
                canvas.FillColor = TrackColor;
                canvas.FillRoundedRectangle(x, 0, width, height, radius);

                double fill = Math.Clamp(Value - i, 0, 1);
                if (fill > 0)
                {
                    canvas.FillColor = ProgressColor;
                    canvas.FillRoundedRectangle(x, 0, Math.Max(height, width * (float)fill), height, radius);
                }
            }
        }
    }
}
