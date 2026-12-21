# Contrat : fichiers

Tous les fichiers sont en UTF-8, avec le point comme séparateur décimal.

## Entrées

| Fichier | Format |
|---|---|
| `lyon_polygon.json` | tableau d'objets `{ "lat", "lon" }`, un par sommet |
| `truck_gps.json` | tableau d'objets `{ "id", "timestamp", "lat", "lon" }` ; seuls `lat` et `lon` sont obligatoires |
| `accelerometer_data.csv` | en-tête `timestamp,acc_x,acc_y,acc_z`, puis une mesure par ligne |

L'en-tête est obligatoire, avec ces colonnes dans cet ordre. Seuls les espaces, la casse et la marque
d'encodage UTF-8 (BOM, Byte Order Mark) en début de fichier sont tolérés.

Un fichier est **inutilisable** s'il est absent, interdit en lecture, vide, si son JSON (JavaScript Object
Notation) est invalide, si le polygone a un sommet invalide ou moins de 3
sommets distincts, si l'en-tête de l'accéléromètre est différent, ou s'il n'a aucune ligne valide. Une trace GPS lisible sans point valide est utilisable : la distance vaut `null`.

## Sortie : `daily_score.json`

Résultat attendu avec l'annexe 3 et les paramètres par défaut :

```json
{
  "date": "2023-03-15",
  "distanceKm": 10.37,
  "harshBrakingCount": 1,
  "harshBrakingPer100Km": 9.65,
  "parameters": {
    "thresholdMps2": -2.5,
    "smoothingWindowMs": 300,
    "refractoryPeriodMs": 2000
  },
  "rowsRead": 10,
  "rowsIgnored": 0,
  "harshBrakingEvents": [
    { "timestamp": "2023-03-15T11:33:25Z", "accelerationYMps2": -3.45 }
  ]
}
```

- Distance, score et accélérations sont arrondis à deux décimales, 0,005 étant arrondi à 0,01.
- `distanceKm` et `harshBrakingPer100Km` sont toujours présents, avec `null` si la valeur est inconnue.
- Un instant non entier garde ses décimales, à la milliseconde : `2023-03-15T11:33:25.01Z`.

## Fichiers invalides de test : `data/invalid/`

| Fichier | Cas |
|---|---|
| `empty.json` | fichier vide |
| `polygon-two-vertices.json` | moins de 3 sommets |
| `polygon-bad-syntax.json` | JSON invalide |
| `polygon-bad-vertex.json` | sommet non numérique |
| `polygon-not-closed.json` | polygone non fermé : accepté, avec un avertissement |
| `gps-corrupted-middle.json` | trace corrompue au milieu, avec au moins deux points valides entre l'entrée en zone et la corruption |
| `gps-bad-points.json` | points invalides parmi des points valides |
| `accelerometer-bad-rows.csv` | lignes corrompues, valeurs absurdes et horodatage qui recule |
| `accelerometer-no-valid-row.csv` | aucune ligne valide |
| `accelerometer-bad-header.csv` | en-tête différent |
