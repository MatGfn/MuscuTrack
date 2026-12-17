using Android.Graphics.Drawables;
using Google.Android.Material.BottomNavigation;
using Microsoft.Maui.Controls.Handlers.Compatibility;
using Microsoft.Maui.Controls.Platform;
using Microsoft.Maui.Controls.Platform.Compatibility;
using Microsoft.Maui.Platform;

namespace MuscuTrack.Platforms.Android
{
    // Shell on Android draws its tab bar with a native BottomNavigationView.
    // To add the thin line above it (mockup), we give Shell our own "appearance tracker".
    public class TabBarShellRenderer : ShellRenderer
    {
        protected override IShellBottomNavViewAppearanceTracker CreateBottomNavViewAppearanceTracker(ShellItem shellItem) =>
            new TopLineAppearanceTracker(this, shellItem);
    }

    internal class TopLineAppearanceTracker : ShellBottomNavViewAppearanceTracker
    {
        public TopLineAppearanceTracker(IShellContext context, ShellItem item) : base(context, item)
        {
        }

        public override void SetAppearance(BottomNavigationView bottomView, IShellAppearanceElement appearance)
        {
            base.SetAppearance(bottomView, appearance);

            // Two layers: the line color, then the background drawn 1 dp lower
            var resources = Microsoft.Maui.Controls.Application.Current!.Resources;
            var line = new ColorDrawable(((Color)resources["ButtonSecondary"]).ToPlatform());
            var background = new ColorDrawable(((Color)resources["Background"]).ToPlatform());
            var layers = new LayerDrawable([line, background]);
            int onePixelDp = (int)Math.Max(1, bottomView.Context!.Resources!.DisplayMetrics!.Density);
            layers.SetLayerInset(1, 0, onePixelDp, 0, 0);
            bottomView.Background = layers;
        }
    }
}
