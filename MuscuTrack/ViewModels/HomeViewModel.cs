using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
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
        public partial int SessionsDone { get; set; }

        [ObservableProperty]
        public partial int SessionsPlanned { get; set; }

        [ObservableProperty]
        public partial int SessionsThisMonth { get; set; }

        [ObservableProperty]
        public partial int WeekStreak { get; set; }

        public ObservableCollection<PersonalRecord> LatestRecords { get; } = new();

        // Called by HomePage.OnAppearing: reloads everything from the database.
        public async Task LoadAsync()
        {
            var programDays = (await _dataService.GetProgramDaysAsync())
                .ToDictionary(d => d.DayOfWeek);

            var monday = StartOfWeek(Today);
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
                TodayDetails = $"{exerciseCount} exercices · environ {minutes} min";
                HasSessionToday = true;
            }
            else
            {
                TodayTitle = "Repos";
                TodayDetails = "Pas de séance prévue aujourd'hui";
                HasSessionToday = false;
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

        // Monday of the week containing date
        private static DateTime StartOfWeek(DateTime date) =>
            date.Date.AddDays(-(((int)date.DayOfWeek + 6) % 7));

        // Consecutive weeks with at least one workout, going back in time.
        // The current week counts only if it already has a workout (it is not over yet).
        private int CountWeekStreak(List<Workout> workouts)
        {
            var activeWeeks = workouts.Select(w => StartOfWeek(w.Date)).ToHashSet();
            var week = StartOfWeek(Today);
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
    }
}
