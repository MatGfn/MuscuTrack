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

        // Fake data until lesson 11c.
        public int SessionsThisMonth { get; } = 7;
        public int WeekStreak { get; } = 5;

        public ObservableCollection<PersonalRecord> LatestRecords { get; } = new()
        {
            new PersonalRecord { ExerciseName = "Développé couché", Weight = 82.5, Reps = 5 },
            new PersonalRecord { ExerciseName = "Squat", Weight = 110, Reps = 5 }
        };

        // Called by HomePage.OnAppearing: reloads everything from the database.
        public async Task LoadAsync()
        {
            var programDays = (await _dataService.GetProgramDaysAsync())
                .ToDictionary(d => d.DayOfWeek);

            int offset = ((int)Today.DayOfWeek + 6) % 7;
            var monday = Today.AddDays(-offset);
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
