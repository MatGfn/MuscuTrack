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

        // ---------- Backup ----------

        // Consistent copy of the whole database, even while it is in use (SQLite's VACUUM INTO).
        // Written in the cache folder, which the share sheet can read.
        public async Task<string> ExportAsync()
        {
            var db = await GetDatabaseAsync();
            var path = Path.Combine(FileSystem.CacheDirectory, $"muscutrack-{DateTime.Now:yyyy-MM-dd-HHmm}.db3");
            if (File.Exists(path))
                File.Delete(path);
            await db.ExecuteAsync("VACUUM INTO ?", path);
            return path;
        }

        // Replaces the database by a backup. Throws InvalidDataException if the file is not one.
        public async Task RestoreAsync(Stream backup)
        {
            var temp = Path.Combine(FileSystem.CacheDirectory, "restore.db3");
            await using (var file = File.Create(temp))
                await backup.CopyToAsync(file);

            await CheckBackupAsync(temp);

            // Close the current connection, replace the file, open again on the next call
            if (_initTask is not null)
            {
                var db = await _initTask;
                await db.CloseAsync();
                _initTask = null;
            }
            File.Copy(temp, DatabasePath, overwrite: true);
            foreach (var suffix in new[] { "-wal", "-shm", "-journal" })
                if (File.Exists(DatabasePath + suffix))
                    File.Delete(DatabasePath + suffix);
            File.Delete(temp);
        }

        private static async Task CheckBackupAsync(string path)
        {
            // Every SQLite file starts with "SQLite format 3\0"
            var header = new byte[16];
            await using (var file = File.OpenRead(path))
                if (await file.ReadAsync(header) < 16 || System.Text.Encoding.ASCII.GetString(header, 0, 15) != "SQLite format 3")
                    throw new InvalidDataException("Ce fichier n'est pas une base SQLite.");

            var db = new SQLiteAsyncConnection(path, SQLiteOpenFlags.ReadOnly);
            try
            {
                int tables = await db.ExecuteScalarAsync<int>(
                    "SELECT COUNT(*) FROM sqlite_master WHERE type = 'table' AND name IN ('Workout', 'ExerciseSet', 'ProgramDay')");
                if (tables < 3)
                    throw new InvalidDataException("Ce fichier n'est pas une sauvegarde de MuscuTrack.");
            }
            finally
            {
                await db.CloseAsync();
            }
        }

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

        // The program row of a day of the week, created (as a rest day) if missing.
        public async Task<ProgramDay> GetProgramDayAsync(DayOfWeek dayOfWeek)
        {
            var db = await GetDatabaseAsync();
            var day = await db.Table<ProgramDay>().Where(d => d.DayOfWeek == dayOfWeek).FirstOrDefaultAsync();
            if (day is null)
            {
                day = new ProgramDay { DayOfWeek = dayOfWeek };
                await db.InsertAsync(day);
            }
            return day;
        }

        public async Task UpdateProgramDayAsync(ProgramDay day)
        {
            var db = await GetDatabaseAsync();
            await db.UpdateAsync(day);
        }

        public async Task<List<Block>> GetBlocksAsync(int programDayId)
        {
            var db = await GetDatabaseAsync();
            return await db.Table<Block>().Where(b => b.ProgramDayId == programDayId).OrderBy(b => b.Position).ToListAsync();
        }

        public async Task<Block?> GetBlockAsync(int id)
        {
            var db = await GetDatabaseAsync();
            return await db.Table<Block>().Where(b => b.Id == id).FirstOrDefaultAsync();
        }

        public async Task<List<BlockExercise>> GetBlockExercisesAsync(IEnumerable<int> blockIds)
        {
            var db = await GetDatabaseAsync();
            var ids = blockIds.ToList();
            return await db.Table<BlockExercise>().Where(be => ids.Contains(be.BlockId)).OrderBy(be => be.Position).ToListAsync();
        }

        // Inserts or updates a block and replaces its exercises, all or nothing (transaction).
        public async Task SaveBlockAsync(Block block, IList<BlockExercise> items)
        {
            var db = await GetDatabaseAsync();
            if (block.Id == 0)
            {
                var last = await db.Table<Block>().Where(b => b.ProgramDayId == block.ProgramDayId)
                    .OrderByDescending(b => b.Position).FirstOrDefaultAsync();
                block.Position = (last?.Position ?? -1) + 1; // added at the end of the session
            }

            // RunInTransactionAsync gives a synchronous connection: no await inside.
            await db.RunInTransactionAsync(conn =>
            {
                if (block.Id == 0)
                    conn.Insert(block);
                else
                    conn.Update(block);

                conn.Execute("DELETE FROM BlockExercise WHERE BlockId = ?", block.Id);
                for (int i = 0; i < items.Count; i++)
                {
                    items[i].Id = 0;
                    items[i].BlockId = block.Id;
                    items[i].Position = i;
                    conn.Insert(items[i]);
                }
            });
        }

        public async Task DeleteBlockAsync(int blockId)
        {
            var db = await GetDatabaseAsync();
            await db.RunInTransactionAsync(conn =>
            {
                conn.Execute("DELETE FROM BlockExercise WHERE BlockId = ?", blockId);
                conn.Delete<Block>(blockId);
            });
        }

        // Workouts with from <= Date < to
        public async Task<List<Workout>> GetWorkoutsBetweenAsync(DateTime from, DateTime to)
        {
            var db = await GetDatabaseAsync();
            return await db.Table<Workout>()
                .Where(w => w.Date >= from && w.Date < to)
                .ToListAsync();
        }

        public async Task<Workout?> GetWorkoutAsync(int id)
        {
            var db = await GetDatabaseAsync();
            return await db.Table<Workout>().Where(w => w.Id == id).FirstOrDefaultAsync();
        }

        // Latest body weight entered (null if none yet)
        public async Task<double?> GetLatestWeightAsync()
        {
            var db = await GetDatabaseAsync();
            var entry = await db.Table<WeightEntry>().OrderByDescending(w => w.Date).FirstOrDefaultAsync();
            return entry?.WeightKg;
        }

        public async Task<List<WeightEntry>> GetWeightEntriesAsync()
        {
            var db = await GetDatabaseAsync();
            return await db.Table<WeightEntry>().OrderBy(w => w.Date).ToListAsync();
        }

        // One entry per day: today's entry is replaced
        public async Task SaveWeightAsync(double weightKg)
        {
            var db = await GetDatabaseAsync();
            var today = DateTime.Today;
            var entry = await db.Table<WeightEntry>().Where(w => w.Date >= today).FirstOrDefaultAsync();
            if (entry is null)
            {
                await db.InsertAsync(new WeightEntry { Date = today, WeightKg = weightKg });
            }
            else
            {
                entry.WeightKg = weightKg;
                await db.UpdateAsync(entry);
            }
        }

        public async Task<List<ExerciseSet>> GetAllSetsAsync()
        {
            var db = await GetDatabaseAsync();
            return await db.Table<ExerciseSet>().ToListAsync();
        }

        public async Task<List<ExerciseSet>> GetSetsAsync(int workoutId)
        {
            var db = await GetDatabaseAsync();
            return await db.Table<ExerciseSet>().Where(s => s.WorkoutId == workoutId).ToListAsync();
        }

        public async Task AddWorkoutAsync(Workout workout)
        {
            var db = await GetDatabaseAsync();
            await db.InsertAsync(workout); // sets workout.Id
        }

        public async Task AddSetAsync(ExerciseSet set)
        {
            var db = await GetDatabaseAsync();
            await db.InsertAsync(set);
        }

        public async Task UpdateWorkoutAsync(Workout workout)
        {
            var db = await GetDatabaseAsync();
            await db.UpdateAsync(workout);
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
