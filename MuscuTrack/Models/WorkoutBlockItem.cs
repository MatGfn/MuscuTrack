namespace MuscuTrack.Models
{
    // One row of the workout screen (display model).
    public class WorkoutBlockItem
    {
        public int Number { get; init; }
        public string Title { get; init; } = "";
        public string Details { get; init; } = "";    // "4 × 10 · 60 kg", "Pompes 15 · Gainage 30 s"
        public BlockStatus Status { get; init; }
        public string ProgressText { get; init; } = ""; // "Série 3/4", "Tour 2/4"
        public string RoundsBadge { get; init; } = "";  // "4 TOURS"
        public bool IsCircuit { get; init; }
        public bool IsDuration { get; init; }           // timed exercise: chrono icon

        public bool IsCurrent => Status == BlockStatus.Current;
        public bool IsDone => Status == BlockStatus.Done;
        public bool ShowNumber => Status != BlockStatus.Done;
        public bool ShowChrono => IsDuration && Status == BlockStatus.Upcoming;
    }
}
