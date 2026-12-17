using MuscuTrack.ViewModels;

namespace MuscuTrack.Views
{
    public partial class SetEntryPage : ContentPage
    {
        private readonly SetEntryViewModel _viewModel;

        public SetEntryPage(SetEntryViewModel viewModel)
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
