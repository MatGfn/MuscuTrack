using MuscuTrack.ViewModels;

namespace MuscuTrack.Views
{
    public partial class ProgramPage : ContentPage
    {
        private readonly ProgramViewModel _viewModel;

        public ProgramPage(ProgramViewModel viewModel)
        {
            InitializeComponent();
            BindingContext = _viewModel = viewModel;
        }

        // Reloaded each time: the program may have changed in the day page.
        protected override async void OnAppearing()
        {
            base.OnAppearing();
            await _viewModel.LoadAsync();
        }
    }
}
