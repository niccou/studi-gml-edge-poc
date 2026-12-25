# Moteur autonome Edge de GreenMove Logistics

Preuve de concept d'un moteur embarqué dans une tablette de camion, qui fonctionne sans réseau :

- **module ZFE** (zone à faibles émissions) : alerte quand le camion entre dans la zone ;
- **module Safety** : compte les freinages violents et écrit le score du jour dans `daily_score.json`.

## Essayer sans installer .NET

Les exécutables autonomes contiennent déjà .NET. Télécharger le paquet de la
[dernière version](https://github.com/niccou/studi-gml-edge-poc/releases/latest), le décompresser, puis
ouvrir un terminal dans le dossier obtenu :

| Système | Paquet | Commande |
|---|---|---|
| Windows (x64) | `gml-edge-poc-win-x64.zip` | `.\GmlEdge.Cli.exe demo` |
| Linux (x64) | `gml-edge-poc-linux-x64.zip` | `./GmlEdge.Cli demo` |
| macOS (puce Apple) | `gml-edge-poc-osx-arm64.zip` | `./GmlEdge.Cli demo` |

Les exécutables ne sont pas signés : Windows ou macOS peut demander une confirmation au premier lancement.
Les autres commandes de ce fichier s'utilisent de la même façon, en remplaçant
`dotnet run --project src/GmlEdge.Cli -c Release --` par le nom de l'exécutable.

## Prérequis pour construire le projet

[SDK .NET 10](https://dotnet.microsoft.com/download/dotnet/10.0) (kit de développement), sous Windows, Linux
ou macOS. Le réseau sert seulement à la première construction, pour télécharger les paquets de test.

## Lancer la démo

À la racine du dépôt :

```bash
dotnet run --project src/GmlEdge.Cli -c Release -- demo
```

La démo dure environ 20 secondes et enchaîne :

1. le cas normal avec les données de l'énoncé, à raison d'un point GPS (Global Positioning System) par
   seconde. Le score est écrit dans `daily_score.json`, dans le dossier courant, et affiché à l'écran ;
2. un fichier bruité à 100 mesures par seconde, avec 3 vrais freinages : 6 comptés sans filtre, 3 avec ;
3. 13 erreurs provoquées exprès, à raison d'une par seconde.

Elle se termine par `Démo terminée : 15 cas conformes sur 15`. Pour supprimer les pauses, ajouter
`--delay-ms 0`. Un `daily_score.json` déjà présent dans le dossier courant est remplacé.

## Tester en local

```bash
dotnet build GmlEdge.slnx -c Release -warnaserror
dotnet test GmlEdge.slnx --no-build -c Release
```

Résultat attendu : aucun avertissement, aucun échec, aucun test ignoré.

Pour lancer les deux modules sur les données de l'énoncé :

```bash
dotnet run --project src/GmlEdge.Cli -c Release -- run --polygon data/lyon_polygon.json --gps data/truck_gps.json --input data/accelerometer_data.csv --output daily_score.json
```

Résultat attendu : `[WARN ZFE]` au point 3, `[ALERT ZFE]` au point 4, un `[BRAKING]` à -3,45 m/s² et un score
de 9,65 freinages violents pour 100 km dans `daily_score.json`.

## Prouver l'utilité du filtre

La démo le montre sur 36 secondes de mesures. Pour l'essayer sur un fichier plus long, cette séquence génère 6 minutes de mesures bruitées, avec 12 vrais freinages et 12 pointes isolées
(nids-de-poule) :

```bash
dotnet run --project src/GmlEdge.Cli -c Release -- generate --hours 0.1 --hz 100 --accel-out accel.csv --gps-points 1000 --gps-out gps.json
dotnet run --project src/GmlEdge.Cli -c Release -- safety --input accel.csv --gps gps.json --output daily_score.json --quiet
dotnet run --project src/GmlEdge.Cli -c Release -- safety --input accel.csv --gps gps.json --output daily_score.json --quiet --window-ms 0
```

Résultat attendu : 12 freinages avec le filtre, 24 sans.

## Commandes

| Commande | Rôle | Options obligatoires | Options facultatives |
|---|---|---|---|
| `zfe` | Surveiller l'entrée dans la zone | `--polygon`, `--gps` | `--warn-distance-m`, `--delay-ms`, `--quiet` |
| `safety` | Compter les freinages, écrire le score | `--input`, `--output` | `--gps`, `--threshold`, `--window-ms`, `--refractory-ms`, `--quiet` |
| `run` | Enchaîner les deux modules | `--polygon`, `--gps`, `--input`, `--output` | `--warn-distance-m`, `--threshold`, `--window-ms`, `--refractory-ms`, `--quiet` |
| `generate` | Écrire de gros fichiers de test | `--hours`, `--hz`, `--accel-out`, `--gps-points`, `--gps-out` | `--seed`, `--brakings` |
| `demo` | Jouer la démo | aucune | `--delay-ms` |

| Option | Sens | Défaut |
|---|---|---|
| `--threshold` | Un freinage est violent strictement sous cette valeur, en m/s² | -2.5 |
| `--window-ms` | Fenêtre de la moyenne glissante ; 0 = pas de filtre | 300 |
| `--refractory-ms` | Temps minimal entre les débuts de deux freinages comptés | 2000 |
| `--warn-distance-m` | Distance de pré-alerte avant la zone ; 0 = pas de pré-alerte | 500 |
| `--delay-ms` | Pause entre deux points GPS affichés, et avant chaque erreur dans `demo` ; 0 = aucune | 1000 pour `demo`, 0 pour `zfe` |
| `--quiet` | Masque le défilement, jamais les alertes ni les erreurs | non |
| `--seed` | Graine du tirage aléatoire | 42 |
| `--brakings` | Nombre de freinages à générer | 12 |

Les nombres s'écrivent avec un point : `-2.5`. L'ancien fichier `--output` est supprimé à chaque lancement.
Une commande refuse d'écrire dans l'un de ses fichiers d'entrée.

## Messages

| Étiquette | Sens |
|---|---|
| `[INFO]` | Point, mesure, total ou résultat |
| `[WARN ZFE]` | Zone toute proche |
| `[ALERT ZFE]` | Entrée dans la zone |
| `[EXIT ZFE]` | Sortie de la zone |
| `[BRAKING]` | Freinage violent |
| `[WARNING]` | Donnée invalide ignorée ; le traitement continue |
| `[ERROR]` | Fichier inutilisable ; seul le module concerné s'arrête |

## Codes de sortie

| Code | Signification |
|---|---|
| 0 | Succès, même si des lignes ou points invalides ont été ignorés |
| 1 | Commande ou paramètre invalide, ou erreur imprévue |
| 2 | Échec du module ZFE |
| 3 | Échec du module Safety |
| 4 | Échec des deux modules |

`demo` renvoie 0 si chaque cas donne le résultat prévu, 1 sinon. `generate` renvoie 0 ou 1.

## Pour aller plus loin

- [Complexité des algorithmes, pic mémoire et limites connues](docs/notes-algo.md)
- [Spécification](specs/001-edge-engine/spec.md) et [plan technique](specs/001-edge-engine/plan.md)
- [Décisions](docs/decisions-en-attente.md) et [journal des échanges avec l'IA](docs/ia/journal-prompts.md)
  (intelligence artificielle)
