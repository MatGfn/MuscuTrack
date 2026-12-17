namespace MuscuTrack.Models
{
    // One row of the exercise library: display data only, built from an Exercise.
    public class ExerciseListItem
    {
        public int Id { get; init; }
        public string Name { get; init; } = "";
        public string NameEn { get; init; } = "";
        public string Subtitle { get; init; } = "";   // "Pectoraux · Barre"
        public bool IsCustom { get; init; }
        public bool IsTranslated { get; init; }
        public string[] MuscleKeys { get; init; } = [];
        public ImageSource? Thumbnail { get; init; }
    }
}
