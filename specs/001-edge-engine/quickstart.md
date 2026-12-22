# Quickstart : vérifier le moteur Edge

Commandes à lancer à la racine du dépôt. Les options sont décrites dans
[contracts/cli.md](./contracts/cli.md).

## Prérequis

SDK .NET 10. Aucun réseau après la restauration des paquets.

```bash
dotnet restore GmlEdge.slnx
dotnet build GmlEdge.slnx --no-restore -c Release -warnaserror
CLI=src/GmlEdge.Cli/bin/Release/net10.0/GmlEdge.Cli.dll
mkdir -p tmp
```

## 1. Tests (toutes les PR)

```bash
dotnet test GmlEdge.slnx --no-build -c Release
```

Attendu : aucun échec, aucun test désactivé.

## 2. Zone à faibles émissions (PR 2)

```bash
dotnet "$CLI" zfe --polygon data/lyon_polygon.json --gps data/truck_gps.json; echo "code $?"
```

Attendu : `[WARN ZFE]` au point 3, `[ALERT ZFE]` au point 4, rien de plus au point 5, code 0.

## 3. Freinages et score (PR 3)

```bash
dotnet "$CLI" safety --input data/accelerometer_data.csv --gps data/truck_gps.json --output tmp/daily_score.json; echo "code $?"
```

Attendu : un `[BRAKING]`, code 0 et le contenu décrit dans [contracts/files.md](./contracts/files.md).

## 4. Erreurs et codes de sortie (PR 4)

```bash
dotnet "$CLI" run --polygon absent.json --gps data/truck_gps.json --input data/accelerometer_data.csv --output tmp/daily_score.json; echo "code $?"
dotnet "$CLI" run --polygon absent.json --gps data/truck_gps.json --input absent.csv --output tmp/daily_score.json; echo "code $?"
```

Attendu : code 2 avec un score écrit, puis code 4 sans score.

## 5. Filtre et volume (PR 4)

```bash
dotnet "$CLI" generate --hours 8 --hz 100 --accel-out tmp/accel.csv --gps-points 100000 --gps-out tmp/gps.json
dotnet "$CLI" safety --input tmp/accel.csv --gps tmp/gps.json --output tmp/filtre.json --quiet
dotnet "$CLI" safety --input tmp/accel.csv --gps tmp/gps.json --output tmp/brut.json --quiet --window-ms 0
```

Attendu : 12 freinages dans `filtre.json`, 24 dans `brut.json`. Le pic mémoire est mesuré par le job
« Budget mémoire » de l'intégration continue. En local, il se mesure en plaçant `/usr/bin/time -v` devant
la commande `safety` (paquet `time`, absent du conteneur de développement).

## 6. Démo (PR 5)

```bash
dotnet "$CLI" demo; echo "code $?"
```

Attendu : cas normal et contenu de `daily_score.json`, fichier bruité (6 freinages sans filtre, 3 avec), puis
erreurs annoncées, jusqu'au bout, code 0.
