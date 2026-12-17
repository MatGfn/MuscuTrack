namespace MuscuTrack.Models
{
    // A block of today's session with its exercises (loaded once at the start).
    public class SessionBlock
    {
        public required Block Block { get; init; }
        public required List<SessionExercise> Exercises { get; init; }

        public bool IsCircuit => Block.BlockType == BlockType.Circuit;
    }

    public record SessionExercise(BlockExercise Target, Exercise Exercise);
}
