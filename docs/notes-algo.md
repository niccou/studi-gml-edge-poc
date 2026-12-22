# Notes sur les algorithmes

Complexité de chaque fonction publique (principe III de la constitution). N : points ou mesures lus.
V : sommets du polygone.

## Lecture des fichiers

| Fonction | Temps | Mémoire | Pourquoi |
|---|---|---|---|
| `ZoneReader.ReadAsync` | O(V) | O(V) | Les sommets restent en mémoire : ils servent à chaque point GPS (Global Positioning System) |
| `GpsTraceReader.ReadAsync` | O(N) | O(1) | Un point à la fois, tampon de 128 octets |
| `AccelerometerReader.Read` | O(N) | O(1) | Une ligne à la fois |
| `GeoPoint.IsValid` | O(1) | O(1) | Deux comparaisons par coordonnée |

## Ligne de commande

| Fonction | Temps | Mémoire | Pourquoi |
|---|---|---|---|
| `CommandLineOptions.Parse` | O(A), avec A arguments | O(A) | Un dictionnaire, sans relire les options déjà vues |
| Chaque option de `CommandLineOptions` | O(1) | O(1) | Recherche dans le dictionnaire |
| `CliApplication.RunAsync` et `GuardAsync` | celui de la commande | O(1) | Choisissent la commande et traduisent les erreurs |

## Limites connues

- **Un seul score conservé** : `daily_score.json` est supprimé puis réécrit à chaque lancement. En
  production, il faudrait un score par jour, gardé jusqu'à son envoi.
- **Fenêtre presque vide** : au début du fichier ou après un trou de plus de 300 ms, la moyenne ne porte
  que sur une mesure. Une pointe isolée peut alors être comptée comme un freinage.
- **Camion qui longe le bord de la zone** : à cause de l'imprécision du GPS,
  il peut entrer et sortir plusieurs fois, donc déclencher plusieurs alertes.
- **Pas de mesure sur la tablette** : la Zebra ET40 est sous Android (annexe 1 de l'énoncé : « Accès : API
  Android (Natif) »). Le POC (preuve de concept) valide les algorithmes sur PC, pas sur la tablette.
  `GmlEdge.Core` n'a ni console ni accès fichier : il est donc conçu pour être réutilisé dans une application
  .NET pour Android. La mémoire et le temps restent à mesurer sur la vraie tablette.
- **Ligne ou élément géant** : une ligne CSV (Comma-Separated Values) ou un élément JSON (JavaScript Object
  Notation) de plusieurs centaines de mégaoctets serait chargé en entier, car .NET lit une ligne ou un
  élément à la fois.
