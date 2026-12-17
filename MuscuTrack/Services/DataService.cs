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
    }
}
