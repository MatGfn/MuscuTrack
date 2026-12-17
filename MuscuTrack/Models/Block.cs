using SQLite;

namespace MuscuTrack.Models
{
    public enum BlockType
    {
        Standard, // one exercise, sets x reps
        Circuit   // several exercises chained, repeated for N rounds
    }

    // A part of a session: a standard exercise or a circuit.
    public class Block
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }

        [Indexed]
        public int ProgramDayId { get; set; }

        // Order in the session ("Order" is a reserved SQL word)
        public int Position { get; set; }

        public BlockType BlockType { get; set; }

        // Circuit only
        public string? Name { get; set; } // e.g. "Circuit finisher"
        public int Rounds { get; set; } = 1;
        public int RestBetweenExercisesSeconds { get; set; }
        public int RestBetweenRoundsSeconds { get; set; }
    }
}
