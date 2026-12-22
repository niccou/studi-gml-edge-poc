# Research: Moteur autonome Edge

Les points marqués « vérifié » ont été testés le 2026-12-21 avec le SDK 10.0.404, sur un prototype
jetable.

## R1. Lire la trace GPS en flux

- **Decision**: `JsonSerializer.DeserializeAsyncEnumerable<JsonElement>`, puis contrôle de chaque
  élément à la main.
- **Rationale**: un élément au mauvais format peut être ignoré sans arrêter la lecture. Vérifié : 1 million
  de points lus avec un pic de 61 Mo ; un fichier vide, tronqué ou qui n'est pas un tableau lève
  `JsonException`.
- **Alternatives considered**: désérialiser vers un type C# (un seul point invalide arrête tout) ;
  `Utf8JsonReader` à la main (plus long à écrire et à expliquer).
- **À savoir**: le tampon de lecture est réduit à 128 octets (`DefaultBufferSize`). Vérifié : avec la
  taille par défaut, une petite trace corrompue au milieu ne donne aucun point avant l'erreur ; avec 128
  octets, 3 des 4 points valides sortent, sans ralentir la lecture. Le dernier point avant la corruption
  peut donc manquer. Les alertes déjà affichées restent justes, le module ZFE échoue et la distance devient `null`, jamais partielle.
- **À savoir**: `1e999` est lu comme l'infini. Il faut donc vérifier que chaque nombre est fini.

## R2. Représenter le temps et les accélérations

- **Decision**: `decimal` pour les accélérations ; horodatages en microsecondes entières (`long`).
- **Rationale**: avec des nombres à virgule flottante, une somme mise à jour des millions de fois
  dérive, et une valeur égale à -2,5 pourrait passer à tort sous le seuil. `decimal` calcule juste.
  Vérifié : environ 0,35 s pour analyser et additionner 2 880 000 valeurs.
- **Alternatives considered**: `double` avec recalcul périodique de la somme (plus difficile à
  expliquer).

## R3. Fenêtre de la moyenne glissante

- **Decision**: la fenêtre contient les mesures dont l'instant est supérieur à `t - 300 ms` et
  inférieur ou égal à `t`. Avec 0 ms, seule la mesure courante compte.
- **Rationale**: elle n'utilise que le passé, comme sur un vrai camion. À 100 mesures par seconde, elle
  contient 30 mesures ; à une par seconde, une seule.
- **Alternatives considered**: fenêtre centrée (elle a besoin de mesures futures).

## R4. File bornée

- **Decision**: 10 000 mesures au plus ; au-delà, la plus ancienne sort et un avertissement s'affiche.
- **Rationale**: des horodatages égaux ne font jamais sortir les anciennes mesures. La borne couvre une
  fenêtre de 300 ms jusqu'à environ 33 000 mesures par seconde.
- **Alternatives considered**: file sans limite (contraire au principe III).

## R5. Géométrie

- **Decision**: conversion en mètres sur un plan local, centré sur la latitude moyenne du polygone.
  Tolérance de 1 cm pour « sur un côté ».
- **Rationale**: une seule unité pour la boîte, la distance et la tolérance. À l'échelle d'une ville,
  l'erreur est négligeable. La distance parcourue utilise Haversine, comme décidé.
- **Alternatives considered**: calcul en degrés (un degré n'a pas la même longueur en latitude et en
  longitude).

## R6. Suppression et écriture du score

- **Decision**: supprimer l'ancien fichier avant de lire le moindre fichier de données, écrire
  `daily_score.json.tmp` dans le même dossier, puis le renommer.
- **Rationale**: un renommage dans le même dossier ne laisse jamais un fichier à moitié écrit. Supprimer
  d'abord évite qu'une coupure pendant la lecture laisse un ancien score.
- **À savoir**: sous Linux, un fichier ouvert par un autre programme peut quand même être supprimé
  (vérifié). Le test d'un score impossible à supprimer place donc un **dossier** nommé
  `daily_score.json` : la suppression échoue avec `UnauthorizedAccessException` (vérifié sous Linux).

## R7. Nombres et textes

- **Decision**: `CultureInfo.InvariantCulture` pour toute lecture et écriture de nombre ; fins de ligne
  `\n` dans les fichiers générés ; console en UTF-8. Un test s'exécute avec la culture `fr-FR`.
- **Rationale**: sur un Windows français, la virgule serait sinon prise pour séparateur décimal.

## R8. Options de la ligne de commande

- **Decision**: petite classe `CommandLineOptions` écrite à la main.
- **Rationale**: moins de quinze options, toutes de la forme `--nom valeur`, sauf `--quiet`.
- **Alternatives considered**: `System.CommandLine` (dépendance supplémentaire).

## R9. Paquets de test

| Paquet | Pourquoi |
|---|---|
| `xunit` | Choix de Nicolas ; version fournie par le modèle du SDK |
| `Microsoft.NET.Test.Sdk` | Nécessaire à `dotnet test` |
| `xunit.runner.visualstudio` | Permet à `dotnet test` de trouver les tests xUnit |
| `coverlet.collector` | Produit le rapport Cobertura lu par `ci.yml` |

- **Alternatives considered**: `xunit.v3`, plus récent, mais non fourni par le modèle du SDK.
- Vérifié : `dotnet test --collect:"XPlat Code Coverage"` donne un seul rapport avec `Core` et `Cli`, et
  le contrôle de couverture de `ci.yml` le lit correctement.
- Les tests appellent `CliApplication` directement. Lancée comme programme séparé, la `Cli` ne serait
  pas comptée dans la couverture.

## R10. Données générées au résultat garanti

- **Decision**: la durée est divisée en autant de tranches que de freinages. Chaque tranche contient un
  freinage au début et une pointe isolée plus loin.
  - bruit : entre -0,3 et +0,3 m/s² ;
  - freinage : 1 à 2 s, entre -7 et -4 m/s² ;
  - pointe : une mesure entre -8 et -4 m/s², au moins 2 s après le début du freinage.
- **Rationale**: chaque pas de la moyenne monte ou descend toujours dans le même sens au début et à la
  fin d'un freinage, car le freinage est bien plus fort que le bruit. Il n'y a donc jamais de double
  comptage. À 100 mesures par seconde, une pointe pèse au plus 0,57 m/s² dans la moyenne, bruit
  compris. Avec une fenêtre de 0 ms, chaque pointe est comptée : 24 au lieu de 12.
- **À savoir**: la garantie demande au moins 4 mesures par fenêtre. D'où les minimums de D9 : 20 mesures
  par seconde et 10 s par freinage.
- **Trace GPS**: ligne droite d'ouest en est à travers la zone, donc 1 entrée et 1 sortie. Il faut au
  moins 10 points pour qu'un point tombe toujours dans la zone.

## R11. Emplacement des données de démo

- **Decision**: chercher `data/` dans le dossier courant, puis à côté de l'exécutable.
- **Rationale**: fonctionne depuis le dépôt et depuis le paquet produit par `release.yml`.

## Limites connues, à reporter dans docs/notes-algo.md

- Une ligne CSV ou un élément JSON de plusieurs centaines de mégaoctets serait chargé en entier : .NET
  lit une ligne ou un élément à la fois. Si la mémoire manque, le dernier filet tente de renvoyer 1.
- La reproductibilité de `generate` dépend de l'algorithme de `System.Random`, stable pour une version
  donnée de .NET.
