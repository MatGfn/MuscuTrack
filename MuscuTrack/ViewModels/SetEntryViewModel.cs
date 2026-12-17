using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MuscuTrack.Models;
using MuscuTrack.Services;

namespace MuscuTrack.ViewModels
{
    // Entry of the sets of the current standard block (reps + weight). Route "logset".
    public partial class SetEntryViewModel : ObservableObject
    {
        private readonly WorkoutSession _session;
        private readonly DataService _dataService;
        private SessionBlock? _block;

        public SetEntryViewModel(WorkoutSession session, DataService dataService)
        {
            _session = session;
            _dataService = dataService;
        }

        [ObservableProperty] public partial string ExerciseName { get; set; } = "";
        [ObservableProperty] public partial int SetNumber { get; set; }
        [ObservableProperty] public partial int TotalSets { get; set; }
        [ObservableProperty] public partial string LastTimeText { get; set; } = "";
        [ObservableProperty] public partial bool HasWeight { get; set; } = true; // false: bodyweight exercise
        [ObservableProperty] public partial double Weight { get; set; }
        [ObservableProperty] public partial double Reps { get; set; }
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(HasDoneSets))]
        public partial IReadOnlyList<SetLine> DoneSets { get; set; } = [];

        public bool HasDoneSets => DoneSets.Count > 0;

        public async Task LoadAsync()
        {
            _block = _session.CurrentBlock;
            if (_block is null || _block.IsCircuit)
            {
                await Shell.Current.GoToAsync("..");
                return;
            }

            var (target, exercise) = _block.Exercises[0];
            ExerciseName = exercise.Name;
            TotalSets = target.TargetSets;
            HasWeight = exercise.Equipment != "body only" || target.TargetWeight is > 0;

            // Start from the target, or from the last set done today (same load as before)
            var done = _session.SetsOf(_block);
            var last = done.LastOrDefault();
            Weight = last?.Weight ?? target.TargetWeight ?? 0;
            Reps = last?.Reps ?? target.TargetReps ?? 10;
            Refresh(done);

            // "dernière fois 10 × 57,5 kg": best set of the previous workout with this exercise
            var previous = (await _dataService.GetExerciseHistoryAsync(exercise.Id))
                .FirstOrDefault(s => _session.Workout is null || s.Date != _session.Workout.Date);
            var best = previous?.Sets.OrderByDescending(s => s.Weight ?? 0).ThenByDescending(s => s.Reps ?? 0).FirstOrDefault();
            LastTimeText = best is null ? "" : $" · dernière fois {Describe(best.Reps ?? 0, best.Weight)}";
        }

        private void Refresh(List<ExerciseSet> done)
        {
            SetNumber = Math.Min(done.Count + 1, TotalSets);
            DoneSets = done.Select((s, i) => new SetLine($"Série {i + 1}", Describe(s.Reps ?? 0, s.Weight))).ToList();
            OnPropertyChanged(nameof(ValidateText));
        }

        public string ValidateText => $"Valider la série {SetNumber}";

        // ---------- Rest timer (owned by the session, displayed here) ----------

        [ObservableProperty] public partial string RestText { get; set; } = "";
        [ObservableProperty] public partial bool IsRestVisible { get; set; }
        [ObservableProperty] public partial bool IsRestOver { get; set; }

        public void Attach()
        {
            _session.Tick += OnSessionTick;
            UpdateRest();
        }

        // Unsubscribe: otherwise the singleton keeps this ViewModel (and its page) alive
        public void Detach() => _session.Tick -= OnSessionTick;

        private void OnSessionTick(object? sender, EventArgs e) => UpdateRest();

        private void UpdateRest()
        {
            IsRestOver = _session.RestOver;
            IsRestVisible = _session.IsResting || _session.RestOver;
            int s = _session.RestRemainingSeconds;
            RestText = _session.IsResting ? $"Repos {s / 60}:{s % 60:00}" : "Repos terminé";
        }

        // Tap on the rest pill: skip the rest
        [RelayCommand]
        private void SkipRest() => _session.SkipRest();

        private static string Describe(int reps, double? weight) =>
            weight is > 0 ? $"{reps} × {TargetFormatter.Weight(weight.Value)}" : $"{reps} reps";

        [RelayCommand] private void IncreaseWeight() => Weight += 2.5;
        [RelayCommand] private void DecreaseWeight() => Weight = Math.Max(0, Weight - 2.5);
        [RelayCommand] private void IncreaseReps() => Reps += 1;
        [RelayCommand] private void DecreaseReps() => Reps = Math.Max(1, Reps - 1);

        [RelayCommand]
        private async Task ValidateAsync()
        {
            if (_block is null)
                return;

            await _session.AddSetAsync(new ExerciseSet
            {
                ExerciseId = _block.Exercises[0].Exercise.Id,
                SetNumber = _session.DoneSets(_block) + 1,
                Reps = (int)Reps,
                Weight = HasWeight && Weight > 0 ? Weight : null
            });

            // Rest between sets (also before the next exercise when the block is finished)
            _session.StartRest(_block.Exercises[0].Target.RestBetweenSetsSeconds);

            if (_session.IsDone(_block))
                await Shell.Current.GoToAsync(".."); // block finished: back to the session
            else
                Refresh(_session.SetsOf(_block));
        }

        [RelayCommand]
        private Task OpenExerciseAsync() =>
            _block is null ? Task.CompletedTask : Shell.Current.GoToAsync($"exercise?id={_block.Exercises[0].Exercise.Id}");

        [RelayCommand]
        private Task GoBackAsync() => Shell.Current.GoToAsync("..");
    }
}
