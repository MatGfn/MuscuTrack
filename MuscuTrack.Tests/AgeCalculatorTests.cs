using MuscuTrack.Services;

namespace MuscuTrack.Tests
{
    public class AgeCalculatorTests
    {
        [Theory]
        [InlineData("1988-12-17", "2026-12-17", 38)] // birthday today
        [InlineData("1988-12-18", "2026-12-17", 37)] // birthday tomorrow
        [InlineData("1988-01-01", "2026-12-17", 38)] // birthday passed
        [InlineData("1988-12-31", "2026-01-01", 37)] // across the new year
        [InlineData("2000-02-29", "2027-02-28", 26)] // leap day, non-leap year: not yet
        [InlineData("2000-02-29", "2027-03-01", 27)]
        [InlineData("2000-02-29", "2028-02-29", 28)] // leap year: on the day
        public void Years_old(string birth, string today, int expected)
        {
            Assert.Equal(expected, AgeCalculator.YearsOld(DateTime.Parse(birth), DateTime.Parse(today)));
        }

        [Fact]
        public void Time_of_day_is_ignored()
        {
            Assert.Equal(38, AgeCalculator.YearsOld(new DateTime(1988, 12, 17, 23, 0, 0), new DateTime(2026, 12, 17, 8, 0, 0)));
        }
    }
}
