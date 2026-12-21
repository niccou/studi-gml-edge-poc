# Exigences de l'énoncé

Citations de l'énoncé Studi (bloc 2), fournies par Nicolas. L'énoncé complet n'est pas dans le dépôt.
Chaque test d'acceptation cite au moins un identifiant de ce tableau (principe V de la constitution).

| Id | Source | Citation | Vérifiée par |
|---|---|---|---|
| EN-01 | Dossier 4, module 1 | « Implémentez le Ray Casting (Point in Polygon) + l'optimisation Bounding Box. » | T021 |
| EN-02 | Dossier 4, module 1 | « Input : lyon_polygon.json + truck_gps.json. » « Output : Log [ALERT ZFE]. » | T021, T044 |
| EN-03 | Dossier 4, module 2 | « Lisez le fichier accelerometer_data.csv. » | T036, T044 |
| EN-04 | Dossier 4, module 2 | « Appliquez un mécanisme de Filtrage/Seuil (> 2.5G) pour identifier le "Freinage Violent" caché dans le bruit. » | T036, T047 |
| EN-05 | Dossier 4, module 2 | « Output : Fichier daily_score.json. (Constitué d'un format de donnée que vous aurez défini) » | T036, T044 |
| EN-06 | Dossier 4 | « README.md indiquant la procédure de test en local » | T058, T061 |
| EN-07 | Dossier 5, question 2 | « Montrez en temps réel que l'alerte ZFE se déclenche instantanément lorsque le GPS simulé entre dans le polygone. » | T021, T055 |
| EN-08 | Dossier 5, question 2 | « Montrez comment votre algorithme traite le fichier CSV bruité pour isoler et logger le "Freinage Violent" caché. » | T036, T047, T055 |
| EN-09 | Dossier 5, question 2 | « Prouvez que le code gère les exceptions et ne plante pas durant l'exécution. » | T010, T021, T036, T044, T047, T055 |
| EN-10 | Annexe 2 | « RAM disponible pour l'app : 150 Mo maximum » | T053 (job mémoire) |
| EN-11 | Annexe 2 | « Tout algorithme en O(N^2) fera planter l'interface. » | T048 |
| EN-12 | Annexe 3 | « Une décélération supérieure à 2.5 m/s² (donc une valeur < -2.5). » | T036 |

**Écart entre EN-04 et EN-12** : EN-04 parle de 2,5 G, soit environ 24,5 m/s², et EN-12 de 2,5 m/s². Nicolas
a retenu EN-12, seule valeur cohérente avec les données de l'annexe 3.
