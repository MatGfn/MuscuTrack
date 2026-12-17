using System.Text.Json;
using System.Text.Json.Serialization;
using MuscuTrack.Models;
using SQLite;

namespace MuscuTrack.Services
{
    // Imports free-exercise-db (Resources/Raw/exercises.json) into the Exercise table.
    public static class ExerciseImporter
    {
        public static async Task ImportAsync(SQLiteAsyncConnection db)
        {
            // Files in Resources/Raw are packaged with the app (MauiAsset).
            await using var stream = await FileSystem.OpenAppPackageFileAsync("exercises.json");
            var items = await JsonSerializer.DeserializeAsync(stream, ExerciseJsonContext.Default.ListExerciseJson)
                        ?? [];

            var exercises = items.Select(item => new Exercise
            {
                SourceId = item.Id,
                Name = ExerciseTranslations.Names.TryGetValue(item.Id, out var french) ? french : item.Name,
                NameEn = item.Name,
                Muscles = string.Join(",", item.PrimaryMuscles),
                SecondaryMuscles = string.Join(",", item.SecondaryMuscles),
                Equipment = item.Equipment ?? "other",
                // Held positions (plank, stretches) are measured in seconds
                MeasureType = item.Force == "static" ? MeasureType.Duration : MeasureType.RepsWeight,
                Instructions = string.Join("\n", item.Instructions),
                ImagePath = item.Images.ElementAtOrDefault(0),
                SecondImagePath = item.Images.ElementAtOrDefault(1),
                IsCustom = false
            });

            await db.InsertAllAsync(exercises); // one transaction for ~900 rows
        }
    }

    // Shape of one entry of exercises.json
    public class ExerciseJson
    {
        public string Id { get; set; } = "";
        public string Name { get; set; } = "";
        public string? Force { get; set; }
        public string? Equipment { get; set; }
        public List<string> PrimaryMuscles { get; set; } = [];
        public List<string> SecondaryMuscles { get; set; } = [];
        public List<string> Instructions { get; set; } = [];
        public List<string> Images { get; set; } = [];
    }

    // System.Text.Json source generator: the (de)serialization code is generated
    // at compile time, so it keeps working when the Release build trims the app.
    [JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
    [JsonSerializable(typeof(List<ExerciseJson>))]
    public partial class ExerciseJsonContext : JsonSerializerContext
    {
    }
}
