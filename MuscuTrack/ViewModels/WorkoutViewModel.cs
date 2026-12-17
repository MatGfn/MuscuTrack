using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MuscuTrack.Models;
using MuscuTrack.Services;

namespace MuscuTrack.ViewModels
{
    // "Séance du jour" screen: list of the blocks with their state, progress, next action.
    public partial class WorkoutViewModel : ObservableObject
    {
        private readonly WorkoutSession _session;
        private readonly DataService _dataService;

        public WorkoutViewModel(WorkoutSession session, DataService dataService)
        {
            _session = session;
            _dataService = dataService;
        }

        public DateTime Today => DateTime.Today;

        [ObservableProperty] public partial string SessionName { get; set; } = "";
        // "12:34" elapsed, or "Repos 0:45" while resting
        [ObservableProperty] public partial string TimerText { get; set; } = "";

        public void Attach() => _session.Tick += OnSessionTick;
        public void Detach() => _session.Tick -= OnSessionTick;
        private void OnSessionTick(object? sender, EventArgs e) => UpdateTimer();

        private void UpdateTimer()
        {
            if (_session.IsResting)
            {
                int s = _session.RestRemainingSeconds;
                TimerText = $"Repos {s / 60}:{s % 60:00}";
                return;
            }
            var elapsed = _session.Elapsed;
            TimerText = elapsed.TotalHours >= 1 ? elapsed.ToString(@"h\:mm\:ss") : elapsed.ToString(@"mm\:ss");
        }
        [ObservableProperty] public partial string ProgressText { get; set; } = "";
        [ObservableProperty] public partial string RemainingText { get; set; } = "";
        [ObservableProperty] public partial double Progress { get; set; } // 0..1, ProgressBar
        [ObservableProperty] public partial IReadOnlyList<WorkoutBlockItem> Blocks { get; set; } = [];

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(ContinueCommand))]
        public partial string ContinueText { get; set; } = "";

        // Tap on a block: do it now (any order)
        [ObservableProperty] public partial WorkoutBlockItem? SelectedBlock { get; set; }

        async partial void OnSelectedBlockChanged(WorkoutBlockItem? value)
        {
            if (value is null)
                return;

            SelectedBlock = null;
            if (value.IsDone)
                return;

            _session.Focus(_session.Blocks[value.Number - 1]);
            await ContinueAsync();
        }

        public async Task LoadAsync()
        {
            await _session.StartAsync();

            SessionName = _session.Day?.Name ?? "Séance";
            UpdateTimer();

            var current = _session.CurrentBlock;
            Blocks = _session.Blocks.Select((block, index) => BuildItem(block, index + 1, block == current)).ToList();

            int doneBlocks = _session.Blocks.Count(_session.IsDone);
            int totalSets = _session.Blocks.Sum(_session.TotalSets);
            int doneSets = _session.Blocks.Sum(b => Math.Min(_session.DoneSets(b), _session.TotalSets(b)));
            Progress = totalSets == 0 ? 0 : (double)doneSets / totalSets;
            ProgressText = $"{doneBlocks} sur {_session.Blocks.Count} exercices";

            var (_, minutes) = await _dataService.GetSessionSummaryAsync(_session.Day!.Id);
            int remaining = (int)Math.Round(minutes * (1 - Progress));
            RemainingText = remaining > 0 ? $"environ {remaining} min restantes" : "";

            ContinueText = current is null
                ? "Terminer la séance"
                : $"{(doneSets == 0 ? "Commencer" : "Continuer")} : {Title(current)}";
        }

        private WorkoutBlockItem BuildItem(SessionBlock block, int number, bool isCurrent)
        {
            int done = _session.DoneSets(block);
            var status = _session.IsDone(block) ? BlockStatus.Done
                : isCurrent ? BlockStatus.Current
                : BlockStatus.Upcoming;

            if (block.IsCircuit)
            {
                int rounds = block.Block.Rounds;
                int currentRound = Math.Min(rounds, done / block.Exercises.Count + 1);
                return new WorkoutBlockItem
                {
                    Number = number,
                    Title = Title(block),
                    Details = string.Join(" · ", block.Exercises.Select(e => $"{e.Exercise.Name} {ShortTarget(e)}")),
                    Status = status,
                    ProgressText = $"Tour {currentRound}/{rounds}",
                    RoundsBadge = $"{rounds} TOURS",
                    IsCircuit = true
                };
            }

            var (target, exercise) = block.Exercises[0];
            bool isDuration = exercise.MeasureType == MeasureType.Duration;
            string details = isDuration
                ? $"{target.TargetSets} × {TargetFormatter.Duration(target.TargetDurationSeconds ?? 0)} · chrono"
                : target.TargetWeight is > 0
                    ? $"{target.TargetSets} × {target.TargetReps} · {TargetFormatter.Weight(target.TargetWeight.Value)}"
                    : $"{target.TargetSets} × {target.TargetReps} · poids du corps";

            return new WorkoutBlockItem
            {
                Number = number,
                Title = exercise.Name,
                Details = details,
                Status = status,
                ProgressText = $"Série {Math.Min(done + 1, target.TargetSets)}/{target.TargetSets}",
                IsDuration = isDuration
            };
        }

        private static string Title(SessionBlock block) => block.IsCircuit
            ? block.Block.Name ?? "Circuit"
            : block.Exercises[0].Exercise.Name;

        // "15", "30 s" (circuit details)
        private static string ShortTarget(SessionExercise e) =>
            e.Exercise.MeasureType == MeasureType.Duration
                ? TargetFormatter.Duration(e.Target.TargetDurationSeconds ?? 0)
                : $"{e.Target.TargetReps}";

        // Everything done: the button finishes the session
        private bool CanContinue() => _session.CurrentBlock is not null || _session.Workout is not null;

        // Opens the screen that fits the current block
        [RelayCommand(CanExecute = nameof(CanContinue))]
        private Task ContinueAsync()
        {
            var block = _session.CurrentBlock;
            if (block is null)
                return EndAsync();
            if (block.IsCircuit)
                return Shell.Current.GoToAsync("circuit");
            return Shell.Current.GoToAsync(block.Exercises[0].Exercise.MeasureType == MeasureType.Duration ? "timedset" : "logset");
        }

        [RelayCommand]
        private async Task FinishAsync()
        {
            string message = _session.Workout is null
                ? "Aucune série enregistrée : rien ne sera ajouté à l'historique."
                : "La séance sera enregistrée dans l'historique.";
            if (!await Shell.Current.DisplayAlertAsync("Terminer la séance ?", message, "Terminer", "Annuler"))
                return;

            await EndAsync();
        }

        // Closes the session; the summary replaces this page ("../summary": back, then summary)
        private async Task EndAsync()
        {
            int? workoutId = await _session.FinishAsync();
            await Shell.Current.GoToAsync(workoutId is null ? ".." : $"../summary?id={workoutId}");
        }

        // The session stays in memory: coming back resumes it.
        [RelayCommand]
        private Task GoBackAsync() => Shell.Current.GoToAsync("..");
    }
}
