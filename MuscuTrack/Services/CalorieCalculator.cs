namespace MuscuTrack.Services
{
    // Effort of one block of a workout: its MET and an estimate of the time spent on it.
    public record BlockEffort(double Met, int EstimatedSeconds);

    // Calories with the MET method. Pure C# (no MAUI): tested by MuscuTrack.Tests.
    // kcal = MET x weight (kg) x duration (h), block by block.
    // MET values: Compendium of Physical Activities 2024.
    public static class CalorieCalculator
    {
        public const double StrengthMet = 3.5;       // classic strength training, 8-15 reps
        public const double HeavyStrengthMet = 6.0;  // heavy sets (6 reps or less)
        public const double DefaultWorkSeconds = 40; // time of a set of repetitions

        public static double Kcal(double met, double weightKg, double seconds) =>
            met * weightKg * seconds / 3600.0;

        // Standard block: heavy when the average of the reps done is 6 or less
        public static double StandardMet(double? averageReps) =>
            averageReps is > 0 and <= 6 ? HeavyStrengthMet : StrengthMet;

        // Circuit: the shorter the rest between exercises, the more intense
        public static double CircuitMet(int restBetweenExercisesSeconds) => restBetweenExercisesSeconds switch
        {
            <= 15 => 7.5,
            <= 30 => 6.0,
            _ => 5.0
        };

        // Standard block: work of each set + a rest between two sets
        public static int StandardSeconds(int setCount, int totalHeldSeconds, int restBetweenSetsSeconds)
        {
            if (setCount <= 0)
                return 0;
            double work = totalHeldSeconds > 0 ? totalHeldSeconds : setCount * DefaultWorkSeconds;
            return (int)Math.Round(work + (setCount - 1) * restBetweenSetsSeconds);
        }

        // Circuit (setCount = exercises done, all rounds together): work, rest between
        // exercises inside a round, rest between rounds
        public static int CircuitSeconds(int setCount, int roundCount, int totalHeldSeconds, int repsExerciseCount,
                                         int restBetweenExercisesSeconds, int restBetweenRoundsSeconds)
        {
            if (setCount <= 0 || roundCount <= 0)
                return 0;
            double work = totalHeldSeconds + repsExerciseCount * DefaultWorkSeconds;
            double rests = (setCount - roundCount) * restBetweenExercisesSeconds   // inside each round
                         + (roundCount - 1) * restBetweenRoundsSeconds;
            return (int)Math.Round(work + Math.Max(0, rests));
        }

        // Keytel et al. (2005): energy from the average heart rate, weight, age and sex.
        // Gives kJ per minute; / 4.184 for kcal.
        public static int Keytel(double averageHeartRate, double weightKg, int age, bool isMale, int seconds)
        {
            if (averageHeartRate <= 0 || weightKg <= 0 || age <= 0 || seconds <= 0)
                return 0;
            double kjPerMinute = isMale
                ? -55.0969 + 0.6309 * averageHeartRate + 0.1988 * weightKg + 0.2017 * age
                : -20.4022 + 0.4472 * averageHeartRate - 0.1263 * weightKg + 0.074 * age;
            double kcal = Math.Max(0, kjPerMinute) / 4.184 * seconds / 60.0;
            return (int)Math.Round(kcal);
        }

        // Total of the workout. The estimated times are scaled so that they add up to the real
        // duration (moving between machines, set-up... are shared between the blocks).
        public static int Total(IReadOnlyList<BlockEffort> blocks, double weightKg, int workoutSeconds)
        {
            double estimated = blocks.Sum(b => b.EstimatedSeconds);
            if (estimated <= 0 || workoutSeconds <= 0 || weightKg <= 0)
                return 0;

            double scale = workoutSeconds / estimated;
            double kcal = blocks.Sum(b => Kcal(b.Met, weightKg, b.EstimatedSeconds * scale));
            return (int)Math.Round(kcal);
        }
    }
}
