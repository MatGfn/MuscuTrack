using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MuscuTrack.Controls;
using MuscuTrack.Models;
using MuscuTrack.Services;

namespace MuscuTrack.ViewModels
{
    // "Historique": max load curve of one exercise over a period, and the recent workouts.
    public partial class HistoryViewModel : ObservableObject
    {
        private static readonly CultureInfo French = new("fr-FR");
        private readonly DataService _dataService;

        public HistoryViewModel(DataService dataService)
        {
            _dataService = dataService;
        }

        [ObservableProperty] public partial IReadOnlyList<ExerciseOption> Exercises { get; set; } = [];
        // Picker bound by index: works whatever the order in which ItemsSource and selection arrive
        [ObservableProperty] public partial int SelectedIndex { get; set; } = -1;

        private ExerciseOption? SelectedExercise =>
            SelectedIndex >= 0 && SelectedIndex < Exercises.Count ? Exercises[SelectedIndex] : null;

        // Period in months: 1, 3 or 12
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(Is1M), nameof(Is3M), nameof(Is1Y))]
        public partial int PeriodMonths { get; set; } = 3;

        public bool Is1M => PeriodMonths == 1;
        public bool Is3M => PeriodMonths == 3;
        public bool Is1Y => PeriodMonths == 12;

        [ObservableProperty] public partial IReadOnlyList<ChartPoint> Points { get; set; } = [];
        [ObservableProperty] public partial IReadOnlyList<string> AxisLabels { get; set; } = [];
        [ObservableProperty] public partial string MaxText { get; set; } = "";
        [ObservableProperty] public partial string GainText { get; set; } = "";
        [ObservableProperty] public partial bool HasPoints { get; set; }
        [ObservableProperty] public partial bool HasNoPoints { get; set; }

        [ObservableProperty] public partial IReadOnlyList<WorkoutHistoryItem> Workouts { get; set; } = [];
        [ObservableProperty] public partial WorkoutHistoryItem? SelectedWorkout { get; set; }

        public async Task LoadAsync()
        {
            var workouts = await _dataService.GetAllWorkoutsAsync();
            var sets = await _dataService.GetAllSetsAsync();
            var names = (await _dataService.GetExercisesAsync()).ToDictionary(e => e.Id, e => e.Name);

            // Exercises with a load, the most often done first
            var options = sets.Where(s => s.Weight is > 0)
                .GroupBy(s => s.ExerciseId)
                .OrderByDescending(g => g.Select(s => s.WorkoutId).Distinct().Count())
                .Select(g => new ExerciseOption(g.Key, names.GetValueOrDefault(g.Key, "?")))
                .ToList();
            int? previousId = SelectedExercise?.Id;
            int index = options.FindIndex(o => o.Id == previousId);
            if (index < 0)
                index = options.Count > 0 ? 0 : -1;

            // The Picker resets its selection to -1 when ItemsSource changes, after our code:
            // choose the exercise on the next turn of the UI thread.
            SelectedIndex = -1;
            Exercises = options;
            Application.Current!.Dispatcher.Dispatch(() => SelectedIndex = index);

            Workouts = BuildWorkouts(workouts, sets);
            await LoadChartAsync();
        }

        partial void OnSelectedIndexChanged(int value) => _ = LoadChartAsync();
        partial void OnPeriodMonthsChanged(int value) => _ = LoadChartAsync();

        [RelayCommand]
        private void SetPeriod(string months) => PeriodMonths = int.Parse(months);

        // One point per workout: the heaviest set of the exercise that day
        private async Task LoadChartAsync()
        {
            if (SelectedExercise is null)
            {
                Points = [];
                HasPoints = false;
                HasNoPoints = true;
                return;
            }

            var end = DateTime.Today.AddDays(1);
            var start = DateTime.Today.AddMonths(-PeriodMonths);
            var history = await _dataService.GetExerciseHistoryAsync(SelectedExercise.Id);
            var best = history
                .Where(h => h.Date >= start && h.Date < end)
                .Select(h => (h.Date, Max: h.Sets.Max(s => s.Weight) ?? 0))
                .Where(x => x.Max > 0)
                .OrderBy(x => x.Date)
                .ToList();

            double span = (end - start).TotalDays;
            Points = best.Select(x => new ChartPoint((x.Date - start).TotalDays / span, x.Max)).ToList();
            HasPoints = best.Count > 0;
            HasNoPoints = !HasPoints;

            MaxText = HasPoints ? TargetFormatter.Weight(best.Max(x => x.Max)) : "";
            double gain = HasPoints ? best[^1].Max - best[0].Max : 0;
            string period = PeriodMonths == 12 ? "1 an" : $"{PeriodMonths} mois";
            GainText = gain > 0 ? $"+{TargetFormatter.Weight(gain)} en {period}"
                : gain < 0 ? $"{TargetFormatter.Weight(gain)} en {period}"
                : $"stable sur {period}";

            // 4 evenly spaced dates under the chart
            string format = PeriodMonths == 1 ? "d MMM" : "MMM";
            AxisLabels = Enumerable.Range(0, 4)
                .Select(i => start.AddDays(span * (i + 0.5) / 4).ToString(format, French))
                .ToList();
        }

        private static List<WorkoutHistoryItem> BuildWorkouts(List<Workout> workouts, List<ExerciseSet> sets)
        {
            // Workouts where a record was beaten (same rule as the home page)
            var dates = workouts.ToDictionary(w => w.Id, w => w.Date);
            var best = new Dictionary<int, double>();
            var withRecord = new HashSet<int>();
            foreach (var set in sets.Where(s => s.Weight is > 0 && dates.ContainsKey(s.WorkoutId))
                         .OrderBy(s => dates[s.WorkoutId]).ThenBy(s => s.Id))
            {
                if (best.TryGetValue(set.ExerciseId, out var previous) && set.Weight > previous)
                    withRecord.Add(set.WorkoutId);
                if (!best.ContainsKey(set.ExerciseId) || set.Weight > previous)
                    best[set.ExerciseId] = set.Weight!.Value;
            }

            var bySet = sets.GroupBy(s => s.WorkoutId).ToDictionary(g => g.Key, g => g.ToList());
            return workouts
                .OrderByDescending(w => w.Date)
                .Take(30)
                .Select(w =>
                {
                    var parts = new List<string>();
                    if (w.DurationSeconds > 0)
                        parts.Add($"{Math.Max(1, (int)Math.Round(w.DurationSeconds / 60.0))} min");
                    double volume = bySet.GetValueOrDefault(w.Id, []).Sum(s => (s.Reps ?? 0) * (s.Weight ?? 0));
                    if (volume > 0)
                        parts.Add($"{volume.ToString("N0", French)} kg");
                    if (w.Calories is int kcal)
                        parts.Add($"≈ {kcal} kcal");
                    string shortDay = w.Date.ToString("ddd", French).TrimEnd('.').ToUpperInvariant();
                    return new WorkoutHistoryItem(w.Id, shortDay, w.Date.Day, w.Name, string.Join(" · ", parts), withRecord.Contains(w.Id));
                })
                .ToList();
        }

        // Tap a workout: its summary (lesson 24), with a simple "Retour"
        async partial void OnSelectedWorkoutChanged(WorkoutHistoryItem? value)
        {
            if (value is null)
                return;
            SelectedWorkout = null;
            await Shell.Current.GoToAsync($"summary?id={value.Id}&from=history");
        }
    }
}
