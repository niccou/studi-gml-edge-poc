# Notes sur les algorithmes

La complexité de chaque fonction publique sera notée ici avec le code (principe III de la
constitution).

## Limites connues

- **Un seul score conservé** : `daily_score.json` est supprimé puis réécrit à chaque lancement. En
  production, il faudrait un score par jour, gardé jusqu'à son envoi.
