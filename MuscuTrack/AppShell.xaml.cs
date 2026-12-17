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
        }
    }
}
