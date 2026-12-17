using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MuscuTrack.Models;
using MuscuTrack.Services;

namespace MuscuTrack.ViewModels
{
    // IQueryAttributable: Shell calls ApplyQueryAttributes with the parameters
    // of the navigation ("exercise?id=42" -> query["id"] = "42").
    public partial class ExerciseDetailViewModel : ObservableObject, IQueryAttributable
    {
        private readonly DataService _dataService;
        private static readonly CultureInfo French = new("fr-FR");

        public ExerciseDetailViewModel(DataService dataService)
        {
            _dataService = dataService;
        }

        [ObservableProperty] public partial string Name { get; set; } = "";
        [ObservableProperty] public partial ImageSource? StartImage { get; set; }
        [ObservableProperty] public partial ImageSource? EndImage { get; set; }
        [ObservableProperty] public partial bool HasTwoImages { get; set; }
        [ObservableProperty] public partial bool HasSingleImage { get; set; }
        [ObservableProperty] public partial bool HasInstructions { get; set; }
        [ObservableProperty] public partial IReadOnlyList<MuscleChip> Muscles { get; set; } = [];
        [ObservableProperty] public partial string EquipmentLabel { get; set; } = "";
        [ObservableProperty] public partial string MeasureLabel { get; set; } = "";
        [ObservableProperty] public partial bool HasRecord { get; set; }
        [ObservableProperty] public partial string RecordText { get; set; } = "";
        [ObservableProperty] public partial string RecordDate { get; set; } = "";
        [ObservableProperty] public partial IReadOnlyList<HistoryLine> History { get; set; } = [];
        [ObservableProperty] public partial bool HasHistory { get; set; }
        [ObservableProperty] public partial string Instructions { get; set; } = "";

        public async void ApplyQueryAttributes(IDictionary<string, object> query)
        {
            if (query.TryGetValue("id", out var value) && int.TryParse(value?.ToString(), out var id))
                await LoadAsync(id);
        }

        private async Task LoadAsync(int id)
        {
            var exercise = await _dataService.GetExerciseAsync(id);
            if (exercise is null)
                return;

            Name = exercise.Name;
            StartImage = ExerciseImages.GetSource(exercise.ImagePath, exercise.IsCustom);
            EndImage = ExerciseImages.GetSource(exercise.SecondImagePath, exercise.IsCustom);
            HasTwoImages = StartImage is not null && EndImage is not null;
            HasSingleImage = StartImage is not null && EndImage is null;

            Muscles = SplitKeys(exercise.Muscles).Select(m => new MuscleChip(ExerciseTranslations.TranslateMuscle(m), true))
                .Concat(SplitKeys(exercise.SecondaryMuscles).Select(m => new MuscleChip(ExerciseTranslations.TranslateMuscle(m), false)))
                .ToList();

            EquipmentLabel = ExerciseTranslations.TranslateEquipment(exercise.Equipment);
            MeasureLabel = exercise.MeasureType == MeasureType.Duration ? "Durée" : "Reps + poids";
            Instructions = exercise.Instructions ?? "";
            HasInstructions = Instructions.Length > 0;

            var sessions = await _dataService.GetExerciseHistoryAsync(id);

            // Record: heaviest set (ties: the most recent one)
            var best = sessions
                .SelectMany(s => s.Sets.Where(x => x.Weight is not null).Select(x => (s.Date, Set: x)))
                .OrderByDescending(x => x.Set.Weight).ThenByDescending(x => x.Date)
                .FirstOrDefault();
            HasRecord = best.Set is not null;
            if (best.Set is not null)
            {
                RecordText = $"{best.Set.Weight:0.#} kg × {best.Set.Reps}";
                RecordDate = "le " + best.Date.ToString("d MMMM", French);
            }

            History = sessions.Take(3).Select(s => new HistoryLine(
                Capitalize(s.Date.ToString("ddd d MMM", French)), // "Mar. 15 déc."
                Summarize(s.Sets))).ToList();
            HasHistory = History.Count > 0;
        }

        // "4 × 8 · 70 kg", "4 × 10 · 60 à 62,5 kg", "3 × 60 s"
        private static string Summarize(List<ExerciseSet> sets)
        {
            var first = sets[0];
            if (first.DurationSeconds is int seconds)
                return $"{sets.Count} × {seconds} s";

            var text = $"{sets.Count} × {first.Reps}";
            var weights = sets.Where(s => s.Weight is not null).Select(s => s.Weight!.Value).ToList();
            if (weights.Count == 0)
                return text;

            double min = weights.Min(), max = weights.Max();
            return min == max ? $"{text} · {max:0.#} kg" : $"{text} · {min:0.#} à {max:0.#} kg";
        }

        private static string Capitalize(string text) =>
            text.Length == 0 ? text : char.ToUpper(text[0], French) + text[1..];

        private static IEnumerable<string> SplitKeys(string? keys) =>
            (keys ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries);

        [RelayCommand]
        private Task GoBackAsync() => Shell.Current.GoToAsync("..");
    }
}
