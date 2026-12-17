namespace MuscuTrack.Services
{
    public static class DateHelper
    {
        // Monday of the week containing date
        public static DateTime StartOfWeek(DateTime date) =>
            date.Date.AddDays(-(((int)date.DayOfWeek + 6) % 7));

        // Monday first: Monday = 0 ... Sunday = 6
        public static int MondayIndex(DayOfWeek day) => ((int)day + 6) % 7;
    }
}
