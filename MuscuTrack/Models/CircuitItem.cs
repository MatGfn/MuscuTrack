using CommunityToolkit.Mvvm.ComponentModel;
using MuscuTrack.Services;

namespace MuscuTrack.Models
{
    // One exercise of the circuit being edited. Observable: its target text
    // changes in place when the target is edited.
    public partial class CircuitItem : ObservableObject
    {
        public int ExerciseId { get; init; }
        public string Name { get; init; } = "";
        public MeasureType MeasureType { get; init; }
        public bool IsBodyweight { get; init; } // no weight question

        public int? Reps { get; set; }
        public double? Weight { get; set; }
        public int? DurationSeconds { get; set; }

        [ObservableProperty] public partial string TargetText { get; set; } = "";

        public BlockExercise ToBlockExercise() => new()
        {
            ExerciseId = ExerciseId,
            TargetSets = 1, // one set per round
            TargetReps = MeasureType == MeasureType.Duration ? null : Reps,
            TargetWeight = MeasureType == MeasureType.Duration ? null : Weight,
            TargetDurationSeconds = MeasureType == MeasureType.Duration ? DurationSeconds : null
        };

        public void RefreshText() =>
            TargetText = TargetFormatter.CircuitTarget(ToBlockExercise(), MeasureType);
    }
}
