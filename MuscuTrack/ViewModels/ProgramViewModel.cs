using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using MuscuTrack.Models;
using MuscuTrack.Services;

namespace MuscuTrack.ViewModels
{
    public partial class ProgramViewModel : ObservableObject
    {
        private readonly DataService _dataService;

        public ProgramViewModel(DataService dataService)
        {
            _dataService = dataService;
        }

        [ObservableProperty] public partial IReadOnlyList<ProgramDayItem> Days { get; set; } = [];
        [ObservableProperty] public partial int SessionsPerWeek { get; set; }

        // Tapped day: opens its session (lesson 17)
        [ObservableProperty] public partial ProgramDayItem? SelectedDay { get; set; }

        async partial void OnSelectedDayChanged(ProgramDayItem? value)
        {
            if (value is null)
                return;

            SelectedDay = null;
            await Shell.Current.GoToAsync($"programday?day={(int)value.DayOfWeek}");
        }

        public async Task LoadAsync()
        {
            var french = new CultureInfo("fr-FR");
            var today = DateTime.Today;
            var monday = DateHelper.StartOfWeek(today);
            var programDays = await _dataService.GetProgramDaysAsync();
            var workouts = await _dataService.GetWorkoutsBetweenAsync(monday, monday.AddDays(7));

            var days = new List<ProgramDayItem>();
            for (int i = 0; i < 7; i++)
            {
                var date = monday.AddDays(i);
                var programDay = programDays.FirstOrDefault(d => d.DayOfWeek == date.DayOfWeek);
                bool isRest = programDay is null || programDay.IsRest;

                string details = "";
                if (!isRest)
                {
                    var (count, minutes) = await _dataService.GetSessionSummaryAsync(programDay!.Id);
                    details = count == 0 ? "Aucun exercice" : $"{count} exercice{(count > 1 ? "s" : "")} · {minutes} min";
                }

                days.Add(new ProgramDayItem
                {
                    DayOfWeek = date.DayOfWeek,
                    ShortName = date.ToString("ddd", french).TrimEnd('.').ToUpper(french), // "lun." -> "LUN"
                    DayNumber = date.Day,
                    Name = isRest ? "Repos" : programDay!.Name!,
                    Details = details,
                    IsRest = isRest,
                    IsToday = date == today,
                    IsDone = workouts.Any(w => w.Date.Date == date)
                });
            }

            Days = days;
            SessionsPerWeek = days.Count(d => !d.IsRest);
        }
    }
}
