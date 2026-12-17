using MuscuTrack.ViewModels;

namespace MuscuTrack.Views
{
    public partial class ProgramDayPage : ContentPage
    {
        private readonly ProgramDayViewModel _viewModel;

        public ProgramDayPage(ProgramDayViewModel viewModel)
        {
            InitializeComponent();
            BindingContext = _viewModel = viewModel;
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await _viewModel.LoadAsync();
        }

        // Back button, Android back gesture or opening a block: the name is saved in every case.
        protected override async void OnDisappearing()
        {
            base.OnDisappearing();
            await _viewModel.SaveAsync();
        }
    }
}
