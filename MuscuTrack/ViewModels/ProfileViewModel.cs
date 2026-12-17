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
        private readonly IHeartRateSource _heartRate;
        private double? _savedWeight;

        public ProfileViewModel(DataService dataService, ProfileSettings settings, IHeartRateSource heartRate)
        {
            _dataService = dataService;
            _settings = settings;
            _heartRate = heartRate;
        }

        // ---------- Connected watch (Health Connect) ----------

        [ObservableProperty] public partial string WatchText { get; set; } = "";
        [ObservableProperty] public partial bool IsWatchConnected { get; set; }
        [ObservableProperty] public partial bool CanConnectWatch { get; set; }

        private async Task LoadWatchAsync()
        {
            try
            {
                var status = await _heartRate.GetStatusAsync();
                IsWatchConnected = status == HeartRateStatus.Ready;
                CanConnectWatch = status == HeartRateStatus.NeedsPermission;
                WatchText = status switch
                {
                    HeartRateStatus.Unavailable => "Non disponible sur cet appareil",
                    HeartRateStatus.NeedsPermission => "Autorise la lecture du pouls",
                    _ => await LastSampleTextAsync()
                };
            }
            catch (Exception ex)
            {
                IsWatchConnected = CanConnectWatch = false;
                WatchText = $"Erreur : {ex.Message}";
            }
        }

        private async Task<string> LastSampleTextAsync()
        {
            var samples = await _heartRate.ReadAsync(DateTime.Now.AddDays(-1), DateTime.Now);
            if (samples.Count == 0)
                return "Connecté · aucun pouls ces dernières 24 h";
            var last = samples.Max(s => s.Time);
            int minutes = (int)(DateTime.Now - last).TotalMinutes;
            string ago = minutes < 1 ? "à l'instant" : minutes < 60 ? $"il y a {minutes} min" : $"il y a {minutes / 60} h";
            return $"Connecté · pouls reçu {ago}";
        }

        [RelayCommand]
        private async Task ConnectWatchAsync()
        {
            await _heartRate.RequestPermissionAsync();
            await LoadWatchAsync();
        }

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(WeightText))]
        public partial double? Weight { get; set; }

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(AgeText))]
        public partial DateTime? BirthDate { get; set; }

        private int? _legacyAge;
        private bool _loading;

        // Date shown by the hidden DatePicker. Never null: with no birth date yet,
        // the calendar opens about at the right year instead of today.
        [ObservableProperty]
        public partial DateTime PickerDate { get; set; }

        partial void OnPickerDateChanged(DateTime value)
        {
            if (!_loading)
                BirthDate = value.Date;
        }

        public DateTime MaximumBirthDate => DateTime.Today;
        public DateTime MinimumBirthDate => DateTime.Today.AddYears(-110);

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(SexText))]
        public partial bool? IsMale { get; set; }

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsAutomatic), nameof(IsHeartRate), nameof(IsMet))]
        public partial CalorieMode CalorieMode { get; set; }

        public string WeightText => Weight is null ? "—" : $"{Weight.Value.ToString("0.#", French)} kg";
        public string AgeText =>
            (BirthDate is DateTime birth ? AgeCalculator.YearsOld(birth, DateTime.Today) : _legacyAge) is int age
                ? $"{age} ans"
                : "—";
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

            _loading = true;
            _legacyAge = _settings.LegacyAge;
            BirthDate = _settings.BirthDate;
            PickerDate = BirthDate ?? DateTime.Today.AddYears(-(_legacyAge ?? 30));
            _loading = false;
            IsMale = _settings.IsMale;
            CalorieMode = _settings.CalorieMode;
            await LoadWatchAsync();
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

        // ---------- Backup ----------

        // Share sheet: Drive, e-mail, Files... the user chooses where the copy goes
        [RelayCommand]
        private async Task ExportAsync()
        {
            var path = await _dataService.ExportAsync();
            await Share.Default.RequestAsync(new ShareFileRequest
            {
                Title = "Sauvegarde MuscuTrack",
                File = new ShareFile(path, "application/octet-stream")
            });
        }

        [RelayCommand]
        private async Task RestoreAsync()
        {
            var page = Shell.Current.CurrentPage;
            var file = await FilePicker.Default.PickAsync(new PickOptions { PickerTitle = "Choisir une sauvegarde MuscuTrack" });
            if (file is null)
                return;
            if (!await page.DisplayAlertAsync("Restaurer cette sauvegarde ?",
                    $"Toutes les données actuelles (séances, programme, exercices perso) seront remplacées par « {file.FileName} ».",
                    "Restaurer", "Annuler"))
                return;

            try
            {
                await using var stream = await file.OpenReadAsync();
                await _dataService.RestoreAsync(stream);
            }
            catch (InvalidDataException ex)
            {
                await page.DisplayAlertAsync("Restauration impossible", ex.Message, "OK");
                return;
            }
            await page.DisplayAlertAsync("Sauvegarde restaurée", "Tes données ont été remplacées.", "OK");
            await Shell.Current.GoToAsync("//home"); // every page reloads from the restored database
        }

        [RelayCommand]
        private async Task SaveAsync()
        {
            if (Weight is double kg && kg != _savedWeight)
                await _dataService.SaveWeightAsync(kg);
            if (BirthDate is not null)
                _settings.BirthDate = BirthDate;
            _settings.IsMale = IsMale;
            _settings.CalorieMode = CalorieMode;
            await Shell.Current.GoToAsync("..");
        }

        [RelayCommand]
        private Task GoBackAsync() => Shell.Current.GoToAsync("..");
    }
}
