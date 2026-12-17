using SQLite;

namespace MuscuTrack.Models
{
    // One row per day of the week in the training program.
    public class ProgramDay
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }

        [Unique]
        public DayOfWeek DayOfWeek { get; set; }

        // Session name, e.g. "Pectoraux & triceps". Null = rest day.
        public string? Name { get; set; }

        // Computed, not stored: [Ignore] keeps it out of the table.
        [Ignore]
        public bool IsRest => string.IsNullOrWhiteSpace(Name);
    }
}
