using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MuscuTrack.Models;
using MuscuTrack.Services;

namespace MuscuTrack.ViewModels
{
    // Block editor. Routes: "block?dayId=3" (new block) or "block?id=12" (existing block).
    // The exercise picker comes back with "exerciseId".
    public partial class BlockViewModel : ObservableObject, IQueryAttributable
    {
        private readonly DataService _dataService;
        private Block _block = new();
        private Exercise? _exercise;
        private bool _loaded;

        public BlockViewModel(DataService dataService)
        {
            _dataService = dataService;
        }

        [ObservableProperty] public partial string Heading { get; set; } = "NOUVEAU BLOC";
        [ObservableProperty] public partial bool IsExisting { get; set; }

        // Standard block: one exercise
        [ObservableProperty]
        [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
        public partial string? ExerciseName { get; set; }

        [ObservableProperty] public partial string ExerciseDetails { get; set; } = "";
        [ObservableProperty] public partial bool IsDuration { get; set; }
        [ObservableProperty] public partial bool IsReps { get; set; } = true;

        // double: bound to NumberStepper.Value (converted to int when saved)
        [ObservableProperty] public partial double Sets { get; set; } = 3;
        [ObservableProperty] public partial double Reps { get; set; } = 10;
        [ObservableProperty] public partial double Weight { get; set; }
        [ObservableProperty] public partial double DurationSeconds { get; set; } = 30;
        [ObservableProperty] public partial double RestSeconds { get; set; } = 90;

        // Called on arrival ("id" or "dayId"), and again when the picker comes back
        // ("exerciseId"). The block is loaded only the first time, otherwise the
        // changes made before opening the picker would be lost.
        public async void ApplyQueryAttributes(IDictionary<string, object> query)
        {
            if (!_loaded)
            {
                _loaded = true;
                if (query.TryGetValue("id", out var id) && int.TryParse(id?.ToString(), out var blockId))
                    await LoadAsync(blockId);
                else if (query.TryGetValue("dayId", out var day) && int.TryParse(day?.ToString(), out var dayId))
                    _block = new Block { ProgramDayId = dayId, BlockType = BlockType.Standard };
            }

            // Back from the exercise picker
            if (query.TryGetValue("exerciseId", out var picked) && picked is int exerciseId)
                await SetExerciseAsync(exerciseId);
        }

        private async Task LoadAsync(int blockId)
        {
            var block = await _dataService.GetBlockAsync(blockId);
            if (block is null)
                return;

            _block = block;
            Heading = "MODIFIER LE BLOC";
            IsExisting = true;

            var item = (await _dataService.GetBlockExercisesAsync([block.Id])).FirstOrDefault();
            if (item is null)
                return;

            await SetExerciseAsync(item.ExerciseId);
            Sets = item.TargetSets;
            Reps = item.TargetReps ?? Reps;
            Weight = item.TargetWeight ?? 0;
            DurationSeconds = item.TargetDurationSeconds ?? DurationSeconds;
            RestSeconds = item.RestBetweenSetsSeconds;
        }

        private async Task SetExerciseAsync(int exerciseId)
        {
            _exercise = await _dataService.GetExerciseAsync(exerciseId);
            if (_exercise is null)
                return;

            ExerciseName = _exercise.Name;
            var muscle = _exercise.Muscles.Split(',', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
            ExerciseDetails = $"{ExerciseTranslations.TranslateMuscle(muscle ?? "")} · {ExerciseTranslations.TranslateEquipment(_exercise.Equipment)}";
            IsDuration = _exercise.MeasureType == MeasureType.Duration;
            IsReps = !IsDuration;
        }

        // Opens the library in "pick" mode
        [RelayCommand]
        private Task ChooseExerciseAsync() => Shell.Current.GoToAsync("pickexercise?mode=pick");

        private bool CanSave() => ExerciseName is not null;

        [RelayCommand(CanExecute = nameof(CanSave))]
        private async Task SaveAsync()
        {
            var item = new BlockExercise
            {
                ExerciseId = _exercise!.Id,
                TargetSets = (int)Sets,
                TargetReps = IsDuration ? null : (int)Reps,
                TargetWeight = !IsDuration && Weight > 0 ? Weight : null,
                TargetDurationSeconds = IsDuration ? (int)DurationSeconds : null,
                RestBetweenSetsSeconds = (int)RestSeconds
            };
            _block.BlockType = BlockType.Standard;
            _block.Rounds = 1;
            await _dataService.SaveBlockAsync(_block, [item]);
            await Shell.Current.GoToAsync("..");
        }

        [RelayCommand]
        private async Task DeleteAsync()
        {
            bool confirmed = await Shell.Current.DisplayAlertAsync("Supprimer ce bloc ?",
                "Il sera retiré de la séance. L'historique des séances passées est conservé.", "Supprimer", "Annuler");
            if (!confirmed)
                return;

            await _dataService.DeleteBlockAsync(_block.Id);
            await Shell.Current.GoToAsync("..");
        }

        [RelayCommand]
        private Task GoBackAsync() => Shell.Current.GoToAsync("..");
    }
}
