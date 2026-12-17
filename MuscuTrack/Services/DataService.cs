using MuscuTrack.Models;
using SQLite;

namespace MuscuTrack.Services
{
    // Single entry point to the SQLite database (registered as a singleton).
    public class DataService
    {
        // AppDataDirectory = the app's private folder on the phone
        // (/data/data/<package>/files on Android), kept across updates.
        public static string DatabasePath =>
            Path.Combine(FileSystem.AppDataDirectory, "muscutrack.db3");

        private Task<SQLiteAsyncConnection>? _initTask;

        // Lazy init: the database is opened, and the tables created,
        // on the first call only. Next calls reuse the same Task.
        private Task<SQLiteAsyncConnection> GetDatabaseAsync() =>
            _initTask ??= InitAsync();

        private static async Task<SQLiteAsyncConnection> InitAsync()
        {
            var db = new SQLiteAsyncConnection(DatabasePath,
                SQLiteOpenFlags.ReadWrite | SQLiteOpenFlags.Create | SQLiteOpenFlags.SharedCache);

            // Creates each missing table, adds missing columns to existing ones.
            await db.CreateTablesAsync(CreateFlags.None,
                typeof(Exercise),
                typeof(ProgramDay),
                typeof(Block),
                typeof(BlockExercise),
                typeof(Workout),
                typeof(ExerciseSet),
                typeof(WeightEntry));

            // First launch: import the exercise library (free-exercise-db).
            if (await db.Table<Exercise>().Where(e => e.SourceId != null).CountAsync() == 0)
                await ExerciseImporter.ImportAsync(db);

            // First launch: empty program, fill the database with demo content.
            if (await db.Table<ProgramDay>().CountAsync() == 0)
                await DemoData.SeedAsync(db);

            return db;
        }

        public async Task<List<ProgramDay>> GetProgramDaysAsync()
        {
            var db = await GetDatabaseAsync();
            return await db.Table<ProgramDay>().ToListAsync();
        }

        // Workouts with from <= Date < to
        public async Task<List<Workout>> GetWorkoutsBetweenAsync(DateTime from, DateTime to)
        {
            var db = await GetDatabaseAsync();
            return await db.Table<Workout>()
                .Where(w => w.Date >= from && w.Date < to)
                .ToListAsync();
        }

        public async Task<List<Exercise>> GetExercisesAsync()
        {
            var db = await GetDatabaseAsync();
            return await db.Table<Exercise>().ToListAsync();
        }

        public async Task AddExerciseAsync(Exercise exercise)
        {
            var db = await GetDatabaseAsync();
            await db.InsertAsync(exercise); // sets exercise.Id
        }

        public async Task<Exercise?> GetExerciseAsync(int id)
        {
            var db = await GetDatabaseAsync();
            return await db.Table<Exercise>().Where(e => e.Id == id).FirstOrDefaultAsync();
        }

        // Every workout where this exercise was done, newest first, with its sets.
        public async Task<List<ExerciseSession>> GetExerciseHistoryAsync(int exerciseId)
        {
            var db = await GetDatabaseAsync();
            var sets = await db.Table<ExerciseSet>().Where(s => s.ExerciseId == exerciseId).ToListAsync();
            var workoutIds = sets.Select(s => s.WorkoutId).Distinct().ToList();
            var workouts = await db.Table<Workout>().Where(w => workoutIds.Contains(w.Id)).ToListAsync();

            return workouts
                .OrderByDescending(w => w.Date)
                .Select(w => new ExerciseSession(w.Date,
                    sets.Where(s => s.WorkoutId == w.Id).OrderBy(s => s.Round).ThenBy(s => s.SetNumber).ToList()))
                .ToList();
        }

        public async Task<List<Workout>> GetAllWorkoutsAsync()
        {
            var db = await GetDatabaseAsync();
            return await db.Table<Workout>().ToListAsync();
        }

        // Most recent personal records: a set is a record when its weight beats
        // every previous set of the same exercise. One record per exercise, newest first.
        public async Task<List<PersonalRecord>> GetLatestRecordsAsync(int count)
        {
            var db = await GetDatabaseAsync();
            var workoutDates = (await db.Table<Workout>().ToListAsync()).ToDictionary(w => w.Id, w => w.Date);
            var exerciseNames = (await db.Table<Exercise>().ToListAsync()).ToDictionary(e => e.Id, e => e.Name);
            var sets = await db.Table<ExerciseSet>().Where(s => s.Weight != null).ToListAsync();

            var best = new Dictionary<int, double>();          // exerciseId -> best weight so far
            var records = new Dictionary<int, (DateTime Date, PersonalRecord Record)>(); // last record per exercise

            foreach (var set in sets.OrderBy(s => workoutDates[s.WorkoutId]).ThenBy(s => s.Id))
            {
                double weight = set.Weight!.Value;
                if (best.TryGetValue(set.ExerciseId, out var previous) && weight > previous)
                {
                    records[set.ExerciseId] = (workoutDates[set.WorkoutId], new PersonalRecord
                    {
                        ExerciseName = exerciseNames[set.ExerciseId],
                        Weight = weight,
                        Reps = set.Reps ?? 0
                    });
                }
                if (!best.ContainsKey(set.ExerciseId) || weight > previous)
                    best[set.ExerciseId] = weight;
            }

            return records.Values
                .OrderByDescending(r => r.Date)
                .Take(count)
                .Select(r => r.Record)
                .ToList();
        }

        // Number of exercises and estimated duration of a program day's session.
        public async Task<(int ExerciseCount, int EstimatedMinutes)> GetSessionSummaryAsync(int programDayId)
        {
            var db = await GetDatabaseAsync();
            var blocks = await db.Table<Block>().Where(b => b.ProgramDayId == programDayId).ToListAsync();
            var blockIds = blocks.Select(b => b.Id).ToList();
            var items = await db.Table<BlockExercise>().Where(be => blockIds.Contains(be.BlockId)).ToListAsync();

            const int workSeconds = 40;      // average time of one set
            const int transitionSeconds = 120; // setting up the next exercise
            int total = 0;

            foreach (var block in blocks)
            {
                var blockItems = items.Where(be => be.BlockId == block.Id).ToList();
                if (block.BlockType == BlockType.Circuit)
                {
                    int oneRound = blockItems.Sum(be => be.TargetDurationSeconds ?? workSeconds)
                                   + (blockItems.Count - 1) * block.RestBetweenExercisesSeconds;
                    total += block.Rounds * oneRound + (block.Rounds - 1) * block.RestBetweenRoundsSeconds;
                }
                else
                {
                    foreach (var be in blockItems)
                        total += be.TargetSets * (be.TargetDurationSeconds ?? workSeconds)
                                 + (be.TargetSets - 1) * be.RestBetweenSetsSeconds;
                }
                total += transitionSeconds;
            }

            int minutes = (int)Math.Round(total / 60.0 / 5) * 5; // rounded to 5 min
            return (items.Select(be => be.ExerciseId).Distinct().Count(), minutes);
        }
    }
}
