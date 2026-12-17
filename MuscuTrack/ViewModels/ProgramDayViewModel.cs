using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MuscuTrack.Models;
using MuscuTrack.Services;

namespace MuscuTrack.ViewModels
{
    // One day of the program: session name and blocks. Route "programday?day=4".
    public partial class ProgramDayViewModel : ObservableObject, IQueryAttributable
    {
        private readonly DataService _dataService;
        private ProgramDay? _day;

        public ProgramDayViewModel(DataService dataService)
        {
            _dataService = dataService;
        }

        [ObservableProperty] public partial string DayName { get; set; } = "";
        [ObservableProperty] public partial string SessionName { get; set; } = "";
        [ObservableProperty] public partial IReadOnlyList<BlockItem> Blocks { get; set; } = [];
        [ObservableProperty] public partial BlockItem? SelectedBlock { get; set; }

        public async void ApplyQueryAttributes(IDictionary<string, object> query)
        {
            if (query.TryGetValue("day", out var value) && int.TryParse(value?.ToString(), out var day))
            {
                _day = await _dataService.GetProgramDayAsync((DayOfWeek)day);
                await LoadAsync();
            }
        }

        // Called by the page each time it appears again (back from the block editor).
        public async Task LoadAsync()
        {
            if (_day is null)
                return; // query not received yet

            var french = new CultureInfo("fr-FR");
            var dayName = french.DateTimeFormat.GetDayName(_day.DayOfWeek);
            DayName = char.ToUpper(dayName[0], french) + dayName[1..];
            SessionName = _day.Name ?? "";

            var blocks = await _dataService.GetBlocksAsync(_day.Id);
            var items = await _dataService.GetBlockExercisesAsync(blocks.Select(b => b.Id));
            var exercises = (await _dataService.GetExercisesAsync()).ToDictionary(e => e.Id);

            Blocks = blocks.Select(block =>
            {
                var blockItems = items.Where(be => be.BlockId == block.Id).ToList();
                if (block.BlockType == BlockType.Circuit)
                {
                    var names = string.Join(", ", blockItems.Select(be => exercises[be.ExerciseId].Name));
                    return new BlockItem
                    {
                        Id = block.Id,
                        IsCircuit = true,
                        Title = string.IsNullOrWhiteSpace(block.Name) ? "Circuit" : block.Name,
                        Details = $"{block.Rounds} tours · {names}"
                    };
                }

                var first = blockItems.FirstOrDefault();
                var exercise = first is null ? null : exercises[first.ExerciseId];
                return new BlockItem
                {
                    Id = block.Id,
                    Title = exercise?.Name ?? "Exercice à choisir",
                    Details = first is null || exercise is null ? "" : TargetFormatter.Standard(first, exercise.MeasureType)
                };
            }).ToList();
        }

        // Empty name = rest day. Saved when the page disappears.
        public async Task SaveAsync()
        {
            if (_day is null)
                return;

            var name = string.IsNullOrWhiteSpace(SessionName) ? null : SessionName.Trim();
            if (name == _day.Name)
                return;

            _day.Name = name;
            await _dataService.UpdateProgramDayAsync(_day);
        }

        async partial void OnSelectedBlockChanged(BlockItem? value)
        {
            if (value is null)
                return;

            SelectedBlock = null;
            await Shell.Current.GoToAsync($"block?id={value.Id}");
        }

        [RelayCommand]
        private async Task AddBlockAsync()
        {
            if (_day is not null)
                await Shell.Current.GoToAsync($"block?dayId={_day.Id}");
        }

        [RelayCommand]
        private Task GoBackAsync() => Shell.Current.GoToAsync("..");
    }
}
