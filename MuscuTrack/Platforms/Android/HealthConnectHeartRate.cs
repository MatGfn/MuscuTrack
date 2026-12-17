using Android.Content;
using Android.Runtime;
using AndroidX.Health.Connect.Client;
using AndroidX.Health.Connect.Client.Records;
using AndroidX.Health.Connect.Client.Records.Metadata;
using AndroidX.Health.Connect.Client.Request;
using AndroidX.Health.Connect.Client.Response;
using AndroidX.Health.Connect.Client.Time;
using Kotlin.Coroutines;
using MuscuTrack.Services;

namespace MuscuTrack.Platforms.Android
{
    // Heart rate read from Health Connect (Samsung Health, a watch... write their data there).
    // The library is written in Kotlin: its "suspend" functions take a Continuation
    // (a callback) instead of returning a Task. KotlinTask turns them into Tasks.
    public class HealthConnectHeartRate : IHeartRateSource
    {
        public const string ReadHeartRate = "android.permission.health.READ_HEART_RATE";
        private const int PermissionRequestCode = 4242;
        private static TaskCompletionSource<bool>? _permissionRequest;

        private static Context Context => Platform.AppContext;

        public async Task<HeartRateStatus> GetStatusAsync()
        {
            if (HealthConnectClient.GetSdkStatus(Context) != HealthConnectClient.SdkAvailable)
                return HeartRateStatus.Unavailable;
            return await HasPermissionAsync() ? HeartRateStatus.Ready : HeartRateStatus.NeedsPermission;
        }

        private static async Task<bool> HasPermissionAsync()
        {
            var client = HealthConnectClient.GetOrCreate(Context);
            var granted = await KotlinTask.Run(c => client.PermissionController.GetGrantedPermissions(c));
            var set = granted?.JavaCast<Java.Util.ISet>();
            return set is not null && set.Contains(new Java.Lang.String(ReadHeartRate));
        }

        // Android 14+: health permissions are ordinary runtime permissions, asked with MAUI's
        // Permissions API (custom permission below). Before: the Health Connect app's screen.
        public async Task<bool> RequestPermissionAsync()
        {
            if (OperatingSystem.IsAndroidVersionAtLeast(34))
            {
                await Permissions.RequestAsync<HeartRatePermission>();
                return await HasPermissionAsync();
            }

            var activity = Platform.CurrentActivity;
            if (activity is null)
                return false;
            try
            {
                var contract = PermissionController.CreateRequestPermissionResultContract();
                var permissions = new Java.Util.HashSet();
                permissions.Add(new Java.Lang.String(ReadHeartRate));
                var intent = contract.CreateIntent(activity, permissions);
                _permissionRequest = new TaskCompletionSource<bool>();
                activity.StartActivityForResult(intent, PermissionRequestCode);
                await _permissionRequest.Task;
            }
            catch (Java.Lang.Exception)
            {
                return false; // not tested: the phone runs Android 17
            }
            return await HasPermissionAsync();
        }

        // Called by MainActivity.OnActivityResult
        public static void OnActivityResult(int requestCode)
        {
            if (requestCode == PermissionRequestCode)
                _permissionRequest?.TrySetResult(true);
        }

        public async Task<IReadOnlyList<(DateTime Time, int Bpm)>> ReadAsync(DateTime from, DateTime to)
        {
            var client = HealthConnectClient.GetOrCreate(Context);
            var filter = TimeRangeFilter.Between(ToInstant(from), ToInstant(to));
            var type = Kotlin.Jvm.JvmClassMappingKt.GetKotlinClass(Java.Lang.Class.FromType(typeof(HeartRateRecord)));
            var request = new ReadRecordsRequest(type, filter, new List<DataOrigin>(), true, 1000, null);

            var response = (await KotlinTask.Run(c => client.ReadRecords(request, c)))?.JavaCast<ReadRecordsResponse>();
            var samples = new List<(DateTime, int)>();
            if (response is null)
                return samples;
            foreach (var record in response.Records)
            {
                if (record is not HeartRateRecord heartRate)
                    continue;
                foreach (var sample in heartRate.Samples)
                    samples.Add((FromInstant(sample.Time), (int)sample.BeatsPerMinute));
            }
            return samples;
        }

        private static Java.Time.Instant ToInstant(DateTime local) =>
            Java.Time.Instant.OfEpochMilli(new DateTimeOffset(local).ToUnixTimeMilliseconds())!;

        private static DateTime FromInstant(Java.Time.Instant instant) =>
            DateTimeOffset.FromUnixTimeMilliseconds(instant.ToEpochMilli()).LocalDateTime;
    }

    // Custom MAUI permission: Permissions.RequestAsync<HeartRatePermission>()
    public class HeartRatePermission : Permissions.BasePlatformPermission
    {
        public override (string androidPermission, bool isRuntime)[] RequiredPermissions =>
            [(HealthConnectHeartRate.ReadHeartRate, true)];
    }

    // Bridge Kotlin coroutine -> Task: the Continuation completes a TaskCompletionSource.
    internal class KotlinTask : Java.Lang.Object, IContinuation
    {
        private readonly TaskCompletionSource<Java.Lang.Object?> _tcs = new();

        public ICoroutineContext Context => EmptyCoroutineContext.Instance;

        public void ResumeWith(Java.Lang.Object result)
        {
            // A failure arrives as a kotlin.Result$Failure (not bound in C#): read its "exception" field
            if (result?.Class.Name == "kotlin.Result$Failure")
            {
                var field = result.Class.GetDeclaredField("exception");
                field.Accessible = true;
                var error = field.Get(result)?.JavaCast<Java.Lang.Throwable>();
                _tcs.TrySetException(new Exception(error?.Message ?? "Health Connect error"));
            }
            else
            {
                _tcs.TrySetResult(result);
            }
        }

        // The function either returns its result at once, or COROUTINE_SUSPENDED and calls ResumeWith later
        public static Task<Java.Lang.Object?> Run(Func<IContinuation, Java.Lang.Object?> call)
        {
            var continuation = new KotlinTask();
            var direct = call(continuation);
            if (direct is not null && direct != Kotlin.Coroutines.Intrinsics.IntrinsicsKt.COROUTINE_SUSPENDED)
                return Task.FromResult<Java.Lang.Object?>(direct);
            return continuation._tcs.Task;
        }
    }
}
