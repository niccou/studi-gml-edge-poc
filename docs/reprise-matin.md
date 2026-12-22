# Reprise du matin

État au 2026-12-22. Aucune PR de code n'est fusionnée ; seule la PR n° 10 (Claude sur GitHub) est entrée dans `main`.

## État des pull requests

Les PR (pull requests) sont empilées : chacune contient les précédentes. La CI (intégration continue) de
chaque PR se voit avec `gh pr checks <numéro>`.

| Ordre | PR | Branche | Contenu | Tests | Couverture |
|---|---|---|---|---|---|
| 1 | [n° 5](https://github.com/niccou/studi-gml-edge-poc/pull/5) | `feat/skeleton-and-readers` | Squelette, lecture des fichiers, options | 89 | 96 % |
| 2 | [n° 6](https://github.com/niccou/studi-gml-edge-poc/pull/6) | `feat/zfe-module` | Zone à faibles émissions (ZFE), commande `zfe` | 165 | 97 % |
| 3 | [n° 7](https://github.com/niccou/studi-gml-edge-poc/pull/7) | `feat/safety-module` | Freinages, score, commande `safety` | 243 | 98 % |
| 4 | [n° 8](https://github.com/niccou/studi-gml-edge-poc/pull/8) | `feat/run-and-generate` | Commandes `run` et `generate`, mémoire | 286 | 98 % |
| 5 | [n° 9](https://github.com/niccou/studi-gml-edge-poc/pull/9) | `feat/demo-and-readme` | Commande `demo`, README, cette note | 300 | 98 % |

Pic mémoire mesuré par la CI sur 2 880 000 mesures : 55 Mo pour `safety`, 58 Mo pour `run`, pour un budget de
150 Mo. La limite est dans l'application depuis la PR n° 9 ; les PR n° 5 à 8 seules ne l'ont pas.

## Décisions à prendre

Aucune. Le 2026-12-22, Nicolas a tranché D16 à D22 et validé les deux protections ; tout est appliqué dans la
PR n° 9.

Les deux remarques de Copilot sur la PR n° 7 sont traitées dans la PR n° 9 :

- l'ancien score est supprimé avant toute lecture, dans `safety` et `run` ;
- la protection des fichiers d'entrée ne suit pas les liens symboliques : c'est une limite connue, notée dans
  [notes-algo.md](./notes-algo.md).

Sa remarque sur la PR n° 8 (mesurer aussi `run`) est traitée dans la PR n° 9.

## Ordre de relecture

1. **PR n° 6**, `Zone.cs` puis `ZoneMonitor.cs` : le cœur à expliquer en vidéo.
2. **PR n° 7**, `BrakingDetector.cs`, `MovingAverage.cs`, `DailyScore.cs`.
3. **PR n° 5**, `AccelerometerReader.cs`, `GpsTraceReader.cs`, `CliApplication.cs`.
4. **PR n° 8**, `RunCommand.cs`, puis `ci.yml`.
5. **PR n° 9**, `README.md`, puis `DemoCommand.cs`.

Chaque PR a ses questions de relecture. Copilot a laissé une remarque sur la PR n° 5 : le lecteur signale un
polygone ouvert sans ajouter le sommet manquant. C'est voulu : `Zone` relie toujours le dernier sommet au
premier, et le test `AnOpenPolygonBehavesLikeTheClosedOne` le vérifie.

## Fusionner

Dans l'ordre 5, 6, 7, 8, 9, avec « Create a merge commit » (pas « Squash », qui créerait des conflits entre
PR empilées). Après chaque fusion, supprimer la branche fusionnée : GitHub fait alors viser `main` à la PR
suivante. Vérifier cette cible avant de fusionner.

## Commande de démo

```bash
dotnet run --project src/GmlEdge.Cli -c Release -- demo
```

Attendu : `Démo terminée : 15 cas conformes sur 15`, en 20 secondes environ une fois le projet construit.

## Ce qui reste

- **T061** : valider la lisibilité de la démo et le README sur une machine propre.
- **Démo réseau coupé** : non vérifiée, car le conteneur interdit de couper le réseau. Un test vérifie
  seulement que le code n'utilise aucune bibliothèque réseau.
- **`release.yml`** : non exécuté, faute de tag `v*`. L'exécutable Linux autonome a été construit à la main et
  joue la démo ; ceux de Windows et macOS n'ont pas été essayés.
- **Tablette** : mémoire et temps restent à mesurer sur la vraie Zebra ET40.
