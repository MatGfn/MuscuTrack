using MuscuTrack.ViewModels;

namespace MuscuTrack.Views
{
    public partial class ProfilePage : ContentPage
    {
        private readonly ProfileViewModel _viewModel;
        private bool _loaded;

        public ProfilePage(ProfileViewModel viewModel)
        {
            InitializeComponent();
            BindingContext = _viewModel = viewModel;
        }

        // Load once: OnAppearing runs again after the prompts, and would undo the unsaved changes
        protected override async void OnAppearing()
        {
            base.OnAppearing();
            if (_loaded)
                return;
            _loaded = true;
            await _viewModel.LoadAsync();
        }
    }
}
