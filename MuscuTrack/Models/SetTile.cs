namespace MuscuTrack.Models
{
    // One set of a timed exercise: "SÉRIE 1" / "62 s", "en cours" or "—"
    public record SetTile(string Label, string Value, bool IsCurrent, bool IsPending);
}
