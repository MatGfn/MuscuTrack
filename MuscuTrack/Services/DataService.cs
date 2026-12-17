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
