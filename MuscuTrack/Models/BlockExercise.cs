using SQLite;

namespace MuscuTrack.Models
{
    // An exercise inside a block, with its target.
    public class BlockExercise
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }

        [Indexed]
        public int BlockId { get; set; }

        [Indexed]
        public int ExerciseId { get; set; }

        public int Position { get; set; }

        // Target: sets x reps (x weight), or a duration for MeasureType.Duration
        public int TargetSets { get; set; } = 1;
        public int? TargetReps { get; set; }
        public double? TargetWeight { get; set; }
        public int? TargetDurationSeconds { get; set; }

        // Standard block: rest between two sets of this exercise
        public int RestBetweenSetsSeconds { get; set; }
    }
}
