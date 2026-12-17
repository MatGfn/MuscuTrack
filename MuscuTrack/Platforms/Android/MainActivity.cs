using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;

namespace MuscuTrack
{
    // Name: a stable Java name, used by the Health Connect activity-alias in AndroidManifest.xml
    [Activity(Name = "com.companyname.muscutrack.MainActivity", Theme = "@style/Maui.SplashTheme", MainLauncher = true, LaunchMode = LaunchMode.SingleTop, ConfigurationChanges = ConfigChanges.ScreenSize | ConfigChanges.Orientation | ConfigChanges.UiMode | ConfigChanges.ScreenLayout | ConfigChanges.SmallestScreenSize | ConfigChanges.Density)]
    public class MainActivity : MauiAppCompatActivity
    {
        // Answer of the Health Connect permission screen
        protected override void OnActivityResult(int requestCode, Result resultCode, Intent? data)
        {
            base.OnActivityResult(requestCode, resultCode, data);
            Platforms.Android.HealthConnectHeartRate.OnActivityResult(requestCode);
        }
    }
}
