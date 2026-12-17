namespace MuscuTrack.Services
{
    public enum HeartRateStatus { Unavailable, NeedsPermission, Ready }

    // Heart rate from a watch. Android: Health Connect (Platforms/Android/HealthConnectHeartRate.cs).
    // Other platforms: NoHeartRateSource.
    public interface IHeartRateSource
    {
        Task<HeartRateStatus> GetStatusAsync();
        Task<bool> RequestPermissionAsync();

        // Every heart rate sample (bpm) between the two times, with its time
        Task<IReadOnlyList<(DateTime Time, int Bpm)>> ReadAsync(DateTime from, DateTime to);
    }

    public class NoHeartRateSource : IHeartRateSource
    {
        public Task<HeartRateStatus> GetStatusAsync() => Task.FromResult(HeartRateStatus.Unavailable);
        public Task<bool> RequestPermissionAsync() => Task.FromResult(false);
        public Task<IReadOnlyList<(DateTime Time, int Bpm)>> ReadAsync(DateTime from, DateTime to) =>
            Task.FromResult<IReadOnlyList<(DateTime, int)>>([]);
    }
}
