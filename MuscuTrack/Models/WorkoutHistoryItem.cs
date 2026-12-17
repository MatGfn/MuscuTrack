namespace MuscuTrack.Models
{
    // A line of "SÉANCES RÉCENTES": "LUN" / "14" / "Pectoraux & triceps" / "52 min · 5 820 kg · ≈ 360 kcal"
    public record WorkoutHistoryItem(int Id, string ShortDay, int DayNumber, string Name, string Details, bool HasRecord);
}
