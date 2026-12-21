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
- **Pas de mesure sur la tablette** : la Zebra ET40 est sous Android (annexe 1 de l'énoncé : « Accès : API
  Android (Natif) »). Le POC (preuve de concept) valide les algorithmes sur PC, pas sur la tablette.
  `GmlEdge.Core` n'a ni console ni accès fichier : il est donc conçu pour être réutilisé dans une application
  .NET pour Android. La mémoire et le temps restent à mesurer sur la vraie tablette.
