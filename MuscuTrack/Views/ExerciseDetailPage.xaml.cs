using MuscuTrack.ViewModels;

namespace MuscuTrack.Views
{
    public partial class ExerciseDetailPage : ContentPage
    {
        public ExerciseDetailPage(ExerciseDetailViewModel viewModel)
        {
            InitializeComponent();
            BindingContext = viewModel;
        }
    }
}
