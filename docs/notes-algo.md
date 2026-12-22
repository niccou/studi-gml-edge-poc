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

## Module ZFE (zone à faibles émissions)

| Fonction | Temps | Mémoire | Pourquoi |
|---|---|---|---|
| `new Zone(...)` | O(V) | O(V) | Conversion en mètres et boîte englobante, une seule fois |
| `Zone.Locate` et `ZoneMonitor.Update` | O(1) loin de la zone, O(V) sinon | O(1) | La boîte élargie écarte les points lointains ; sinon, un passage sur les côtés pour la distance et un pour le ray casting |
| `Zone.IsInBoundingBox` et `BoundingBox.Contains` | O(1) | O(1) | Quatre comparaisons |
| `Zone.DistanceToEdgeMeters` | O(V) | O(1) | Un passage sur les côtés |
| `GpsPass.RunAsync` et `ZfeCommand.RunAsync` | O(N) loin de la zone, O(N × V) au pire | O(V) | N et V sont deux jeux de données différents : ce n'est pas du O(N²) |

**Écart avec l'énoncé, point GPS n° 3** : l'annexe 3 le marque « IN (Bordure) ». Il est dans la boîte
englobante, mais hors du polygone, à 451 m du bord. L'algorithme n'est pas modifié pour coller à cette valeur
(principe V) : le point déclenche `[WARN ZFE]`, et `[ALERT ZFE]` arrive au point 4.

## Module Safety et score du jour

B : freinages comptés.

| Fonction | Temps | Mémoire | Pourquoi |
|---|---|---|---|
| `MovingAverage.Add` | O(1) amorti | O(1), 10 000 mesures au plus | File circulaire et somme courante : chaque mesure entre et sort une seule fois, rien n'est recalculé |
| `BrakingDetector.Add` | O(1) amorti | O(B) | Compare la moyenne au seuil et garde seulement les freinages |
| `BrakingDetector.Complete` | O(1) | O(1) | Termine le freinage en cours |
| `Haversine.DistanceKm`, `DistanceAccumulator.Add` | O(1) | O(1) | Une formule par point ; seul le point précédent est gardé |
| Propriétés de `DailyScore`, fonctions de `UnixTime` | O(1) | O(1) | Une division ou une conversion |
| `DailyScoreWriter.Write`, `ScoreFile.Write` | O(B) | O(B) | Une entrée par freinage |
| `ScoreFile.DeletePrevious`, `SafetyModule.DeletePreviousScore` | O(1) | O(1) | Une suppression de fichier |
| `SafetyModule.Run`, `SafetyCommand.RunAsync` | O(N) | O(B) | Un seul passage sur les mesures, puis sur les points GPS |

**Pourquoi `decimal`** : la somme courante est mise à jour à chaque mesure. Avec des nombres à virgule
flottante, l'erreur s'accumulerait sur des millions de mesures, et une valeur égale à -2,5 pourrait passer à
tort sous le seuil.

**Annexe 3** : à une mesure par seconde, la fenêtre de 300 ms ne contient qu'une mesure. Le filtre ne lisse
donc rien sur ces données ; son utilité se voit à 100 mesures par seconde.

## Enchaînement et données générées

| Fonction | Temps | Mémoire | Pourquoi |
|---|---|---|---|
| `RunCommand.RunAsync` | O(N) loin de la zone, O(N × V) au pire | O(V + B) | Les deux modules l'un après l'autre, chaque fichier lu une seule fois |
| `AccelerometerGenerator.Write`, `GpsTraceGenerator.Write`, `GenerateCommand.Run` | O(N) | O(1) | Chaque ligne est écrite dès qu'elle est calculée |
| `DemoCommand.RunAsync` | celui de 14 appels à `RunCommand`, plus O(N) pour le fichier bruité lu deux fois | comme `RunCommand` | Petits fichiers de `data/` et 3 600 mesures générées |

**Utilité du filtre** : sur un fichier généré avec 12 freinages et 12 pointes isolées, la fenêtre de 300 ms
trouve 12 freinages. Sans filtre (`--window-ms 0`), 24 sont comptés, dont 12 à tort.

**Temps proportionnel** : un test vérifie que doubler le nombre de mesures multiplie le temps par 2,5 au plus.

## Pic mémoire mesuré

Budget : 150 Mo (annexe 2). Mesures sur 2 880 000 lignes (8 h à 100 mesures par seconde) et 100 000 points GPS,
avec l'application telle qu'elle est livrée, le 2026-12-22 :

| Machine | `safety` | `zfe` | `run` |
|---|---|---|---|
| Conteneur de développement | 55 Mo | 52 Mo | 55 Mo |
| Intégration continue GitHub | 55 Mo | 51 Mo | 58 Mo |

**Pourquoi une limite dans l'application** : les algorithmes gardent très peu de données, mais chaque ligne lue
crée des objets temporaires. .NET les laisse s'accumuler avant de nettoyer, et la quantité tolérée dépend de la
machine, notamment du cache de son processeur. Sans limite, `safety` a donc atteint 175 Mo sur une autre
machine, au-dessus du budget.

**Solution** : `GmlEdge.Cli.csproj` limite le tas .NET (la mémoire des objets) à 100 Mo, avec
`System.GC.HeapHardLimit`. Les 50 Mo restants sont pour .NET lui-même : code chargé, piles, bibliothèques. Si
la limite était atteinte malgré le nettoyage, l'application afficherait une erreur et renverrait le code 1.

**Vérification** : `safety`, dans le conteneur de développement, en forçant la quantité d'objets temporaires
tolérée (variable `DOTNET_GCgen0size`) :

| Quantité tolérée | Sans limite | Avec la limite livrée |
|---|---|---|
| 64 Mo | 110 Mo | 78 Mo |
| 128 Mo | 174 Mo | 78 Mo |
| 256 Mo | 175 Mo | 78 Mo |

**Correction** : les premières mesures de la CI (intégration continue), 64 Mo et 55 Mo, utilisaient une limite
de 150 Mo posée par la CI elle-même. Elles ne décrivaient pas l'application livrée. Cette limite a été retirée
de `ci.yml`. Le job « Budget mémoire 150 Mo » mesure `safety`, `zfe` et `run` à chaque pull request, et
échoue au-dessus de 150 Mo.

## Ligne de commande

| Fonction | Temps | Mémoire | Pourquoi |
|---|---|---|---|
| `CommandLineOptions.Parse` | O(A), avec A arguments | O(A) | Un dictionnaire, sans relire les options déjà vues |
| Chaque option de `CommandLineOptions` | O(1) | O(1) | Recherche dans le dictionnaire |
| `InputFile.Open`, `InputFile.IsFileProblem` | O(1) | O(1) | Ouvre un flux, sans rien lire |
| Fonctions de `ConsoleReporter` | O(1) | O(1) | Une ligne écrite par message |
| `CliApplication.RunAsync` et `GuardAsync` | celui de la commande | O(1) | Choisissent la commande et traduisent les erreurs |

## Limites connues

- **Un seul score conservé** : `daily_score.json` est supprimé puis réécrit à chaque lancement. En
  production, il faudrait un score par jour, gardé jusqu'à son envoi.
- **Liens symboliques non suivis** : une commande refuse d'écrire dans l'un de ses fichiers d'entrée, mais elle
  compare les chemins écrits, sans suivre les liens symboliques (raccourcis vers un autre fichier ou dossier).
  Si `--output` et une entrée mènent au même fichier par un tel lien, la protection ne le voit pas et le
  fichier d'entrée peut être supprimé.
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
- **Zone à cheval sur le 180e méridien ou près d'un pôle** : non gérée, car le plan local suppose une zone de
  la taille d'une ville.
- **Données générées** : le même tirage aléatoire est garanti pour une version donnée de .NET, pas entre deux
  versions majeures.
