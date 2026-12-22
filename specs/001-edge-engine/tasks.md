# Tasks: Moteur autonome Edge

**Input**: documents de conception dans `specs/001-edge-engine/`

**Prerequisites**: [plan.md](./plan.md), [spec.md](./spec.md), [research.md](./research.md),
[data-model.md](./data-model.md), [contracts/cli.md](./contracts/cli.md),
[contracts/files.md](./contracts/files.md)

**Tests**: obligatoires (principe V). Dans chaque pull request (PR), les tests sont écrits en premier et
échouent avant le code qui les fait passer.

**Organization**: les tâches suivent les 5 PR du plan. Chaque phase indique le parcours utilisateur servi.

## Format: `[ID] [P?] [Story] Description`

- **[P]** : réalisable en parallèle (fichiers différents, aucune dépendance non terminée)
- **[US1]** à **[US4]** : parcours utilisateur de la spec
- Raccourcis de chemin : `Core/` = `src/GmlEdge.Core/`, `Cli/` = `src/GmlEdge.Cli/`,
  `Tests/` = `tests/GmlEdge.Tests/`

| PR | Phases | Tâches | Résultat |
|---|---|---|---|
| 1 | 1 et 2 | T001 à T017 | Squelette, intégration continue, lecture des fichiers |
| 2 | 3 | T018 à T027 | Commande `zfe` |
| 3 | 4 et 5 | T028 à T043 | Commande `safety` et score |
| 4 | 6 | T044 à T054 | Commandes `run` et `generate`, mesure mémoire |
| 5 | 7 | T055 à T063 | Commande `demo` et README |

Règles valables pour chaque PR : code et commits en anglais, documentation XML citant l'exigence sur
toute fonction publique, aucun test désactivé, couverture d'au moins 80 % sur `Core` et `Cli`, taux
indiqué dans le texte de la PR.

Règle des tests d'acceptation (dossier `Tests/Acceptance/`) : chacun cite au moins un identifiant de
[docs/exigences-enonce.md](../../docs/exigences-enonce.md) avec `[Trait("Requirement", "EN-xx")]`, et suit un
scénario écrit : situation de départ, action, résultat attendu.

---

## Phase 1: Setup (PR 1)

**Purpose**: solution qui compile et intégration continue verte

- [X] T001 Créer `GmlEdge.slnx`, `src/GmlEdge.Core/GmlEdge.Core.csproj`, `src/GmlEdge.Cli/GmlEdge.Cli.csproj` et `tests/GmlEdge.Tests/GmlEdge.Tests.csproj` (net10.0, paquets de test de research.md R9, références de projet Cli → Core et Tests → Core et Cli)
- [X] T002 Créer `Directory.Build.props` (Nullable, avertissements en erreurs, documentation XML exigée sauf pour les tests) et `.editorconfig` ; `dotnet format --verify-no-changes` doit réussir
- [X] T003 [P] Ajouter `tmp/`, `TestResults/` et `daily_score.json` à `.gitignore`
- [X] T004 [P] Retirer de `.github/workflows/ci.yml` l'étape « Démo (fumée) » et le job `memory-budget`, rétablis par T059 et T053 (version complète dans le commit `8a57291`) ; la CI de la PR 1 doit être verte
- [X] T005 [P] Écrire à la main les 10 fichiers de `data/invalid/` listés dans contracts/files.md

---

## Phase 2: Foundational (PR 1)

**Purpose**: lecture des trois fichiers, options et codes de sortie, nécessaires à tous les parcours

**⚠️ CRITICAL**: aucun parcours ne peut commencer avant la fin de cette phase

### Tests de la phase 2

- [X] T006 [P] Écrire `Tests/Unit/ZoneReaderTests.cs` : annexe 3 lue, fichier vide, JSON invalide, moins de 3 sommets distincts, sommet invalide refusé, polygone non fermé accepté et signalé
- [X] T007 [P] Écrire `Tests/Unit/GpsTraceReaderTests.cs` : annexe 3 lue, points invalides rendus comme erreurs sans arrêter la lecture, `1e999` refusé, identifiant ou heure absents acceptés, trace corrompue au milieu qui rend ses premiers points puis échoue, tableau vide accepté
- [X] T008 [P] Écrire `Tests/Unit/AccelerometerReaderTests.cs` : annexe 3 lue, en-tête différent refusé, espaces, casse et marque d'encodage UTF-8 tolérés, horodatage décimal, horodatage égal accepté, horodatage qui recule refusé, ±200 accepté et ±200,01 refusé, horodatage hors des dates représentables refusé, lignes vides non comptées, lecture correcte avec la culture `fr-FR`
- [X] T009 [P] Écrire `Tests/Unit/CommandLineOptionsTests.cs` : valeurs par défaut et limites de contracts/cli.md, option inconnue, répétée ou sans valeur
- [X] T010 [P] Écrire `Tests/Acceptance/CliApplicationTests.cs` : commande absente ou inconnue et paramètre invalide donnent le code 1 avec un message clair ; une erreur imprévue donne le code 1 sans trace technique ; cite EN-09

### Code de la phase 2

- [X] T011 [P] Créer `Core/Geo/GeoPoint.cs` selon data-model.md, `GeoPoint.Latitude` et `GeoPoint.Longitude`, et `Core/Input/UnusableInputException.cs`
- [X] T012 Créer `Core/Input/ZoneReader.cs`, qui rend les sommets et indique si le polygone a été fermé automatiquement, selon data-model.md, `Zone.Vertices`
- [X] T013 [P] Créer `Core/Input/GpsTraceReader.cs` : lecture en flux avec un tampon de 128 octets (research.md R1)
- [X] T014 [P] Créer `Core/Safety/AccelerometerMeasure.cs` et `Core/Input/AccelerometerReader.cs` : lecture ligne par ligne, selon data-model.md, `AccelerometerMeasure.TimestampMicroseconds`, `AccelerometerMeasure.X`, `AccelerometerMeasure.Y` et `AccelerometerMeasure.Z`
- [X] T015 [P] Créer `Cli/CommandLineOptions.cs` : lecture et contrôle des options avant tout accès aux fichiers
- [X] T016 Créer `Cli/ExitCode.cs`, `Cli/CliApplication.cs` (reçoit les arguments et les flux de sortie) et `Cli/Program.cs` (console en UTF-8, dernier filet vers le code 1)
- [X] T017 Noter les complexités de lecture dans `docs/notes-algo.md`, mettre à jour `docs/ia/journal-prompts.md` et la section « Current state » de `CLAUDE.md`

**Checkpoint PR 1**

- **À relire en priorité** : `Core/Input/AccelerometerReader.cs`, `Core/Input/GpsTraceReader.cs`, `Cli/CliApplication.cs`
- **Vérifier** :

  ```bash
  dotnet format GmlEdge.slnx --verify-no-changes && dotnet build GmlEdge.slnx -c Release -warnaserror && dotnet test GmlEdge.slnx --no-build -c Release
  ```

  Attendu : aucun écart de format, aucun avertissement, aucun échec, aucun test ignoré.

---

## Phase 3: User Story 1 - Être alerté à l'entrée d'une zone (Priority: P1) 🎯 MVP (PR 2)

**Goal**: pré-alerte, alerte et sortie, affichées dès le point concerné

**Independent Test**: lancer `zfe` seul avec l'annexe 3 et comparer les messages aux scénarios de la spec

### Tests for User Story 1

- [X] T018 [P] [US1] Écrire `Tests/Unit/ZoneTests.cs` : les 5 points de l'annexe 3 (point 3 dehors, à environ 451 m), point sur un côté, sur un sommet et à 1 cm du bord, polygone concave, point dans la boîte englobante mais hors du polygone
- [X] T019 [P] [US1] Écrire `Tests/Unit/ZoneMonitorTests.cs` : les 9 transitions du plan, premier point dedans, premier point en approche, nouvelle entrée après une sortie, pré-alerte réarmée à 500 m ou plus
- [X] T020 [P] [US1] Écrire `Tests/Unit/ConsoleReporterTests.cs` : étiquettes et sorties de contracts/cli.md, `--quiet` ne masque ni alerte ni erreur, pause demandée après l'affichage du point et de son alerte, jamais après le dernier, aucune pause à 0
- [X] T021 [P] [US1] Écrire `Tests/Acceptance/ZfeCommandTests.cs` : scénarios 1 à 7 et 9 du parcours 1, totaux des points ignorés, polygone fermé automatiquement avec avertissement, code 0, code 2 pour chaque polygone ou trace inutilisable, alertes conservées avec `gps-corrupted-middle.json`, alerte affichée moins d'une seconde après la lecture du point (SC-002) ; cite EN-01, EN-02, EN-07 et EN-09

### Implementation for User Story 1

- [X] T022 [US1] Créer `Core/Zfe/Zone.cs` : boîte englobante selon data-model.md, `Zone.BoundingBox`, distance au bord, point sur un côté à 1 cm près et ray casting pair-impair
- [X] T023 [US1] Créer `Core/Zfe/ZoneState.cs`, `Core/Zfe/ZoneEvent.cs` et `Core/Zfe/ZoneMonitor.cs` selon la table de transitions du plan et data-model.md, `ZoneMonitor.State` et `ZoneMonitor.Event`
- [X] T024 [P] [US1] Créer `Cli/ConsoleReporter.cs` : étiquettes, `--quiet` et pause, celle-ci étant reçue comme une fonction pour rester testable
- [X] T025 [US1] Créer `Cli/GpsPass.cs` : une seule lecture de la trace, qui alimente la détection de zone et compte les points ignorés
- [X] T026 [US1] Créer `Cli/Commands/ZfeCommand.cs` et le brancher dans `Cli/CliApplication.cs`
- [X] T027 [US1] Compléter `docs/notes-algo.md` (O(1) puis O(V) par point, écart du point 3 avec la valeur « expected ») et `docs/ia/journal-prompts.md`

**Checkpoint PR 2**

- **À relire en priorité** : `Core/Zfe/Zone.cs`, `Core/Zfe/ZoneMonitor.cs`, `Tests/Unit/ZoneTests.cs`
- **Vérifier** :

  ```bash
  dotnet build GmlEdge.slnx -c Release -warnaserror && dotnet test GmlEdge.slnx --no-build -c Release && dotnet src/GmlEdge.Cli/bin/Release/net10.0/GmlEdge.Cli.dll zfe --polygon data/lyon_polygon.json --gps data/truck_gps.json; echo "code $?"
  ```

  Attendu : `[WARN ZFE]` au point 3, `[ALERT ZFE]` au point 4, rien de plus au point 5, code 0.

---

## Phase 4: User Story 2 - Compter les freinages violents (Priority: P2) (PR 3)

**Goal**: un freinage réel compte une fois, le bruit ne compte pas

**Independent Test**: soumettre les mesures de l'annexe 3 à la détection : 1 freinage

### Tests for User Story 2

- [X] T028 [P] [US2] Écrire `Tests/Unit/MovingAverageTests.cs` : fenêtre de 300 ms à 1 et à 100 mesures par seconde, fenêtre de 0 ms, somme exacte après de nombreuses mesures, file limitée à 10 000 mesures avec des horodatages égaux
- [X] T029 [P] [US2] Écrire `Tests/Unit/BrakingDetectorTests.cs` : -2,50 = 0 et -2,51 = 1 ; freinage continu de 5 s = 1 ; deux freinages de 1 s aux débuts espacés de 4 s = 2 ; deux coups de frein à moins de 2 s = 1, même si le second se prolonge ; valeur la plus négative du second conservée ; fichier fini en plein freinage = 1 ; pointe isolée à 100 mesures par seconde = 0 ; seuil, fenêtre et période modifiés ; annexe 3 = 1 freinage à l'instant 1678880005, valeur -3,45

### Implementation for User Story 2

- [X] T030 [US2] Créer `Core/Safety/MovingAverage.cs` : tableau circulaire et somme courante en `decimal`
- [X] T031 [US2] Créer `Core/Safety/BrakingEvent.cs` et `Core/Safety/BrakingDetector.cs` selon la règle du plan et data-model.md, `BrakingEvent.StartMicroseconds` et `BrakingEvent.LowestAcceleration`

**Checkpoint** : la détection est testée sans fichier ni trace GPS.

---

## Phase 5: User Story 3 - Obtenir le score du jour (Priority: P3) (PR 3)

**Goal**: `daily_score.json` complet, ou aucun fichier si l'accéléromètre est inutilisable

**Independent Test**: lancer `safety` avec l'annexe 3 et comparer le fichier à contracts/files.md

### Tests for User Story 3

- [X] T032 [P] [US3] Écrire `Tests/Unit/DistanceAccumulatorTests.cs` : annexe 3 = 10,37 km, aucun ou un seul point = distance inconnue, points identiques = 0
- [X] T033 [P] [US3] Écrire `Tests/Unit/DailyScoreTests.cs` : 3 freinages et 150 km = 2 ; 0,99 km = `null` ; 1,00 km = score calculé ; annexe 3 = 9,65 ; aucun freinage = 0 ; distance inconnue = `null`
- [X] T034 [P] [US3] Écrire `Tests/Unit/DailyScoreWriterTests.cs` : contenu exact de contracts/files.md, `null` présents, arrondis, instant décimal, même résultat avec la culture `fr-FR`
- [X] T035 [P] [US3] Écrire `Tests/Unit/ScoreFileTests.cs` : ancien score supprimé, aucun fichier temporaire restant, suppression impossible simulée par un dossier nommé `daily_score.json`, dossier de sortie absent
- [X] T036 [P] [US3] Écrire `Tests/Acceptance/SafetyCommandTests.cs` : annexe 3, `--gps` absent = code 0 et `null`, trace inutilisable ou corrompue au milieu = code 3 et `null` sans distance partielle, accéléromètre inutilisable = code 3, ancien score supprimé et aucun nouveau, score impossible à supprimer = code 3, distance sous 1 km = avertissement et code 0, lignes ignorées comptées, freinage affiché dès son début, paramètre invalide = code 1 sans toucher à l'ancien score, écriture impossible = code 3, trace avec moins de deux points valides = code 0 et `null`, plus de 10 000 mesures au même instant = avertissement « file pleine » affiché une seule fois ; cite EN-03, EN-04, EN-05, EN-08, EN-09 et EN-12

### Implementation for User Story 3

- [X] T037 [P] [US3] Créer `Core/Geo/Haversine.cs` et `Core/Geo/DistanceAccumulator.cs`
- [X] T038 [US3] Créer `Core/Safety/DailyScore.cs`, avec la constante `MinimumScoredDistanceKm`, selon data-model.md, `DailyScore.Date`, `DailyScore.DistanceKm`, `DailyScore.HarshBrakingCount`, `DailyScore.HarshBrakingPer100Km`, `DailyScore.Parameters`, `DailyScore.RowsRead`, `DailyScore.RowsIgnored` et `DailyScore.Events`
- [X] T039 [US3] Créer `Core/Safety/DailyScoreWriter.cs`, qui écrit dans un flux
- [X] T040 [P] [US3] Créer `Cli/ScoreFile.cs` : suppression préalable, fichier temporaire, puis renommage
- [X] T041 [US3] Ajouter la distance à `Cli/GpsPass.cs`, abandonnée si la trace est inutilisable
- [X] T042 [US3] Créer `Cli/Commands/SafetyCommand.cs` et le brancher dans `Cli/CliApplication.cs`
- [X] T043 [US3] Compléter `docs/notes-algo.md` (moyenne O(1) par mesure, mémoire bornée, distance O(N)) et `docs/ia/journal-prompts.md`

**Checkpoint PR 3**

- **À relire en priorité** : `Core/Safety/BrakingDetector.cs`, `Core/Safety/MovingAverage.cs`, `Core/Safety/DailyScore.cs`
- **Vérifier** :

  ```bash
  dotnet build GmlEdge.slnx -c Release -warnaserror && dotnet test GmlEdge.slnx --no-build -c Release && mkdir -p tmp && dotnet src/GmlEdge.Cli/bin/Release/net10.0/GmlEdge.Cli.dll safety --input data/accelerometer_data.csv --gps data/truck_gps.json --output tmp/daily_score.json; echo "code $?"; cat tmp/daily_score.json
  ```

  Attendu : un `[BRAKING]`, code 0, 10 lignes lues, 1 freinage à -3,45, 10,37 km et un score de 9,65.

---

## Phase 6: `run`, `generate` et mesure mémoire (PR 4)

**Goal**: les deux modules enchaînés, l'utilité du filtre prouvée et le budget mémoire contrôlé

**Independent Test**: lancer `run` avec chaque fichier inutilisable, puis `safety` sur un fichier généré

### Tests de la phase 6

- [X] T044 [P] [US3] Écrire `Tests/Acceptance/RunCommandTests.cs` : tableau des situations de contracts/cli.md avec les codes 0, 1, 2, 3 et 4, distance connue même sans polygone, points invalides signalés une seule fois, trace corrompue au milieu = code 2 et `null`, score impossible à supprimer = code 3 et module ZFE terminé ; cite EN-02, EN-03, EN-05 et EN-09
- [X] T045 [P] [US2] Écrire `Tests/Unit/AccelerometerGeneratorTests.cs` : même graine = même contenu, nombre de lignes exact, freinages de 1 à 2 s, une pointe isolée par tranche
- [X] T046 [P] [US1] Écrire `Tests/Unit/GpsTraceGeneratorTests.cs` : même contenu à paramètres égaux, 1 entrée et 1 sortie avec 10 points comme avec 10 000 (scénario 8 du parcours 1)
- [X] T047 [P] [US2] Écrire `Tests/Acceptance/GenerateCommandTests.cs` : `--hours 0.1 --hz 100` donne 12 freinages à 300 ms et 24 à 0 ms ; `--hz 19` ou moins de 10 s par freinage donne le code 1 et les valeurs minimales ; écriture impossible donne le code 1 ; cite EN-04, EN-08 et EN-09
- [X] T048 [P] [US2] Écrire `Tests/Acceptance/ScalingTests.cs` : doubler les mesures multiplie le temps par 2,5 au plus, sur la médiane de plusieurs essais (SC-005) ; cite EN-11

### Code de la phase 6

- [X] T049 [US3] Créer `Cli/Commands/RunCommand.cs` selon « Enchaînement de `run` » du plan, avec une pause reçue en paramètre C# et toujours nulle pour la commande `run`, et le brancher dans `Cli/CliApplication.cs`
- [X] T050 [P] [US2] Créer `Core/Generation/AccelerometerGenerator.cs` : écriture en flux selon research.md R10
- [X] T051 [P] [US1] Créer `Core/Generation/GpsTraceGenerator.cs` : traversée de la zone d'ouest en est, écriture en flux
- [X] T052 [US2] Créer `Cli/Commands/GenerateCommand.cs` et le brancher dans `Cli/CliApplication.cs`
- [X] T053 [US2] Rétablir le job `memory-budget` dans `.github/workflows/ci.yml`, avec `--quiet` sur `safety` et la vérification des 12 freinages ; citer EN-10 en commentaire du job
- [X] T054 [US2] Noter dans `docs/notes-algo.md` le pic mémoire mesuré par le job et les limites de research.md, puis mettre à jour `docs/ia/journal-prompts.md`

**Checkpoint PR 4**

- **À relire en priorité** : `Cli/Commands/RunCommand.cs`, `Core/Generation/AccelerometerGenerator.cs`, `.github/workflows/ci.yml`
- **Vérifier** :

  ```bash
  dotnet build GmlEdge.slnx -c Release -warnaserror && dotnet test GmlEdge.slnx --no-build -c Release && mkdir -p tmp && CLI=src/GmlEdge.Cli/bin/Release/net10.0/GmlEdge.Cli.dll && dotnet $CLI generate --hours 8 --hz 100 --accel-out tmp/accel.csv --gps-points 100000 --gps-out tmp/gps.json && dotnet $CLI safety --input tmp/accel.csv --gps tmp/gps.json --output tmp/daily_score.json --quiet && grep harshBrakingCount tmp/daily_score.json
  ```

  Attendu : 12 freinages. Le job « Budget mémoire 150 Mo » de la PR est vert et affiche le pic mesuré.

---

## Phase 7: User Story 4 - Suivre une démo claire (Priority: P4) (PR 5)

**Goal**: une commande unique pour la vidéo, et un README suffisant sur une machine propre

**Independent Test**: suivre le README sur une machine propre, réseau coupé après la restauration

### Tests for User Story 4

- [X] T055 [P] [US4] Écrire `Tests/Acceptance/DemoCommandTests.cs` : cas normal puis erreurs annoncées, démo menée jusqu'au bout, pause de 1 000 ms par défaut, mêmes messages avec `--delay-ms 0`, code 0 si tout est conforme, code 1 si un cas donne un autre résultat ou si `data/` est introuvable ; cite EN-07, EN-08 et EN-09
- [X] T056 [P] [US4] Écrire `Tests/Unit/OfflineTests.cs` : `Core` et `Cli` ne référencent aucune bibliothèque réseau (FR-015)

### Implementation for User Story 4

- [X] T057 [US4] Créer `Cli/Commands/DemoCommand.cs` : `run` sur l'annexe 3, puis cas d'erreur de `data/invalid/`, chacun comparé à son code attendu ; pause transmise à `RunCommand` en paramètre C# ; recherche de `data/` selon research.md R11
- [X] T058 [P] [US4] Écrire `README.md` (EN-06) : prérequis, procédure de test en local, commande unique de démo, commandes et options, tableau des codes de sortie
- [X] T059 [US4] Rétablir l'étape « Démo (fumée) » avec `demo --delay-ms 0` dans `.github/workflows/ci.yml`
- [X] T060 [US4] Relire `docs/notes-algo.md` (toutes les fonctions publiques y figurent) et mettre à jour `docs/ia/journal-prompts.md`
- [X] T062 [US4] Compléter `Tests/Acceptance/DemoCommandTests.cs` puis `Cli/Commands/DemoCommand.cs` : score du cas normal dans le dossier courant et affiché, fichier bruité compté sans puis avec filtre, pause avant chaque erreur (scénarios 8 à 10 du parcours 4) ; cite EN-04, EN-05, EN-07 et EN-08
- [X] T063 [US3] Compléter `Tests/Acceptance/SafetyCommandTests.cs` et `Tests/Acceptance/RunCommandTests.cs`, puis `Cli/SafetyModule.cs`, `Cli/Commands/SafetyCommand.cs` et `Cli/Commands/RunCommand.cs` : ancien score supprimé avant toute lecture (FR-014) ; cite EN-05 et EN-09
- [X] T061 [US4] Faire valider par Nicolas la lisibilité de la démo (SC-008) et le README sur une machine propre, en suivant `specs/001-edge-engine/quickstart.md`

**Checkpoint PR 5**

- **À relire en priorité** : `Cli/Commands/DemoCommand.cs`, `README.md`, `Tests/Acceptance/DemoCommandTests.cs`
- **Vérifier** :

  ```bash
  dotnet build GmlEdge.slnx -c Release -warnaserror && dotnet test GmlEdge.slnx --no-build -c Release && dotnet src/GmlEdge.Cli/bin/Release/net10.0/GmlEdge.Cli.dll demo; echo "code $?"
  ```

  Attendu : cas normal, fichier bruité, puis erreurs annoncées, jusqu'au bout, code 0.

---

## Dependencies & Execution Order

- **Ordre des PR** : 1 → 2 → 3 → 4 → 5. Chaque PR part de `main` après la fusion de la précédente.
- **Phase 2** bloque tous les parcours.
- **US1** (phase 3) et **US2** (phase 4) ne dépendent que de la phase 2.
- **US3** (phase 5) dépend de US2, ainsi que de `ConsoleReporter` (T024) et `GpsPass` (T025).
- **Phase 6** dépend de US1, US2 et US3. **US4** (phase 7) dépend de la phase 6.
- **Dans une phase** : tests, puis calculs de `Core`, puis commande de `Cli`, puis documentation.

### Parallel Opportunities

- Tous les tests marqués [P] d'une même phase s'écrivent en parallèle.
- PR 1 : T013, T014 et T015 après T011.
- PR 3 : T037 et T040, puis T038.
- PR 4 : T050 et T051.

## Parallel Example: User Story 1

```text
T018 Tests/Unit/ZoneTests.cs
T019 Tests/Unit/ZoneMonitorTests.cs
T020 Tests/Unit/ConsoleReporterTests.cs
T021 Tests/Acceptance/ZfeCommandTests.cs
```

## Exigences couvertes

| Exigences | Tâches |
|---|---|
| FR-001, FR-006, FR-016, FR-020 | T006 à T016 |
| FR-002 à FR-005 | T018, T019, T021 à T023 |
| FR-007 à FR-010, FR-023 | T028 à T031, T036 |
| FR-011 à FR-014, FR-025 | T032 à T042, T063 |
| FR-015, FR-021 | T055 à T059, T062 |
| FR-017, FR-018 | T010, T016, T021, T036, T044, T049, T058 |
| FR-019, FR-022, FR-024 | T020, T021, T024, T036, T055 |
| FR-026 à FR-029 | T005, T045 à T047, T050 à T052 |
| SC-001, SC-002 | T021 |
| SC-003 | T029, T036 |
| SC-004, SC-005 | T048, T053, T054 |
| SC-006 | T021, T036, T044 |
| SC-007, SC-008 | T055, T056, T061 |

## Implementation Strategy

- **MVP (Minimum Viable Product)** : PR 1 et PR 2. L'alerte ZFE fonctionne seule, sur les données de
  l'annexe 3.
- **Livraisons suivantes** : chaque PR ajoute une commande utilisable, vérifiée par sa commande unique.
- **Arrêt à chaque PR** : Nicolas relit, vérifie et fusionne avant que la suivante commence.
