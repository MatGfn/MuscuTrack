# MuscuTrack

Application Android personnelle de suivi des séances de musculation : exercices, programme de la semaine, saisie des séries (répétitions + poids, ou durée tenue), historique et progression.

- Stack : **.NET 10 MAUI**, C#, XAML. Cible principale : **Android** (téléphone Samsung, déploiement USB depuis Visual Studio). iOS et Windows restent dans le projet mais ne sont pas prioritaires.
- Données : **SQLite en local** (prévu : `sqlite-net-pcl`), pas de serveur.
- Architecture : **MVVM** avec `CommunityToolkit.Mvvm` (pas encore installé).
- Dépôt : GitHub `MatGfn/MuscuTrack`, branche `main`.

## Mode de travail : IMPORTANT

Mathieu **apprend** MAUI avec ce projet. Il est développeur C# (environ 3 ans, WPF, ASP.NET Core, Angular), mais c'est sa première app mobile.

- Réponds **en français**.
- **Explique avant de coder.** Pour chaque notion nouvelle, dis à quoi elle sert et compare avec WPF quand c'est pertinent (DataContext/BindingContext, ItemsControl/BindableLayout, StackPanel/VerticalStackLayout...).
- **Ne fais pas le travail à sa place** : donne un squelette ou un exemple, puis laisse-le écrire la suite sous forme d'exercice. Il te renvoie son code et une capture d'écran, et tu le relis (ce qui est bien, ce qui coince, pourquoi).
- Avance **par petites étapes**, une notion à la fois.
- Tu peux écrire directement dans les fichiers seulement s'il le demande explicitement (« fais-le », « écris-le pour moi »), ou pour de la plomberie sans valeur pédagogique. Dans ce cas, explique ce que tu as changé.
- Il compile et lance l'app lui-même depuis **Visual Studio** (F5 sur le téléphone ou « Windows Machine »). Ne lance pas de build Android long sans le prévenir.

## État actuel (décembre 2026)

Fait :
- Thème sombre : couleurs dans `Resources/Styles/Colors.xaml`, styles dans `Resources/Styles/Styles.xaml`.
- Polices Inter et Space Grotesk enregistrées dans `MauiProgram.cs`.
- Splash screen et icône (logo sans texte, fond transparent, couleur `#101010` dans le `.csproj`).
- `MainPage.xaml` = début de l'écran d'accueil : en-tête, carte « Aujourd'hui », rangée des 7 jours (encore écrite en dur).

En cours, leçon 5 (MVVM sur l'accueil) :
- installer `CommunityToolkit.Mvvm` ;
- créer `Models/JourSemaine.cs` (Lettre, Date, EstAujourdhui) et `ViewModels/AccueilViewModel.cs` (`ObservableCollection<JourSemaine> Jours`, semaine qui commence le lundi) ;
- `BindingContext = new AccueilViewModel();` dans `MainPage.xaml.cs` ;
- remplacer le `Grid` des 7 jours par un `FlexLayout JustifyContent="SpaceBetween"` + `BindableLayout` + `DataTemplate x:DataType="models:JourSemaine"` (bindings compilés) ;
- étape suivante : mettre aujourd'hui en vert grâce à `EstAujourdhui`, puis rendre la date de l'en-tête dynamique.

Restes du template à nettoyer plus tard : `dotnet_bot.png`, styles `Headline`/`SubHeadline`, couleurs `Primary`, `Gray*`, etc.

## Design

Style retenu : **« Sombre et sportif »**. Les maquettes (accueil, séance du jour, saisie d'une série) sont sur un canevas Claude Design : https://claude.ai/artifact/Sv3nY9SPkVGBBXN6ddFEJc

Palette (`Colors.xaml`) :

| Clé | Valeur | Usage |
|---|---|---|
| `Background` | `#101010` | fond des pages (gris neutre, choisi à la place de `#0E0F11` qui paraissait bleuté sur l'écran Samsung) |
| `Cartes` | `#1A1C20` | fond des cartes |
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
- explicites : `Carte` (Border, `Cartes`, `RoundRectangle 16`, Padding 16), `Surtitre`, `Titre`, `TextSecondaire`, `RondJour` (Border 38x38, rond), `LettreJour`

Repères de mise en page : marges de page 20, coins des cartes 16, zones tactiles d'au moins 44.

## Conventions

- Noms des styles et des classes métier **en français** (`Carte`, `JourSemaine`, `AccueilViewModel`...). Garde la même graphie pour les nouveaux noms (attention au mélange `Text...`/`Texte...`).
- **Un seul thème sombre** : pas d'`AppThemeBinding` dans nos styles, valeurs directes `{StaticResource ...}`.
- Couleurs toujours via `Colors.xaml`, jamais de valeur hexadécimale en dur dans une page.
- Factoriser par des styles dès qu'un bloc se répète, puis générer depuis des données (MVVM) plutôt que dupliquer du XAML.
- `x:DataType` sur les pages et les `DataTemplate` (bindings compilés).
- Dossiers : `Models/`, `ViewModels/`, puis `Services/` (accès SQLite) et `Views/` quand il y aura plusieurs pages.

## Modèle de données prévu

- **Exercice** : nom, type de mesure (répétitions + poids, ou durée), groupe musculaire, image.
- **Programme** : jours de la semaine, avec pour chaque jour les exercices prévus (séries, répétitions ou durée cible, charge).
- **Séance** : date, jour de programme suivi.
- **Série** : exercice, numéro, répétitions, poids, ou durée tenue.

Base d'exercices prévue : **free-exercise-db** (github.com/yuhonas/free-exercise-db, licence Unlicense, environ 870 exercices en JSON avec 2 photos chacun, en anglais). Plan : JSON dans `Resources/Raw`, import dans SQLite au premier lancement, noms traduits en français, images téléchargées à la demande avec cache, et possibilité d'ajouter des exercices perso avec photo. Pas d'ExerciseDB/AscendAPI (stockage interdit par leurs conditions).

## Feuille de route

1. Accueil en MVVM (en cours)
2. SQLite : service d'accès aux données, création des tables
3. Bibliothèque d'exercices (import free-exercise-db)
4. Écran séance du jour + saisie des séries (pré-remplir avec les valeurs de la dernière fois, minuteur de repos, chrono pour les exercices tenus)
5. Programme de la semaine
6. Historique et progression par exercice

## Pièges déjà rencontrés

- **Hot Reload** ne réapplique pas toujours les changements de `Colors.xaml`/`Styles.xaml`, et jamais les polices : arrêter l'app et relancer.
- Un **style explicite** (`Style="{StaticResource X}"`) remplace complètement le style implicite, il ne s'y ajoute pas.
- Alias de police mal orthographié = police par défaut, **sans erreur**.
- Ne pas combiner `FontAttributes="Bold"` avec une police déjà grasse (rendu baveux sur Android).
- Splash et icône : Nettoyer + Régénérer, et désinstaller l'app du téléphone (cache de l'icône Android).
- `Platforms/Android/Resources/values/colors.xml` ne sert qu'au natif Android : les couleurs de l'app vont dans `Resources/Styles/Colors.xaml`.
- Samsung : le « Bloqueur automatique » désactive le débogage USB.

## Build

- Visual Studio (Windows) : F5 sur le téléphone en USB ou sur « Windows Machine ».
- En ligne de commande : `dotnet build -f net10.0-android`.
