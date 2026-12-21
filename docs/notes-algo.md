# Notes sur les algorithmes

La complexité de chaque fonction publique sera notée ici avec le code (principe III de la
constitution).

## Limites connues

- **Un seul score conservé** : `daily_score.json` est supprimé puis réécrit à chaque lancement. En
  production, il faudrait un score par jour, gardé jusqu'à son envoi.
- **Fenêtre presque vide** : au début du fichier ou après un trou de plus de 300 ms, la moyenne ne porte
  que sur une mesure. Une pointe isolée peut alors être comptée comme un freinage.
- **Camion qui longe le bord de la zone** : à cause de l'imprécision du GPS (Global Positioning System),
  il peut entrer et sortir plusieurs fois, donc déclencher plusieurs alertes.
