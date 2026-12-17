namespace MuscuTrack
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();

            // Pages outside the tab bar, opened with Shell.Current.GoToAsync("exercise?id=...")
            Routing.RegisterRoute("exercise", typeof(Views.ExerciseDetailPage));
            Routing.RegisterRoute("newexercise", typeof(Views.NewExercisePage));
            Routing.RegisterRoute("programday", typeof(Views.ProgramDayPage));
            Routing.RegisterRoute("block", typeof(Views.BlockPage));
            Routing.RegisterRoute("workout", typeof(Views.WorkoutPage));
            Routing.RegisterRoute("logset", typeof(Views.SetEntryPage));
            Routing.RegisterRoute("timedset", typeof(Views.TimedSetPage));
            Routing.RegisterRoute("circuit", typeof(Views.CircuitPage));
            Routing.RegisterRoute("summary", typeof(Views.SummaryPage));
            Routing.RegisterRoute("profile", typeof(Views.ProfilePage));
            Routing.RegisterRoute("pickexercise", typeof(Views.ExercisesPage)); // same page, "pick" mode
        }
    }
}
