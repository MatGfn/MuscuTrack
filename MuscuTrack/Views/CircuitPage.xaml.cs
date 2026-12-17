using MuscuTrack.ViewModels;

namespace MuscuTrack.Views
{
    public partial class CircuitPage : ContentPage
    {
        private readonly CircuitViewModel _viewModel;

        public CircuitPage(CircuitViewModel viewModel)
        {
            InitializeComponent();
            BindingContext = _viewModel = viewModel;
        }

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
