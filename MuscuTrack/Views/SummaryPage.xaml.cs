using MuscuTrack.ViewModels;

namespace MuscuTrack.Views
{
    public partial class SummaryPage : ContentPage
    {
        public SummaryPage(SummaryViewModel viewModel)
        {
            InitializeComponent();
            BindingContext = viewModel;
        }
    }
}
