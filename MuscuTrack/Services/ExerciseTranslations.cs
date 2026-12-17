namespace MuscuTrack.Services
{
    // French labels for free-exercise-db. Keys stay in English in the database;
    // only the display is translated. Exercises missing from Names keep their English name.
    public static class ExerciseTranslations
    {
        public static readonly Dictionary<string, string> Muscles = new()
        {
            ["abdominals"] = "Abdominaux",
            ["abductors"] = "Abducteurs",
            ["adductors"] = "Adducteurs",
            ["biceps"] = "Biceps",
            ["calves"] = "Mollets",
            ["chest"] = "Pectoraux",
            ["forearms"] = "Avant-bras",
            ["glutes"] = "Fessiers",
            ["hamstrings"] = "Ischio-jambiers",
            ["lats"] = "Grand dorsal",
            ["lower back"] = "Lombaires",
            ["middle back"] = "Milieu du dos",
            ["neck"] = "Cou",
            ["quadriceps"] = "Quadriceps",
            ["shoulders"] = "Épaules",
            ["traps"] = "Trapèzes",
            ["triceps"] = "Triceps",
        };

        public static readonly Dictionary<string, string> Equipment = new()
        {
            ["body only"] = "Poids du corps",
            ["barbell"] = "Barre",
            ["dumbbell"] = "Haltères",
            ["cable"] = "Poulie",
            ["machine"] = "Machine",
            ["kettlebells"] = "Kettlebell",
            ["bands"] = "Élastiques",
            ["medicine ball"] = "Médecine-ball",
            ["exercise ball"] = "Swiss ball",
            ["foam roll"] = "Rouleau",
            ["e-z curl bar"] = "Barre EZ",
            ["other"] = "Autre",
        };

        // Key: free-exercise-db id
        public static readonly Dictionary<string, string> Names = new()
        {
            // Chest
            ["Barbell_Bench_Press_-_Medium_Grip"] = "Développé couché",
            ["Barbell_Incline_Bench_Press_-_Medium_Grip"] = "Développé incliné barre",
            ["Decline_Barbell_Bench_Press"] = "Développé décliné barre",
            ["Close-Grip_Barbell_Bench_Press"] = "Développé couché prise serrée",
            ["Dumbbell_Bench_Press"] = "Développé couché haltères",
            ["Incline_Dumbbell_Press"] = "Développé incliné haltères",
            ["Decline_Dumbbell_Bench_Press"] = "Développé décliné haltères",
            ["Dumbbell_Flyes"] = "Écarté couché haltères",
            ["Incline_Dumbbell_Flyes"] = "Écarté incliné haltères",
            ["Flat_Bench_Cable_Flyes"] = "Écarté à la poulie",
            ["Butterfly"] = "Pec deck (butterfly)",
            ["Dips_-_Chest_Version"] = "Dips (pectoraux)",
            ["Pushups"] = "Pompes",
            ["Decline_Push-Up"] = "Pompes déclinées",
            ["Incline_Push-Up"] = "Pompes inclinées",

            // Back
            ["Pullups"] = "Tractions",
            ["Chin-Up"] = "Tractions supination",
            ["Band_Assisted_Pull-Up"] = "Tractions assistées (élastique)",
            ["Bent_Over_Barbell_Row"] = "Rowing barre",
            ["Bent_Over_Two-Dumbbell_Row"] = "Rowing haltères",
            ["One-Arm_Dumbbell_Row"] = "Rowing haltère à un bras",
            ["Seated_Cable_Rows"] = "Tirage horizontal à la poulie",
            ["T-Bar_Row_with_Handle"] = "Rowing T-bar",
            ["Wide-Grip_Lat_Pulldown"] = "Tirage vertical",
            ["Close-Grip_Front_Lat_Pulldown"] = "Tirage vertical prise serrée",
            ["Barbell_Deadlift"] = "Soulevé de terre",
            ["Romanian_Deadlift"] = "Soulevé de terre roumain",
            ["Barbell_Shrug"] = "Shrug barre",
            ["Dumbbell_Shrug"] = "Shrug haltères",
            ["Face_Pull"] = "Face pull",
            ["Hyperextensions_Back_Extensions"] = "Extensions lombaires",
            ["Good_Morning"] = "Good morning",

            // Shoulders
            ["Standing_Military_Press"] = "Développé militaire",
            ["Seated_Barbell_Military_Press"] = "Développé militaire assis",
            ["Dumbbell_Shoulder_Press"] = "Développé épaules haltères",
            ["Arnold_Dumbbell_Press"] = "Développé Arnold",
            ["Side_Lateral_Raise"] = "Élévations latérales",
            ["Front_Dumbbell_Raise"] = "Élévations frontales",
            ["Reverse_Flyes"] = "Oiseau (écarté inversé)",
            ["Cable_Rear_Delt_Fly"] = "Oiseau à la poulie",
            ["Standing_Dumbbell_Upright_Row"] = "Rowing menton haltères",
            ["Upright_Barbell_Row"] = "Rowing menton barre",

            // Arms
            ["Dumbbell_Bicep_Curl"] = "Curl haltères",
            ["Dumbbell_Alternate_Bicep_Curl"] = "Curl haltères alterné",
            ["Barbell_Curl"] = "Curl barre",
            ["Close-Grip_EZ_Bar_Curl"] = "Curl barre EZ",
            ["Hammer_Curls"] = "Curl marteau",
            ["Preacher_Curl"] = "Curl pupitre",
            ["Incline_Dumbbell_Curl"] = "Curl incliné haltères",
            ["Concentration_Curls"] = "Curl concentré",
            ["Triceps_Pushdown"] = "Extension triceps poulie",
            ["Triceps_Pushdown_-_Rope_Attachment"] = "Extension triceps poulie (corde)",
            ["EZ-Bar_Skullcrusher"] = "Barre au front",
            ["Dips_-_Triceps_Version"] = "Dips",
            ["Bench_Dips"] = "Dips sur banc",
            ["Standing_Dumbbell_Triceps_Extension"] = "Extension triceps haltère au-dessus de la tête",
            ["Tricep_Dumbbell_Kickback"] = "Kickback triceps",

            // Legs
            ["Barbell_Squat"] = "Squat",
            ["Front_Barbell_Squat"] = "Squat avant",
            ["Goblet_Squat"] = "Goblet squat",
            ["Leg_Press"] = "Presse à cuisses",
            ["Leg_Extensions"] = "Leg extension",
            ["Lying_Leg_Curls"] = "Leg curl allongé",
            ["Seated_Leg_Curl"] = "Leg curl assis",
            ["Dumbbell_Lunges"] = "Fentes",
            ["Barbell_Lunge"] = "Fentes barre",
            ["Bodyweight_Walking_Lunge"] = "Fentes marchées",
            ["Barbell_Hip_Thrust"] = "Hip thrust",
            ["Barbell_Glute_Bridge"] = "Pont fessier barre",
            ["Single_Leg_Glute_Bridge"] = "Pont fessier une jambe",
            ["Standing_Calf_Raises"] = "Mollets debout",
            ["Seated_Calf_Raise"] = "Mollets assis",
            ["Dumbbell_Step_Ups"] = "Step-up haltères",

            // Core
            ["Plank"] = "Gainage",
            ["Push_Up_to_Side_Plank"] = "Pompe vers gainage latéral",
            ["Crunches"] = "Crunch",
            ["Sit-Up"] = "Sit-up",
            ["Russian_Twist"] = "Russian twist",
            ["Hanging_Leg_Raise"] = "Relevés de jambes suspendu",
            ["Cable_Crunch"] = "Crunch à la poulie",
            ["Mountain_Climbers"] = "Mountain climbers",

            // Full body, cardio
            ["Burpees"] = "Burpees",
            ["One-Arm_Kettlebell_Swings"] = "Kettlebell swing",
            ["Jumping_Jacks"] = "Jumping jacks",
            ["Farmers_Walk"] = "Marche du fermier",
            ["Front_Box_Jump"] = "Box jump",
        };

        public static string TranslateMuscle(string key) =>
            Muscles.TryGetValue(key, out var label) ? label : key;

        public static string TranslateEquipment(string key) =>
            Equipment.TryGetValue(key, out var label) ? label : key;
    }
}
