namespace MuscuTrack.Services
{
    // Pure function (no MAUI): linked into MuscuTrack.Tests like CalorieCalculator.
    public static class AgeCalculator
    {
        // Full years between the birth date and today.
        // Not just "today.Year - birth.Year": one year less until this year's birthday.
        // Born on February 29: one year older on March 1 in a non-leap year.
        public static int YearsOld(DateTime birthDate, DateTime today)
        {
            int age = today.Year - birthDate.Year;
            if (birthDate.Date > today.Date.AddYears(-age))
                age--;
            return age;
        }
    }
}
