using SQLite;

namespace MuscuTrack.Models
{
    // One set actually done during a workout.
    public class ExerciseSet
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }

        [Indexed]
        public int WorkoutId { get; set; }

        [Indexed]
        public int ExerciseId { get; set; }

        public int SetNumber { get; set; }

        // Circuit only: round number
        public int? Round { get; set; }

        public int? Reps { get; set; }
        public double? Weight { get; set; }
        public int? DurationSeconds { get; set; }
    }
}
