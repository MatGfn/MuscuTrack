using MuscuTrack.Models;

namespace MuscuTrack.Services
{
    // Texts of the targets of a block ("4 × 8 · 70 kg", "45 s", "repos 1:30").
    // Current culture is fr-FR: 67.5 is written "67,5".
    public static class TargetFormatter
    {
        public static string Duration(int seconds) =>
            seconds < 60 ? $"{seconds} s" : $"{seconds / 60}:{seconds % 60:00}";

        public static string Weight(double weight) => $"{weight:0.#} kg";

        // One exercise of a circuit: "15 reps", "12 · 16 kg", "45 s"
        public static string CircuitTarget(BlockExercise be, MeasureType measure)
        {
            if (measure == MeasureType.Duration)
                return Duration(be.TargetDurationSeconds ?? 0);
            return be.TargetWeight is > 0
                ? $"{be.TargetReps ?? 0} · {Weight(be.TargetWeight.Value)}"
                : $"{be.TargetReps ?? 0} reps";
        }

        // Standard block: "4 × 8 · 70 kg · repos 1:30", "3 × 45 s · repos 1:00"
        public static string Standard(BlockExercise be, MeasureType measure)
        {
            var text = measure == MeasureType.Duration
                ? $"{be.TargetSets} × {Duration(be.TargetDurationSeconds ?? 0)}"
                : $"{be.TargetSets} × {be.TargetReps ?? 0}";
            if (measure == MeasureType.RepsWeight && be.TargetWeight is > 0)
                text += $" · {Weight(be.TargetWeight.Value)}";
            if (be.RestBetweenSetsSeconds > 0)
                text += $" · repos {Duration(be.RestBetweenSetsSeconds)}";
            return text;
        }
    }
}
