namespace MuscuTrack.Services
{
    // Where exercise photos come from: GitHub for the library, the phone for custom ones.
    public static class ExerciseImages
    {
        private const string BaseUrl = "https://raw.githubusercontent.com/yuhonas/free-exercise-db/main/exercises/";

        // Downloaded once, then read from the phone's cache for 30 days.
        private static readonly TimeSpan CacheValidity = TimeSpan.FromDays(30);

        public static ImageSource? GetSource(string? path, bool isCustom)
        {
            if (string.IsNullOrEmpty(path))
                return null;

            if (isCustom)
                return ImageSource.FromFile(path);

            return new UriImageSource
            {
                Uri = new Uri(BaseUrl + path),
                CachingEnabled = true,
                CacheValidity = CacheValidity
            };
        }
    }
}
