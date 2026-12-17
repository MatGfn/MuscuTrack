using System.Globalization;
using Microsoft.Extensions.Logging;
using MuscuTrack.Services;
using MuscuTrack.ViewModels;
using MuscuTrack.Views;

namespace MuscuTrack
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            // The app is French only: dates and numbers must not follow the phone language.
            var french = new CultureInfo("fr-FR");
            CultureInfo.DefaultThreadCurrentCulture = french;
            CultureInfo.DefaultThreadCurrentUICulture = french;
            CultureInfo.CurrentCulture = french;
            CultureInfo.CurrentUICulture = french;

            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("Inter_18pt-Regular.ttf", "InterRegular");
                    fonts.AddFont("Inter_18pt-SemiBold.ttf", "InterSemiBold");
                    fonts.AddFont("SpaceGrotesk-Bold.ttf", "SpaceGroteskBold");
                })
                .ConfigureMauiHandlers(handlers =>
                {
#if ANDROID
                    // Our Shell renderer: thin line above the tab bar
                    handlers.AddHandler<Shell, Platforms.Android.TabBarShellRenderer>();
#endif
                });

            // Dependency injection: the Shell asks the container for HomePage,
            // which receives its HomeViewModel in its constructor.
            // Singleton: one DataService (and one database connection) for the whole app.
            builder.Services.AddSingleton<DataService>();
            builder.Services.AddSingleton<WorkoutSession>(); // the workout in progress, shared by its pages
            // Transient: a new instance each time one is requested.
            builder.Services.AddTransient<HomeViewModel>();
            builder.Services.AddTransient<HomePage>();
            builder.Services.AddTransient<ProgramViewModel>();
            builder.Services.AddTransient<ProgramPage>();
            builder.Services.AddTransient<ProgramDayViewModel>();
            builder.Services.AddTransient<ProgramDayPage>();
            builder.Services.AddTransient<BlockViewModel>();
            builder.Services.AddTransient<BlockPage>();
            builder.Services.AddTransient<WorkoutViewModel>();
            builder.Services.AddTransient<WorkoutPage>();
            builder.Services.AddTransient<SetEntryViewModel>();
            builder.Services.AddTransient<SetEntryPage>();
            builder.Services.AddTransient<TimedSetViewModel>();
            builder.Services.AddTransient<TimedSetPage>();
            builder.Services.AddTransient<CircuitViewModel>();
            builder.Services.AddTransient<CircuitPage>();
            builder.Services.AddTransient<SummaryViewModel>();
            builder.Services.AddTransient<SummaryPage>();
            builder.Services.AddTransient<HistoryViewModel>();
            builder.Services.AddTransient<HistoryPage>();
            builder.Services.AddSingleton<ProfileSettings>();
#if ANDROID
            builder.Services.AddSingleton<IHeartRateSource, Platforms.Android.HealthConnectHeartRate>();
#else
            builder.Services.AddSingleton<IHeartRateSource, NoHeartRateSource>();
#endif
            builder.Services.AddTransient<ProfileViewModel>();
            builder.Services.AddTransient<ProfilePage>();
            builder.Services.AddTransient<ExercisesViewModel>();
            builder.Services.AddTransient<ExercisesPage>();
            builder.Services.AddTransient<ExerciseDetailViewModel>();
            builder.Services.AddTransient<ExerciseDetailPage>();
            builder.Services.AddTransient<NewExerciseViewModel>();
            builder.Services.AddTransient<NewExercisePage>();

            // Handler customization: removes the Android underline of every Entry
            // (the native EditText draws it; MAUI has no property for it).
            Microsoft.Maui.Handlers.EntryHandler.Mapper.AppendToMapping("NoUnderline", (handler, view) =>
            {
#if ANDROID
                handler.PlatformView.BackgroundTintList =
                    Android.Content.Res.ColorStateList.ValueOf(Android.Graphics.Color.Transparent);
#endif
            });
            // Same for the Picker (also an EditText on Android)
            Microsoft.Maui.Handlers.PickerHandler.Mapper.AppendToMapping("NoUnderline", (handler, view) =>
            {
#if ANDROID
                handler.PlatformView.BackgroundTintList =
                    Android.Content.Res.ColorStateList.ValueOf(Android.Graphics.Color.Transparent);
#endif
            });

#if DEBUG
    		builder.Logging.AddDebug();
#endif

            return builder.Build();
        }
    }
}
