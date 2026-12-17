using SQLite;

namespace MuscuTrack.Models
{
    // User body weight history (profile, calories).
    public class WeightEntry
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }

        [Indexed]
        public DateTime Date { get; set; }

        public double WeightKg { get; set; }
    }
}
