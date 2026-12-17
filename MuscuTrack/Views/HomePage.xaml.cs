using MuscuTrack.ViewModels;

namespace MuscuTrack.Views
{
    public partial class HomePage : ContentPage
    {
        public HomePage()
        {
            InitializeComponent();
            BindingContext = new HomeViewModel();
        }

        
    }
}
