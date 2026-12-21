# Feature Specification: Moteur autonome Edge (zone à faibles émissions et conduite)

**Feature Branch**: `001-edge-engine`

**Created**: 2026-12-21

**Status**: Draft

**Input**: Description fournie par Nicolas Cousin : moteur autonome embarqué dans une tablette de
camion, sans réseau, avec un module ZFE (alerte d'entrée en zone) et un module Safety (freinages
violents et score du jour).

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
8. **Given** la trace de l'annexe 3, **When** le point n° 3, marqué « IN (Bordure) », est traité,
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

1. **Given** le seuil par défaut, **When** l'accélération filtrée sur l'axe Y atteint -2,5 m/s² ou
   moins, **Then** un freinage violent est affiché et compté.
2. **Given** un freinage déjà compté, **When** le seuil est de nouveau franchi pendant la période
   réfractaire, **Then** le compte n'augmente pas.
3. **Given** un freinage déjà compté, **When** un nouveau freinage survient après la période
   réfractaire, **Then** il est compté séparément.
4. **Given** une secousse isolée dont la moyenne glissante reste au-dessus du seuil, **When** elle
   est traitée, **Then** aucun freinage n'est compté.
5. **Given** un fichier à 100 mesures par seconde, avec des horodatages décimaux, **When** la moyenne
   glissante est calculée, **Then** la fenêtre de 300 ms couvre 300 ms de mesures, et non une seconde
   entière.
6. **Given** un seuil, une fenêtre ou une période modifiés par l'utilisateur, **When** le module est
   lancé, **Then** les nouvelles valeurs sont appliquées.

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
2. **Given** une distance nulle, **When** le score est calculé, **Then** il est absent (`null`), le
   nombre de freinages est conservé et le traitement réussit.
3. **Given** une trace GPS lisible mais avec moins de deux points valides, **When** le score est calculé, **Then** la
   distance et le score sont absents (`null`), sans erreur sur le module Safety.
4. **Given** les données de l'annexe 3 et les paramètres par défaut, **When** le fichier est écrit,
   **Then** il contient la date 2023-03-15, 10 lignes lues, 0 ligne ignorée, 1 freinage à -3,45 m/s², une distance
   d'environ 10,37 km et un score d'environ 9,65.
5. **Given** une trace GPS absente ou illisible, **When** le moteur est lancé, **Then** les freinages
   sont comptés, `daily_score.json` est écrit avec la distance et le score à `null`, un message
   signale la trace et le code de sortie est différent de 0.
6. **Given** un accéléromètre absent, illisible ou sans ligne valide, **When** le moteur est lancé,
   **Then** aucun `daily_score.json` n'est écrit, le module ZFE va au bout et le code de sortie est
   différent de 0.
7. **Given** un `daily_score.json` d'un lancement précédent et un accéléromètre inutilisable,
   **When** le moteur est lancé, **Then** l'ancien fichier est supprimé et aucun score ne reste.
8. **Given** un ancien `daily_score.json` verrouillé, **When** le moteur est lancé, **Then** un message
   clair nomme le fichier, le module Safety s'arrête, le module ZFE va au bout et le code de sortie
   est différent de 0.
9. **Given** aucun freinage violent, **When** le fichier est écrit, **Then** la liste est vide et le
   score vaut 0 si la distance est connue et non nulle.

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
3. **Given** un polygone absent ou illisible, **When** le moteur est lancé, **Then** le module Safety
   va au bout et le code de sortie documenté, différent de 0, est renvoyé.
4. **Given** la commande de démo, **When** un cas d'erreur provoqué exprès commence, **Then** il est
   annoncé à l'écran, et la démo continue jusqu'au dernier cas.
5. **Given** une démo où chaque cas donne le résultat prévu, **When** elle se termine, **Then** elle
   renvoie 0 ; si un cas donne un autre résultat, elle renvoie une valeur différente de 0.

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
- **Ligne d'accéléromètre corrompue** : ignorée, signalée et comptée ; le traitement continue.
- **Horodatage d'accéléromètre qui recule** : ligne invalide, donc ignorée, signalée et comptée. Un
  horodatage égal au précédent est accepté.
- **Aucune ligne d'accéléromètre exploitable** : fichier considéré comme illisible (FR-018).
- **Paramètre invalide** (seuil positif, fenêtre ou période négative) : refusé avant tout
  traitement.
- **Écriture du score impossible** : message clair et code de sortie documenté.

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
  hors de la zone et à moins de 500 m du bord le plus proche du polygone.
  Elle s'affiche une seule fois par approche et jamais à la sortie. Elle est réarmée quand le camion
  est dehors, à 500 m ou plus.

**Module Safety**

- **FR-006**: Le système DOIT lire les mesures horodatées des axes X, Y et Z, en m/s², dans
  `accelerometer_data.csv`. Les horodatages sont en secondes Unix, décimales acceptées (exemple :
  `1678880000.01`).
- **FR-007**: Le système DOIT atténuer le bruit de l'axe Y par une moyenne glissante sur une fenêtre
  exprimée en millisecondes.
- **FR-008**: Le système DOIT détecter un freinage violent quand la valeur filtrée est inférieure ou
  égale au seuil, fixé par défaut à -2,5 m/s².
- **FR-009**: Le système DOIT compter un même freinage une seule fois, grâce à une période
  réfractaire.
- **FR-010**: Le seuil, la fenêtre et la période réfractaire DOIVENT être paramétrables sans
  modifier le code. Par défaut, la fenêtre vaut 300 ms et la période réfractaire 2 000 ms.

**Score du jour**

- **FR-011**: Le système DOIT calculer la distance parcourue à partir de la trace GPS, avec la
  formule de Haversine.
- **FR-012**: Le système DOIT calculer le score ainsi : freinages violents ÷ distance en km × 100.
  Un score plus bas indique une conduite plus sûre.
- **FR-013**: Le score DOIT être `null` si la trace GPS est absente ou illisible, si elle a moins de
  deux points valides, ou si la distance est nulle. Seule la trace absente ou illisible est une
  erreur (FR-018).
- **FR-014**: Le système DOIT écrire le résultat dans `daily_score.json`, avec : la
  date, la distance en km, le nombre de freinages violents, le score pour 100 km, les paramètres
  utilisés (seuil, fenêtre, période réfractaire), le nombre de lignes lues, le nombre de lignes
  ignorées et la liste horodatée des freinages avec leur valeur. Les noms de champs sont en anglais,
  la distance, le score et les valeurs sont arrondis à deux décimales et les dates sont en temps
  universel. La date du score vient du fichier d'accéléromètre. Le `daily_score.json` d'un lancement
  précédent DOIT être supprimé au début du traitement Safety ; si la suppression est impossible,
  c'est une erreur bloquante du module Safety (FR-018).

**Robustesse et démo**

- **FR-015**: Le système DOIT fonctionner entièrement sans réseau.
- **FR-016**: Aucune entrée, quelle qu'elle soit, NE DOIT provoquer d'arrêt brutal.
- **FR-017**: Chaque erreur DOIT produire un message clair ; chaque erreur bloquante DOIT renvoyer
  un code de sortie documenté.
- **FR-018**: Une erreur bloquante DOIT arrêter seulement le module concerné. Le programme affiche un
  message clair, termine l'autre module, puis renvoie un code de sortie différent de 0 :
  - polygone absent, illisible ou de moins de 3 sommets distincts : pas de détection ZFE, le module
    Safety continue ;
  - trace GPS absente ou illisible : pas de détection ZFE ; le module Safety compte les freinages et
    écrit `daily_score.json` avec la distance et le score à `null` ;
  - accéléromètre absent, illisible ou sans aucune ligne valide : aucun `daily_score.json` n'est
    écrit, le module ZFE continue ;
  - ancien `daily_score.json` impossible à supprimer (fichier verrouillé) : le module Safety
    s'arrête, le module ZFE continue.
- **FR-019**: Le système DOIT ignorer, signaler et compter chaque ligne ou point invalide, puis
  afficher les totaux en fin d'exécution.
- **FR-020**: Le système DOIT lire les données en flux, avec un temps de traitement proportionnel au
  nombre de mesures.
- **FR-021**: Une commande unique DOIT enchaîner le cas normal, puis les cas d'erreur, et toujours
  aller jusqu'au bout. Chaque erreur provoquée exprès DOIT être annoncée à l'écran. La commande
  renvoie 0 si tout s'est passé comme prévu, une autre valeur sinon.
- **FR-022**: Chaque type de message (information, pré-alerte, alerte, erreur) DOIT être
  identifiable par son étiquette, sans dépendre de la couleur seule.

### Key Entities

- **Zone** : contour géographique fermé d'une zone à faibles émissions, défini par ses sommets.
- **Point GPS** : position du camion (latitude, longitude) à un instant donné.
- **Événement de zone** : pré-alerte, entrée ou sortie, rattachée à un point GPS.
- **Mesure d'accélération** : valeurs X, Y et Z à un instant donné.
- **Freinage violent** : événement unique, avec son instant et son intensité filtrée.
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
  1 million de mesures.
- **SC-005**: Doubler le nombre de mesures multiplie le temps de traitement par 2,5 au plus.
- **SC-006**: 100 % des cas d'erreur listés se terminent par un message clair, sans arrêt brutal.
- **SC-007**: La démo complète se déroule réseau coupé, avec une seule commande.
- **SC-008**: Une personne non technique qui regarde la vidéo identifie l'alerte ZFE, le freinage et
  l'erreur gérée sans explication.

## Assumptions

- La structure des trois fichiers d'entrée est celle de l'annexe 3, copiée dans `data/`.
- La trace GPS n'a pas de date ; elle est supposée du même jour que le fichier d'accéléromètre.
- Avec une mesure par seconde, la fenêtre de 300 ms ne lisse pas les données de l'annexe 3. L'effet
  du filtre est vérifié sur un jeu de test supplémentaire, à fréquence plus élevée.
- Une trace GPS et un fichier d'accéléromètre correspondent à un seul camion et à une seule journée.
- L'énoncé cite aussi « 2.5G », soit environ 24,5 m/s² : valeur écartée par Nicolas, car
  incohérente avec les données.
- Un seul score est conservé, celui du dernier lancement. Limite notée dans `docs/notes-algo.md`.
- Hors périmètre : lecture de vrais capteurs, envoi à l'assureur, calcul du bonus, plusieurs zones,
  interface graphique.
