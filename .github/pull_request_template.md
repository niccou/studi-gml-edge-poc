<!-- Une PR = un module ou un lot cohérent. Seul Nicolas fusionne. -->

## Tâches
<!-- Ids Spec Kit (ex. T004 à T009) et titres -->

## Quoi
<!-- Ce qui change, en 3 lignes maximum -->

## Pourquoi
<!-- Exigence servie : énoncé bloc 2 (dossier 4, annexe 2 ou 3), principe de la constitution -->

## Comment vérifier
```bash
# commandes exactes
```
Résultat attendu :

## À comprendre (pour Nicolas)
<!-- 3 à 5 points clés du code : complexité, choix de structure, gestion d'erreur -->
1.
2.
3.

## À relire en priorité
<!-- Fichiers du cœur : ray casting et bounding box, freinage et score, gestion des erreurs. Le reste se survole si la CI est verte -->
-

## Questions de relecture
<!-- 2 ou 3 questions auxquelles Nicolas doit savoir répondre avant de fusionner (préparent la vidéo) -->
- [ ]
- [ ]

## Choix ouverts
<!-- Ce que l'agent a supposé faute de décision ; renvoyer vers docs/decisions-en-attente.md. « Aucun » si rien -->

## Check-list
- [ ] Tests écrits avant ou avec le code, cas d'erreur compris
- [ ] Aucun algorithme en O(N²), complexité notée dans `docs/notes-algo.md` si fonction publique
- [ ] Aucune exception non gérée possible sur une entrée invalide
- [ ] Lecture en flux pour les fichiers de données (pas de chargement complet)
- [ ] Commentaires = pourquoi, pas quoi ; doc XML sur les fonctions publiques
- [ ] Aucun secret, aucune dépendance ajoutée sans justification
- [ ] `README.md` à jour si une commande change
- [ ] `docs/ia/journal-prompts.md` à jour
- [ ] CI verte
