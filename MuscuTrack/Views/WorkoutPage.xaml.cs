using MuscuTrack.ViewModels;

namespace MuscuTrack.Views
{
    public partial class WorkoutPage : ContentPage
    {
        private readonly WorkoutViewModel _viewModel;

        public WorkoutPage(WorkoutViewModel viewModel)
        {
            InitializeComponent();
            BindingContext = _viewModel = viewModel;
        }

        // Reloaded each time: sets entered on the next screens change the states.
        protected override async void OnAppearing()
        {
            base.OnAppearing();
            _viewModel.Attach();
            await _viewModel.LoadAsync();
        }

        protected override void OnDisappearing()
        {
            base.OnDisappearing();
            _viewModel.Detach();
        }
    }
}
