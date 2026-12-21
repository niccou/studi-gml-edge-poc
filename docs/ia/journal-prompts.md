# Journal des prompts

Suivi des échanges significatifs avec les agents d'intelligence artificielle (principe VIII de la
constitution).

| Date | Tâche | Outil et version | Demande | Résultat | Décision de Nicolas |
|---|---|---|---|---|---|
| 2026-12-21 | Constitution | 2.1.354 (Claude Code), modèle Opus 5.6 | Rédiger la constitution à partir de neuf principes fournis, puis ajouter tests d'acceptation, scénarios et couverture de 80 % | Constitution 1.3.0, pull request n° 1 | Tests d'acceptation automatisés ; pull request fusionnée |
| 2026-12-21 | Spécification | 2.1.354 (Claude Code), modèle Opus 5.6 | Spécifier le moteur Edge (modules ZFE et Safety) à partir de la description et des décisions fournies | Spécification `001-edge-engine` et six décisions en attente ; données de l'annexe 3 placées dans `data/` et vérifiées | D1 : A, D2 : A, D3 : C ; D4 à D7 validées ; une erreur bloquante n'arrête que le module concerné ; déroulé de la démo précisé ; D8 : ancien score supprimé, erreur bloquante de Safety si c'est impossible ; horodatages égaux acceptés et trace GPS du même jour validés |
| 2026-12-21 | Clarification | 2.1.354 (Claude Code), modèle Opus 5.6 | Repérer les ambiguïtés de la spécification et poser au plus cinq questions | Cinq clarifications intégrées à la spécification | Freinage continu : un seul événement ; valeur la plus négative enregistrée ; pause `--delay-ms` ; codes de sortie 0 à 4 ; `generate` produit accéléromètre et trace GPS ; options des commandes et entrée progressive de l'intégration continue |
| 2026-12-21 | Plan technique | 2.1.354 (Claude Code), modèle Opus 5.6 | Planifier le moteur en C# et .NET 10, avec structure, algorithmes et découpage en 5 pull requests imposés par Nicolas | Plan, recherche, modèle de données, contrats et guide de vérification ; points techniques vérifiés sur un prototype jetable | Plan validé ; D9 à D12 tranchées ; seuil strict, valeurs absurdes refusées, aucune distance partielle ; couverture de 80 % sur `Core` et `Cli` |
