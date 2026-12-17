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

        // Display name (French when translated)
        [NotNull]
        public string Name { get; set; } = "";

        // Original English name, also used by the search
        public string? NameEn { get; set; }

        // No lists in sqlite-net: comma-separated text, e.g. "chest,triceps".
        // Keys stay in English, translated for display (ExerciseTranslations).
        public string Muscles { get; set; } = "";

        public string? SecondaryMuscles { get; set; }

        public string Equipment { get; set; } = "";

        public MeasureType MeasureType { get; set; }

        // Steps separated by line breaks
        public string? Instructions { get; set; }

        // Library: relative path in free-exercise-db ("Plank/0.jpg").
        // Custom exercise: absolute path of the photo on the phone.
        public string? ImagePath { get; set; }
        public string? SecondImagePath { get; set; }

        public bool IsCustom { get; set; }
    }
}
