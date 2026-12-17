namespace MuscuTrack.Models
{
    // A muscle label on the exercise detail page: primary muscles are highlighted.
    public record MuscleChip(string Label, bool IsPrimary);
}
