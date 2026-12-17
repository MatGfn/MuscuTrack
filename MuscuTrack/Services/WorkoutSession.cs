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

        public WorkoutSession(DataService dataService)
        {
            _dataService = dataService;
        }

        public ProgramDay? Day { get; private set; }
        public List<SessionBlock> Blocks { get; } = [];
        public List<ExerciseSet> Sets { get; } = [];
        public DateTime StartedAt { get; private set; }
        public Workout? Workout { get; private set; }

        public bool IsActive => Day is not null;

        // Starts today's session, or resumes it (in memory, or from a workout already saved today).
        public async Task StartAsync()
        {
            var today = DateTime.Today;
            var day = await _dataService.GetProgramDayAsync(today.DayOfWeek);
            if (IsActive && Day!.Id == day.Id && StartedAt.Date == today)
                return; // already running

            Day = day;
            Blocks.Clear();
            Sets.Clear();
            Workout = null;
            StartedAt = DateTime.Now;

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

            // Resume a session already started today (app closed in the middle)
            var existing = (await _dataService.GetWorkoutsBetweenAsync(today, today.AddDays(1)))
                .FirstOrDefault(w => w.ProgramDayId == day.Id);
            if (existing is not null)
            {
                Workout = existing;
                StartedAt = existing.Date;
                Sets.AddRange(await _dataService.GetSetsAsync(existing.Id));
            }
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

        public SessionBlock? CurrentBlock => Blocks.FirstOrDefault(b => !IsDone(b));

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
        }

        // Saves the duration (if at least one set was done) and closes the session.
        public async Task FinishAsync()
        {
            if (Workout is not null)
            {
                Workout.DurationSeconds = (int)(DateTime.Now - StartedAt).TotalSeconds;
                await _dataService.UpdateWorkoutAsync(Workout);
            }
            Day = null;
            Blocks.Clear();
            Sets.Clear();
            Workout = null;
        }
    }
}
