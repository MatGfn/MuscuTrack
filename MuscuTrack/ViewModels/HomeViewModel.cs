using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using System.Text;
using MuscuTrack.Models;
using MuscuTrack.Services;

namespace MuscuTrack.ViewModels
{
    public partial class HomeViewModel : ObservableObject
    {
        public ObservableCollection<WeekDay> Days { get; } = new();

        public DateTime Today { get; } = DateTime.Today;

        // Fake data until the SQLite database exists (lesson 9).
        [ObservableProperty]
        public partial string TodayTitle { get; set; } = "Pectoraux & triceps";

        [ObservableProperty]
        public partial string TodayDetails { get; set; } = "4 exercices · environ 55 min";

        // Computed from Days in the constructor.
        public int SessionsDone { get; }
        public int SessionsPlanned { get; }

        // Fake data until the SQLite database exists (lesson 9).
        public int SessionsThisMonth { get; } = 7;
        public int WeekStreak { get; } = 5;

        public ObservableCollection<PersonalRecord> LatestRecords { get; } = new()
        {
            new PersonalRecord { ExerciseName = "Développé couché", Weight = 82.5, Reps = 5 },
            new PersonalRecord { ExerciseName = "Squat", Weight = 110, Reps = 5 }
        };

        private readonly DataService _dataService;

        public HomeViewModel(DataService dataService)
        {
            _dataService = dataService;

            var today = Today;
            int offset = ((int)today.DayOfWeek + 6 ) % 7 ;
            var monday = today.AddDays(-offset);
            string letters = "LMMJVSD";

            for(int i = 0; i < 7; i++)
            {
                var date = monday.AddDays(i);
                
                var day = new WeekDay
                {
                    Date = date,
                    Letter = letters[i].ToString(),
                    IsToday = date == today,
                    Status = GetStatus(date, today)
                };

                Days.Add(day);
            }

            SessionsDone = Days.Count(d => d.Status == DayStatus.Done);
            SessionsPlanned = Days.Count(d => d.Status != DayStatus.Rest);
        }

        // Called by HomePage.OnAppearing. Lesson 11 will build the screen from the database.
        public async Task LoadAsync()
        {
            var programDays = await _dataService.GetProgramDaysAsync();
            System.Diagnostics.Debug.WriteLine($"ProgramDay rows: {programDays.Count}");
        }

        // Fake weekly program until the SQLite database exists (lesson 9).
        private static DayStatus GetStatus(DateTime date, DateTime today)
        {
            bool isRestDay = date.DayOfWeek is DayOfWeek.Wednesday or DayOfWeek.Sunday;

            return date switch
            {
                _ when date == today => DayStatus.Today,
                _ when isRestDay => DayStatus.Rest,
                _ when date < today => DayStatus.Done,
                _ => DayStatus.Planned
            };
        }
    }
}
