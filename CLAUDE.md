# MuscuTrack

Application Android personnelle de suivi des séances de musculation : exercices, programme de la semaine, saisie des séries (répétitions + poids, ou durée tenue), historique et progression.

- Stack : **.NET 10 MAUI**, C#, XAML. Cible principale : **Android** (téléphone Samsung, déploiement USB depuis Visual Studio). iOS et Windows restent dans le projet mais ne sont pas prioritaires.
- Données : **SQLite en local** avec `sqlite-net-pcl` **1.11.285** (embarque SQLitePCLRaw 3.0 et le moteur natif `SourceGear.sqlite3` : ne **pas** ajouter `SQLitePCLRaw.bundle_green` 2.1.x, qui entrerait en conflit), pas de serveur.
- Architecture : **MVVM** avec `CommunityToolkit.Mvvm` 8.4.2.
- Packages : `Microsoft.Maui.Controls` doit rester sur `Version="$(MauiVersion)"` (workload MAUI 10.0.110). Ne jamais accepter une mise à jour NuGet vers les packages 11.x : ils exigent le workload MAUI 11 et cassent la restauration de tous les packages.
- Dépôt : GitHub `MatGfn/MuscuTrack`, branche `main`.

## Mode de travail : IMPORTANT

Mathieu **apprend** MAUI avec ce projet. Il est développeur C# (environ 3 ans, WPF, ASP.NET Core, Angular), mais c'est sa première app mobile.

- Réponds **en français**, mais écris **tout le code en anglais** (voir Conventions).
- **Explique avant de coder.** Pour chaque notion nouvelle, dis à quoi elle sert et compare avec WPF quand c'est pertinent (DataContext/BindingContext, ItemsControl/BindableLayout, StackPanel/VerticalStackLayout...).
- **Ne fais pas le travail à sa place** : donne un squelette ou un exemple, puis laisse-le écrire la suite sous forme d'exercice. Il te renvoie son code et une capture d'écran, et tu le relis (ce qui est bien, ce qui coince, pourquoi).
- Avance **par petites étapes**, une notion à la fois.
- Tu peux écrire directement dans les fichiers seulement s'il le demande explicitement (« fais-le », « écris-le pour moi »), ou pour de la plomberie sans valeur pédagogique. Dans ce cas, explique ce que tu as changé.
- Il compile et lance l'app lui-même depuis **Visual Studio** (F5 sur le téléphone ou « Windows Machine »). Ne lance pas de build Android long sans le prévenir.

## État actuel (décembre 2026)

Fait (leçons 1 à 6) :
- Thème sombre : couleurs dans `Resources/Styles/Colors.xaml`, styles dans `Resources/Styles/Styles.xaml`.
- Polices Inter et Space Grotesk enregistrées dans `MauiProgram.cs`.
- Splash screen et icône (logo sans texte, fond transparent, couleur `#1A1919` = `Background` dans le `.csproj` et `appicon.svg`).
- `MainPage.xaml` : début de l'écran d'accueil (en-tête, carte « Aujourd'hui », rangée des 7 jours).
- Leçon 5 terminée : `Models/WeekDay.cs` (`Letter`, `Date`, `IsToday`) et `ViewModels/HomeViewModel.cs` (`ObservableCollection<WeekDay> Days`, semaine qui commence le lundi). `BindingContext = new HomeViewModel();` dans `MainPage.xaml.cs`. La rangée des jours est un `FlexLayout JustifyContent="SpaceBetween"` + `BindableLayout` + `DataTemplate x:DataType="models:WeekDay"`.

- Leçon 6 terminée : `Models/DayStatus.cs` (`Done`, `Today`, `Planned`, `Rest`), propriété `WeekDay.Status` calculée par `HomeViewModel.GetStatus` (programme simulé : repos mercredi et dimanche, en attendant SQLite). Affichage par des `DataTrigger` (`Value="{x:Static models:DayStatus.X}"`) placés dans le `DataTemplate` (bindings compilés) : rond `Accent` avec coche « ✓ » (`Done`), contour `Accent` (`Today`), pointillés `TextSecondary` `StrokeDashArray="2,2"` (`Planned`), style `DayCircle` gris par défaut (`Rest`). Valeurs par défaut dans le style, jamais en dur sur le `Border` (une valeur locale bat un trigger).

- Leçon 7a terminée : `x:DataType="vm:HomeViewModel"` sur la `ContentPage` (bindings de la page compilés). En-tête : `DateTime Today` + `StringFormat='{0:dddd d MMMM}'` + `TextTransform="Uppercase"`. Carte « Aujourd'hui » : `TodayTitle` et `TodayDetails` en `[ObservableProperty] public partial string ... { get; set; }` (syntaxe C# 14, valeurs factices). Culture `fr-FR` imposée au début de `MauiProgram.CreateMauiApp()`.

- Leçon 7b/7c terminées : « CETTE SEMAINE x / y séances » (`SessionsDone`/`SessionsPlanned` calculés depuis `Days`, `FormattedString` + `Span`), deux cartes de stats (`SessionsThisMonth`, `WeekStreak`, style `StatValue`), « DERNIERS RECORDS » (`Models/PersonalRecord.cs`, `LatestRecords`, `BindableLayout` sur un `VerticalStackLayout`, style `ListRow`, icône trophée en `Path` avec le tracé SVG du mockup). Valeurs factices.

- Leçon 8 terminée : `MainPage` renommée `Views/HomePage` (namespace `MuscuTrack.Views`). `AppShell.xaml` : `TabBar` à 4 `ShellContent` (routes `home`, `program`, `history`, `exercises`), pages provisoires `ProgramPage`, `HistoryPage`, `ExercisesPage`. Icônes d'onglets : SVG du mockup dans `Resources/Images/tab_*.svg`, référencées en `.png` (converties au build). Style `Shell` réécrit sans `AppThemeBinding` : `NavBarIsVisible=False`, fonds `Background`, onglet actif `Accent`, inactifs `TextSecondary`.

- Leçon 9 terminée : tables dans `Models/` (attributs sqlite-net) : `Exercise` (+ enum `MeasureType`), `ProgramDay` (`DayOfWeek` unique, `Name` null = repos, `IsRest` en `[Ignore]`), `Block` (+ enum `BlockType`, `Position`, tours et repos en secondes), `BlockExercise` (objectif séries/reps/charge/durée, repos entre séries), `Workout` (+ enum `CalorieMethod`, copie du nom de séance), `ExerciseSet` (`Round` pour les circuits), `WeightEntry`. Relations = simples `int ...Id` indexés (pas de navigation). Durées en secondes (`int`), jamais en `TimeSpan`.

- Leçon 10 terminée : `Services/DataService.cs` (singleton) : base `FileSystem.AppDataDirectory/muscutrack.db3`, initialisation paresseuse (`_initTask ??= InitAsync()`) qui fait `CreateTablesAsync` des 7 tables, `GetProgramDaysAsync()`. Injection dans `MauiProgram` : `AddSingleton<DataService>`, `AddTransient<HomeViewModel>`, `AddTransient<HomePage>` ; le Shell résout `HomePage(HomeViewModel)` par le conteneur. `HomePage.OnAppearing` appelle `HomeViewModel.LoadAsync()`.

- Leçon 11 terminée : `Services/DemoData.cs` remplit la base au premier lancement (table `ProgramDay` vide) : 18 exercices, programme (repos mercredi et dimanche, circuit le samedi), 6 semaines de séances avec charges +2,5 kg/semaine, poids. `DataService` : `GetWorkoutsBetweenAsync`, `GetAllWorkoutsAsync`, `GetSessionSummaryAsync` (nombre d'exercices + durée estimée arrondie à 5 min), `GetLatestRecordsAsync` (série qui bat le meilleur poids précédent de l'exercice). `HomeViewModel.LoadAsync` construit tout l'accueil depuis la base (plus aucune valeur factice) ; propriétés en `[ObservableProperty]` car remplies après l'affichage. Nouveau `DayStatus.Missed` (séance passée non faite, affichée comme `Rest`). Bouton « Démarrer » masqué un jour de repos (`HasSessionToday`).

- Leçon 12 terminée : `Resources/Raw/exercises.json` (free-exercise-db, 887 exercices) importé au premier lancement par `Services/ExerciseImporter.cs` (`FileSystem.OpenAppPackageFileAsync`, `System.Text.Json` avec générateur de source `ExerciseJsonContext`). `Exercise` gagne `NameEn`, `SecondaryMuscles`, `Instructions`, `SecondImagePath`. `force == "static"` → `MeasureType.Duration`. `Services/ExerciseTranslations.cs` : muscles et équipements en français (clés anglaises en base), 86 noms traduits (les autres restent en anglais). `DemoData` référence les exercices importés par `SourceId`.

- Leçon 13 terminée : `Views/ExercisesPage` + `ViewModels/ExercisesViewModel` (DI). Liste = `CollectionView` (virtualisée, `EmptyView`) liée à `IReadOnlyList<ExerciseListItem> Exercises` remplacée à chaque filtrage. Recherche : `Entry` + `partial void OnSearchTextChanged`, insensible à la casse et aux accents (`CompareOptions.IgnoreNonSpace`), sur `Name` et `NameEn`. Filtres (`Models/MuscleFilter`) : `CollectionView` horizontale `SelectionMode="Single"` + `SelectedItem`, apparence par l'état visuel `Selected` (styles `Chip`, `Badge`). Tri : perso, puis traduits, puis alphabétique. Soulignement Android des `Entry` supprimé par `EntryHandler.Mapper.AppendToMapping` dans `MauiProgram`. Style `Entry` du template corrigé (Inter, couleurs du thème). `colors.xml` natif : `colorAccent` = `#C6F432` (curseur), `colorPrimary` = `#1A1919`.

- Leçon 14 terminée : `Views/ExerciseDetailPage` (`Shell.TabBarIsVisible="False"`, bouton retour `GoToAsync("..")`) + `ViewModels/ExerciseDetailViewModel` (`IQueryAttributable`, reçoit `id`). Route `exercise` enregistrée dans `AppShell.xaml.cs` (`Routing.RegisterRoute`), ouverte depuis la liste par `SelectedItem` → `OnSelectedExerciseChanged` → `GoToAsync($"exercise?id={id}")`. Photos : `Services/ExerciseImages.cs` (`UriImageSource` vers raw.githubusercontent.com, `CacheValidity` 30 jours ; `FromFile` pour un exercice perso), vignettes dans la liste. Détail : puces de muscles (`MuscleChip`, principal en `Accent`), équipement, mesure, record, 3 dernières séances (`DataService.GetExerciseHistoryAsync`, `HistoryLine`), consignes en anglais.

- Leçon 15 terminée : bouton « + » (Accent) dans l'en-tête de `ExercisesPage` → route `newexercise` → `Views/NewExercisePage` + `ViewModels/NewExerciseViewModel`. Formulaire : photo (`MediaPicker.Default.CapturePhotoAsync` / `PickPhotosAsync` avec `SelectionLimit = 1`, redimensionnée à 1080 px, qualité 85), copiée dans `AppDataDirectory/photos/<guid>.jpg` car le fichier rendu est temporaire ; nom (`Entry`) ; muscle, équipement, mesure en puces (`Models/ChoiceOption` Key/Label, un seul `DataTemplate` partagé dans `ContentPage.Resources`). « Enregistrer » : `[RelayCommand(CanExecute = nameof(CanSave))]` + `[NotifyCanExecuteChangedFor]` (bouton grisé par l'état `Disabled` tant que nom ou muscle manquent). `DataService.AddExerciseAsync`. Nouveau style `SecondaryButton`. Manifeste : permission `CAMERA` + `<queries>` `IMAGE_CAPTURE` (la galerie n'exige aucune permission : sélecteur de photos système). Détail : une seule grande photo pour un exercice perso (`HasSingleImage`), consignes masquées si vides. Dans la base du téléphone : un exercice « Test perso » créé pendant la vérification.

- Leçon 16 terminée : `Views/ProgramPage` + `ViewModels/ProgramViewModel` (DI, rechargé dans `OnAppearing`). Liste des 7 jours de la semaine en cours (`Models/ProgramDayItem` : `ShortName` « LUN », `DayNumber`, `Details` « 4 exercices · 30 min », `IsRest`, `IsToday`, `IsDone`, `ShowChevron`). `Selectors/ProgramDayTemplateSelector` choisit entre `SessionTemplate`, `TodayTemplate` (contour `Accent`) et `RestTemplate`, trois `DataTemplate` des ressources de la page passés au sélecteur en XAML. `Services/DateHelper` (`StartOfWeek`, `MondayIndex`), partagé avec l'accueil. Couleurs `RestBackground` (`#232428`) et `Outline` (`#3A3E45`), styles `DayShortName`, `DayNumber`, `RestRow`, `DashedButton`.

- Leçon 17 terminée : page d'un jour `Views/ProgramDayPage` + `ViewModels/ProgramDayViewModel` (route `programday?day=4`, ouverte depuis `ProgramPage` par `SelectedItem`) : nom de la séance (`Entry`, vide = repos, enregistré dans `OnDisappearing`), liste des blocs (`Models/BlockItem`, badge « CIRCUIT »), bouton pointillé « + Ajouter un bloc ». Éditeur `Views/BlockPage` + `ViewModels/BlockViewModel` (routes `block?dayId=3` ou `block?id=12`) pour un bloc classique : exercice, séries, répétitions ou durée (selon `MeasureType`, propriétés `IsDuration`/`IsReps`), charge, repos ; suppression avec `DisplayAlertAsync`. Contrôle réutilisable `Controls/NumberStepper` (`ContentView`, `BindableProperty` `Title`, `Value` TwoWay, `Step`, `Minimum`, `Maximum`, `Suffix`, `IsDuration` ; `Root.BindingContext = this` pour que le contrôle garde le ViewModel de la page comme `BindingContext`). Choix d'un exercice : route `pickexercise?mode=pick` sur la même `ExercisesPage` (`ExercisesViewModel` devient `IQueryAttributable`, `IsPickMode`, `Shell.TabBarIsVisible="{Binding IsBrowseMode}"`), retour par `GoToAsync("..", new ShellNavigationQueryParameters { ["exerciseId"] = id })`. `DataService` : `GetProgramDayAsync`, `UpdateProgramDayAsync`, `GetBlocksAsync`, `GetBlockAsync`, `GetBlockExercisesAsync`, `SaveBlockAsync` / `DeleteBlockAsync` (transaction `RunInTransactionAsync`). `Block.Name` ajouté (colonne créée par `CreateTablesAsync`). `Services/TargetFormatter` (« 4 × 8 · 70 kg · repos 1:30 »). Dans la base du téléphone : le bloc « Fentes » du jeudi a été remplacé par « Fentes marchées » 3 × 10 · 22,5 kg pendant la vérification.

- Leçon 18 terminée : `BlockPage` gagne un sélecteur « Exercice classique / Circuit » (deux `Border` style `SegmentOption` + `DataTrigger` sur `IsCircuit` ; couleur par défaut dans le style, jamais en local). Mode circuit = une `CollectionView` dont le `Header` contient le formulaire (nom, `NumberStepper` tours, repos entre exercices, repos entre tours) et le `Footer` le bouton « + Ajouter un exercice », pour que tout défile ensemble. Liste `ObservableCollection<CircuitItem>` (`Models/CircuitItem`, `ObservableObject`, `TargetText` mis à jour sur place) avec `CanReorderItems="True"` (appui long puis glisser ; l'ordre de la collection est l'ordre enregistré). Toucher un exercice : `DisplayActionSheetAsync` (« Retirer du circuit » / « Modifier l'objectif ») puis `DisplayPromptAsync` (`Keyboard.Numeric`) pour les répétitions, la durée, la charge (pas de question de charge au poids du corps). `CollectionChanged` met à jour l'estimation (« 4 exercices × 4 tours · environ 18 min ») et `SaveCommand.NotifyCanExecuteChanged()`. Dans la base du téléphone : le circuit du samedi s'appelle « Full body », ordre Kettlebell swing, Burpees (15), Pompes, Gainage.

- Leçon 19 terminée : bouton « Démarrer la séance » de l'accueil (`StartWorkoutCommand`) → route `workout` → `Views/WorkoutPage` + `ViewModels/WorkoutViewModel` (rechargé dans `OnAppearing`). `Services/WorkoutSession` (**singleton**) garde la séance en cours entre les pages : `Day`, `Blocks` (`Models/SessionBlock` + `SessionExercise`), `Sets`, `StartedAt`, `Workout` ; `StartAsync` (reprend une séance en mémoire, ou un `Workout` du même jour de programme déjà en base), `DoneSets`/`TotalSets`/`IsDone` (une série n'a pas de `BlockId` : rattachée par exercice et par `Round` null ou non), `CurrentBlock`, `FinishAsync` (durée enregistrée). Le `Workout` ne sera créé en base qu'à la **première série** (leçon 20), pour qu'ouvrir la séance ne marque pas le jour comme fait. Écran : date, nom, progression (« 0 sur 4 exercices », « environ 35 min restantes », `ProgressBar`), blocs (`Models/WorkoutBlockItem`, `Models/BlockStatus` `Upcoming`/`Current`/`Done` rendus par `DataTrigger` ; styles `StepCircle`, `StepNumber`, `Pill`), « Commencer : Squat » (saisie à la leçon 20, message provisoire), lien « Terminer la séance ». `DataService` : `GetSetsAsync`, `UpdateWorkoutAsync`.

- Leçon 20 terminée : route `logset` → `Views/SetEntryPage` + `ViewModels/SetEntryViewModel` (bloc classique en cours, reps + poids). « Série 3 sur 4 · dernière fois 6 × 102,5 kg » (meilleure série de la séance précédente, `GetExerciseHistoryAsync`), gros boutons − / + (styles `BigStepperButton`, `BigNumber` ; pas de 2,5 kg, carte poids masquée au poids du corps), « SÉRIES FAITES » (`Models/SetLine`), « Valider la série N » → `WorkoutSession.AddSetAsync` (crée le `Workout` à la première série, copie le nom de la séance), puis retour à la séance quand le bloc est fini. Valeurs proposées : dernière série du jour, sinon l'objectif. `WorkoutViewModel.Continue` ouvre l'écran adapté au bloc. Reprise vérifiée après redéploiement (séance relue en base). Accueil : bouton « Reprendre la séance » si une séance est déjà enregistrée aujourd'hui (`StartButtonText`). Dans la base du téléphone : séance « Jambes » du 17 décembre commencée pendant la vérification (squat 4 séries).

- Leçon 21 terminée : minuteur dans `WorkoutSession` (pas dans une page, pour que le repos continue d'une page à l'autre) : `IDispatcherTimer` (`Application.Current.Dispatcher.CreateTimer()`, 1 s, démarré par `StartAsync`, arrêté par `FinishAsync`), événement `Tick` auquel les ViewModels s'abonnent dans `OnAppearing` (`Attach`) et se désabonnent dans `OnDisappearing` (`Detach`, sinon le singleton garde la page en vie). Repos stocké comme une heure de fin (`RestEndsAt`), `StartRest` (après chaque série, durée `RestBetweenSetsSeconds`), `SkipRest` (toucher la pastille), `RestOver` (pastille verte « Repos terminé ») et `Vibration.Default.Vibrate` à la fin (permission `VIBRATE`). `DeviceDisplay.Current.KeepScreenOn` pendant la séance. Page séance : la pastille affiche la durée écoulée (« 03:50 ») ou « Repos 1:44 ». Le repos n'est gardé qu'en mémoire (perdu si l'app redémarre).

- Leçon 22 terminée : route `timedset` → `Views/TimedSetPage` + `ViewModels/TimedSetViewModel` (bloc classique dont l'exercice est en `MeasureType.Duration`). Contrôle `Controls/ProgressRing` : un `GraphicsView` qui est son propre `IDrawable` (`Draw(ICanvas, RectF)`, `FillCircle`, `DrawCircle`, `DrawArc` en degrés depuis 3 h, sens antihoraire ; départ à 90 = midi, `clockwise: true`), `BindableProperty` `Progress`, couleurs, `Thickness`, et `Invalidate()` dans chaque `propertyChanged` (comme `OnRender` en WPF). États `ChronoState` `Ready` / `Running` / `Paused`, temps cumulé (`_accumulated` + `DateTime.Now - _runningSince`), deuxième `IDispatcherTimer` à 100 ms propre à la page pour un anneau fluide, une vibration à l'objectif (le chrono continue), « Terminer la série » enregistre `DurationSeconds` puis lance le repos. Tuiles des séries (`Models/SetTile`), record (plus longue durée tenue avant aujourd'hui). Pastille de repos factorisée : `Controls/RestPill` (`ContentView` sans `BindingContext` propre, hérite du ViewModel de la page) + classe de base `ViewModels/SessionPageViewModel` (`Attach`/`Detach`, `RestText`, `SkipRest`, `GoBack`, `IsCounterVisible`), dont héritent `SetEntryViewModel` et `TimedSetViewModel`. Séance : toucher un bloc l'ouvre tout de suite (`WorkoutSession.Focus`, ordre libre) ; `StartAsync` recharge les blocs à chaque fois (un bloc ajouté au programme pendant la séance apparaît). Dans la base du téléphone : bloc « Gainage » 3 × 10 s ajouté au jeudi, 3 séries courtes enregistrées dans la séance « Jambes » du 17 décembre.

- Leçon 23 terminée : route `circuit` → `Views/CircuitPage` + `ViewModels/CircuitViewModel` (hérite de `SessionPageViewModel`). Machine à états `Models/CircuitPhase` (`Exercise` → `Rest` / `RoundRest` / `Finished` ; `Rest`/`RoundRest` → `Exercise` quand le repos de la session se termine, dans `OnTick`, ou par « Passer le repos »). Position (tour, exercice) **déduite des séries enregistrées** (`SetsOf(block).Count` divisé et modulo le nombre d'exercices) : reprise gratuite. « Fait · suivant » enregistre l'objectif avec `Round` ; « Passer » enregistre 0 ; exercice chronométré : « Démarrer » puis compte à rebours sur le minuteur de la session, vibration et fin automatique à 0 (ou arrêt anticipé, durée tenue enregistrée). Barres des tours : `Controls/RoundBars` (`GraphicsView`, `FillRoundedRectangle`). Liste « CE TOUR » (`Models/CircuitStepItem`). Bouton principal sur toute la largeur pendant le repos (`DataTrigger` sur `Grid.Column`/`Grid.ColumnSpan`). Dans la base du téléphone : bloc « Test circuit » (Pompes 10, Gainage 5 s, 2 tours, repos 5 s / 15 s) ajouté au jeudi et fait pendant la vérification. Bouton « Passer » non testé sur le téléphone.

- Leçon 24 terminée : `WorkoutSession.FinishAsync` renvoie l'id de la séance enregistrée (ou null) et enregistre durée et calories (estimation provisoire : MET 3,5, ou 5 s'il y a un circuit, × dernier poids de `WeightEntry` (75 kg par défaut) × heures, `CalorieMethod.Met` ; calcul bloc par bloc à la leçon 27). `WorkoutViewModel` : « Terminer la séance » ouvre `../summary?id=N` (la page de résumé **remplace** la page séance dans la pile) ; quand tout est fait, le bouton « Continuer » devient « Terminer la séance » (non testé sur le téléphone). `Views/SummaryPage` + `ViewModels/SummaryViewModel` (`IQueryAttributable`, tout relu en base) : durée, volume (reps × poids), calories et méthode, records battus (meilleure charge du jour > toutes les séances précédentes), carte « NOUVEAU RECORD », résumé par exercice (`Models/SummaryLine` : « 4 séries · 5 à 6 reps · 105 kg », « 3 séries · max 13 s », une ligne par circuit), « Retour à l'accueil » = `GoToAsync("//home")` (route absolue, la pile est vidée). `DataService` : `GetWorkoutAsync`, `GetLatestWeightAsync`. Dans la base du téléphone : la séance « Jambes » du 17 décembre a été terminée (20 min, 132 kcal).

- Leçon 25 terminée : onglet `Views/HistoryPage` + `ViewModels/HistoryViewModel` (DI, rechargé dans `OnAppearing`). Une seule `CollectionView` (séances récentes, `Models/WorkoutHistoryItem` : « JEU 17 », « 20 min · 3 645 kg · ≈ 132 kcal », trophée si un record a été battu) dont le `Header` contient le titre, le choix de l'exercice (`Picker` lié par `SelectedIndex`, `ItemDisplayBinding`, `Models/ExerciseOption`, exercices avec charge triés par nombre de séances), la période 1M / 3M / 1A (style `SegmentOption` + `DataTrigger`, `SetPeriodCommand` avec `CommandParameter`) et la carte de courbe : « Charge max », badge « +15 kg en 3 mois », `Controls/LineChart` (`GraphicsView` : grille en pointillés `StrokeDashPattern`, `PathF`, points, dernier point évidé ; `Models` `ChartPoint` X entre 0 et 1 = position dans la période), 4 dates sous l'axe. Toucher une séance ouvre le résumé de la leçon 24 (`summary?id=N&from=history` : titre « Séance », bouton « Retour » = `..`). Style `Picker` du template réécrit (Inter, couleurs du thème) et soulignement Android retiré (`PickerHandler.Mapper`). `DataService.GetAllSetsAsync`.

- Leçon 26 terminée : bouton profil (rond, icône personne) dans l'en-tête de l'accueil → route `profile` → `Views/ProfilePage` + `ViewModels/ProfileViewModel`. `Services/ProfileSettings` (singleton) enveloppe `Preferences` (âge, sexe, `CalorieMode` `Automatic`/`HeartRate`/`Met` stocké en texte) ; le poids va dans `WeightEntry` (`DataService.GetWeightEntriesAsync`, `SaveWeightAsync` : une entrée par jour). Tuiles Poids / Âge / Sexe modifiées par `DisplayPromptAsync` (virgule ou point acceptés) et `DisplayActionSheetAsync`, modifications gardées en mémoire jusqu'à « Enregistrer » (chargement une seule fois : `OnAppearing` est rappelé après chaque boîte de dialogue). « Voir l'évolution » (`Span` avec `TapGestureRecognizer`) affiche la courbe du poids (même `LineChart`). Méthode de calcul : trois cartes façon bouton radio (`Ellipse` + `DataTrigger`). Section montre / Health Connect à la leçon 28. Dans le profil du téléphone : 38 ans, homme, MET, 78,5 kg le 17 décembre (valeurs de test, à corriger).

- Leçon 27 terminée : `Services/CalorieCalculator.cs`, classe statique **pure** (aucune dépendance MAUI) : `Kcal` (MET × kg × h), `StandardMet` (3,5, ou 6,0 si moyenne ≤ 6 répétitions), `CircuitMet` (7,5 si repos entre exercices ≤ 15 s, 6,0 si ≤ 30 s, sinon 5,0), `StandardSeconds` / `CircuitSeconds` (durée estimée d'un bloc d'après les séries faites : 40 s par série de répétitions ou durée tenue, plus les repos), `Total` (durées estimées mises à l'échelle de la durée réelle de la séance, puis somme bloc par bloc). `WorkoutSession.FinishAsync` construit un `BlockEffort` par bloc. Projet **`MuscuTrack.Tests`** (xUnit, `net10.0`, ajouté à `MuscuTrack.slnx`) : il ne référence pas l'app MAUI mais **lie** le fichier (`<Compile Include="..\MuscuTrack\Services\CalorieCalculator.cs" Link=...>`) ; 16 tests (`[Fact]`, `[Theory]` + `[InlineData]`), lancés par `dotnet test` dans `MuscuTrack.Tests` ou l'Explorateur de tests de Visual Studio. Dans la base du téléphone : la séance « Jambes » du 17 décembre a été terminée une seconde fois (33 min, 228 kcal).

- Leçon 28 terminée (partiellement vérifiée) : paquet `Xamarin.AndroidX.Health.Connect.ConnectClient` **1.1.0-alpha07** (Android seulement ; les versions 1.1.0.x exigent AndroidX Lifecycle 2.11 et entrent en conflit NU1107 avec MAUI 10), `minSdk` Android passé à **26**. `Services/IHeartRateSource` (+ `NoHeartRateSource` hors Android) ; `Platforms/Android/HealthConnectHeartRate` : `GetSdkStatus`, `GetGrantedPermissions`, `ReadRecords` (`HeartRateRecord`, `TimeRangeFilter.Between`, `JvmClassMappingKt.GetKotlinClass`), pont coroutine Kotlin → `Task` (`KotlinTask` : `IContinuation`, `COROUTINE_SUSPENDED`, échec lu dans `kotlin.Result$Failure`). Demande d'autorisation : Android 14+ = permission d'exécution ordinaire, via une permission MAUI personnalisée (`HeartRatePermission : Permissions.BasePlatformPermission`) ; avant Android 14, contrat `PermissionController` (non testé). Manifeste : `READ_HEART_RATE`, `activity-alias` `VIEW_PERMISSION_USAGE` / `ACTION_SHOW_PERMISSIONS_RATIONALE` (obligatoire, sinon la demande est refusée), d'où `MainActivity` nommée `com.companyname.muscutrack.MainActivity`. `CalorieCalculator.Keytel` (+ 4 tests, 20 au total). `WorkoutSession.FinishAsync` : mode Automatique ou Fréquence cardiaque, autorisation accordée, âge et sexe connus et au moins 5 mesures de pouls pendant la séance → Keytel (`CalorieMethod.HeartRate`), sinon MET ; `Workout.AverageHeartRate` ajouté ; résumé « Calculé avec ta montre · pouls moyen 124 bpm ». Profil : section « MONTRE CONNECTÉE » (état, « Autoriser la lecture du pouls »). **Vérifié** : lecture de l'état, ouverture de l'écran d'autorisation Health Connect, retour sans plantage. **Non vérifié** (autorisation volontairement non accordée par Claude) : lecture du pouls, calcul de Keytel en fin de séance. Non fait : enregistrer les séances dans Health Connect (permission `WRITE_EXERCISE`).

- Leçon 29 terminée : nettoyage du modèle MAUI : `Colors.xaml` réduit à la palette (plus de `Primary`, `Gray*`, pinceaux…), tous les `AppThemeBinding` des styles implicites du modèle remplacés par la palette (valeur du thème sombre), `OpenSansRegular` → `InterRegular`, styles `Headline`/`SubHeadline` et `dotnet_bot.png` supprimés. Icône et splash sur `#1A1919`. Trait au-dessus de la barre d'onglets : `Platforms/Android/TabBarShellRenderer` (dérive `ShellRenderer`, `CreateBottomNavViewAppearanceTracker` → tracker dont `SetAppearance` pose un `LayerDrawable` : ligne `ButtonSecondary` + fond `Background` décalé de 1 dp), enregistré par `ConfigureMauiHandlers` / `AddHandler<Shell, ...>`. États vides : `BindableLayout.EmptyView` pour « DERNIERS RECORDS » (les `CollectionView` avaient déjà leur `EmptyView`). Accueil : séance du jour terminée (durée enregistrée) → bouton « Revoir la séance » qui ouvre son résumé.

Prochaine étape, leçon 30 : sauvegarde / export de la base.

À faire plus tard : boîtes de dialogue Android (`DisplayAlertAsync`, `DisplayPromptAsync`, `Picker`, écran Health Connect) blanches, à passer en thème sombre ; la ligne du jour dans l'onglet Programme ne montre pas la coche quand la séance du jour est faite ; enregistrer les séances dans Health Connect.

## Design

Style retenu : **« Sombre et sportif »**. Le mockup complet (12 écrans, prototype cliquable) est sur un canevas Claude Design : https://claude.ai/artifact/Sv3nY9SPkVGBBXN6ddFEJc (page « MuscuTrack – mockup complet »). Écrans : 1 Accueil, 2 Séance du jour, 3 Saisie d'une série, 4 Exercice chronométré, 5 Séance terminée, 6 Programme de la semaine, 7 Historique, 8 Bibliothèque d'exercices, 9 Détail d'un exercice, 10 Circuit en cours, 11 Configurer un circuit, 12 Profil et calories.

Palette (`Colors.xaml`, valeurs actuelles du projet) :

| Clé | Valeur | Usage |
|---|---|---|
| `Background` | `#1a1919` | fond des pages |
| `CardBackground` | `#2b2d33` | fond des cartes |
| `ButtonSecondary` | `#26292E` | boutons secondaires, séparateurs, bouton désactivé |
| `Text` | `#F2F2F2` | texte principal |
| `TextSecondary` | `#9BA0A8` | texte secondaire |
| `Accent` | `#C6F432` | vert fluo : actions principales, élément en cours. Texte posé dessus : `Background` |


Polices (alias **sensibles à la casse**) :
- `InterRegular` : texte courant
- `InterSemiBold` : boutons, surtitres
- `SpaceGroteskBold` : titres et gros chiffres

Styles existants dans `Styles.xaml` :
- implicites : `Page` (fond `Background`), `Label` (`Text`, InterRegular), `Button` (fond `Accent`, texte `Background`, InterSemiBold 17, `CornerRadius` 16, `MinimumHeightRequest` 58, état `Disabled`)
- explicites : `Card` (Border, `CardBackground`, `RoundRectangle 16`, Padding 16), `Overline`, `Title`, `SecondaryText`, `DayCircle` (Border 38x38, rond), `DayLetter`

Repères de mise en page : marges de page 20, coins des cartes 16, zones tactiles d'au moins 44.

## Conventions

- **Tout le code est en anglais** : classes, propriétés, variables, clés de styles et de couleurs, tables (`WeekDay`, `HomeViewModel`, `Card`, `CardBackground`...). Seuls le texte affiché à l'écran et les explications sont en français.
- **Un seul thème sombre** : pas d'`AppThemeBinding` dans nos styles, valeurs directes `{StaticResource ...}`.
- Couleurs toujours via `Colors.xaml`, jamais de valeur hexadécimale en dur dans une page.
- Factoriser par des styles dès qu'un bloc se répète, puis générer depuis des données (MVVM) plutôt que dupliquer du XAML.
- `x:DataType` sur les pages et les `DataTemplate` (bindings compilés).
- Dossiers : `Models/`, `ViewModels/`, puis `Services/` (accès SQLite) et `Views/` quand il y aura plusieurs pages.

## Modèle de données prévu

Une séance contient des **blocs** : un bloc est soit un exercice classique (séries × répétitions), soit un **circuit** (X exercices enchaînés pendant N tours).

- `Exercise` : nom, muscles, équipement, `MeasureType` (`RepsWeight` ou `Duration`), image, exercice perso ou non.
- `ProgramDay` : jour de la semaine, nom de la séance (ou repos).
- `Block` : `BlockType` (`Standard` ou `Circuit`), ordre ; pour un circuit : nombre de tours, repos entre exercices, repos entre tours.
- `BlockExercise` : exercice, objectif (séries, répétitions, charge ou durée).
- `Workout` : date, jour de programme, durée, calories, méthode de calcul des calories.
- `ExerciseSet` : exercice, tour (pour un circuit), répétitions, poids ou durée tenue.
- `WeightEntry` : historique du poids de l'utilisateur.

Base d'exercices prévue : **free-exercise-db** (github.com/yuhonas/free-exercise-db, licence Unlicense, environ 870 exercices en JSON avec 2 photos chacun, en anglais). Plan : JSON dans `Resources/Raw`, import dans SQLite au premier lancement, noms traduits en français pour l'affichage, images téléchargées à la demande avec cache, et possibilité d'ajouter des exercices perso avec photo (`MediaPicker`). Pas d'ExerciseDB/AscendAPI (stockage interdit par leurs conditions).

## Calories

Deux méthodes, plus un mode **Automatique** (fréquence cardiaque si une montre est connectée, sinon MET) :
- **MET** : kcal ≈ MET × poids (kg) × durée (h), calculé bloc par bloc avec un MET par type de bloc (valeurs du Compendium of Physical Activities 2024, par exemple 3,5 pour la musculation classique 8-15 répétitions, 6,0 pour la musculation intense, 5,0 à 7,5 pour les circuits selon l'intensité).
- **Fréquence cardiaque** : formule de Keytel (pouls, poids, âge, sexe), pouls lu via **Health Connect** (code spécifique Android, permissions). Option pour enregistrer les séances dans Health Connect.
- Toujours afficher une estimation arrondie (« ≈ 410 kcal ») et la méthode utilisée. Profil nécessaire : poids, âge, sexe.

## Feuille de route

Le parcours complet (31 leçons, chacune liée à un écran du mockup) est dans le doc claude.ai « MuscuTrack – Parcours d'apprentissage » : https://claude.ai/artifact/WEpvUSpbhXWWZ2xG67Ymw4 . Résumé :

- **A – Accueil** : 5 MVVM (fait) · 6 état des jours (`DayStatus`) · 7 date, stats et records en binding · 8 navigation Shell, 4 onglets, `MainPage` → `HomePage`
- **B – Données** : 9 SQLite et modèle (blocs, circuits) · 10 `DataService` et injection de dépendances · 11 accueil branché sur la base
- **C – Bibliothèque** : 12 import free-exercise-db · 13 `CollectionView`, recherche, filtres · 14 page détail, navigation avec paramètre, images en cache · 15 exercice perso avec photo
- **D – Programme** : 16 programme de la semaine (`DataTemplateSelector`) · 17 configurer un bloc · 18 exercices d'un circuit (`CanReorderItems`)
- **E – Séance** : 19 séance du jour · 20 saisie d'une série · 21 minuteur de repos (`IDispatcherTimer`, `Vibration`, `DeviceDisplay.KeepScreenOn`) · 22 exercice chronométré (`GraphicsView`) · 23 mode circuit (machine à états) · 24 fin de séance
- **F – Historique et profil** : 25 historique et courbe · 26 profil (`Preferences`, `WeightEntry`) · 27 calories MET + tests xUnit · 28 calories par fréquence cardiaque (Health Connect)
- **Finitions** : 29 icônes et états vides · 30 sauvegarde/export de la base · 31 APK signé

## Pièges déjà rencontrés

- **Hot Reload** ne réapplique pas toujours les changements de `Colors.xaml`/`Styles.xaml`, et jamais les polices : arrêter l'app et relancer.
- Un **style explicite** (`Style="{StaticResource X}"`) remplace complètement le style implicite, il ne s'y ajoute pas.
- Alias de police mal orthographié = police par défaut, **sans erreur**.
- Ne pas combiner `FontAttributes="Bold"` avec une police déjà grasse (rendu baveux sur Android).
- Splash et icône : Nettoyer + Régénérer, et désinstaller l'app du téléphone (cache de l'icône Android).
- `Platforms/Android/Resources/values/colors.xml` ne sert qu'au natif Android : les couleurs de l'app vont dans `Resources/Styles/Colors.xaml`.
- Samsung : le « Bloqueur automatique » désactive le débogage USB.
- **Versions NuGet** : `Microsoft.Maui.Controls` 11.x avec le workload MAUI 10 = échec de restauration, et alors **aucun** package n'est chargé (erreur trompeuse « `CommunityToolkit` introuvable »). Garder `$(MauiVersion)`.
- Un `DataTemplate` n'accepte qu'**un seul élément racine** (sinon « DataTemplateContent est définie plusieurs fois ») : envelopper dans un layout.
- Les `{StaticResource}` d'un `DataTemplate` ne sont résolus que quand le template sert : une clé manquante ne plante qu'une fois la liste remplie.
- Le téléphone est réglé en **anglais** (`en-US`) : sans culture imposée, `StringFormat` affiche « THURSDAY 17 DECEMBER ». D'où `CultureInfo("fr-FR")` dans `MauiProgram.cs` (attention aux virgules décimales à la saisie).
- `StringFormat` : un espace **final** dans la chaîne est supprimé (`'{0} kg × '` → « kg ×5 »), un espace initial est conservé. Mettre l'espace au début du `Span` suivant.
- Téléphone : « Rester activé » (`stay_on_while_plugged_in` = 3) est activé pour que l'écran ne se verrouille pas pendant le développement. Captures possibles par `adb exec-out screencap -p` (adb : `C:\Program Files (x86)\Android\android-sdk\platform-tools\adb.exe`).
- Inspecter la base du téléphone : `adb exec-out run-as com.companyname.muscutrack cat files/muscutrack.db3 > copie.db3`, puis l'ouvrir avec Python `sqlite3` ou DB Browser for SQLite.
- Plantage au démarrage « This component requires that you specify a valid TextAppearance attribute… Theme.MaterialComponents » (dans `ShellItemRenderer`/`BottomNavigationView`) après une modification de `Platforms/Android/Resources` : déploiement incrémental incohérent, pas un bug de code. **Nettoyer + Régénérer** (`dotnet clean` puis build).
- `ShellNavigationQueryParameters` (paramètres renvoyés par `GoToAsync("..", ...)`) sont en **lecture seule** : `query.Clear()` dans `ApplyQueryAttributes` plante (`InvalidOperationException`). `ApplyQueryAttributes` est rappelé au retour sur la page : ne charger qu'une fois (indicateur `_loaded`).
- `ProgressBar` : ne pas lui donner de `BackgroundColor` (il peint tout le contrôle, pas la piste).
- Une commande `async` (`[RelayCommand]` sur une `Task`) désactive son `Button` pendant son exécution : le bouton passe dans l'état `Disabled` du style (fond gris). Pour un lien texte, utiliser un `Label` + `TapGestureRecognizer`.
- `GraphicsView` ne se redessine pas tout seul : appeler `Invalidate()` quand une propriété change. Angles de `DrawArc` en degrés, 0 = 3 heures, sens antihoraire.
- `Picker` : remplacer `ItemsSource` remet la sélection à -1 **après** notre code. Affecter `SelectedIndex` au tour suivant (`Dispatcher.Dispatch`).
- `dotnet new xunit` choisit le SDK le plus récent installé (`net11.0`) : remettre `net10.0` dans le `.csproj` des tests.
- Health Connect : `HealthPermissionsRequestContract.CreateIntent` de la liaison reçoit `null` (paramètre générique Kotlin) ; sur Android 14+ demander `READ_HEART_RATE` comme une permission d'exécution (`Permissions.RequestAsync`).
- Plantage Android `JavaProxyThrowable` : la vraie erreur est dans l'**InnerException** (ou la fenêtre Sortie).

## Build

- Visual Studio (Windows) : F5 sur le téléphone en USB ou sur « Windows Machine ».
- En ligne de commande : `dotnet build -f net10.0-android`.
- Tests : `dotnet test` dans `MuscuTrack.Tests`.
