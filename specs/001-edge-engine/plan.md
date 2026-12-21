# Implementation Plan: Moteur autonome Edge

**Branch**: `001-edge-engine` | **Date**: 2026-12-21 | **Spec**: [spec.md](./spec.md)

## Summary

Application console hors ligne qui rejoue une trace GPS (Global Positioning System) pour alerter à
l'entrée d'une zone à faibles émissions (ZFE), compte les freinages violents et écrit
`daily_score.json`. Les calculs sont dans une bibliothèque pure (`Core`), les fichiers, l'affichage et
les pauses dans l'application console (`Cli`). Toutes les données sont lues en flux.

## Technical Context

**Language/Version**: C# sur .NET 10 (version à support long terme)

**Primary Dependencies**: aucune en dehors du SDK (Software Development Kit) .NET

**Storage**: fichiers locaux JSON et CSV, décrits dans [contracts/files.md](./contracts/files.md)

**Testing**: xUnit 2.9.3, `Microsoft.NET.Test.Sdk`, `xunit.runner.visualstudio`, `coverlet.collector`,
aux versions du modèle `dotnet new xunit` du SDK 10

**Target Platform**: PC sous Windows, Linux ou macOS, comme prévu par `release.yml`. La tablette Zebra ET40
est sous Android : `Core`, sans console ni accès fichier, est conçu pour être réutilisé dans une
application .NET pour Android

**Project Type**: application console avec une bibliothèque

**Performance Goals**: alerte en moins d'une seconde (SC-002) ; temps proportionnel au nombre de
mesures (SC-005)

**Constraints**: pic mémoire sous 150 Mo sur 2 880 000 mesures (SC-004) ; aucun réseau ; aucun arrêt
brutal

**Scale/Scope**: une zone, un camion, une journée ; 5 commandes ; 5 pull requests

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| Principe | Réponse du plan | État |
|---|---|---|
| I. Auteur humain | Toutes les décisions (D1 à D15) sont prises par Nicolas et notées dans `docs/decisions-en-attente.md` | Conforme |
| II. Une pull request par module | Découpage en 5 pull requests, plus bas | Conforme |
| III. Contraintes matérielles | Lecture en flux, file bornée, complexités ci-dessous, mesure en intégration continue | Conforme |
| IV. Zéro plantage | Erreurs prévues traitées par module, dernier filet dans `Program`, codes 0 à 4 | Conforme |
| V. Tests d'abord | Annexe 3 comme référence ; tests d'acceptation automatisés par la `Cli` ; couverture de 80 % sur `Core` et `Cli` | Conforme |
| VI. Code lisible | Petites classes, documentation XML exigée par le compilateur | Conforme |
| VII. Démontrable | Commande `demo` et README dans la pull request 5 | Conforme |
| VIII. Traçabilité | Journal mis à jour à chaque pull request | Conforme |
| IX. Dépendances | Paquets de test seulement, justifiés dans [research.md](./research.md) (R9) | Conforme |

**Couverture** : le seuil porte sur `Core` et `Cli` réunis, conformément au principe V.

**Après la conception (phase 1)** : aucune violation. Le ray casting coûte O(N × V), avec N points et V
sommets : ce sont deux jeux de données différents, et non une double boucle sur les mêmes données.

## Project Structure

### Documentation (this feature)

```text
specs/001-edge-engine/
├── spec.md
├── plan.md
├── research.md
├── data-model.md
├── quickstart.md
├── contracts/
│   ├── cli.md
│   └── files.md
├── checklists/requirements.md
└── tasks.md             # créé par /speckit-tasks
```

### Source Code (repository root)

```text
GmlEdge.slnx
Directory.Build.props        # Nullable, avertissements = erreurs, documentation XML
.editorconfig
src/GmlEdge.Core/            # calculs purs : ni console, ni pause, ni chemin de fichier
├── Input/                   # ZoneReader, GpsTraceReader, AccelerometerReader, UnusableInputException
├── Geo/                     # GeoPoint, Haversine, DistanceAccumulator
├── Zfe/                     # Zone, ZoneMonitor, ZoneState, ZoneEvent
├── Safety/                  # AccelerometerMeasure, MovingAverage, BrakingDetector, BrakingEvent,
│                            # DailyScore, DailyScoreWriter
└── Generation/              # AccelerometerGenerator, GpsTraceGenerator
src/GmlEdge.Cli/             # fichiers, affichage, pauses, codes de sortie
├── Program.cs               # dernier filet : toute erreur imprévue donne le code 1
├── CliApplication.cs        # choisit la commande ; reçoit les flux de sortie, donc testable
├── CommandLineOptions.cs
├── ExitCode.cs
├── ConsoleReporter.cs       # étiquettes, --quiet, pause
├── GpsPass.cs               # une seule lecture de la trace : zone et distance
├── ScoreFile.cs             # suppression de l'ancien score, écriture atomique
└── Commands/                # ZfeCommand, SafetyCommand, RunCommand, GenerateCommand, DemoCommand
tests/GmlEdge.Tests/
├── Unit/
└── Acceptance/              # un test par scénario de la spec, à travers CliApplication
data/                        # annexe 3, à l'identique
└── invalid/                 # un petit fichier par cas d'erreur
```

**Structure Decision**: deux projets et un projet de test, comme décidé par Nicolas. Aucune interface ni
injection de dépendances. `Core` reçoit des flux déjà ouverts (`Stream`, `TextReader`) et rend des
résultats ; `Cli` ouvre les fichiers et affiche.

## Algorithmes

### Module ZFE

1. À la création de `Zone`, les sommets sont convertis en mètres sur un plan local, et la boîte
   englobante est calculée une fois.
2. Un point hors de la boîte élargie de la distance de pré-alerte est « loin » : O(1).
3. Sinon, la distance au bord est calculée en O(V). À 1 cm ou moins du bord, le point est dedans.
4. S'il est dans la boîte englobante, le ray casting pair-impair décide, en O(V).

| De \ vers | Loin | Approche | Dedans |
|---|---|---|---|
| **Loin** (état initial) | rien | `[WARN ZFE]` | `[ALERT ZFE]` |
| **Approche** | rien (réarmement) | rien | `[ALERT ZFE]` |
| **Dedans** | sortie | sortie, sans pré-alerte | rien |

« Approche » signifie dehors, à moins de 500 m.

### Module Safety

1. `MovingAverage` garde les mesures des 300 dernières millisecondes, mesure courante comprise. La
   somme courante est tenue en `decimal`, donc sans dérive d'arrondi.
2. La file est un tableau circulaire de 10 000 mesures. Au-delà, la plus ancienne sort et un
   avertissement s'affiche une fois.
3. `BrakingDetector` applique la règle suivante :

```text
franchissement = valeur < seuil et valeur précédente >= seuil (ou première mesure)
si franchissement et période réfractaire écoulée depuis le dernier début compté :
    terminer l'événement ouvert, en ouvrir un nouveau, le signaler
sinon, si un événement est ouvert :
    garder la valeur la plus négative
    le terminer si valeur >= seuil et période réfractaire écoulée
en fin de fichier : terminer l'événement ouvert
```

4. `DailyScore` ne calcule le score qu'à partir de 1 km (constante `MinimumScoredDistanceKm`), distance
   comparée avant arrondi.

### Complexités

N : points ou mesures. V : sommets. B : freinages.

| Traitement | Temps | Mémoire |
|---|---|---|
| Lecture du polygone | O(V) | O(V) |
| Détection de zone | O(1) loin de la zone, O(V) sinon ; total O(N × V) | O(V) |
| Distance de Haversine | O(1) par point, total O(N) | O(1) |
| Moyenne glissante | O(1) amorti par mesure, total O(N) | O(1), file bornée |
| Détection des freinages | O(1) par mesure, total O(N) | O(B) |
| Génération | O(N) | O(1) |

## Enchaînement de `run`

1. Lire le polygone. S'il est inutilisable, signaler l'erreur et continuer sans détection.
2. Lire la trace GPS **une seule fois** : détection de zone et distance. Les points invalides ne sont
   donc signalés qu'une fois, et la distance reste connue même sans polygone.
3. Exécuter le module Safety avec cette distance, ou `null` si la trace est inutilisable. Une trace
   corrompue au milieu est inutilisable : la distance partielle est abandonnée.
4. Renvoyer le code : ZFE seul 2, Safety seul 3, les deux 4.

`demo` appelle `RunCommand` directement en C# et lui transmet la pause en paramètre. La commande `run` n'a
pas d'option `--delay-ms` : elle transmet toujours 0.

## Découpage en pull requests

| PR | Contenu | Intégration continue |
|---|---|---|
| 1 | Squelette, lecture des trois fichiers, options et codes de sortie, `data/invalid/` | déjà dans `main` ; retire la démo et le job mémoire de `ci.yml`, et remet la CI au vert |
| 2 | Module ZFE et commande `zfe` | inchangée |
| 3 | Module Safety, score et commande `safety` | inchangée |
| 4 | Commandes `run` et `generate`, mesure mémoire | ajoute le job mémoire et les 12 freinages |
| 5 | Commande `demo` et README | ajoute l'étape de démo |

- Dans le job mémoire, `safety` doit recevoir `--quiet`. Sans cela, il afficherait 2 880 000 lignes.
- `release.yml` a besoin du README : aucun tag `v*` avant la PR 5.

## Complexity Tracking

Aucune violation à justifier.
