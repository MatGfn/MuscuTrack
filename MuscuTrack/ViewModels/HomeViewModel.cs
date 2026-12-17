using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MuscuTrack.Models;
using MuscuTrack.Services;

namespace MuscuTrack.ViewModels
{
    public partial class HomeViewModel : ObservableObject
    {
        private readonly DataService _dataService;

        public HomeViewModel(DataService dataService)
        {
            _dataService = dataService;
        }

        public ObservableCollection<WeekDay> Days { get; } = new();

        public DateTime Today { get; } = DateTime.Today;

        // Set by LoadAsync, after the page is displayed: they must notify the view.
        [ObservableProperty]
        public partial string TodayTitle { get; set; } = "";

        [ObservableProperty]
        public partial string TodayDetails { get; set; } = "";

        [ObservableProperty]
        public partial bool HasSessionToday { get; set; }

        [ObservableProperty]
        public partial string StartButtonText { get; set; } = "Démarrer la séance";

        [ObservableProperty]
        public partial int SessionsDone { get; set; }

        [ObservableProperty]
        public partial int SessionsPlanned { get; set; }

        [ObservableProperty]
        public partial int SessionsThisMonth { get; set; }

        [ObservableProperty]
        public partial int WeekStreak { get; set; }

        public ObservableCollection<PersonalRecord> LatestRecords { get; } = new();

        // Called by HomePage.OnAppearing: reloads everything from the database.
        // Today's workout already finished (duration saved): the button shows its summary
        private int? _finishedWorkoutId;

        [RelayCommand]
        private Task StartWorkoutAsync() => _finishedWorkoutId is int id
            ? Shell.Current.GoToAsync($"summary?id={id}&from=history")
            : Shell.Current.GoToAsync("workout");

        public async Task LoadAsync()
        {
            var programDays = (await _dataService.GetProgramDaysAsync())
                .ToDictionary(d => d.DayOfWeek);

            var monday = DateHelper.StartOfWeek(Today);
            var workouts = await _dataService.GetWorkoutsBetweenAsync(monday, monday.AddDays(7));

            // The week row
            Days.Clear();
            string letters = "LMMJVSD";
            for (int i = 0; i < 7; i++)
            {
                var date = monday.AddDays(i);
                bool isRest = !programDays.TryGetValue(date.DayOfWeek, out var programDay) || programDay.IsRest;
                bool isDone = workouts.Any(w => w.Date.Date == date);

                Days.Add(new WeekDay
                {
                    Date = date,
                    Letter = letters[i].ToString(),
                    IsToday = date == Today,
                    Status = GetStatus(date, isRest, isDone)
                });
            }

            SessionsDone = Days.Count(d => d.Status == DayStatus.Done);
            SessionsPlanned = programDays.Values.Count(p => !p.IsRest);

            // The "Today" card
            if (programDays.TryGetValue(Today.DayOfWeek, out var todayProgram) && !todayProgram.IsRest)
            {
                var (exerciseCount, minutes) = await _dataService.GetSessionSummaryAsync(todayProgram.Id);
                TodayTitle = todayProgram.Name!;
                TodayDetails = $"{exerciseCount} exercice{(exerciseCount > 1 ? "s" : "")} · environ {minutes} min";
                HasSessionToday = true;
                // A workout already saved today: resume it, or look at it once finished
                var todayWorkout = workouts.FirstOrDefault(w => w.Date.Date == Today && w.ProgramDayId == todayProgram.Id);
                _finishedWorkoutId = todayWorkout is { DurationSeconds: > 0 } ? todayWorkout.Id : null;
                StartButtonText = todayWorkout is null ? "Démarrer la séance"
                    : _finishedWorkoutId is null ? "Reprendre la séance"
                    : "Revoir la séance";
            }
            else
            {
                TodayTitle = "Repos";
                TodayDetails = "Pas de séance prévue aujourd'hui";
                HasSessionToday = false;
                _finishedWorkoutId = null;
            }

            // Stats
            var allWorkouts = await _dataService.GetAllWorkoutsAsync();
            var firstOfMonth = new DateTime(Today.Year, Today.Month, 1);
            SessionsThisMonth = allWorkouts.Count(w => w.Date >= firstOfMonth);
            WeekStreak = CountWeekStreak(allWorkouts);

            // Latest records
            LatestRecords.Clear();
            foreach (var record in await _dataService.GetLatestRecordsAsync(2))
                LatestRecords.Add(record);
        }

        // Consecutive weeks with at least one workout, going back in time.
        // The current week counts only if it already has a workout (it is not over yet).
        private int CountWeekStreak(List<Workout> workouts)
        {
            var activeWeeks = workouts.Select(w => DateHelper.StartOfWeek(w.Date)).ToHashSet();
            var week = DateHelper.StartOfWeek(Today);
            if (!activeWeeks.Contains(week))
                week = week.AddDays(-7);

            int streak = 0;
            while (activeWeeks.Contains(week))
            {
                streak++;
                week = week.AddDays(-7);
            }
            return streak;
        }

        private DayStatus GetStatus(DateTime date, bool isRest, bool isDone) => date switch
        {
            _ when isDone => DayStatus.Done,
            _ when date == Today => DayStatus.Today,
            _ when isRest => DayStatus.Rest,
            _ when date < Today => DayStatus.Missed,
            _ => DayStatus.Planned
        };

        [RelayCommand]
        private Task OpenProfileAsync() => Shell.Current.GoToAsync("profile");
    }
}
