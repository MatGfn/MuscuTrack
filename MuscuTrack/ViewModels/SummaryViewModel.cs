using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MuscuTrack.Models;
using MuscuTrack.Services;

namespace MuscuTrack.ViewModels
{
    // "Séance terminée !" (route "summary?id=12"): everything is read back from the database.
    public partial class SummaryViewModel : ObservableObject, IQueryAttributable
    {
        private readonly DataService _dataService;
        private bool _loaded;

        public SummaryViewModel(DataService dataService)
        {
            _dataService = dataService;
        }

        [ObservableProperty] public partial string Subtitle { get; set; } = "";
        [ObservableProperty] public partial string DurationText { get; set; } = "";
        [ObservableProperty] public partial string VolumeText { get; set; } = "";
        [ObservableProperty] public partial string CaloriesText { get; set; } = "";
        [ObservableProperty] public partial string MethodText { get; set; } = "";
        [ObservableProperty] public partial int RecordCount { get; set; }
        [ObservableProperty] public partial bool HasRecord { get; set; }
        [ObservableProperty] public partial string RecordExercise { get; set; } = "";
        [ObservableProperty] public partial string RecordValue { get; set; } = "";
        [ObservableProperty] public partial IReadOnlyList<SummaryLine> Lines { get; set; } = [];

        // Opened from the history: plain title and "Retour" instead of "Retour à l'accueil"
        [ObservableProperty] public partial bool FromHistory { get; set; }
        public string TitleText => FromHistory ? "Séance" : "Séance terminée !";
        public string ButtonText => FromHistory ? "Retour" : "Retour à l'accueil";

        public async void ApplyQueryAttributes(IDictionary<string, object> query)
        {
            if (_loaded || !query.TryGetValue("id", out var value) || !int.TryParse(value?.ToString(), out int id))
                return;
            _loaded = true;
            FromHistory = query.TryGetValue("from", out var from) && from?.ToString() == "history";
            OnPropertyChanged(nameof(TitleText));
            OnPropertyChanged(nameof(ButtonText));
            await LoadAsync(id);
        }

        private async Task LoadAsync(int id)
        {
            var workout = await _dataService.GetWorkoutAsync(id);
            if (workout is null)
                return;

            var culture = new CultureInfo("fr-FR");
            Subtitle = $"{workout.Name} · {workout.Date.ToString("dddd d MMMM", culture)}";
            DurationText = $"{Math.Max(1, (int)Math.Round(workout.DurationSeconds / 60.0))} min";
            CaloriesText = workout.Calories is null ? "—" : $"≈ {workout.Calories}";
            double? bodyWeight = await _dataService.GetLatestWeightAsync();
            MethodText = workout.Calories is null ? "Pas d'estimation des calories pour cette séance"
                : workout.CalorieMethod == CalorieMethod.HeartRate ? $"Calculé avec ta montre · pouls moyen {workout.AverageHeartRate} bpm"
                : bodyWeight is null
                ? "Estimation MET · poids par défaut 75 kg (à saisir dans le profil)"
                : $"Estimation MET · poids {bodyWeight:0.#} kg";

            var sets = await _dataService.GetSetsAsync(id);
            var exercises = (await _dataService.GetExercisesAsync()).ToDictionary(e => e.Id);
            double volume = sets.Sum(s => (s.Reps ?? 0) * (s.Weight ?? 0));
            VolumeText = $"{volume.ToString("N0", culture)} kg";

            await LoadRecordsAsync(workout, sets, exercises);
            Lines = await BuildLinesAsync(workout, sets, exercises);
        }

        // A record: the heaviest set of an exercise today beats every previous workout
        private async Task LoadRecordsAsync(Workout workout, List<ExerciseSet> sets, Dictionary<int, Exercise> exercises)
        {
            var records = new List<(string Name, ExerciseSet Set)>();
            foreach (var group in sets.Where(s => s.Weight is > 0).GroupBy(s => s.ExerciseId))
            {
                var bestToday = group.OrderByDescending(s => s.Weight).ThenByDescending(s => s.Reps).First();
                var history = await _dataService.GetExerciseHistoryAsync(group.Key);
                double bestBefore = history
                    .Where(h => h.Date < workout.Date)
                    .SelectMany(h => h.Sets)
                    .Max(s => s.Weight) ?? 0;
                if (bestBefore > 0 && bestToday.Weight > bestBefore)
                    records.Add((exercises[group.Key].Name, bestToday));
            }

            RecordCount = records.Count;
            HasRecord = records.Count > 0;
            if (HasRecord)
            {
                var (name, set) = records[0];
                RecordExercise = name;
                RecordValue = $"{TargetFormatter.Weight(set.Weight!.Value)} × {set.Reps}";
            }
        }

        // One line per standard exercise, one per circuit (sets with a Round), in the order done
        private async Task<List<SummaryLine>> BuildLinesAsync(Workout workout, List<ExerciseSet> sets, Dictionary<int, Exercise> exercises)
        {
            var lines = new List<SummaryLine>();

            foreach (var group in sets.Where(s => s.Round is null).OrderBy(s => s.Id).GroupBy(s => s.ExerciseId))
            {
                var list = group.ToList();
                var exercise = exercises[group.Key];
                string detail;
                if (exercise.MeasureType == MeasureType.Duration)
                {
                    detail = $"{list.Count} série{(list.Count > 1 ? "s" : "")} · max {list.Max(s => s.DurationSeconds ?? 0)} s";
                }
                else
                {
                    int minReps = list.Min(s => s.Reps ?? 0), maxReps = list.Max(s => s.Reps ?? 0);
                    detail = minReps == maxReps ? $"{list.Count} × {minReps}" : $"{list.Count} séries · {minReps} à {maxReps} reps";
                    var weights = list.Where(s => s.Weight is > 0).Select(s => s.Weight!.Value).ToList();
                    if (weights.Count > 0)
                        detail += weights.Min() == weights.Max()
                            ? $" · {TargetFormatter.Weight(weights.Max())}"
                            : $" · {weights.Min().ToString("0.##", new CultureInfo("fr-FR"))} à {TargetFormatter.Weight(weights.Max())}";
                }
                lines.Add(new SummaryLine(exercise.Name, detail));
            }

            var circuitSets = sets.Where(s => s.Round is not null).ToList();
            if (circuitSets.Count > 0)
            {
                // The circuit's name comes from the program (if it still exists)
                string name = "Circuit";
                if (workout.ProgramDayId is int dayId)
                {
                    var circuit = (await _dataService.GetBlocksAsync(dayId)).FirstOrDefault(b => b.BlockType == BlockType.Circuit);
                    name = circuit?.Name ?? name;
                }
                int rounds = circuitSets.Max(s => s.Round!.Value);
                int count = circuitSets.Select(s => s.ExerciseId).Distinct().Count();
                lines.Add(new SummaryLine(name, $"{rounds} tour{(rounds > 1 ? "s" : "")} · {count} exercice{(count > 1 ? "s" : "")}"));
            }
            return lines;
        }

        // Back to the home tab: "//" = absolute route, the navigation stack is reset
        [RelayCommand]
        private Task GoHomeAsync() => Shell.Current.GoToAsync(FromHistory ? ".." : "//home");
    }
}
