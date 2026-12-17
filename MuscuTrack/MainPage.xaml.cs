using MuscuTrack.ViewModels;

namespace MuscuTrack
{
    public partial class MainPage : ContentPage
    {
        public MainPage()
        {
            InitializeComponent();
            BindingContext = new HomeViewModel();
        }

        
    }
}
