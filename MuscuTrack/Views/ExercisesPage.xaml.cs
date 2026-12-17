using MuscuTrack.ViewModels;

namespace MuscuTrack.Views
{
    public partial class ExercisesPage : ContentPage
    {
        private readonly ExercisesViewModel _viewModel;

        public ExercisesPage(ExercisesViewModel viewModel)
        {
            InitializeComponent();
            BindingContext = _viewModel = viewModel;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await _viewModel.LoadAsync();
        }
    }
}
