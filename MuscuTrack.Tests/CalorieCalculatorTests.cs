using MuscuTrack.Services;

namespace MuscuTrack.Tests
{
    public class CalorieCalculatorTests
    {
        [Fact]
        public void Kcal_is_met_times_weight_times_hours()
        {
            // 3.5 MET x 80 kg x 1 h = 280 kcal
            Assert.Equal(280, CalorieCalculator.Kcal(3.5, 80, 3600), precision: 6);
        }

        [Theory]
        [InlineData(10.0, CalorieCalculator.StrengthMet)]
        [InlineData(8.0, CalorieCalculator.StrengthMet)]
        [InlineData(6.0, CalorieCalculator.HeavyStrengthMet)]
        [InlineData(3.0, CalorieCalculator.HeavyStrengthMet)]
        [InlineData(null, CalorieCalculator.StrengthMet)]   // timed exercise: no reps
        public void Standard_met_depends_on_the_reps(double? averageReps, double expected)
        {
            Assert.Equal(expected, CalorieCalculator.StandardMet(averageReps));
        }

        [Theory]
        [InlineData(0, 7.5)]
        [InlineData(15, 7.5)]
        [InlineData(30, 6.0)]
        [InlineData(60, 5.0)]
        public void Circuit_met_depends_on_the_rest(int restSeconds, double expected)
        {
            Assert.Equal(expected, CalorieCalculator.CircuitMet(restSeconds));
        }

        [Fact]
        public void Standard_block_counts_work_and_rests_between_sets()
        {
            // 4 sets x 40 s + 3 rests x 90 s = 430 s
            Assert.Equal(430, CalorieCalculator.StandardSeconds(4, 0, 90));
        }

        [Fact]
        public void Standard_timed_block_uses_the_held_time()
        {
            // plank: 60 + 45 + 45 s held, 2 rests x 60 s = 270 s
            Assert.Equal(270, CalorieCalculator.StandardSeconds(3, 150, 60));
        }

        [Fact]
        public void Circuit_counts_rests_inside_and_between_rounds()
        {
            // 2 rounds of 4 exercises (8 sets, one 30 s plank per round):
            // work 6 x 40 + 60 = 300, rests 6 x 15 = 90 inside the rounds, 1 x 90 between = 480 s
            Assert.Equal(480, CalorieCalculator.CircuitSeconds(8, 2, 60, 6, 15, 90));
        }

        [Fact]
        public void Nothing_done_means_no_time()
        {
            Assert.Equal(0, CalorieCalculator.StandardSeconds(0, 0, 90));
            Assert.Equal(0, CalorieCalculator.CircuitSeconds(0, 0, 0, 0, 15, 90));
        }

        [Fact]
        public void Total_spreads_the_real_duration_over_the_blocks()
        {
            // Estimated 30 min of strength + 10 min of circuit, done in 60 min:
            // scale 1.5 -> 45 min at 3.5 and 15 min at 7.5, for 80 kg
            var blocks = new[] { new BlockEffort(3.5, 1800), new BlockEffort(7.5, 600) };
            double expected = 3.5 * 80 * 0.75 + 7.5 * 80 * 0.25; // 210 + 150 = 360
            Assert.Equal((int)expected, CalorieCalculator.Total(blocks, 80, 3600));
        }

        [Fact]
        public void Total_is_zero_without_duration_weight_or_blocks()
        {
            var blocks = new[] { new BlockEffort(3.5, 600) };
            Assert.Equal(0, CalorieCalculator.Total(blocks, 80, 0));
            Assert.Equal(0, CalorieCalculator.Total(blocks, 0, 3600));
            Assert.Equal(0, CalorieCalculator.Total([], 80, 3600));
        }
    }
}
