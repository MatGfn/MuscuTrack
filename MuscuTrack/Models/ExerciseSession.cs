namespace MuscuTrack.Models
{
    // The sets of one exercise done during one workout (history of an exercise).
    public record ExerciseSession(DateTime Date, List<ExerciseSet> Sets);
}
