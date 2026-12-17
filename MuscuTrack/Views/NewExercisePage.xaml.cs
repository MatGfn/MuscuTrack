using MuscuTrack.ViewModels;

namespace MuscuTrack.Views
{
    public partial class NewExercisePage : ContentPage
    {
        public NewExercisePage(NewExerciseViewModel viewModel)
        {
            InitializeComponent();
            BindingContext = viewModel;
        }
    }
}
