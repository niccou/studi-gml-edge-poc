# Feature Specification: Moteur autonome Edge (zone à faibles émissions et conduite)

**Feature Branch**: `001-edge-engine`

**Created**: 2026-12-21

**Status**: Draft

**Input**: Description fournie par Nicolas Cousin : moteur autonome embarqué dans une tablette de
camion, sans réseau, avec un module ZFE (alerte d'entrée en zone) et un module Safety (freinages
violents et score du jour).

## Clarifications

### Session 2026-12-21

- Q: Combien de freinages compter quand un camion freine fort sans relâcher pendant plus de
  2 secondes ? → A: Un seul, quelle que soit la durée. Un nouveau freinage exige un retour au seuil
  ou au-dessus et 2 000 ms écoulées depuis le début du freinage compté précédent.
- Q: Quel instant et quelle valeur enregistrer pour chaque freinage ? → A: L'instant du début et la
  valeur filtrée la plus négative de l'événement, second coup de frein regroupé compris. Message
  affiché dès le début, événement enregistré à la fin, y compris si le fichier se termine avant.
- Q: À quel rythme la trace GPS défile-t-elle pendant la démo ? → A: Avec une pause paramétrable entre
  deux points, par l'option `--delay-ms` : 1 000 par défaut dans `demo`, 0 (aucune pause) dans
  `zfe` et dans les tests. Les autres commandes n'ont pas cette option. La pause concerne seulement l'affichage.
- Q: Quels codes de sortie renvoyer quand un module échoue ? → A: 0 succès, 1 commande ou paramètre
  invalide ou erreur imprévue, 2 échec ZFE, 3 échec Safety, 4 échec des deux. Détail en FR-017.
- Q: Que doit produire la commande `generate` ? → A: Un fichier d'accéléromètre et une trace GPS aux
  résultats connus d'avance, reproductibles. Les fichiers corrompus sont écrits à la main dans
  `data/invalid/`. Mesure mémoire sur 8 h à 100 mesures par seconde. Détail en FR-026 à FR-029.

### Session 2026-12-22

- Q: Où la démo laisse-t-elle `daily_score.json` ? → A: Dans le dossier courant, et son contenu est aussi
  affiché à l'écran. Seul le cas normal l'écrit ; les autres cas utilisent un dossier temporaire.
- Q: Faut-il une pause entre les erreurs provoquées ? → A: Oui, la même pause `--delay-ms` avant chaque
  erreur.
- Q: Comment montrer l'utilité du filtre dans la démo ? → A: Par un fichier bruité généré à 100 mesures par
  seconde, avec 3 freinages et des pointes isolées, traité sans filtre puis avec. Les deux comptes
  s'affichent côte à côte.
- Q: Que faire si un fichier à écrire est aussi un fichier d'entrée, ou si `--hours` dépasse les dates
  représentables ? → A: Refuser avec le code 1, avant tout traitement.
- Q: Quand supprimer l'ancien `daily_score.json` ? → A: Avant toute lecture, y compris celle du polygone et
  de la trace GPS, dans `safety` et dans `run`. Si la suppression échoue, le module Safety est en échec,
  mais `run` continue avec le module ZFE.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Être alerté à l'entrée d'une zone à faibles émissions (Priority: P1)

Un camion roule vers la zone à faibles émissions (ZFE) de Lyon, sans réseau. Le moteur rejoue sa
trace GPS (Global Positioning System) point par point. Il prévient à l'approche de la zone, alerte
dès l'entrée et signale la sortie.

**Why this priority**: c'est ce qui évite les amendes, même dans un tunnel sans 4G, et c'est le
moment le plus visible de la démo.

**Independent Test**: lancer le module ZFE seul, réseau coupé, avec le polygone et la trace de
l'annexe 3, puis comparer les messages affichés aux messages attendus.

**Acceptance Scenarios**:

1. **Given** un camion hors de la zone, **When** le point GPS suivant est dans le polygone,
   **Then** un seul message `[ALERT ZFE]` s'affiche, avant le traitement du point suivant.
2. **Given** un camion déjà dans la zone et déjà signalé, **When** le point suivant est aussi dans
   la zone, **Then** aucun nouveau message `[ALERT ZFE]` ne s'affiche.
3. **Given** un camion dans la zone, **When** le point suivant est hors du polygone, **Then** un
   seul message de sortie s'affiche.
4. **Given** un camion sorti de la zone, **When** il y entre à nouveau, **Then** une nouvelle
   alerte `[ALERT ZFE]` s'affiche.
5. **Given** un camion hors de la zone, à 500 m ou plus, **When** le point suivant est dehors à
   moins de 500 m du polygone, **Then** une pré-alerte `[WARN ZFE]` s'affiche, sans `[ALERT ZFE]`.
6. **Given** une pré-alerte déjà affichée, **When** le camion reste dehors à moins de 500 m, **Then**
   aucune nouvelle pré-alerte ne s'affiche.
7. **Given** un camion qui vient de sortir de la zone, **When** il est encore à moins de 500 m,
   **Then** aucune pré-alerte ne s'affiche tant qu'il ne s'est pas éloigné à 500 m ou plus.
8. **Given** une trace générée qui entre dans la zone puis en sort, **When** elle est traitée, **Then**
   les nombres d'entrées et de sorties signalées sont ceux connus à la génération.
9. **Given** la trace de l'annexe 3, **When** le point n° 3, marqué « IN (Bordure) », est traité,
   **Then** il est classé hors du polygone (à environ 450 m du bord), `[WARN ZFE]` s'affiche sans
   `[ALERT ZFE]`, et l'écart avec la valeur attendue de l'énoncé est documenté.

---

### User Story 2 - Compter les freinages violents (Priority: P2)

Le moteur lit les mesures de l'accéléromètre, atténue le bruit et isole les vrais freinages
violents. Un même freinage n'est compté qu'une fois.

**Why this priority**: c'est la donnée de base pour prouver à l'assureur le comportement de
conduite et viser le bonus de 20 % sur la prime.

**Independent Test**: soumettre les seules mesures d'accélération de l'annexe 3 à la détection et
comparer le nombre de freinages au résultat attendu.

**Acceptance Scenarios**:

1. **Given** le seuil par défaut, **When** l'accélération filtrée sur l'axe Y vaut -2,51 m/s², **Then**
   un freinage violent est affiché et compté ; à -2,50 m/s² exactement, aucun n'est compté.
2. **Given** les paramètres par défaut, **When** deux coups de frein débutent à moins de 2 s d'écart,
   **Then** un seul freinage est compté, même si le second se prolonge au-delà des 2 s.
3. **Given** les paramètres par défaut, **When** deux freinages de 1 s ont des débuts espacés de 4 s,
   **Then** deux freinages sont comptés.
4. **Given** une secousse isolée dont la moyenne glissante ne passe pas sous le seuil, **When** elle
   est traitée, **Then** aucun freinage n'est compté.
5. **Given** un fichier à 100 mesures par seconde, avec des horodatages décimaux, **When** la moyenne
   glissante est calculée, **Then** la fenêtre de 300 ms couvre 300 ms de mesures, et non une seconde
   entière.
6. **Given** un seuil, une fenêtre ou une période modifiés par l'utilisateur, **When** le module est
   lancé, **Then** les nouvelles valeurs sont appliquées.
7. **Given** les paramètres par défaut, **When** un freinage continu dure 5 s, **Then** un seul
   freinage est compté.
8. **Given** un fichier qui se termine en plein freinage, **When** il est traité, **Then** un freinage
   est compté et enregistré.
9. **Given** deux coups de frein regroupés, le second étant le plus fort, **When** l'événement est
   enregistré, **Then** il porte l'instant du début du premier et la valeur la plus négative du second.
10. **Given** les données de l'annexe 3, **When** elles sont traitées, **Then** un seul freinage est
    enregistré, à l'instant 1678880005, avec la valeur -3,45 m/s².
11. **Given** un fichier généré à 100 mesures par seconde, avec vibrations et pointes isolées, **When**
    il est traité avec les paramètres par défaut, **Then** le nombre de freinages est exactement celui
    demandé à la génération et aucune pointe n'est comptée.
12. **Given** le même fichier, **When** il est traité avec une fenêtre de 0 ms, **Then** des pointes
    sont comptées à tort et le total dépasse le nombre demandé, ce qui prouve l'utilité du filtre.

---

### User Story 3 - Obtenir le score du jour (Priority: P3)

En fin de traitement, le moteur écrit `daily_score.json`, avec le nombre de freinages violents
rapporté à 100 km.

**Why this priority**: c'est le livrable à présenter à l'assureur, mais il dépend du comptage des
freinages.

**Independent Test**: fournir une trace de distance connue et un nombre connu de freinages, puis
vérifier le contenu du fichier.

**Acceptance Scenarios**:

1. **Given** 3 freinages violents et 150 km parcourus, **When** le score est calculé, **Then** il
   vaut 2 freinages pour 100 km.
2. **Given** une distance de 0,99 km, **When** le score est calculé, **Then** il est absent (`null`), la
   distance et le nombre de freinages sont écrits, un avertissement s'affiche et le code de sortie
   est 0 ; à 1,00 km, le score est calculé.
3. **Given** une trace GPS lisible mais avec moins de deux points valides, **When** le score est
   calculé, **Then** la distance et le score sont absents (`null`), sans erreur sur le module Safety.
4. **Given** les données de l'annexe 3 et les paramètres par défaut, **When** le fichier est écrit,
   **Then** il contient la date 2023-03-15, 10 lignes lues, 0 ligne ignorée, 1 freinage à
   -3,45 m/s², une distance d'environ 10,37 km et un score d'environ 9,65.
5. **Given** une trace GPS absente ou illisible, **When** les freinages sont comptés, **Then**
   `daily_score.json` est écrit avec la distance et le score à `null` et un message signale la trace ;
   le code de sortie est 2 avec `run` et 3 avec `safety --gps`.
6. **Given** un accéléromètre absent, illisible ou sans ligne valide, **When** `run` est lancé,
   **Then** aucun `daily_score.json` n'est écrit, le module ZFE va au bout et le code de sortie est 3.
7. **Given** un `daily_score.json` d'un lancement précédent et un accéléromètre inutilisable,
   **When** le moteur est lancé, **Then** l'ancien fichier est supprimé avant toute lecture, y compris celle de la
   trace GPS, et aucun score ne reste.
8. **Given** un ancien `daily_score.json` verrouillé, **When** `run` est lancé, **Then** un message
   clair nomme le fichier, le module Safety s'arrête, le module ZFE va au bout et le code de sortie
   est 3.
9. **Given** aucun freinage violent, **When** le fichier est écrit, **Then** la liste est vide et le
   score vaut 0 si la distance est d'au moins 1 km.
10. **Given** la commande `safety` sans `--gps`, **When** elle est lancée, **Then** le fichier est écrit
    avec la distance et le score à `null`, et le code de sortie est 0.
11. **Given** une trace GPS corrompue au milieu, **When** `run` est lancé, **Then** les alertes déjà
    affichées restent, le module ZFE est en échec, la distance et le score valent `null` et le code de
    sortie est 2.

---

### User Story 4 - Suivre une démo claire, même en cas d'erreur (Priority: P4)

Le comité d'investissement regarde une vidéo de partage d'écran. Une commande unique montre
l'alerte ZFE en direct, un freinage détecté et des erreurs gérées, sans plantage.

**Why this priority**: elle convainc le comité, mais elle s'appuie sur les trois autres parcours.

**Independent Test**: lancer la commande sur une machine propre, réseau coupé, et vérifier que les
trois séquences s'affichent.

**Acceptance Scenarios**:

1. **Given** une machine préparée selon le README, **When** la commande de démo est lancée,
   **Then** l'alerte ZFE, le freinage et les erreurs gérées apparaissent sans autre action.
2. **Given** un fichier absent, vide ou invalide, **When** il est lu, **Then** un message nomme le
   fichier et le problème, et aucune trace technique brute ne s'affiche.
3. **Given** un polygone absent ou illisible, **When** `run` est lancé, **Then** le module Safety va au
   bout et le code de sortie est 2 ; si l'accéléromètre est aussi inutilisable, le code est 4.
4. **Given** la commande de démo, **When** un cas d'erreur provoqué exprès commence, **Then** il est
   annoncé à l'écran, et la démo continue jusqu'au dernier cas.
5. **Given** la commande de démo sans option, **When** la trace défile, **Then** une pause d'une seconde
   sépare deux points, et l'alerte s'affiche avant la pause qui suit son point.
6. **Given** `--delay-ms 0`, **When** la démo est lancée, **Then** elle se déroule sans aucune pause,
   avec les mêmes messages.
7. **Given** une démo où chaque cas donne le résultat prévu, **When** elle se termine, **Then** elle
   renvoie 0 ; si un cas donne un autre résultat, elle renvoie 1.
8. **Given** la commande de démo, **When** le cas normal se termine, **Then** `daily_score.json` est dans
   le dossier courant, son contenu s'affiche et les cas suivants ne le remplacent pas.
9. **Given** un fichier bruité à 100 mesures par seconde, avec 3 freinages et 3 pointes isolées, **When** la
   démo le traite sans filtre (fenêtre de 0 ms) puis avec (300 ms), **Then** les comptes 6 et 3 s'affichent
   côte à côte.
10. **Given** la commande de démo sans option, **When** les erreurs provoquées s'enchaînent, **Then** une
    pause d'une seconde précède chacune.

### Edge Cases

- **Premier point déjà dans la zone** : traité comme une entrée, donc une alerte.
- **Passage direct de loin à l'intérieur** : `[ALERT ZFE]` s'affiche sans pré-alerte préalable.
- **Zone traversée entre deux points** : non détectée, car seuls les points reçus sont évalués.
- **Point exactement sur un côté du polygone** : considéré dans la zone. Un test explicite le
  vérifie, car un ray casting simple ne le garantit pas.
- **Fichier absent ou illisible, ou polygone de moins de 3 sommets distincts** : seul le module
  concerné s'arrête (FR-018).
- **Point GPS invalide** (coordonnée absente, non numérique ou hors limites) : ignoré, signalé et
  compté ; l'état dedans/dehors ne change pas.
- **Polygone avec un sommet invalide** : polygone refusé, car l'ignorer changerait la forme de la zone.
- **Polygone non fermé** : fermé automatiquement, avec un avertissement.
- **Ligne d'accéléromètre corrompue** : ignorée, signalée et comptée ; le traitement continue.
- **Valeur absurde** : une accélération hors de ±200 m/s² ou un horodatage hors des dates représentables
  rend la ligne invalide.
- **En-tête d'accéléromètre absent ou différent** : fichier illisible (FR-018). Seuls les espaces, la
  casse et la marque d'encodage UTF-8 en début de fichier sont tolérés.
- **Horodatage d'accéléromètre qui recule** : ligne invalide, donc ignorée, signalée et comptée. Un
  horodatage égal au précédent est accepté.
- **Aucune ligne d'accéléromètre exploitable** : fichier considéré comme illisible (FR-018).
- **Paramètre invalide** (seuil positif ou nul, fenêtre, période ou pause négative) : refusé avant tout
  traitement, avec le code 1.
- **Fichier de sortie identique à un fichier d'entrée** : refusé avec le code 1, sans rien supprimer.
- **Durée `--hours` au-delà de 69 millions d'heures** : refusée avec le code 1, car les horodatages
  sortiraient des dates représentables.
- **Écriture du score impossible** : message clair et échec du module Safety.

## Requirements *(mandatory)*

### Functional Requirements

**Module ZFE**

- **FR-001**: Le système DOIT lire la zone dans `lyon_polygon.json` et la trace dans
  `truck_gps.json`.
- **FR-002**: Le système DOIT déterminer si chaque point est dans la zone par ray casting (méthode
  imposée), après un pré-filtre par boîte englobante.
- **FR-003**: Le système DOIT afficher `[ALERT ZFE]` une seule fois à chaque passage dehors →
  dedans, dès le traitement du point concerné.
- **FR-004**: Le système DOIT afficher un message distinct à chaque passage dedans → dehors.
- **FR-005**: Le système DOIT afficher `[WARN ZFE]`, distinct de `[ALERT ZFE]`, quand le camion est
  hors de la zone et à moins de 500 m du bord le plus proche du polygone. Cette distance est
  paramétrable.
  Elle s'affiche une seule fois par approche et jamais à la sortie. Elle est réarmée quand le camion
  est dehors, à 500 m ou plus.

**Module Safety**

- **FR-006**: Le système DOIT lire les mesures horodatées des axes X, Y et Z, en m/s², dans
  `accelerometer_data.csv`. Les horodatages sont en secondes Unix, décimales acceptées (exemple :
  `1678880000.01`).
- **FR-007**: Le système DOIT atténuer le bruit de l'axe Y par une moyenne glissante sur une fenêtre
  exprimée en millisecondes.
- **FR-008**: Le système DOIT détecter un freinage violent quand la valeur filtrée est strictement
  inférieure au seuil, fixé par défaut à -2,5 m/s² (énoncé : « valeur < -2.5 »).
- **FR-009**: Le système DOIT compter un freinage continu une seule fois, quelle que soit sa durée. Un
  freinage débute quand la valeur filtrée passe sous le seuil alors que la précédente était égale ou
  supérieure au seuil, ou dès la première mesure si elle est déjà sous le seuil. Il n'est compté que si
  la période réfractaire est écoulée depuis le début du freinage compté précédent.
- **FR-023**: Le système DOIT afficher un freinage dès son début et l'enregistrer dans la liste quand
  l'événement est terminé : valeur revenue au seuil ou au-dessus et période réfractaire écoulée, début
  d'un nouveau freinage compté, ou fin du fichier.
- **FR-010**: Le seuil, la fenêtre et la période réfractaire DOIVENT être paramétrables sans
  modifier le code. Par défaut, la fenêtre vaut 300 ms et la période réfractaire 2 000 ms. Une
  fenêtre de 0 ms signifie que la valeur brute est utilisée, sans lissage.

**Score du jour**

- **FR-011**: Le système DOIT calculer la distance parcourue à partir de la trace GPS, avec la
  formule de Haversine.
- **FR-012**: Le système DOIT calculer le score ainsi : freinages violents ÷ distance en km × 100.
  Un score plus bas indique une conduite plus sûre.
- **FR-013**: Le score DOIT être `null` si la trace GPS n'est pas fournie, si elle est absente ou
  illisible, si elle a moins de deux points valides, ou si la distance est inférieure à 1 km. Dans ce
  dernier cas, la distance et le nombre de freinages sont écrits, avec un avertissement et le code 0.
  Seule une trace demandée mais absente ou illisible est une erreur (FR-018).
- **FR-014**: Le système DOIT écrire le résultat dans `daily_score.json`, avec : la
  date, la distance en km, le nombre de freinages violents, le score pour 100 km, les paramètres
  utilisés (seuil, fenêtre, période réfractaire), le nombre de lignes lues, le nombre de lignes
  ignorées et la liste des freinages, avec pour chacun l'instant du début et la valeur filtrée la plus
  négative. Les noms de champs sont en anglais,
  la distance, le score et les valeurs sont arrondis à deux décimales et les dates sont en temps
  universel. La date du score vient du fichier d'accéléromètre. Le `daily_score.json` d'un lancement
  précédent DOIT être supprimé avant toute lecture de fichier de données, y compris le polygone et la
  trace GPS, dans `safety` et dans `run` ; si la suppression est impossible,
  c'est une erreur bloquante du module Safety (FR-018).

**Robustesse et démo**

- **FR-015**: Le système DOIT fonctionner entièrement sans réseau.
- **FR-016**: Aucune entrée, quelle qu'elle soit, NE DOIT provoquer d'arrêt brutal.
- **FR-017**: Chaque erreur DOIT produire un message clair qui donne sa cause exacte. Le programme DOIT
  renvoyer l'un des codes de sortie suivants, documentés dans un tableau du README et couverts par au
  moins un test chacun :

  | Code | Signification |
  |---|---|
  | 0 | Succès, même si des lignes ou points invalides ont été ignorés avec avertissement |
  | 1 | Commande ou paramètre invalide, ou erreur imprévue |
  | 2 | Échec du module ZFE |
  | 3 | Échec du module Safety |
  | 4 | Échec des deux modules |

  La commande `demo` renvoie 0 si tout s'est passé comme prévu, 1 sinon. La commande `generate`
  renvoie 0 ou 1.
- **FR-018**: Une erreur bloquante DOIT arrêter seulement le module concerné. Le programme affiche un
  message clair, termine l'autre module, puis renvoie le code prévu par FR-017 :
  - polygone absent, illisible, avec un sommet invalide ou de moins de 3 sommets distincts : pas de détection ZFE, le module
    Safety continue ;
  - trace GPS absente ou illisible : pas de détection ZFE ; le module Safety compte les freinages et
    écrit `daily_score.json` avec la distance et le score à `null`. Une trace corrompue au milieu est
    illisible : les alertes déjà affichées restent, et aucune distance partielle n'est écrite. La
    commande `run` renvoie 2 ; la
    commande `safety` avec un fichier `--gps` inutilisable renvoie 3 ;
  - accéléromètre absent, illisible ou sans aucune ligne valide : aucun `daily_score.json` n'est
    écrit, le module ZFE continue ;
  - ancien `daily_score.json` impossible à supprimer (fichier verrouillé) : le module Safety
    s'arrête, le module ZFE continue.
- **FR-025**: Dans la commande `safety`, l'option `--gps` DOIT être facultative. Sans elle, le fichier
  est écrit avec la distance et le score à `null`, et le code de sortie est 0.
- **FR-019**: Le système DOIT ignorer, signaler et compter chaque ligne ou point invalide, puis
  afficher les totaux en fin d'exécution.
- **FR-020**: Le système DOIT lire les données en flux, avec un temps de traitement proportionnel au
  nombre de mesures.
- **FR-021**: Une commande unique DOIT enchaîner le cas normal, un fichier bruité traité sans
  puis avec filtre, puis les cas d'erreur, et toujours aller jusqu'au bout. Elle DOIT afficher le contenu
  de `daily_score.json`, laissé dans le dossier courant par le cas normal, et les deux comptes de freinages
  du fichier bruité côte à côte. Chaque erreur provoquée exprès DOIT être annoncée à l'écran. La commande
  renvoie 0 si tout s'est passé comme prévu, 1 sinon.
- **FR-024**: L'option `--delay-ms` DOIT fixer la pause entre deux points GPS affichés : 1 000 ms par
  défaut dans la commande `demo`, 0 dans la commande `zfe` ; 0 signifie aucune pause. Les autres
  commandes n'ont pas cette option et ne font aucune pause. Dans `demo`, la même pause DOIT précéder chaque
  erreur provoquée. L'alerte
  DOIT s'afficher dès que le point est traité, avant la pause suivante. La pause NE DOIT PAS faire
  partie des calculs des modules.
- **FR-022**: Chaque type de message (information, pré-alerte, alerte, erreur) DOIT être
  identifiable par son étiquette, sans dépendre de la couleur seule.

**Données de démo et de test**

- **FR-026**: La commande `generate` DOIT écrire un fichier d'accéléromètre (`--accel-out`) et une
  trace GPS (`--gps-out`), selon la durée en heures (`--hours`), la fréquence (`--hz`), le nombre de
  freinages (`--brakings`), le nombre de points GPS (`--gps-points`) et la graine aléatoire
  (`--seed`). Par défaut, la graine vaut 42 et le nombre de freinages 12. Les mêmes paramètres DOIVENT
  produire des fichiers identiques. L'écriture se fait en flux. Une fréquence sous 20 mesures par
  seconde ou une durée de moins de 10 s par freinage DOIT être refusée avec le code 1 et un message qui
  donne les valeurs minimales.
- **FR-027**: Le fichier d'accéléromètre généré DOIT contenir un bruit de vibration, le nombre demandé
  de freinages de 1 à 2 s, espacés de plus de 2 s, et des pointes isolées d'une seule mesure sous
  -2,5 m/s² (nids-de-poule).
- **FR-028**: La trace GPS générée DOIT entrer dans la zone puis en sortir, avec un nombre d'entrées et
  de sorties connu d'avance.
- **FR-029**: Chaque cas d'erreur sur un fichier DOIT avoir un petit fichier écrit à la main dans
  `data/invalid/`, utilisé par la démo et par les tests.

### Key Entities

- **Zone** : contour géographique fermé d'une zone à faibles émissions, défini par ses sommets.
- **Point GPS** : position du camion (latitude, longitude) à un instant donné.
- **Événement de zone** : pré-alerte, entrée ou sortie, rattachée à un point GPS.
- **Mesure d'accélération** : valeurs X, Y et Z à un instant donné.
- **Freinage violent** : événement unique, avec l'instant de son début et sa valeur filtrée la plus
  négative.
- **Score du jour** : date, distance, nombre de freinages, score pour 100 km, paramètres utilisés,
  lignes lues et ignorées, liste des freinages.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Sur la trace de l'annexe 3, 100 % des entrées et sorties sont signalées, sans doublon
  ni fausse alerte. Les écarts avec l'énoncé sont documentés.
- **SC-002**: L'alerte apparaît moins d'une seconde après la réception du point d'entrée.
- **SC-003**: Sur les données de l'annexe 3, le nombre de freinages détectés est égal au nombre
  attendu, établi à la main avec les paramètres par défaut.
- **SC-004**: La mémoire utilisée par l'application reste sous 150 Mo, y compris avec un fichier de
  8 h à 100 mesures par seconde, soit 2 880 000 mesures.
- **SC-005**: Doubler le nombre de mesures multiplie le temps de traitement par 2,5 au plus.
- **SC-006**: 100 % des cas d'erreur listés se terminent par un message clair, sans arrêt brutal.
- **SC-007**: La démo complète se déroule réseau coupé, avec une seule commande.
- **SC-008**: Une personne non technique qui regarde la vidéo identifie l'alerte ZFE, le freinage et
  l'erreur gérée sans explication.

## Assumptions

- Le POC (preuve de concept) valide les algorithmes sur PC, pas sur la tablette Android. Détail dans
  `docs/notes-algo.md`.
- La structure des trois fichiers d'entrée est celle de l'annexe 3, copiée dans `data/`.
- La trace GPS n'a pas de date ; elle est supposée du même jour que le fichier d'accéléromètre.
- Avec une mesure par seconde, la fenêtre de 300 ms ne lisse pas les données de l'annexe 3. L'effet
  du filtre est vérifié sur un fichier généré à 100 mesures par seconde.
- Une trace GPS et un fichier d'accéléromètre correspondent à un seul camion et à une seule journée.
- L'énoncé cite aussi « 2.5G », soit environ 24,5 m/s² : valeur écartée par Nicolas, car
  incohérente avec les données.
- Un seul score est conservé, celui du dernier lancement. Limite notée dans `docs/notes-algo.md`.
- Hors périmètre : lecture de vrais capteurs, envoi à l'assureur, calcul du bonus, plusieurs zones,
  interface graphique.
