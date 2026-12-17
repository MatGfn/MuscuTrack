namespace MuscuTrack.Services
{
    public enum CalorieMode { Automatic, HeartRate, Met }

    // Small settings kept with Preferences (key/value store of the app, like WPF's Settings).
    // The body weight is not here: it has a history, in the WeightEntry table.
    public class ProfileSettings
    {
        private const string AgeKey = "profile_age";
        private const string IsMaleKey = "profile_is_male";
        private const string CalorieModeKey = "profile_calorie_mode";

        public int? Age
        {
            get => Preferences.Default.ContainsKey(AgeKey) ? Preferences.Default.Get(AgeKey, 0) : null;
            set
            {
                if (value is null) Preferences.Default.Remove(AgeKey);
                else Preferences.Default.Set(AgeKey, value.Value);
            }
        }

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
