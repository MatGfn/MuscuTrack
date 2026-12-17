namespace MuscuTrack.Models
{
    // One line of "CE TOUR": done (check), current (dot) or to do
    public record CircuitStepItem(string Name, string Target, bool IsDone, bool IsCurrent)
    {
        public bool IsUpcoming => !IsDone && !IsCurrent;
    }
}
