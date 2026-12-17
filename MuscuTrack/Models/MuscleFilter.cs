namespace MuscuTrack.Models
{
    // A filter chip of the library ("Dos" = lats, middle back, lower back, traps).
    public class MuscleFilter
    {
        public string Label { get; init; } = "";

        // Empty = no filter ("Tous")
        public string[] Muscles { get; init; } = [];
    }
}
