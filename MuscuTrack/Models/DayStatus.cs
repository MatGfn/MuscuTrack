namespace MuscuTrack.Models
{
    public enum DayStatus
    {
        Done,
        Today,
        Planned,
        Rest,
        Missed // planned in the past but not done: shown like Rest (no trigger)
    }
}
