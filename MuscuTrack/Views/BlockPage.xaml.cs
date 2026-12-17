using MuscuTrack.ViewModels;

namespace MuscuTrack.Views
{
    public partial class BlockPage : ContentPage
    {
        public BlockPage(BlockViewModel viewModel)
        {
            InitializeComponent();
            BindingContext = viewModel;
        }
    }
}
