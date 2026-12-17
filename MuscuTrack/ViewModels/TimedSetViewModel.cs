using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MuscuTrack.Models;
using MuscuTrack.Services;

namespace MuscuTrack.ViewModels
{
    public enum ChronoState { Ready, Running, Paused }

    // Timed exercise (plank...): a chrono per set, ring = elapsed / target. Route "timedset".
    public partial class TimedSetViewModel : SessionPageViewModel
    {
        private readonly DataService _dataService;
        private SessionBlock? _block;

        // Own fast timer (100 ms) for a smooth ring; the session timer ticks every second only.
        private IDispatcherTimer? _chrono;
        private DateTime _runningSince;
        private TimeSpan _accumulated;   // time of the previous running periods (pauses)
        private bool _targetReached;

        public TimedSetViewModel(WorkoutSession session, DataService dataService) : base(session)
        {
            _dataService = dataService;
        }

        [ObservableProperty] public partial string ExerciseName { get; set; } = "";
        [ObservableProperty] public partial string CounterText { get; set; } = "";   // "Exercice 4 sur 5"
        [ObservableProperty] public partial int SetNumber { get; set; }
        [ObservableProperty] public partial int TotalSets { get; set; }
        [ObservableProperty] public partial int TargetSeconds { get; set; }
        [ObservableProperty] public partial string ElapsedText { get; set; } = "0:00";
        [ObservableProperty] public partial double Progress { get; set; }
        [ObservableProperty] public partial IReadOnlyList<SetTile> Tiles { get; set; } = [];
        [ObservableProperty] public partial string RecordText { get; set; } = "";
        [ObservableProperty] public partial bool HasRecord { get; set; }

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(PrimaryText), nameof(PauseText), nameof(CanPause))]
        public partial ChronoState State { get; set; }

        public string PrimaryText => State == ChronoState.Ready ? "Démarrer" : "Terminer la série";
        public string PauseText => State == ChronoState.Paused ? "Reprendre" : "Pause";
        public bool CanPause => State != ChronoState.Ready;
        public string TargetText => $"sur {TargetFormatter.Duration(TargetSeconds)}";

        private TimeSpan Elapsed => _accumulated + (State == ChronoState.Running ? DateTime.Now - _runningSince : TimeSpan.Zero);

        public async Task LoadAsync()
        {
            _block = Session.CurrentBlock;
            if (_block is null || _block.IsCircuit || _block.Exercises[0].Exercise.MeasureType != MeasureType.Duration)
            {
                await Shell.Current.GoToAsync("..");
                return;
            }

            var (target, exercise) = _block.Exercises[0];
            ExerciseName = exercise.Name;
            TotalSets = target.TargetSets;
            TargetSeconds = target.TargetDurationSeconds ?? 30;
            OnPropertyChanged(nameof(TargetText));
            CounterText = $"Exercice {Session.Blocks.IndexOf(_block) + 1} sur {Session.Blocks.Count}";
            Reset();

            // Record: longest set ever held (before today)
            var history = await _dataService.GetExerciseHistoryAsync(exercise.Id);
            var best = history
                .Where(s => Session.Workout is null || s.Date != Session.Workout.Date)
                .SelectMany(s => s.Sets.Select(set => (s.Date, Seconds: set.DurationSeconds ?? 0)))
                .OrderByDescending(x => x.Seconds)
                .FirstOrDefault();
            HasRecord = best.Seconds > 0;
            RecordText = HasRecord ? $"{best.Seconds} s, le {best.Date.ToString("d MMMM", new CultureInfo("fr-FR"))}" : "";
        }

        private void Reset()
        {
            State = ChronoState.Ready;
            _accumulated = TimeSpan.Zero;
            _targetReached = false;
            UpdateDisplay();
            BuildTiles();
        }

        private void BuildTiles()
        {
            var done = Session.SetsOf(_block!);
            SetNumber = Math.Min(done.Count + 1, TotalSets);
            Tiles = Enumerable.Range(1, TotalSets).Select(n =>
                n <= done.Count ? new SetTile($"SÉRIE {n}", $"{done[n - 1].DurationSeconds ?? 0} s", false, false)
                : n == done.Count + 1 ? new SetTile($"SÉRIE {n}", State == ChronoState.Ready ? "à faire" : "en cours", true, false)
                : new SetTile($"SÉRIE {n}", "—", false, true)).ToList();
        }

        private void UpdateDisplay()
        {
            var elapsed = Elapsed;
            ElapsedText = $"{(int)elapsed.TotalMinutes}:{elapsed.Seconds:00}";
            Progress = TargetSeconds == 0 ? 0 : elapsed.TotalSeconds / TargetSeconds;

            // Target reached: one vibration, the chrono keeps going (you can hold longer)
            if (!_targetReached && elapsed.TotalSeconds >= TargetSeconds && State == ChronoState.Running)
            {
                _targetReached = true;
                WorkoutSession.Vibrate();
            }
        }

        private void StartChrono()
        {
            if (_chrono is null)
            {
                _chrono = Application.Current!.Dispatcher.CreateTimer();
                _chrono.Interval = TimeSpan.FromMilliseconds(100);
                _chrono.Tick += (_, _) => UpdateDisplay();
            }
            _runningSince = DateTime.Now;
            State = ChronoState.Running;
            _chrono.Start();
        }

        // "Démarrer", then "Terminer la série"
        [RelayCommand]
        private async Task PrimaryAsync()
        {
            if (_block is null)
                return;

            if (State == ChronoState.Ready)
            {
                Session.SkipRest(); // starting a set ends the rest
                StartChrono();
                BuildTiles();
                return;
            }

            int seconds = (int)Math.Round(Elapsed.TotalSeconds);
            _chrono?.Stop();
            await Session.AddSetAsync(new ExerciseSet
            {
                ExerciseId = _block.Exercises[0].Exercise.Id,
                SetNumber = Session.DoneSets(_block) + 1,
                DurationSeconds = seconds
            });
            Session.StartRest(_block.Exercises[0].Target.RestBetweenSetsSeconds);

            if (Session.IsDone(_block))
                await Shell.Current.GoToAsync("..");
            else
                Reset();
        }

        [RelayCommand]
        private void TogglePause()
        {
            if (State == ChronoState.Running)
            {
                _accumulated += DateTime.Now - _runningSince;
                _chrono?.Stop();
                State = ChronoState.Paused;
            }
            else if (State == ChronoState.Paused)
            {
                StartChrono();
            }
        }

        // Leaving the page stops the fast timer (the set in progress is lost)
        public override void Detach()
        {
            base.Detach();
            _chrono?.Stop();
        }
    }
}
