using MuscuTrack.Models;
using SQLite;

namespace MuscuTrack.Services
{
    // Demo content inserted on first launch, so every screen has something to show
    // before the real exercise library (lesson 12) and real workouts exist.
    public static class DemoData
    {
        public static async Task SeedAsync(SQLiteAsyncConnection db)
        {
            // 1. Exercises
            var exercises = new Dictionary<string, Exercise>();
            void Add(string name, string muscles, string equipment, MeasureType measure = MeasureType.RepsWeight) =>
                exercises[name] = new Exercise { Name = name, Muscles = muscles, Equipment = equipment, MeasureType = measure };

            Add("Développé couché", "chest,triceps", "barbell");
            Add("Développé incliné haltères", "chest,shoulders", "dumbbell");
            Add("Dips", "triceps,chest", "body only");
            Add("Extension triceps poulie", "triceps", "cable");
            Add("Tractions", "lats,biceps", "body only");
            Add("Rowing barre", "middle back,lats", "barbell");
            Add("Tirage vertical", "lats", "cable");
            Add("Curl haltères", "biceps", "dumbbell");
            Add("Squat", "quadriceps,glutes", "barbell");
            Add("Soulevé de terre roumain", "hamstrings,glutes", "barbell");
            Add("Fentes", "quadriceps,glutes", "dumbbell");
            Add("Mollets debout", "calves", "machine");
            Add("Développé militaire", "shoulders,triceps", "barbell");
            Add("Élévations latérales", "shoulders", "dumbbell");
            Add("Gainage", "abdominals", "body only", MeasureType.Duration);
            Add("Burpees", "full body", "body only");
            Add("Kettlebell swing", "glutes,hamstrings", "kettlebells");
            Add("Pompes", "chest,triceps", "body only");

            await db.InsertAllAsync(exercises.Values); // sets each Exercise.Id

            // 2. Weekly program (Wednesday and Sunday are rest days)
            var days = new Dictionary<DayOfWeek, ProgramDay>
            {
                [DayOfWeek.Monday] = new() { DayOfWeek = DayOfWeek.Monday, Name = "Pectoraux & triceps" },
                [DayOfWeek.Tuesday] = new() { DayOfWeek = DayOfWeek.Tuesday, Name = "Dos & biceps" },
                [DayOfWeek.Wednesday] = new() { DayOfWeek = DayOfWeek.Wednesday },
                [DayOfWeek.Thursday] = new() { DayOfWeek = DayOfWeek.Thursday, Name = "Jambes" },
                [DayOfWeek.Friday] = new() { DayOfWeek = DayOfWeek.Friday, Name = "Épaules & gainage" },
                [DayOfWeek.Saturday] = new() { DayOfWeek = DayOfWeek.Saturday, Name = "Circuit full body" },
                [DayOfWeek.Sunday] = new() { DayOfWeek = DayOfWeek.Sunday },
            };
            await db.InsertAllAsync(days.Values);

            // 3. Blocks and their exercises
            var blocks = new List<Block>();
            var blockExercises = new List<(Block Block, BlockExercise Item)>();

            void Standard(DayOfWeek day, string exercise, int sets, int? reps, double? weight, int rest, int? duration = null)
            {
                var block = new Block
                {
                    ProgramDayId = days[day].Id,
                    Position = blocks.Count(b => b.ProgramDayId == days[day].Id),
                    BlockType = BlockType.Standard
                };
                blocks.Add(block);
                blockExercises.Add((block, new BlockExercise
                {
                    ExerciseId = exercises[exercise].Id,
                    TargetSets = sets,
                    TargetReps = reps,
                    TargetWeight = weight,
                    TargetDurationSeconds = duration,
                    RestBetweenSetsSeconds = rest
                }));
            }

            Standard(DayOfWeek.Monday, "Développé couché", 4, 8, 80, 120);
            Standard(DayOfWeek.Monday, "Développé incliné haltères", 3, 10, 26, 90);
            Standard(DayOfWeek.Monday, "Dips", 3, 12, null, 90);
            Standard(DayOfWeek.Monday, "Extension triceps poulie", 3, 12, 30, 60);

            Standard(DayOfWeek.Tuesday, "Tractions", 4, 8, null, 120);
            Standard(DayOfWeek.Tuesday, "Rowing barre", 4, 8, 70, 120);
            Standard(DayOfWeek.Tuesday, "Tirage vertical", 3, 10, 60, 90);
            Standard(DayOfWeek.Tuesday, "Curl haltères", 3, 12, 14, 60);

            Standard(DayOfWeek.Thursday, "Squat", 4, 6, 105, 150);
            Standard(DayOfWeek.Thursday, "Soulevé de terre roumain", 3, 8, 90, 120);
            Standard(DayOfWeek.Thursday, "Fentes", 3, 10, 20, 90);
            Standard(DayOfWeek.Thursday, "Mollets debout", 4, 15, 60, 60);

            Standard(DayOfWeek.Friday, "Développé militaire", 4, 8, 50, 120);
            Standard(DayOfWeek.Friday, "Élévations latérales", 3, 15, 10, 60);
            Standard(DayOfWeek.Friday, "Gainage", 3, null, null, 60, duration: 60);

            // Saturday: one circuit block, 4 rounds of 4 chained exercises
            var circuit = new Block
            {
                ProgramDayId = days[DayOfWeek.Saturday].Id,
                BlockType = BlockType.Circuit,
                Rounds = 4,
                RestBetweenExercisesSeconds = 15,
                RestBetweenRoundsSeconds = 90
            };
            blocks.Add(circuit);
            blockExercises.Add((circuit, new BlockExercise { ExerciseId = exercises["Burpees"].Id, Position = 0, TargetReps = 12 }));
            blockExercises.Add((circuit, new BlockExercise { ExerciseId = exercises["Kettlebell swing"].Id, Position = 1, TargetReps = 15, TargetWeight = 16 }));
            blockExercises.Add((circuit, new BlockExercise { ExerciseId = exercises["Pompes"].Id, Position = 2, TargetReps = 15 }));
            blockExercises.Add((circuit, new BlockExercise { ExerciseId = exercises["Gainage"].Id, Position = 3, TargetDurationSeconds = 45 }));

            await db.InsertAllAsync(blocks); // sets each Block.Id
            foreach (var (block, item) in blockExercises)
                item.BlockId = block.Id;
            await db.InsertAllAsync(blockExercises.Select(x => x.Item));

            // 4. Six weeks of history: every planned day before today,
            //    with a few missed days and loads growing 2.5 kg a week.
            var today = DateTime.Today;
            var workouts = new List<(Workout Workout, ProgramDay Day, int WeeksAgo)>();
            for (int daysAgo = 42; daysAgo >= 1; daysAgo--)
            {
                var date = today.AddDays(-daysAgo);
                var day = days[date.DayOfWeek];
                if (day.IsRest || daysAgo % 9 == 4)
                    continue;

                workouts.Add((new Workout
                {
                    Date = date.AddHours(18),
                    ProgramDayId = day.Id,
                    Name = day.Name!,
                    DurationSeconds = 55 * 60
                }, day, daysAgo / 7));
            }
            await db.InsertAllAsync(workouts.Select(w => w.Workout)); // sets each Workout.Id

            var sets = new List<ExerciseSet>();
            foreach (var (workout, day, weeksAgo) in workouts)
            {
                foreach (var (block, item) in blockExercises.Where(x => x.Block.ProgramDayId == day.Id))
                {
                    double? weight = item.TargetWeight is double w ? Math.Max(w - 2.5 * weeksAgo, 2.5) : null;
                    int rounds = block.BlockType == BlockType.Circuit ? block.Rounds : 1;
                    int setsPerRound = block.BlockType == BlockType.Circuit ? 1 : item.TargetSets;

                    for (int round = 1; round <= rounds; round++)
                    for (int setNumber = 1; setNumber <= setsPerRound; setNumber++)
                    {
                        sets.Add(new ExerciseSet
                        {
                            WorkoutId = workout.Id,
                            ExerciseId = item.ExerciseId,
                            SetNumber = setNumber,
                            Round = block.BlockType == BlockType.Circuit ? round : null,
                            Reps = item.TargetReps,
                            Weight = weight,
                            DurationSeconds = item.TargetDurationSeconds
                        });
                    }
                }
            }
            await db.InsertAllAsync(sets);

            // 5. Body weight history (profile, calories)
            await db.InsertAllAsync(Enumerable.Range(0, 6).Select(i => new WeightEntry
            {
                Date = today.AddDays(-7 * i),
                WeightKg = 78 + 0.3 * i
            }));
        }
    }
}
