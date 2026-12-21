# Décisions en attente

Nicolas tranche chaque point. Aucun agent ne code une option avant sa décision (principe I de la
constitution).

## D16. Où la démo laisse-t-elle `daily_score.json` ?

Rien ne le précise. En attendant, la démo écrit dans un dossier temporaire, supprimé à la fin : elle ne peut
donc écraser aucun vrai score.

| Option | Coût | Risque | Effet sur la démo |
|---|---|---|---|
| A. Dossier temporaire (comportement actuel) | aucun | aucun | Le score s'affiche à l'écran, mais aucun fichier à ouvrir |
| B. Dossier courant, pour le cas normal seulement | faible | remplace un score déjà présent | Le fichier peut être ouvert en vidéo juste après (exigence EN-05) |
| C. Afficher aussi le contenu du fichier à l'écran | faible | sortie plus longue | Le contenu est visible sans ouvrir de fichier |

Recommandation : B. En attendant, la commande `run` du README écrit le fichier dans le dossier courant.

## D17. Faut-il une pause entre les erreurs provoquées de la démo ?

La spécification prévoit une pause seulement entre deux points GPS. Les 13 erreurs s'affichent donc d'un coup.

| Option | Coût | Risque | Effet sur la démo |
|---|---|---|---|
| A. Aucune pause (comportement actuel) | aucun | difficile à suivre en vidéo | Il faut remonter dans le terminal pour commenter |
| B. Même pause `--delay-ms` avant chaque erreur | faible, FR-024 à compléter | aucun | Environ 13 s de plus, chaque erreur se lit |
| C. Attendre une touche avant chaque erreur | moyen | bloque si personne n'appuie, contraire à « sans autre action » | Rythme libre |

Recommandation : B.

# Décisions prises

| Décision | Choix de Nicolas | Date |
|---|---|---|
| D1. Pré-alerte `[WARN ZFE]` (FR-005) | A : une fois par approche, pas à la sortie, réarmée à 500 m ou plus | 2026-12-21 |
| D2. Fenêtre et période réfractaire (FR-010) | A : 300 ms et 2 000 ms | 2026-12-21 |
| D3. Format de `daily_score.json` (FR-014) | C : fichier complet avec la liste horodatée des freinages ; l'énoncé n'impose aucun format | 2026-12-21 |
| D4. Premier point déjà dans la zone | A : il déclenche une alerte | 2026-12-21 |
| D5. Point exactement sur un côté | A : il est dans la zone, avec un test explicite | 2026-12-21 |
| D6. Données invalides | A : lignes et points ignorés, signalés et comptés. Une erreur bloquante arrête seulement le module concerné, l'autre continue ; code de sortie différent de 0 | 2026-12-21 |
| D7. Horodatages de l'accéléromètre et date du score | A : secondes Unix, décimales acceptées ; date tirée de ce fichier, en temps universel. Un horodatage qui recule est une ligne invalide | 2026-12-21 |
| D8. Ancien `daily_score.json` | A : supprimé au début du traitement Safety. Suppression impossible : erreur bloquante du module Safety, avec un message clair | 2026-12-21 |
| D9. Limites de `generate` | A : refus sous 20 mesures par seconde ou sous 10 s par freinage, code 1, message avec les valeurs minimales | 2026-12-21 |
| D10. En-tête de l'accéléromètre | A : en-tête exact, sinon fichier refusé. Espaces, casse et marque d'encodage UTF-8 tolérés | 2026-12-21 |
| D11. Sommet de polygone invalide | A : polygone refusé. Un polygone non fermé est accepté et fermé automatiquement, avec un avertissement | 2026-12-21 |
| D12. Distance trop courte | Score `null` sous 1 km ; distance et freinages écrits, avertissement, code 0 ; limite dans une constante nommée | 2026-12-21 |
| D13. Seuil de freinage | Strict : freinage si la valeur filtrée est inférieure à -2,5 m/s² ; fin et réarmement à -2,5 m/s² ou plus | 2026-12-21 |
| D14. Valeurs absurdes | Accélération hors de ±200 m/s² ou horodatage hors des dates représentables : ligne invalide | 2026-12-21 |
| D15. Trace GPS corrompue au milieu | Alertes déjà affichées conservées, échec du module ZFE, distance et score à `null`, jamais de distance partielle | 2026-12-21 |

Les cinq clarifications suivantes (freinage continu, valeur enregistrée, `--delay-ms`, codes de sortie,
`generate`) sont dans la section « Clarifications » de `specs/001-edge-engine/spec.md`.

## Contraintes décidées pour le plan

- L'option `--delay-ms` remplace toute notion de « vitesse de démo » (`--speed`).
- La pause est seulement dans l'affichage (`Cli`), jamais dans les moteurs (`Core`).
- Structure confirmée : `GmlEdge.slnx`, `src/GmlEdge.Core`, `src/GmlEdge.Cli`, `tests/GmlEdge.Tests`
  avec xUnit.
- Options des commandes :

  | Commande | Options |
  |---|---|
  | `zfe` | `--polygon`, `--gps`, `--quiet`, `--delay-ms` |
  | `safety` | `--input`, `--gps` (facultative), `--output`, `--quiet` |
  | `run` | `--polygon`, `--gps`, `--input`, `--output`, `--quiet` |

- Le seuil, la fenêtre, la période réfractaire et la distance de pré-alerte sont aussi des options. Détail
  dans `specs/001-edge-engine/contracts/cli.md`.
- `--quiet` masque le défilement des points et des mesures, jamais les alertes ni les erreurs.
- `generate` : `--seed` vaut 42 et `--brakings` 12 par défaut.
- Intégration continue :
  - `ci.yml`, `release.yml` et `dependabot.yml` sont entrés dans `main` avec la pull request n° 2. La CI
    (intégration continue) est rouge jusqu'à la première pull request de code, qui doit la remettre au
    vert ;
  - l'étape de démo (`demo --delay-ms 0`) et le job mémoire entrent avec les pull requests qui
    livrent ces commandes, sans jamais laisser un test désactivé ;
  - le job mémoire vérifie que `safety` trouve exactement 12 freinages ;
  - la couverture échoue sous 80 % des lignes de l'application, `Core` et `Cli` (principe V), lues
    dans le rapport Cobertura, sans nouvelle dépendance.

## Note sur D2

Constat sur `data/accelerometer_data.csv` : les horodatages augmentent de 1 par ligne. Lus comme des
secondes Unix, ils donnent une mesure par seconde. Le minimum de l'axe Y dépend alors du nombre de
mesures par fenêtre :

| Mesures par fenêtre | Minimum filtré (m/s²) | Freinage détecté à -2,5 |
|---|---|---|
| 1 | -3,45 | Oui |
| 2 | -2,33 | Non |
| 3 | -1,82 | Non |

Les trois options proposées ne contenaient qu'une mesure par fenêtre : elles détectent le
freinage, mais ne filtrent rien sur ce fichier. L'effet du filtre doit être montré avec un jeu de
test supplémentaire, à fréquence plus élevée.

## Note sur D3

Contenu, noms de champs en anglais, arrondi à deux décimales et dates en temps universel validés par
Nicolas. Résultat attendu avec les données de l'annexe 3 :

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
