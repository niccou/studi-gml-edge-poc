# Constitution de la preuve de concept « moteur autonome Edge » de GreenMove Logistics

Examen Studi, bloc 2. Auteur et seul décideur : Nicolas Cousin. Les agents d'intelligence
artificielle (IA) sont des assistants.

## Core Principles

Les neuf principes ci-dessous sont non négociables.

### I. Auteur humain

- Nicolas tranche toute décision d'architecture, de format ou de règle métier.
- Un agent qui rencontre un choix non tranché DOIT proposer 2 ou 3 options (coût, risque, effet sur
  la démo) dans `docs/decisions-en-attente.md` et s'arrêter sur ce point.
- Un agent NE DOIT JAMAIS coder une option « au cas où ».

### II. Une pull request par module

- Chaque module ou lot cohérent fait l'objet d'une pull request (PR), sans limite de lignes.
- Aucun push direct sur `main`. Seul Nicolas fusionne.
- Chaque PR DOIT contenir :
  - **Quoi** ;
  - **Pourquoi**, avec l'exigence de l'énoncé citée ;
  - **Comment vérifier**, avec les commandes exactes ;
  - **À comprendre**, en 3 à 5 points clés ;
  - **Choix ouverts** ;
  - les fichiers à relire en priorité.

### III. Contraintes matérielles de la tablette Zebra ET40

- Le pic mémoire de l'application DOIT rester sous 150 Mo ; il est mesuré et documenté.
- Aucun algorithme en O(N²) : pas de double boucle sur les mêmes données.
- Les fichiers DOIVENT être lus en flux ; un gros fichier n'est jamais chargé en entier.
- La complexité de chaque fonction publique DOIT être notée dans `docs/notes-algo.md`.

### IV. Zéro plantage

- Aucune exception non gérée, quelle que soit l'entrée : fichier absent, JSON (JavaScript Object
  Notation) invalide, ligne CSV (Comma-Separated Values) corrompue, valeur non numérique.
- Chaque erreur DOIT produire un message clair et un code de sortie documenté.
- Les cas d'erreur DOIVENT être testés.

### V. Tests d'abord

- Chaque comportement DOIT avoir un test unitaire automatisé, écrit avant ou avec le code.
- Chaque exigence de l'énoncé DOIT avoir au moins un test d'acceptation automatisé, qui la cite
  et vérifie le résultat attendu sur l'application complète. Seules les mesures sur la tablette
  réelle peuvent rester manuelles ; leur résultat est alors documenté.
- Chaque test d'acceptation DOIT suivre un scénario de test écrit : situation de départ, action,
  résultat attendu.
- Les tests automatisés DOIVENT couvrir au moins 80 % des lignes de code de l'application. Le taux
  est mesuré et indiqué dans chaque PR.
- Les données de l'annexe 3 de l'énoncé DOIVENT être recopiées à l'identique et servir de tests de
  référence.
- Un algorithme NE DOIT JAMAIS être modifié pour coller à une valeur « expected » fausse : l'écart
  est documenté.

### VI. Code lisible sans commentaire

- Les noms DOIVENT être explicites et les fonctions courtes.
- Les commentaires expliquent le pourquoi, jamais le quoi.
- Toute fonction publique DOIT avoir une documentation XML (Extensible Markup Language) qui cite
  l'exigence servie.

### VII. Démontrable

- Une commande unique DOIT lancer la démo de la vidéo : alerte de zone à faibles émissions (ZFE) en
  direct, freinage détecté, erreurs gérées.
- Le README DOIT permettre de tout lancer sur une machine propre.

### VIII. Traçabilité de l'IA

- `docs/ia/journal-prompts.md` DOIT être tenu à jour à chaque échange significatif : date, tâche,
  outil et version, demande, résultat, décision de Nicolas.
- Aucun agent NE DOIT rédiger de texte destiné à la copie d'examen.

### IX. Sécurité et dépendances

- Aucun secret dans le dépôt.
- Seules les versions à support long terme (LTS, Long-Term Support) sont utilisées.
- Toute nouvelle dépendance DOIT être justifiée dans la PR.

## Langue et rédaction

- Code et commits en anglais.
- Documentation, PR et journal en français.
- Les sigles DOIVENT être écrits en toutes lettres à leur première apparition.

## Documents de référence

| Document | Contenu | Principe |
|---|---|---|
| `docs/decisions-en-attente.md` | Choix non tranchés et leurs options | I |
| `docs/notes-algo.md` | Complexité de chaque fonction publique | III |
| `docs/ia/journal-prompts.md` | Journal des échanges avec les agents | VIII |
| `README` | Lancement complet sur une machine propre | VII |

## Governance

- Cette constitution prime sur la spec, le plan et les tâches.
- Seul Nicolas peut la modifier. Un agent ne l'édite que sur sa demande explicite.
- Chaque modification met à jour la version et la date ci-dessous, selon le versionnage sémantique :
  - MAJEURE : principe supprimé ou redéfini de façon incompatible ;
  - MINEURE : principe ou section ajouté, ou règle étendue ;
  - CORRECTIF : clarification ou correction de forme.
- `/speckit-analyze` et la relecture de chaque PR DOIVENT vérifier la conformité à cette
  constitution.

**Version**: 1.3.0 | **Ratified**: 2026-12-21 | **Last Amended**: 2026-12-21
