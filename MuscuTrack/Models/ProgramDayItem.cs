namespace MuscuTrack.Models
{
    // One row of the Program screen (display model, not a table).
    public class ProgramDayItem
    {
        public DayOfWeek DayOfWeek { get; init; }
        public string ShortName { get; init; } = ""; // "LUN"
        public int DayNumber { get; init; }         // day of the month, this week
        public string Name { get; init; } = "";      // session name
        public string Details { get; init; } = "";   // "4 exercices · 55 min"
        public bool IsRest { get; init; }
        public bool IsToday { get; init; }
        public bool IsDone { get; init; }            // workout already done this week
        public bool ShowChevron => !IsDone;
    }
}
