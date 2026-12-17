using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MuscuTrack.Models;
using MuscuTrack.Services;

namespace MuscuTrack.ViewModels
{
    public partial class NewExerciseViewModel : ObservableObject
    {
        private readonly DataService _dataService;

        public NewExerciseViewModel(DataService dataService)
        {
            _dataService = dataService;
            SelectedEquipment = EquipmentOptions[0];
            SelectedMeasure = MeasureOptions[0];
        }

        public IReadOnlyList<ChoiceOption> MuscleOptions { get; } =
            ExerciseTranslations.Muscles.Select(m => new ChoiceOption(m.Key, m.Value)).OrderBy(o => o.Label).ToList();

        public IReadOnlyList<ChoiceOption> EquipmentOptions { get; } =
            ExerciseTranslations.Equipment.Select(e => new ChoiceOption(e.Key, e.Value)).ToList();

        public IReadOnlyList<ChoiceOption> MeasureOptions { get; } =
        [
            new(nameof(MeasureType.RepsWeight), "Reps + poids"),
            new(nameof(MeasureType.Duration), "Durée"),
        ];

        // NotifyCanExecuteChangedFor: the Save button re-evaluates CanSave when these change.
        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
        public partial string Name { get; set; } = "";

        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
        public partial ChoiceOption? SelectedMuscle { get; set; }

        [ObservableProperty] public partial ChoiceOption? SelectedEquipment { get; set; }
        [ObservableProperty] public partial ChoiceOption? SelectedMeasure { get; set; }

        [ObservableProperty] public partial ImageSource? Photo { get; set; }
        [ObservableProperty] public partial bool HasPhoto { get; set; }
        private string? _photoPath;

        private bool CanSave() => !string.IsNullOrWhiteSpace(Name) && SelectedMuscle is not null;

        [RelayCommand]
        private async Task TakePhotoAsync()
        {
            if (!MediaPicker.Default.IsCaptureSupported)
                return;

            // Resized and compressed: a 12 MP photo is useless for a thumbnail
            var photo = await MediaPicker.Default.CapturePhotoAsync(new MediaPickerOptions
            {
                MaximumWidth = 1080,
                MaximumHeight = 1080,
                CompressionQuality = 85
            });
            await KeepPhotoAsync(photo);
        }

        [RelayCommand]
        private async Task PickPhotoAsync()
        {
            var photos = await MediaPicker.Default.PickPhotosAsync(new MediaPickerOptions
            {
                SelectionLimit = 1,
                MaximumWidth = 1080,
                MaximumHeight = 1080,
                CompressionQuality = 85
            });
            await KeepPhotoAsync(photos.FirstOrDefault());
        }

        // The picked file is temporary: copy it into the app's private folder.
        private async Task KeepPhotoAsync(FileResult? photo)
        {
            if (photo is null)
                return; // cancelled

            var folder = Path.Combine(FileSystem.AppDataDirectory, "photos");
            Directory.CreateDirectory(folder);
            var path = Path.Combine(folder, $"{Guid.NewGuid():N}.jpg");

            await using (var source = await photo.OpenReadAsync())
            await using (var target = File.Create(path))
                await source.CopyToAsync(target);

            if (_photoPath is not null)
                File.Delete(_photoPath); // replaced photo
            _photoPath = path;
            Photo = ImageSource.FromFile(path);
            HasPhoto = true;
        }

        [RelayCommand(CanExecute = nameof(CanSave))]
        private async Task SaveAsync()
        {
            await _dataService.AddExerciseAsync(new Exercise
            {
                Name = Name.Trim(),
                NameEn = Name.Trim(),
                Muscles = SelectedMuscle!.Key,
                Equipment = SelectedEquipment?.Key ?? "other",
                MeasureType = SelectedMeasure?.Key == nameof(MeasureType.Duration) ? MeasureType.Duration : MeasureType.RepsWeight,
                ImagePath = _photoPath,
                IsCustom = true
            });
            _photoPath = null; // now owned by the exercise
            await Shell.Current.GoToAsync("..");
        }

        [RelayCommand]
        private async Task CancelAsync()
        {
            if (_photoPath is not null)
                File.Delete(_photoPath);
            await Shell.Current.GoToAsync("..");
        }
    }
}
