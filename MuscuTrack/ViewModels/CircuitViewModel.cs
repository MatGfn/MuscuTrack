using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MuscuTrack.Models;
using MuscuTrack.Services;

namespace MuscuTrack.ViewModels
{
    // Circuit in progress (route "circuit"): a small state machine, see CircuitPhase.
    // The position (round, exercise) is computed from the sets already saved,
    // so the circuit resumes where it stopped, even after a restart.
    public partial class CircuitViewModel : SessionPageViewModel
    {
        private SessionBlock? _block;
        private DateTime? _holdEndsAt;   // countdown of a timed exercise, null = not started
        private bool _busy;

        public CircuitViewModel(WorkoutSession session) : base(session)
        {
        }

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsRestPhase), nameof(IsSkipVisible))]
        public partial CircuitPhase Phase { get; set; }

        public bool IsRestPhase => Phase is CircuitPhase.Rest or CircuitPhase.RoundRest;
        public bool IsSkipVisible => Phase == CircuitPhase.Exercise;

        [ObservableProperty] public partial string CircuitName { get; set; } = "";
        [ObservableProperty] public partial int Round { get; set; }
        [ObservableProperty] public partial int Rounds { get; set; }
        [ObservableProperty] public partial double RoundsValue { get; set; }   // 2.25 = 2 rounds and a quarter
        [ObservableProperty] public partial string ElapsedText { get; set; } = "";

        // The big card
        [ObservableProperty] public partial string CardOverline { get; set; } = "";
        [ObservableProperty] public partial string CardTitle { get; set; } = "";
        [ObservableProperty] public partial string BigValue { get; set; } = "";
        [ObservableProperty] public partial string UnitText { get; set; } = "";

        [ObservableProperty] public partial IReadOnlyList<CircuitStepItem> Steps { get; set; } = [];
        [ObservableProperty] public partial string RestBetweenExercisesText { get; set; } = "";
        [ObservableProperty] public partial string RestBetweenRoundsText { get; set; } = "";
        [ObservableProperty] public partial string PrimaryText { get; set; } = "";

        private int DoneCount => Session.SetsOf(_block!).Count;
        private int Index => DoneCount % _block!.Exercises.Count;          // current exercise
        private SessionExercise Current => _block!.Exercises[Index];
        private bool IsDuration(SessionExercise e) => e.Exercise.MeasureType == MeasureType.Duration;

        public async Task LoadAsync()
        {
            _block = Session.CurrentBlock;
            if (_block is null || !_block.IsCircuit)
            {
                await Shell.Current.GoToAsync("..");
                return;
            }

            CircuitName = (_block.Block.Name ?? "Circuit").ToUpperInvariant();
            Rounds = _block.Block.Rounds;
            RestBetweenExercisesText = $"Repos entre exercices : {TargetFormatter.Duration(_block.Block.RestBetweenExercisesSeconds)}";
            RestBetweenRoundsText = $"entre tours : {TargetFormatter.Duration(_block.Block.RestBetweenRoundsSeconds)}";

            // Coming back to the page during a rest: stay in the rest
            Phase = !Session.IsResting ? CircuitPhase.Exercise
                : Index == 0 && DoneCount > 0 ? CircuitPhase.RoundRest
                : CircuitPhase.Rest;
            _holdEndsAt = null;
            Refresh();
        }

        // Everything the screen shows, from the phase and the sets done
        private void Refresh()
        {
            if (_block is null || Phase == CircuitPhase.Finished)
                return;

            int n = _block.Exercises.Count;
            int done = DoneCount;
            Round = Math.Min(done / n + 1, Rounds);
            RoundsValue = (double)done / n;
            var elapsed = Session.Elapsed;
            ElapsedText = $"{(int)elapsed.TotalMinutes}:{elapsed.Seconds:00}";

            int index = Index;
            Steps = _block.Exercises.Select((e, i) => new CircuitStepItem(e.Exercise.Name, ShortTarget(e), i < index, i == index)).ToList();

            var current = Current;
            switch (Phase)
            {
                case CircuitPhase.Exercise:
                    CardOverline = $"EXERCICE {index + 1} SUR {n}";
                    CardTitle = current.Exercise.Name;
                    if (IsDuration(current))
                    {
                        int target = current.Target.TargetDurationSeconds ?? 30;
                        BigValue = _holdEndsAt is null ? $"{target}" : $"{HoldRemaining()}";
                        UnitText = _holdEndsAt is null ? "secondes" : "secondes restantes";
                        PrimaryText = _holdEndsAt is null ? "Démarrer" : "Fait · suivant";
                    }
                    else
                    {
                        BigValue = $"{current.Target.TargetReps ?? 0}";
                        UnitText = current.Target.TargetWeight is > 0
                            ? $"répétitions · {TargetFormatter.Weight(current.Target.TargetWeight.Value)}"
                            : "répétitions · poids du corps";
                        PrimaryText = "Fait · suivant";
                    }
                    break;

                case CircuitPhase.Rest:
                case CircuitPhase.RoundRest:
                    int s = Session.RestRemainingSeconds;
                    CardOverline = Phase == CircuitPhase.RoundRest ? $"FIN DU TOUR {Round - 1}" : "REPOS";
                    CardTitle = Phase == CircuitPhase.RoundRest
                        ? $"Ensuite : tour {Round}, {current.Exercise.Name}"
                        : $"Ensuite : {current.Exercise.Name}";
                    BigValue = $"{s / 60}:{s % 60:00}";
                    UnitText = "souffle un peu";
                    PrimaryText = "Passer le repos";
                    break;
            }
        }

        private int HoldRemaining() => _holdEndsAt is null
            ? 0
            : Math.Max(0, (int)Math.Ceiling((_holdEndsAt.Value - DateTime.Now).TotalSeconds));

        // "15", "12 · 14 kg", "30 s"
        private string ShortTarget(SessionExercise e) => IsDuration(e)
            ? TargetFormatter.Duration(e.Target.TargetDurationSeconds ?? 0)
            : e.Target.TargetWeight is > 0
                ? $"{e.Target.TargetReps} · {TargetFormatter.Weight(e.Target.TargetWeight.Value)}"
                : $"{e.Target.TargetReps}";

        // Every second (session timer): rest over, countdown of a timed exercise
        protected override void OnTick()
        {
            if (IsRestPhase && !Session.IsResting)
                Phase = CircuitPhase.Exercise;   // transition: rest over -> next exercise

            if (Phase == CircuitPhase.Exercise && _holdEndsAt is not null && HoldRemaining() == 0)
            {
                WorkoutSession.Vibrate();
                _ = CompleteAsync(skipped: false);   // time is up: the exercise is done
                return;
            }
            Refresh();
        }

        [RelayCommand]
        private async Task PrimaryAsync()
        {
            switch (Phase)
            {
                case CircuitPhase.Exercise when IsDuration(Current) && _holdEndsAt is null:
                    _holdEndsAt = DateTime.Now.AddSeconds(Current.Target.TargetDurationSeconds ?? 30);
                    Refresh();
                    break;
                case CircuitPhase.Exercise:
                    await CompleteAsync(skipped: false);
                    break;
                default:
                    Session.SkipRest();              // transition: rest skipped -> next exercise
                    Phase = CircuitPhase.Exercise;
                    Refresh();
                    break;
            }
        }

        // "Passer": the exercise is saved with 0, so the circuit moves on (and resumes right)
        [RelayCommand]
        private Task SkipAsync() => CompleteAsync(skipped: true);

        private async Task CompleteAsync(bool skipped)
        {
            if (_block is null || _busy || Phase != CircuitPhase.Exercise)
                return;
            _busy = true;
            try
            {
                var (target, exercise) = Current;
                int? held = null;
                if (IsDuration(Current))
                {
                    int goal = target.TargetDurationSeconds ?? 30;
                    held = skipped || _holdEndsAt is null ? 0 : goal - HoldRemaining();
                }
                _holdEndsAt = null;

                await Session.AddSetAsync(new ExerciseSet
                {
                    ExerciseId = exercise.Id,
                    Round = Round,
                    SetNumber = Round,
                    Reps = IsDuration(Current) ? null : skipped ? 0 : target.TargetReps,
                    Weight = skipped ? null : target.TargetWeight,
                    DurationSeconds = held
                });

                // Transitions out of Exercise
                if (Session.IsDone(_block))
                {
                    Phase = CircuitPhase.Finished;
                    await Shell.Current.GoToAsync("..");
                    return;
                }

                bool endOfRound = Index == 0;
                int rest = endOfRound ? _block.Block.RestBetweenRoundsSeconds : _block.Block.RestBetweenExercisesSeconds;
                if (rest > 0)
                {
                    Session.StartRest(rest);
                    Phase = endOfRound ? CircuitPhase.RoundRest : CircuitPhase.Rest;
                }
                Refresh();
            }
            finally
            {
                _busy = false;
            }
        }
    }
}
