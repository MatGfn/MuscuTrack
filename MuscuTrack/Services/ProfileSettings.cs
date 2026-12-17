namespace MuscuTrack.Services
{
    public enum CalorieMode { Automatic, HeartRate, Met }

    // Small settings kept with Preferences (key/value store of the app, like WPF's Settings).
    // The body weight is not here: it has a history, in the WeightEntry table.
    public class ProfileSettings
    {
        private const string BirthDateKey = "profile_birth_date";
        private const string LegacyAgeKey = "profile_age"; // before the birth date: an age typed in

        private const string IsMaleKey = "profile_is_male";
        private const string CalorieModeKey = "profile_calorie_mode";

        // Preferences stores a DateTime directly
        public DateTime? BirthDate
        {
            get => Preferences.Default.ContainsKey(BirthDateKey) ? Preferences.Default.Get(BirthDateKey, DateTime.MinValue) : null;
            set
            {
                if (value is null)
                {
                    Preferences.Default.Remove(BirthDateKey);
                    return;
                }
                Preferences.Default.Set(BirthDateKey, value.Value.Date);
                Preferences.Default.Remove(LegacyAgeKey); // no longer needed
            }
        }

        // Age typed in before the birth date existed (fallback until a date is chosen)
        public int? LegacyAge =>
            Preferences.Default.ContainsKey(LegacyAgeKey) ? Preferences.Default.Get(LegacyAgeKey, 0) : null;

        // Always up to date: computed from the birth date on each read
        public int? Age => BirthDate is DateTime birth ? AgeCalculator.YearsOld(birth, DateTime.Today) : LegacyAge;

        public bool? IsMale
        {
            get => Preferences.Default.ContainsKey(IsMaleKey) ? Preferences.Default.Get(IsMaleKey, true) : null;
            set
            {
                if (value is null) Preferences.Default.Remove(IsMaleKey);
                else Preferences.Default.Set(IsMaleKey, value.Value);
            }
        }

        // Stored as text: readable, and safe if the enum order changes
        public CalorieMode CalorieMode
        {
            get => Enum.TryParse(Preferences.Default.Get(CalorieModeKey, nameof(CalorieMode.Automatic)), out CalorieMode mode)
                ? mode
                : CalorieMode.Automatic;
            set => Preferences.Default.Set(CalorieModeKey, value.ToString());
        }
    }
}
