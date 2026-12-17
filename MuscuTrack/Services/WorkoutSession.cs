using MuscuTrack.Models;

namespace MuscuTrack.Services
{
    // The workout in progress, shared by the workout pages (singleton):
    // today's blocks, the sets already done, the start time.
    // The Workout row is created in the database with the first set only,
    // so opening the session to look at it does not mark the day as done.
    public class WorkoutSession
    {
        private readonly DataService _dataService;
        private readonly ProfileSettings _settings;
        private readonly IHeartRateSource _heartRate;

        public WorkoutSession(DataService dataService, ProfileSettings settings, IHeartRateSource heartRate)
        {
            _dataService = dataService;
            _settings = settings;
            _heartRate = heartRate;
        }

        public ProgramDay? Day { get; private set; }
        public List<SessionBlock> Blocks { get; } = [];
        public List<ExerciseSet> Sets { get; } = [];
        public DateTime StartedAt { get; private set; }
        public Workout? Workout { get; private set; }

        public bool IsActive => Day is not null;

        // ---------- Timer: elapsed time and rest countdown ----------

        // One tick per second while a session is active. The pages subscribe
        // in OnAppearing and unsubscribe in OnDisappearing.
        public event EventHandler? Tick;

        private IDispatcherTimer? _timer;

        // End of the rest as a time, not a counter: stays right even if a tick is missed.
        public DateTime? RestEndsAt { get; private set; }
        public bool IsResting => RestEndsAt is not null;
        public bool RestOver { get; private set; } // rest finished, next set not done yet

        public int RestRemainingSeconds => RestEndsAt is null
            ? 0
            : Math.Max(0, (int)Math.Ceiling((RestEndsAt.Value - DateTime.Now).TotalSeconds));

        public TimeSpan Elapsed => DateTime.Now - StartedAt;

        public void StartRest(int seconds)
        {
            RestOver = false;
            RestEndsAt = seconds > 0 ? DateTime.Now.AddSeconds(seconds) : null;
            Tick?.Invoke(this, EventArgs.Empty);
        }

        public void SkipRest()
        {
            RestEndsAt = null;
            RestOver = false;
            Tick?.Invoke(this, EventArgs.Empty);
        }

        private void StartTimer()
        {
            if (_timer is null)
            {
                // Dispatcher timer: Tick runs on the UI thread (like WPF's DispatcherTimer)
                _timer = Application.Current!.Dispatcher.CreateTimer();
                _timer.Interval = TimeSpan.FromSeconds(1);
                _timer.Tick += OnTimerTick;
            }
            if (!_timer.IsRunning)
                _timer.Start();

            // The screen stays on during the workout
            DeviceDisplay.Current.KeepScreenOn = true;
        }

        private void StopTimer()
        {
            _timer?.Stop();
            RestEndsAt = null;
            RestOver = false;
            DeviceDisplay.Current.KeepScreenOn = false;
        }

        private void OnTimerTick(object? sender, EventArgs e)
        {
            if (RestEndsAt is not null && DateTime.Now >= RestEndsAt)
            {
                RestEndsAt = null;
                RestOver = true;
                Vibrate();
            }
            Tick?.Invoke(this, EventArgs.Empty);
        }

        public static void Vibrate(int milliseconds = 600)
        {
            try
            {
                Vibration.Default.Vibrate(TimeSpan.FromMilliseconds(milliseconds));
            }
            catch (FeatureNotSupportedException)
            {
                // no vibrator (Windows, emulator)
            }
        }

        // Starts today's session, or resumes it (in memory, or from a workout already saved today).
        public async Task StartAsync()
        {
            var today = DateTime.Today;
            var day = await _dataService.GetProgramDayAsync(today.DayOfWeek);
            if (IsActive && Day!.Id == day.Id && StartedAt.Date == today)
            {
                // Already running: reload the blocks only (the program may have been edited)
                await LoadBlocksAsync(day);
                StartTimer();
                return;
            }

            Day = day;
            _focused = null;
            Sets.Clear();
            Workout = null;
            StartedAt = DateTime.Now;
            await LoadBlocksAsync(day);

            // Resume a session already started today (app closed in the middle)
            var existing = (await _dataService.GetWorkoutsBetweenAsync(today, today.AddDays(1)))
                .FirstOrDefault(w => w.ProgramDayId == day.Id);
            if (existing is not null)
            {
                Workout = existing;
                StartedAt = existing.Date;
                Sets.AddRange(await _dataService.GetSetsAsync(existing.Id));
            }

            StartTimer();
        }

        private async Task LoadBlocksAsync(ProgramDay day)
        {
            int? focusedId = _focused?.Block.Id;
            Blocks.Clear();
            var blocks = await _dataService.GetBlocksAsync(day.Id);
            var items = await _dataService.GetBlockExercisesAsync(blocks.Select(b => b.Id));
            var exercises = (await _dataService.GetExercisesAsync()).ToDictionary(e => e.Id);
            foreach (var block in blocks)
            {
                var blockExercises = items.Where(be => be.BlockId == block.Id && exercises.ContainsKey(be.ExerciseId))
                    .Select(be => new SessionExercise(be, exercises[be.ExerciseId]))
                    .ToList();
                if (blockExercises.Count > 0)
                    Blocks.Add(new SessionBlock { Block = block, Exercises = blockExercises });
            }
            _focused = Blocks.FirstOrDefault(b => b.Block.Id == focusedId);
        }

        // Sets of this block already done. A set has no BlockId: it is matched
        // by exercise, and by Round (circuit) or no Round (standard block).
        public int DoneSets(SessionBlock block)
        {
            var ids = block.Exercises.Select(e => e.Exercise.Id).ToHashSet();
            return Sets.Count(s => ids.Contains(s.ExerciseId) && (s.Round is not null) == block.IsCircuit);
        }

        public int TotalSets(SessionBlock block) => block.IsCircuit
            ? block.Block.Rounds * block.Exercises.Count
            : block.Exercises[0].Target.TargetSets;

        public bool IsDone(SessionBlock block) => DoneSets(block) >= TotalSets(block);

        // The block being done: the one chosen in the list (Focus), or else the first not done.
        public SessionBlock? CurrentBlock => _focused is not null && !IsDone(_focused)
            ? _focused
            : Blocks.FirstOrDefault(b => !IsDone(b));

        private SessionBlock? _focused;

        // Do the blocks in another order (machine taken...)
        public void Focus(SessionBlock block) => _focused = block;

        // Sets of a block in the order they were done
        public List<ExerciseSet> SetsOf(SessionBlock block)
        {
            var ids = block.Exercises.Select(e => e.Exercise.Id).ToHashSet();
            return Sets.Where(s => ids.Contains(s.ExerciseId) && (s.Round is not null) == block.IsCircuit)
                .OrderBy(s => s.Id).ToList();
        }

        // Saves a set. The first set of the session creates the Workout row.
        public async Task AddSetAsync(ExerciseSet set)
        {
            if (Workout is null)
            {
                Workout = new Workout
                {
                    Date = StartedAt,
                    ProgramDayId = Day!.Id,
                    Name = Day.Name ?? "Séance" // copy: the history keeps the name if the program changes
                };
                await _dataService.AddWorkoutAsync(Workout);
            }

            set.WorkoutId = Workout.Id;
            await _dataService.AddSetAsync(set);
            Sets.Add(set);
            RestOver = false;
        }

        // Average heart rate of the workout, or null (MET mode, no watch, no permission, too few samples)
        private async Task<int?> AverageHeartRateAsync()
        {
            if (_settings.CalorieMode == CalorieMode.Met)
                return null;
            try
            {
                if (await _heartRate.GetStatusAsync() != HeartRateStatus.Ready)
                    return null;
                var samples = await _heartRate.ReadAsync(StartedAt, DateTime.Now);
                return samples.Count >= 5 ? (int)Math.Round(samples.Average(s => s.Bpm)) : null;
            }
            catch (Exception)
            {
                return null; // Health Connect error: fall back on MET
            }
        }

        // MET and estimated time of a block, from the sets really done
        private BlockEffort Effort(SessionBlock block)
        {
            var sets = SetsOf(block);
            int held = sets.Sum(s => s.DurationSeconds ?? 0);
            if (block.IsCircuit)
            {
                int rounds = sets.Count == 0 ? 0 : sets.Max(s => s.Round ?? 1);
                return new BlockEffort(
                    CalorieCalculator.CircuitMet(block.Block.RestBetweenExercisesSeconds),
                    CalorieCalculator.CircuitSeconds(sets.Count, rounds, held, sets.Count(s => s.DurationSeconds is null),
                        block.Block.RestBetweenExercisesSeconds, block.Block.RestBetweenRoundsSeconds));
            }

            var reps = sets.Where(s => s.Reps is > 0).Select(s => (double)s.Reps!.Value).ToList();
            return new BlockEffort(
                CalorieCalculator.StandardMet(reps.Count > 0 ? reps.Average() : null),
                CalorieCalculator.StandardSeconds(sets.Count, held, block.Exercises[0].Target.RestBetweenSetsSeconds));
        }

        // Saves the duration and calories (if at least one set was done) and closes the session.
        // Returns the id of the saved workout, or null when nothing was done.
        public async Task<int?> FinishAsync()
        {
            int? workoutId = Workout?.Id;
            if (Workout is not null)
            {
                Workout.DurationSeconds = (int)(DateTime.Now - StartedAt).TotalSeconds;

                double weight = await _dataService.GetLatestWeightAsync() ?? 75;
                int? averageHeartRate = await AverageHeartRateAsync();
                if (averageHeartRate is int bpm && _settings.Age is int age && _settings.IsMale is bool isMale)
                {
                    // Keytel: heart rate from the watch
                    Workout.Calories = CalorieCalculator.Keytel(bpm, weight, age, isMale, Workout.DurationSeconds);
                    Workout.CalorieMethod = CalorieMethod.HeartRate;
                }
                else
                {
                    // MET, block by block
                    Workout.Calories = CalorieCalculator.Total(Blocks.Select(Effort).ToList(), weight, Workout.DurationSeconds);
                    Workout.CalorieMethod = CalorieMethod.Met;
                }
                Workout.AverageHeartRate = averageHeartRate;

                await _dataService.UpdateWorkoutAsync(Workout);
            }
            StopTimer();
            _focused = null;
            Day = null;
            Blocks.Clear();
            Sets.Clear();
            Workout = null;
            return workoutId;
        }
    }
}
