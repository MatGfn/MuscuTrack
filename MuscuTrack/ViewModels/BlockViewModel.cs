using System.Collections.ObjectModel;
using System.Globalization;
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
        private Exercise? _exercise; // standard block
        private bool _loaded;

        public BlockViewModel(DataService dataService)
        {
            _dataService = dataService;
            // Adding, removing or moving an exercise: summary and Save button change
            CircuitItems.CollectionChanged += (_, _) =>
            {
                UpdateSummary();
                SaveCommand.NotifyCanExecuteChanged();
            };
        }

        [ObservableProperty] public partial string Heading { get; set; } = "NOUVEAU BLOC";
        [ObservableProperty] public partial bool IsExisting { get; set; }

        // Block type (segmented control)
        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(IsStandard), nameof(TypeTitle))]
        [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
        public partial bool IsCircuit { get; set; }

        public bool IsStandard => !IsCircuit;
        public string TypeTitle => IsCircuit ? "Circuit" : "Exercice classique";

        [RelayCommand] private void SetStandard() => IsCircuit = false;
        [RelayCommand] private void SetCircuit() => IsCircuit = true;

        // ---------- Standard block: one exercise ----------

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

        // ---------- Circuit: several exercises, N rounds ----------

        [ObservableProperty] public partial string CircuitName { get; set; } = "";
        [ObservableProperty] public partial double Rounds { get; set; } = 4;
        [ObservableProperty] public partial double RestBetweenExercises { get; set; } = 15;
        [ObservableProperty] public partial double RestBetweenRounds { get; set; } = 90;
        [ObservableProperty] public partial string Summary { get; set; } = "";

        // ObservableCollection: required by CanReorderItems (the CollectionView moves the items itself)
        public ObservableCollection<CircuitItem> CircuitItems { get; } = [];

        [ObservableProperty] public partial CircuitItem? SelectedCircuitItem { get; set; }

        partial void OnRoundsChanged(double value) => UpdateSummary();
        partial void OnRestBetweenExercisesChanged(double value) => UpdateSummary();
        partial void OnRestBetweenRoundsChanged(double value) => UpdateSummary();

        // Same estimate as DataService.GetSessionSummaryAsync: 40 s per set without a duration
        private void UpdateSummary()
        {
            int count = CircuitItems.Count;
            if (count == 0)
            {
                Summary = "Ajoutez au moins un exercice";
                return;
            }

            int rounds = (int)Rounds;
            int oneRound = CircuitItems.Sum(i => i.DurationSeconds ?? 40) + (count - 1) * (int)RestBetweenExercises;
            int total = rounds * oneRound + (rounds - 1) * (int)RestBetweenRounds;
            int minutes = Math.Max(1, (int)Math.Round(total / 60.0));
            Summary = $"{count} exercice{(count > 1 ? "s" : "")} × {rounds} tours · environ {minutes} min";
        }

        // ---------- Navigation ----------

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
                    _block = new Block { ProgramDayId = dayId };
                UpdateSummary();
            }

            // Back from the exercise picker
            if (query.TryGetValue("exerciseId", out var picked) && picked is int exerciseId)
            {
                if (IsCircuit)
                    await AddCircuitItemAsync(exerciseId);
                else
                    await SetExerciseAsync(exerciseId);
            }
        }

        private async Task LoadAsync(int blockId)
        {
            var block = await _dataService.GetBlockAsync(blockId);
            if (block is null)
                return;

            _block = block;
            Heading = "MODIFIER LE BLOC";
            IsExisting = true;
            IsCircuit = block.BlockType == BlockType.Circuit;
            var items = await _dataService.GetBlockExercisesAsync([block.Id]);

            if (IsCircuit)
            {
                CircuitName = block.Name ?? "";
                Rounds = block.Rounds;
                RestBetweenExercises = block.RestBetweenExercisesSeconds;
                RestBetweenRounds = block.RestBetweenRoundsSeconds;
                foreach (var be in items)
                {
                    var exercise = await _dataService.GetExerciseAsync(be.ExerciseId);
                    if (exercise is null)
                        continue;
                    var item = new CircuitItem
                    {
                        ExerciseId = exercise.Id,
                        Name = exercise.Name,
                        MeasureType = exercise.MeasureType,
                        IsBodyweight = exercise.Equipment == "body only",
                        Reps = be.TargetReps,
                        Weight = be.TargetWeight,
                        DurationSeconds = be.TargetDurationSeconds
                    };
                    item.RefreshText();
                    CircuitItems.Add(item);
                }
                return;
            }

            var first = items.FirstOrDefault();
            if (first is null)
                return;

            await SetExerciseAsync(first.ExerciseId);
            Sets = first.TargetSets;
            Reps = first.TargetReps ?? Reps;
            Weight = first.TargetWeight ?? 0;
            DurationSeconds = first.TargetDurationSeconds ?? DurationSeconds;
            RestSeconds = first.RestBetweenSetsSeconds;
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

        private async Task AddCircuitItemAsync(int exerciseId)
        {
            var exercise = await _dataService.GetExerciseAsync(exerciseId);
            if (exercise is null)
                return;

            bool isDuration = exercise.MeasureType == MeasureType.Duration;
            var item = new CircuitItem
            {
                ExerciseId = exercise.Id,
                Name = exercise.Name,
                MeasureType = exercise.MeasureType,
                IsBodyweight = exercise.Equipment == "body only",
                Reps = isDuration ? null : 10,
                DurationSeconds = isDuration ? 30 : null
            };
            item.RefreshText();
            CircuitItems.Add(item);
        }

        // Opens the library in "pick" mode (for the standard exercise or a new circuit exercise)
        [RelayCommand]
        private Task ChooseExerciseAsync() => Shell.Current.GoToAsync("pickexercise?mode=pick");

        // Tap on a circuit exercise: remove it, or edit its target
        async partial void OnSelectedCircuitItemChanged(CircuitItem? value)
        {
            if (value is null)
                return;

            SelectedCircuitItem = null;
            const string edit = "Modifier l'objectif";
            var choice = await Shell.Current.DisplayActionSheetAsync(value.Name, "Annuler", "Retirer du circuit", edit);

            if (choice == "Retirer du circuit")
                CircuitItems.Remove(value);
            else if (choice == edit)
                await EditTargetAsync(value);
        }

        private static async Task EditTargetAsync(CircuitItem item)
        {
            var page = Shell.Current;
            if (item.MeasureType == MeasureType.Duration)
            {
                var seconds = await page.DisplayPromptAsync(item.Name, "Durée en secondes", "OK", "Annuler",
                    maxLength: 4, keyboard: Keyboard.Numeric, initialValue: item.DurationSeconds?.ToString() ?? "");
                if (int.TryParse(seconds, out var s) && s > 0)
                    item.DurationSeconds = s;
            }
            else
            {
                var reps = await page.DisplayPromptAsync(item.Name, "Répétitions", "OK", "Annuler",
                    maxLength: 3, keyboard: Keyboard.Numeric, initialValue: item.Reps?.ToString() ?? "");
                if (reps is null)
                    return; // cancelled
                if (int.TryParse(reps, out var r) && r > 0)
                    item.Reps = r;

                if (item.IsBodyweight)
                {
                    item.RefreshText();
                    return;
                }

                var weight = await page.DisplayPromptAsync(item.Name, "Charge en kg (vide = sans charge)", "OK", "Annuler",
                    maxLength: 5, keyboard: Keyboard.Numeric, initialValue: item.Weight?.ToString("0.#") ?? "");
                if (weight is not null)
                {
                    // "22.5" or "22,5": both accepted
                    item.Weight = double.TryParse(weight.Replace('.', ','), NumberStyles.Number,
                        new CultureInfo("fr-FR"), out var w) && w > 0 ? w : null;
                }
            }
            item.RefreshText();
        }

        // ---------- Save / delete ----------

        private bool CanSave() => IsCircuit ? CircuitItems.Count > 0 : ExerciseName is not null;

        [RelayCommand(CanExecute = nameof(CanSave))]
        private async Task SaveAsync()
        {
            List<BlockExercise> items;
            if (IsCircuit)
            {
                _block.BlockType = BlockType.Circuit;
                _block.Name = string.IsNullOrWhiteSpace(CircuitName) ? null : CircuitName.Trim();
                _block.Rounds = (int)Rounds;
                _block.RestBetweenExercisesSeconds = (int)RestBetweenExercises;
                _block.RestBetweenRoundsSeconds = (int)RestBetweenRounds;
                // The order of the list is the order of the circuit (after any drag and drop)
                items = CircuitItems.Select(i => i.ToBlockExercise()).ToList();
            }
            else
            {
                _block.BlockType = BlockType.Standard;
                _block.Name = null;
                _block.Rounds = 1;
                _block.RestBetweenExercisesSeconds = 0;
                _block.RestBetweenRoundsSeconds = 0;
                items =
                [
                    new BlockExercise
                    {
                        ExerciseId = _exercise!.Id,
                        TargetSets = (int)Sets,
                        TargetReps = IsDuration ? null : (int)Reps,
                        TargetWeight = !IsDuration && Weight > 0 ? Weight : null,
                        TargetDurationSeconds = IsDuration ? (int)DurationSeconds : null,
                        RestBetweenSetsSeconds = (int)RestSeconds
                    }
                ];
            }

            await _dataService.SaveBlockAsync(_block, items);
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
