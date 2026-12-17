using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MuscuTrack.Controls;
using MuscuTrack.Services;

namespace MuscuTrack.ViewModels
{
    // Profile (route "profile"): weight, age, sex, calorie method.
    // Changes stay in memory until "Enregistrer".
    public partial class ProfileViewModel : ObservableObject
    {
        private static readonly CultureInfo French = new("fr-FR");
        private readonly DataService _dataService;
        private readonly ProfileSettings _settings;
        private double? _savedWeight;

        public ProfileViewModel(DataService dataService, ProfileSettings settings)
        {
            _dataService = dataService;
            _settings = settings;
        }

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(WeightText))]
        public partial double? Weight { get; set; }

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(AgeText))]
        public partial int? Age { get; set; }

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(SexText))]
        public partial bool? IsMale { get; set; }

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsAutomatic), nameof(IsHeartRate), nameof(IsMet))]
        public partial CalorieMode CalorieMode { get; set; }

        public string WeightText => Weight is null ? "—" : $"{Weight.Value.ToString("0.#", French)} kg";
        public string AgeText => Age is null ? "—" : $"{Age} ans";
        public string SexText => IsMale switch { true => "Homme", false => "Femme", null => "—" };
        public bool IsAutomatic => CalorieMode == CalorieMode.Automatic;
        public bool IsHeartRate => CalorieMode == CalorieMode.HeartRate;
        public bool IsMet => CalorieMode == CalorieMode.Met;

        [ObservableProperty] public partial string WeightDateText { get; set; } = "";
        [ObservableProperty] public partial bool IsChartVisible { get; set; }
        [ObservableProperty] public partial IReadOnlyList<ChartPoint> WeightPoints { get; set; } = [];
        [ObservableProperty] public partial string WeightRangeText { get; set; } = "";

        public async Task LoadAsync()
        {
            var entries = await _dataService.GetWeightEntriesAsync();
            var last = entries.LastOrDefault();
            _savedWeight = last?.WeightKg;
            Weight = _savedWeight;
            WeightDateText = last is null
                ? "Poids pas encore saisi"
                : $"Poids mis à jour le {FormatDay(last.Date)}";

            // Weight curve: X = position between the first and the last entry
            if (entries.Count > 0)
            {
                var first = entries[0].Date;
                double span = Math.Max(1, (last!.Date - first).TotalDays);
                WeightPoints = entries.Select(e => new ChartPoint((e.Date - first).TotalDays / span, e.WeightKg)).ToList();
                WeightRangeText = $"{first.ToString("d MMM", French)} → {last.Date.ToString("d MMM", French)}";
            }

            Age = _settings.Age;
            IsMale = _settings.IsMale;
            CalorieMode = _settings.CalorieMode;
        }

        // "1ᵉʳ décembre", "15 décembre"
        private static string FormatDay(DateTime date) =>
            (date.Day == 1 ? "1ᵉʳ" : date.Day.ToString()) + date.ToString(" MMMM", French);

        [RelayCommand]
        private async Task EditWeightAsync()
        {
            string? text = await Shell.Current.CurrentPage.DisplayPromptAsync("Poids", "Ton poids en kg",
                "OK", "Annuler", "78,5", maxLength: 5, keyboard: Keyboard.Numeric,
                initialValue: Weight?.ToString("0.#", French) ?? "");
            // Accept "78,5" and "78.5"
            if (text is not null && double.TryParse(text.Replace('.', ','), NumberStyles.Number, French, out double kg) && kg is > 20 and < 400)
                Weight = Math.Round(kg, 1);
        }

        [RelayCommand]
        private async Task EditAgeAsync()
        {
            string? text = await Shell.Current.CurrentPage.DisplayPromptAsync("Âge", "Ton âge en années",
                "OK", "Annuler", "38", maxLength: 3, keyboard: Keyboard.Numeric, initialValue: Age?.ToString() ?? "");
            if (int.TryParse(text, out int years) && years is > 10 and < 110)
                Age = years;
        }

        [RelayCommand]
        private async Task EditSexAsync()
        {
            string choice = await Shell.Current.CurrentPage.DisplayActionSheetAsync("Sexe", "Annuler", null, "Homme", "Femme");
            if (choice == "Homme") IsMale = true;
            else if (choice == "Femme") IsMale = false;
        }

        [RelayCommand]
        private void SetCalorieMode(string mode) => CalorieMode = Enum.Parse<CalorieMode>(mode);

        [RelayCommand]
        private void ToggleChart() => IsChartVisible = !IsChartVisible;

        [RelayCommand]
        private async Task SaveAsync()
        {
            if (Weight is double kg && kg != _savedWeight)
                await _dataService.SaveWeightAsync(kg);
            _settings.Age = Age;
            _settings.IsMale = IsMale;
            _settings.CalorieMode = CalorieMode;
            await Shell.Current.GoToAsync("..");
        }

        [RelayCommand]
        private Task GoBackAsync() => Shell.Current.GoToAsync("..");
    }
}
