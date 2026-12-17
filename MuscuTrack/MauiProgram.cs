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
                });

            // Dependency injection: the Shell asks the container for HomePage,
            // which receives its HomeViewModel in its constructor.
            // Singleton: one DataService (and one database connection) for the whole app.
            builder.Services.AddSingleton<DataService>();
            // Transient: a new instance each time one is requested.
            builder.Services.AddTransient<HomeViewModel>();
            builder.Services.AddTransient<HomePage>();

#if DEBUG
    		builder.Logging.AddDebug();
#endif

            return builder.Build();
        }
    }
}
