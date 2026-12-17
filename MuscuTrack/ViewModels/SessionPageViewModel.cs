using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MuscuTrack.Services;

namespace MuscuTrack.ViewModels
{
    // Base of the workout screens that show the rest pill (Controls/RestPill).
    // The timer belongs to WorkoutSession; this class only displays it.
    public abstract partial class SessionPageViewModel : ObservableObject
    {
        protected readonly WorkoutSession Session;

        protected SessionPageViewModel(WorkoutSession session)
        {
            Session = session;
        }

        [ObservableProperty] public partial string RestText { get; set; } = "";
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsCounterVisible))]
        public partial bool IsRestVisible { get; set; }

        // What a page shows in place of the rest pill when there is no rest
        public bool IsCounterVisible => !IsRestVisible;
        [ObservableProperty] public partial bool IsRestOver { get; set; }

        public void Attach()
        {
            Session.Tick += OnSessionTick;
            UpdateRest();
        }

        // Unsubscribe: otherwise the singleton keeps this ViewModel (and its page) alive
        public virtual void Detach() => Session.Tick -= OnSessionTick;

        private void OnSessionTick(object? sender, EventArgs e)
        {
            UpdateRest();
            OnTick();
        }

        // Called every second (elapsed time, etc.)
        protected virtual void OnTick() { }

        private void UpdateRest()
        {
            IsRestOver = Session.RestOver;
            IsRestVisible = Session.IsResting || Session.RestOver;
            int s = Session.RestRemainingSeconds;
            RestText = Session.IsResting ? $"Repos {s / 60}:{s % 60:00}" : "Repos terminé";
        }

        // Tap on the rest pill: skip the rest
        [RelayCommand]
        private void SkipRest() => Session.SkipRest();

        [RelayCommand]
        private Task GoBackAsync() => Shell.Current.GoToAsync("..");
    }
}
