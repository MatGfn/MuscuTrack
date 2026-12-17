using SQLite;

namespace MuscuTrack.Models
{
    public enum CalorieMethod
    {
        Met,      // MET x weight x duration
        HeartRate // Keytel formula, heart rate from Health Connect
    }

    // A session actually done (history).
    public class Workout
    {
        [PrimaryKey, AutoIncrement]
        public int Id { get; set; }

        [Indexed]
        public DateTime Date { get; set; }

        // Program day it came from (null if the program changed or free session)
        public int? ProgramDayId { get; set; }

        // Copy of the session name: history stays right if the program is edited
        public string Name { get; set; } = "";

        public int DurationSeconds { get; set; }

        public int? Calories { get; set; }
        public CalorieMethod? CalorieMethod { get; set; }

        // Average heart rate during the workout (Health Connect), when known
        public int? AverageHeartRate { get; set; }
    }
}
