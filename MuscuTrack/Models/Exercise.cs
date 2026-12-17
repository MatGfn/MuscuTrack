using SQLite;

namespace MuscuTrack.Models
{
    public enum MeasureType
    {
        RepsWeight, // sets x reps x weight
        Duration    // time held (plank...)
    }

    public class Exercise
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }

        // Identifier in free-exercise-db (lesson 12), null for a custom exercise
        [Indexed]
        public string? SourceId { get; set; }

        [NotNull]
        public string Name { get; set; } = "";

        // No lists in sqlite-net: comma-separated text, e.g. "chest,triceps"
        public string Muscles { get; set; } = "";

        public string Equipment { get; set; } = "";

        public MeasureType MeasureType { get; set; }

        public string? ImagePath { get; set; }

        public bool IsCustom { get; set; }
    }
}
