# Data Model: Moteur autonome Edge

## GeoPoint

| Champ | Type | Règle |
|---|---|---|
| `Latitude` | nombre | fini, entre -90 et 90 |
| `Longitude` | nombre | fini, entre -180 et 180 |

L'identifiant et l'heure d'un point GPS servent seulement à l'affichage : s'ils manquent, le point reste
valide. Le champ `expected` de l'annexe 3 est ignoré par le moteur et lu seulement par les tests.

## Zone

| Champ | Règle |
|---|---|
| `Vertices` | sommets : au moins 3 distincts ; le dernier peut répéter le premier |
| `BoundingBox` | boîte englobante, calculée une fois à la création |

Un sommet invalide rend le polygone inutilisable. Un polygone non fermé est fermé automatiquement, avec
un avertissement.

## ZoneMonitor

| Champ | Règle |
|---|---|
| `State` | état : `Far`, `Approaching` ou `Inside` ; `Far` au départ |
| `Event` | événement rendu pour chaque point : `None`, `Approach`, `Entry` ou `Exit` |

- **Transitions** : tableau du [plan](./plan.md#module-zfe).
- Un point invalide n'est pas transmis : l'état ne change pas.

## AccelerometerMeasure

| Champ | Type | Règle |
|---|---|---|
| `TimestampMicroseconds` | entier | secondes Unix, décimales acceptées, dans les dates représentables par .NET (années 1 à 9999) ; ne recule pas par rapport à la dernière mesure valide |
| `X`, `Y`, `Z` | `decimal`, m/s² | entre -200 et 200 |

Une ligne valide a exactement 4 colonnes numériques. Les lignes vides sont sautées sans être comptées.

La borne de 200 m/s², soit environ 20 fois la pesanteur, écarte les valeurs absurdes et empêche la somme
de déborder.

## BrakingEvent

| Champ | Règle |
|---|---|
| `StartMicroseconds` | instant, en microsecondes Unix, de la première mesure filtrée strictement sous le seuil |
| `LowestAcceleration` | valeur filtrée la plus négative de l'événement |

Cycle : ouvert au franchissement, signalé aussitôt, enregistré quand il se termine.

## DailyScore

| Champ | Règle |
|---|---|
| `Date` | date en temps universel de la première mesure valide |
| `DistanceKm` | `null` si la trace n'est pas fournie, est inutilisable ou a moins de deux points valides |
| `HarshBrakingCount` | nombre d'événements |
| `HarshBrakingPer100Km` | freinages ÷ distance × 100, calculé avant arrondi ; `null` si la distance est `null` ou inférieure à 1 km |
| `Parameters` | seuil, fenêtre, période réfractaire |
| `RowsRead` | lignes de données lues, valides ou non, sans l'en-tête ni les lignes vides |
| `RowsIgnored` | lignes invalides |
| `Events` | liste des `BrakingEvent`, dans l'ordre |

Sous 1 km, la distance et le nombre de freinages sont quand même écrits, avec un avertissement. La limite
est comparée à la distance avant arrondi.
