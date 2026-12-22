# Contrat : ligne de commande

`GmlEdge.Cli <commande> [options]`. Une option a la forme `--nom valeur`, sauf `--quiet`, sans valeur.

## Commandes

| Commande | Options obligatoires | Options facultatives |
|---|---|---|
| `zfe` | `--polygon`, `--gps` | `--warn-distance-m`, `--delay-ms`, `--quiet` |
| `safety` | `--input`, `--output` | `--gps`, `--threshold`, `--window-ms`, `--refractory-ms`, `--quiet` |
| `run` | `--polygon`, `--gps`, `--input`, `--output` | `--warn-distance-m`, `--threshold`, `--window-ms`, `--refractory-ms`, `--quiet` |
| `generate` | `--hours`, `--hz`, `--accel-out`, `--gps-points`, `--gps-out` | `--seed`, `--brakings` |
| `demo` | aucune | `--delay-ms` |

## Valeurs

| Option | Défaut | Valeurs acceptées |
|---|---|---|
| `--threshold` | -2.5 | strictement négative, en m/s² |
| `--window-ms` | 300 | entier, 0 ou plus ; 0 = valeur brute |
| `--refractory-ms` | 2000 | entier, 0 ou plus |
| `--warn-distance-m` | 500 | 0 ou plus ; 0 = pas de pré-alerte |
| `--delay-ms` | 1000 pour `demo`, 0 pour `zfe` | entier, 0 ou plus ; 0 = aucune pause |
| `--seed` | 42 | entier |
| `--brakings` | 12 | entier, 0 ou plus |
| `--hours` | aucun | décimales acceptées ; au moins 10 s par freinage, et 10 s au total |
| `--hz` | aucun | entier, de 20 à 1000 |
| `--gps-points` | aucun | entier, 10 ou plus |

Si `--hz` ou `--hours` est trop petit, le message donne les valeurs minimales.

Un fichier à écrire qui est aussi un fichier d'entrée de la même commande est refusé, de même qu'une durée
`--hours` de plus de 69 millions d'heures.

Une commande ou option inconnue, répétée, sans valeur ou hors limites donne le code 1, avant toute
lecture, écriture ou suppression de fichier.

## Codes de sortie

| Code | Signification |
|---|---|
| 0 | Succès, même avec des lignes ou points ignorés |
| 1 | Commande ou paramètre invalide, ou erreur imprévue |
| 2 | Échec du module ZFE |
| 3 | Échec du module Safety |
| 4 | Échec des deux modules |

| Situation | `zfe` | `safety` | `run` |
|---|---|---|---|
| Polygone inutilisable | 2 | sans objet | 2 |
| Trace GPS inutilisable, même corrompue au milieu | 2 | 3, score écrit avec `null` | 2, score écrit avec `null` |
| Distance inférieure à 1 km | 0 | 0, score `null` | 0, score `null` |
| `--gps` non fourni | 1 | 0, score écrit avec `null` | 1 |
| Accéléromètre inutilisable | sans objet | 3, aucun score | 3, aucun score |
| Score impossible à supprimer ou à écrire | sans objet | 3 | 3 |
| Polygone et accéléromètre inutilisables | sans objet | sans objet | 4 |

`demo` renvoie 0 ou 1. `generate` renvoie 0 ou 1.

`safety` et `run` suppriment l'ancien score avant de lire le moindre fichier. Si c'est impossible, `safety`
s'arrête et `run` continue avec le module ZFE.

## Messages

| Étiquette | Usage | Sortie | Masqué par `--quiet` |
|---|---|---|---|
| `[INFO]` | défilement des points et des mesures | standard | oui |
| `[INFO]` | totaux et résultat final | standard | non |
| `[WARN ZFE]` | pré-alerte | standard | non |
| `[ALERT ZFE]` | entrée dans la zone | standard | non |
| `[EXIT ZFE]` | sortie de la zone | standard | non |
| `[BRAKING]` | début d'un freinage violent | standard | non |
| `[WARNING]` | ligne ou point ignoré, polygone fermé automatiquement, distance trop courte, file pleine | erreur | non |
| `[ERROR]` | erreur bloquante, avec le fichier et la cause | erreur | non |

Le texte des messages est en français. La pause a lieu après l'affichage d'un point et de son alerte,
jamais après le dernier point. Seules `zfe` et `demo` ont l'option `--delay-ms`.
Dans `demo`, la même pause précède aussi chaque erreur provoquée.

## Démo

1. Cas normal sur l'annexe 3 : `daily_score.json` est écrit dans le dossier courant et son contenu s'affiche.
2. Fichier bruité de 36 s à 100 mesures par seconde, avec 3 freinages et 3 pointes isolées, traité avec une
   fenêtre de 0 ms puis de 300 ms : 6 et 3 freinages, affichés côte à côte.
3. Treize erreurs provoquées, chacune comparée à son code attendu.

Les cas 2 et 3 écrivent dans un dossier temporaire, supprimé à la fin.
