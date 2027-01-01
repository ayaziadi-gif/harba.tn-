# ASSET REPLACEMENT PLAN — CONTREBANDE TUNISIE

Date : 25 décembre 2026 · Référence obligatoire : `ART_DIRECTION_BIBLE.md`
Basé sur `ASSET_INVENTORY.md` · Sources détaillées : `ASSET_SOURCES.md`

**Statut : proposition à valider par aya. Rien n'est téléchargé, acheté ni intégré.**

---

## 1. Ce qu'on a appris en cherchant

1. **Il n'existe aucun pack « Tunisie du sud » prêt à l'emploi.** Les packs « arabes » de l'Asset Store sont surtout du Moyen-Orient historique (Perse, Égypte, Golfe) ou du bas-poly cartoon. La charte interdit les deux. Une seule piste intéressante : *Arabic Neoclassical Authentic Buildings, Shops and Street Props* de **Carthage Studio** (129 $, 3,7 Go), mais il est orienté Égypte et très lourd pour la Radeon.
2. **Les pages de l'Asset Store donnent rarement les chiffres techniques** (triangles, taille des textures, LOD). Pour chaque achat, il faut ouvrir l'onglet *Package Content* et les captures avant de payer.
3. **Beaucoup de véhicules réalistes ne sont compatibles qu'avec le Built-in**, pas URP (ex. *Police sedan*, *80s Standart Sedan*). Ils restent utilisables avec le convertisseur de matériaux d'URP, mais c'est du travail en plus et un risque.
4. **Les textures CC0 (Poly Haven, ambientCG) couvrent tout le sol et les murs gratuitement**, sans crédit obligatoire. C'est le meilleur rapport impact / effort du projet.
5. **Attention aux licences « NonCommercial »** sur Sketchfab. Exemple vérifié : *Traditional Door – Medina of Tunis* (Tanit XR) est en CC BY-NC-SA et fait 277 000 triangles. Il est inutilisable si le jeu est vendu, et beaucoup trop lourd. Il sert seulement de **référence visuelle**.

**Conséquence : stratégie mixte.**
- **Bâtiments** : on garde les volumes générés par le code (les maisons basses à toit plat du sud sont justement des volumes simples) et on leur donne de **vrais matériaux PBR** + quelques **portes et fenêtres modélisées**. C'est plus authentique qu'un pack moyen-oriental.
- **Véhicules, végétation, props** : on achète ou télécharge des modèles, en vérifiant la charte.
- **Personnages** : on garde les Mixamo et on ajoute les animations Mixamo.

## 2. Règle de cohérence des styles

Pour ne pas mélanger cartoon, bas-poly et réaliste dans une même vue, on remplace **par ensembles complets**, dans cet ordre :

| Vague | Ensemble | Ce qui doit être cohérent à la fin de la vague |
|---|---|---|
| 1 | Ce qui est toujours à l'écran | Pick-up + conducteur animé + route + bas-côtés + ciel |
| 2 | La menace | Voitures de police + barrages + policiers |
| 3 | Le décor | Palmiers, oliviers, buissons, maisons (matériaux + portes), bidons |
| 4 | Le reste (après le 15/01) | Garage, boutique, menu, animaux, collines en Terrain |

Les packs **bas-poly ou stylisés sont refusés** (ex. *Low-poly generic pickup cars*, *Police Vehicle Pack Low Poly Style*), même s'ils sont pas chers.

## 3. Besoins par catégorie

Budgets rappelés de la charte (annexe E). « Statut » = ce que la recherche a trouvé.

### 3.1 Véhicules

| Besoin | Spécification charte | Budget | Candidats trouvés | Statut |
|---|---|---|---|---|
| **Pick-up du joueur** | Compact, simple cabine, 2 portes, benne longue, blanc, usé, sans logo | 30 000 à 60 000 tris, 2K | *Realistic Pickup truck* (8 $, URP), *Modular Pickup* (9,99 $, URP), *Pickup Truck 03 Blue* (56,40 $, URP), *Old Pickup Truck PBR* (4,99 $, 2016) | **Aucun confirmé simple cabine.** Vérifier les captures. Sinon, chercher sur Fab / CGTrader « single cab pickup game ready » ou faire modéliser |
| Police / Garde nationale | Berline ou petit SUV blanc + bandes bleue / verte (on peint nous-mêmes) | 10 000 à 25 000 tris + LOD, 1K | *Police sedan* (46,99 $, Built-in seulement) | **À trouver** : prendre plutôt une berline civile générique URP et la peindre aux couleurs tunisiennes |
| Voitures civiles | Berlines années 70-90, louage blanc | 10 000 à 25 000 tris | *80s Standart Sedan* (44,99 $, Built-in) | À trouver en URP |

### 3.2 Environnement

| Besoin | Spécification charte | Solution recommandée | Statut |
|---|---|---|---|
| Maisons tunisiennes | Basses, toit plat, crépi blanc cassé ou ocre, acrotère | **Volumes du code + matériaux CC0** (crépi, enduit, béton) | Textures trouvées (CC0) |
| Commerces, cafés | Rideaux métalliques, enseignes peintes, chaises plastique, auvents | Volumes du code + props + textures CC0 (tôle) | Props à trouver |
| Portes et fenêtres | Portes métalliques bleues / vertes, grilles en fer forgé, volets | Modèles simples à faire faire ou acheter, **référence visuelle** : portes de Tunis (Sketchfab, NC) | À trouver / modéliser |
| Ksour à ghorfas (montagne) | Pierre sèche ocre, voûtes empilées | P3 : modélisation sur mesure | Après le 15/01 |
| Routes et trottoirs | Asphalte usé et rapiécé, gravier, sable, bordures | **Textures CC0** sur les meshes actuels | Trouvé |
| Arbres et végétation | Palmier dattier, olivier, alfa, figuier de Barbarie | *Mobile Date Palm Tree* (4,99 $, URP), *Desert vegetation volume 3* (15,99 $, pipeline non indiqué) | Palmier : candidat. Olivier : à trouver |
| Mobilier urbain | Lampadaires, poteaux électriques, panneaux, bornes | Pack props urbains réaliste URP | À trouver |
| Ciel | Aube et heure dorée | ZgawCiel (FINAL3) ou HDRI CC0 Poly Haven | Trouvé |

### 3.3 Personnages

| Besoin | Solution recommandée | Statut |
|---|---|---|
| Hommes, femmes, âgés | Les 5 Mixamo existants + d'autres personnages Mixamo gratuits pour les figurants | Gratuit, usage commercial autorisé |
| Vêtements traditionnels (jebba, sefseri, chéchia, kofiya) | Court terme : recoloration + accessoires par le code (déjà dans `ModeleReel`). Moyen terme : vêtements modélisés (commande ou création) | **Aucun asset trouvé** qui soit tunisien. Les packs « Arab » sont du Golfe (bisht, keffieh blanc) ou Built-in |
| Animations humaines | Mixamo : Idle, Walking, Driving, Picking Up, Texting, Waving, Talking | Gratuit |

### 3.4 Props

| Besoin | Candidats | Statut |
|---|---|---|
| Bidons (jerrycans plastique) | CGTrader (plusieurs « plastic jerrycan » bas-poly PBR, payants ou gratuits selon le modèle) | À choisir : **1 seul modèle réutilisé 1 122 fois** |
| Barils, fûts | *Barrel 03* Poly Haven (~1 000 tris, CC0) | Trouvé |
| Caisses, palettes | Poly Haven / ambientCG | À choisir |
| Marchandises | Cartons, sacs, packs d'eau, bouteilles de gaz | À trouver |
| Panneaux | Modèle simple + texte existant (TextMesh) | À faire |
| Objets de garage | *Garage Tools URP* (8 $, 2020, contenu à vérifier), packs « Garage Environment PBR » | À vérifier |

## 4. Liste des assets prioritaires

Classés par ordre d'intégration conseillé. Coût estimé à partir des prix lus le 25/12/2026.

| # | Asset | Remplace | Source pressentie | Coût | Vague | Avant le 15/01 ? |
|---|---|---|---|---|---|---|
| 1 | **Animations Mixamo** (6 à 8 clips) | Personnages immobiles | Mixamo | 0 $ | 1 | Oui |
| 2 | **Textures sol et route** : asphalte usé, sable, gravier, terre | ~5 500 objets en couleur unie | ambientCG / Poly Haven | 0 $ | 1 | Oui |
| 3 | **Ciel** ZgawCiel ou HDRI d'aube | Ciel par défaut | FINAL3 / Poly Haven | 0 $ | 1 | Oui |
| 4 | **Pick-up simple cabine** | `ApparenceVoiture` | À choisir (voir §3.1) | 5 à 60 $ | 1 | Oui, si un modèle convient |
| 5 | **Textures murs** : crépi blanc, enduit ocre, béton, tôle | 72 maisons + dépôts | ambientCG | 0 $ | 3 | Oui |
| 6 | **Jerrycan plastique** | 1 122 bidons | CGTrader / Poly Haven | 0 à 10 $ | 3 | Oui |
| 7 | **Palmier dattier avec LOD** | 129 palmiers | *Mobile Date Palm Tree* | 4,99 $ | 3 | Oui |
| 8 | **Voiture civile URP peinte en police** | 30 voitures de police | À trouver | 20 à 50 $ | 2 | Si le temps le permet |
| 9 | **Olivier avec LOD** + végétation désertique | 115 oliviers, 262 buissons | *Desert vegetation volume 3* ou autre | 0 à 20 $ | 3 | Si le temps le permet |
| 10 | **Props de barrage et de café** | Plots, chicane, chaises, tables | À trouver | 0 à 20 $ | 2-3 | Si le temps le permet |

**Budget total estimé : 0 $ pour les priorités 1, 2, 3 et 5 ; environ 30 à 170 $ pour l'ensemble des 10.**

## 5. Procédure de validation pour chaque asset

1. Vérifier la checklist de `ART_DIRECTION_BIBLE.md` (annexe G).
2. Vérifier sur la page : compatibilité **URP** avec Unity 6, captures, *Package Content* (triangles, textures, LOD), date de mise à jour, licence.
3. Noter l'asset dans le tableau de `ASSET_SOURCES.md` (colonne « Décision »).
4. aya valide.
5. Seulement ensuite : import dans un **projet de test séparé** (copie), contrôle visuel et des performances, puis intégration au jeu en suivant le principe « prefab si présent, sinon forme simple ».

## 6. Ce qui doit être décidé par aya

- Le pick-up : accepter un modèle générique proche (cabine allongée par exemple) ou payer une modélisation sur mesure simple cabine ?
- Budget maximum pour les achats d'ici le 15 janvier.
- Le jeu sera-t-il vendu ou gratuit ? Ça change les licences acceptables (CC BY-NC interdit si vendu).
