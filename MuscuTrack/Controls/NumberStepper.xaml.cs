using MuscuTrack.Services;

namespace MuscuTrack.Controls
{
    public partial class NumberStepper : ContentView
    {
        // BindableProperty = DependencyProperty of WPF: a static field that declares
        // the property (name, type, owner, default value), plus a CLR wrapper.
        public static readonly BindableProperty TitleProperty =
            BindableProperty.Create(nameof(Title), typeof(string), typeof(NumberStepper), "");

        // TwoWay by default: the + and - buttons write back into the ViewModel.
        public static readonly BindableProperty ValueProperty =
            BindableProperty.Create(nameof(Value), typeof(double), typeof(NumberStepper), 0.0,
                BindingMode.TwoWay, propertyChanged: OnDisplayChanged);

        public static readonly BindableProperty StepProperty =
            BindableProperty.Create(nameof(Step), typeof(double), typeof(NumberStepper), 1.0);

        public static readonly BindableProperty MinimumProperty =
            BindableProperty.Create(nameof(Minimum), typeof(double), typeof(NumberStepper), 0.0);

        public static readonly BindableProperty MaximumProperty =
            BindableProperty.Create(nameof(Maximum), typeof(double), typeof(NumberStepper), 999.0);

        // Text after the number: " kg"
        public static readonly BindableProperty SuffixProperty =
            BindableProperty.Create(nameof(Suffix), typeof(string), typeof(NumberStepper), "",
                propertyChanged: OnDisplayChanged);

        // Value in seconds, shown "45 s" or "1:30"
        public static readonly BindableProperty IsDurationProperty =
            BindableProperty.Create(nameof(IsDuration), typeof(bool), typeof(NumberStepper), false,
                propertyChanged: OnDisplayChanged);

        public string Title { get => (string)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
        public double Value { get => (double)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
        public double Step { get => (double)GetValue(StepProperty); set => SetValue(StepProperty, value); }
        public double Minimum { get => (double)GetValue(MinimumProperty); set => SetValue(MinimumProperty, value); }
        public double Maximum { get => (double)GetValue(MaximumProperty); set => SetValue(MaximumProperty, value); }
        public string Suffix { get => (string)GetValue(SuffixProperty); set => SetValue(SuffixProperty, value); }
        public bool IsDuration { get => (bool)GetValue(IsDurationProperty); set => SetValue(IsDurationProperty, value); }

        public string DisplayText => IsDuration
            ? TargetFormatter.Duration((int)Value)
            : $"{Value:0.#}{Suffix}";

        public NumberStepper()
        {
            InitializeComponent();
            // Only the inside of the control binds to itself: the control's own
            // BindingContext stays the page's ViewModel, so Value="{Binding Sets}" works.
            Root.BindingContext = this;
        }

        private static void OnDisplayChanged(BindableObject bindable, object oldValue, object newValue) =>
            ((NumberStepper)bindable).OnPropertyChanged(nameof(DisplayText));

        private void OnMinusTapped(object? sender, TappedEventArgs e) =>
            Value = Math.Max(Minimum, Value - Step);

        private void OnPlusTapped(object? sender, TappedEventArgs e) =>
            Value = Math.Min(Maximum, Value + Step);
    }
}
