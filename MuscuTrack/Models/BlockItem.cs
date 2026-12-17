namespace MuscuTrack.Models
{
    // One block in the day page (display model).
    public class BlockItem
    {
        public int Id { get; init; }
        public bool IsCircuit { get; init; }
        public string Title { get; init; } = "";   // exercise name, or circuit name
        public string Details { get; init; } = ""; // targets, or "4 tours · Burpees, Pompes..."
    }
}
