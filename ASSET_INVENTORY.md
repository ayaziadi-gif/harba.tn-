# ASSET INVENTORY — CONTREBANDE TUNISIE

Date : 25 décembre 2026 · Projet : `C:\Users\user\Desktop\jeux\ContrebandeTunisie`
Référence obligatoire : `ART_DIRECTION_BIBLE.md` · Voir aussi `PROJECT_AUDIT.md`, `ASSET_REPLACEMENT_PLAN.md`, `ASSET_SOURCES.md`

Aucun fichier n'a été téléchargé, remplacé ou modifié.

## 1. État des dossiers demandés

| Dossier | État réel (lu le 25/12/2026) |
|---|---|
| `Assets/Models` | **Vide** |
| `Assets/Prefabs` | **Vide** |
| `Assets/Resources/Personnages` | 5 fichiers FBX Mixamo |
| `Assets/Materials` | **N'existe pas** |
| `Assets/Textures` | **N'existe pas** |

Dans tout le dossier `Assets`, il n'y a **aucun** fichier `.prefab`, `.mat`, `.png`, `.jpg`, `.tga`, `.glb` ou `.blend`. Les seuls modèles 3D importés sont les 5 FBX. Tout le reste du monde visible est **fabriqué par les scripts** au lancement ou par « Generer les routes », avec des primitives Unity (cubes, cylindres, sphères) et des couleurs unies.

L'inventaire couvre donc deux familles :
- **A. Fichiers importés** (vrais assets sur le disque) ;
- **B. Objets générés par le code** (ce qu'on voit à l'écran et qu'il faut remplacer).

**Légende Qualité** : 1 = formes simples de base · 2 = formes simples soignées · 3 = correct pour un jeu · 4 = bon · 5 = très bon.
**Priorité** : P1 = avant le 15 janvier, impact maximal · P2 = avant le 15 janvier si le temps le permet · P3 = après le 15 janvier.

## 2. Inventaire

### A. Fichiers importés

| Nom de l'asset | Catégorie | Emplacement | Qualité actuelle | Compatible URP | À conserver ou remplacer | Asset de remplacement recommandé | Priorité |
|---|---|---|---|---|---|---|---|
| Zgaw.fbx | Personnage | `Resources/Personnages` | 3 : Mixamo « Ch01 », ~29 000 triangles, 65 os, textures 4 maps intégrées | Oui, mais flux Spéculaire à convertir en Métallique | **Conserver**, corriger : Rig Humanoid, extraire et convertir les textures, tenue tunisienne | Mixamo (animations) | P1 |
| Ba5ana.fbx | Personnage | idem (87 Mo) | 3 (à confirmer, non ouvert) | Oui, à vérifier | **Conserver**, mêmes corrections | Mixamo (animations) | P1 |
| Ba5ano.fbx | Personnage | idem (54 Mo) | 3 (à confirmer) | Oui, à vérifier | **Conserver**, mêmes corrections | Mixamo | P1 |
| Zarga.fbx | Personnage | idem (50 Mo) | 3 (à confirmer) | Oui, à vérifier | **Conserver**, mêmes corrections | Mixamo | P1 |
| Serpent.fbx | Personnage | idem (53 Mo) | 3 (à confirmer) | Oui, à vérifier | **Conserver**, mêmes corrections | Mixamo | P1 |
| Animations personnages | Animation | **Aucune** | — | — | **À créer** | Mixamo : Idle, Walking, Driving, Picking Up, Texting, Waving | P1 |
| intro_1, Intro_2, intro_4, intro_5, Intro_6 (.wav) | Son | `Resources/Sons` | Voix de l'intro (intro_3 manque) | Sans objet | Conserver | — | — |
| musique_menu, musique_route, musique_poursuite (.mp3) | Musique | `Resources/Sons` | 4,6 à 8,8 Mo | Sans objet | Conserver | — | — |
| TestVoiture.unity | Scène | `Settings/Scenes` | 17 288 objets, niveau d'une ancienne version | Oui | Conserver, régénérer une fois et sauvegarder | — | P1 |
| PC_RPAsset, PC_Renderer, Volume profiles | Réglages rendu | `Assets/Settings` | Réglages URP du modèle de base | Oui | Conserver, ajuster pour la Radeon | — | P2 |
| ZgawCiel.shader, ZgawTexte3D.shader | Shader | **Absents** du PC (présents dans FINAL3) | — | Oui | Installer avec FINAL3 | — | P1 |

### B. Objets générés par le code

Nombre = objets présents dans `TestVoiture.unity` (lu dans le fichier). « Code » = script qui les fabrique.

| Nom de l'asset | Catégorie | Emplacement (code) | Qualité actuelle | Compatible URP | À conserver ou remplacer | Asset de remplacement recommandé | Priorité |
|---|---|---|---|---|---|---|---|
| Pick-up du joueur (carrosserie, roues, intérieur, conducteur) | Véhicule | `ApparenceVoiture.cs` | 2 | Oui (URP/Lit en couleurs) | **Remplacer**, garder en secours | Pick-up compact simple cabine, voir Plan §3.1 | **P1** |
| Voitures de police / Garde nationale (×30) | Véhicule | `VoiturePoliceTunisie.cs` | 2 | Oui | **Remplacer** | Berline ou petit SUV blanc générique + bandes bleue / verte | **P1** |
| Rival contrebandier | Véhicule | `RivalContrebandier.cs` | 1-2 | Oui | Remplacer | Même pick-up, autre couleur | P2 |
| Camion de pastèques | Véhicule | `AnimationsRoute.cs` | 1-2 | Oui | Remplacer | Petit camion plateau | P3 |
| Asphalte, piste, ornières, rapiéçages, ligne usée (~2 300) | Sol / route | `GenerateurRoutes.cs` | 1 (couleur unie) | Oui | **Conserver la forme, remplacer les matériaux** | Textures PBR CC0 (asphalte, sable, gravier) | **P1** |
| Bas-côtés, pierres de bord, gravier, sable sur la route (~3 200) | Sol | `GenerateurRoutes.cs` | 1 | Oui | Conserver la forme, matériaux PBR | Textures CC0 | **P1** |
| Collines (1 113) | Paysage | `GenerateurRoutes.cs` | 1 | Oui | Remplacer à terme | Terrain Unity + textures sable / roche | P2 |
| Palmiers (129 : tronc, palmes, palmes sèches, dattes) | Végétation | `GenerateurRoutes.cs` | 2 | Oui | **Remplacer** | Palmier dattier URP avec LOD | **P1** |
| Oliviers (115 : tronc, branches, feuillage, fruits) | Végétation | `GenerateurRoutes.cs` | 2 | Oui | **Remplacer** | Olivier avec LOD | P2 |
| Buissons (262), raquettes (650), fleurs | Végétation | `GenerateurRoutes.cs` | 1-2 | Oui | Remplacer | Pack végétation désertique | P2 |
| Maisons (72 : murs, toits, acrotères, fenêtres, portes, citernes, paraboles) | Bâtiment | `GenerateurRoutes.cs` | 2 | Oui | **Conserver les volumes, remplacer matériaux et détails** | Crépi chaulé CC0 + portes et fenêtres modélisées | P1 (matériaux) / P2 (détails) |
| Dépôts (hangars) de la cour de départ | Bâtiment | `GenerateurRoutes.cs` | 2 | Oui | Matériaux PBR (tôle, parpaing) | Textures CC0 | P2 |
| Barrages de police (plots, chicane, cabine, bornes) | Props | `GenerateurRoutes.cs` | 2 | Oui | Remplacer | Pack props routiers (plots, barrières) | P2 |
| Panneaux de route (TextMesh, 91 textes) | Props / UI 3D | `GenerateurRoutes.cs` | 2 | Oui | Conserver le texte, modèle de panneau | Panneaux modélisés simples | P3 |
| Bidons (1 122), palettes, citernes, fûts | Props | `GenerateurRoutes.cs`, `ApparenceVoiture.cs` | 2 | Oui | **Remplacer par 1 modèle réutilisé** (gain de performance) | Jerrycan plastique bas-poly PBR | **P1** |
| Chaises, tables, kanoun, théière, natte (cour) | Props | `AmbianceThe.cs` | 2 | Oui | Remplacer | Props de café (chaises plastique, table métal) | P2 |
| Buveurs de thé, policier, figurants | Personnage | `Personnage.cs`, `ModeleHeros.cs` | 2 | Oui | **Remplacer** par Mixamo | Personnages Mixamo + tenues | P2 |
| Personnages du menu / galerie (ancien système) | Personnage | `ModeleHeros.cs`, `HerosVivant.cs` | 2 | Oui | Déjà remplacés par `ModeleReel` si les FBX sont trouvés | — | — |
| Chèvre, moutons, âne, berger | Animal | `AnimationsRoute.cs` | 1-2 | Oui | Remplacer | Animaux de ferme animés | P3 |
| Garage (plateau, murs, outils) | Décor | `GarageVoiture.cs` | 2 | Oui | Remplacer | Pack garage PBR | P3 |
| Boutique de 3am Bechir (zellige, jarres, lanternes…) | Décor | `BoutiqueTenues.cs` | 2 | Oui | Remplacer en partie | Props artisanaux + portes de Tunis | P3 |
| Décor du menu (cour de Ben Guerdane, studio Sidi Bou Saïd) | Décor | `DecorMenu.cs` | 2 | Oui | Remplacer en partie | Mêmes kits que l'environnement | P3 |
| Cachette en palmes, bâche (intro) | Décor | `IntroCinema.cs` | 2 | Oui | Remplacer | Bâche tissu, structure en palmes | P3 |
| Ciel | Ciel | `GraphismesHD.cs` | Ciel par défaut (shader Zgaw absent) | Oui | Installer ZgawCiel (FINAL3), puis éventuellement un HDRI CC0 | Poly Haven HDRI aube | P1 |
| Poussière, fumée de panne | Effets | `PoussiereVoiture.cs`, `Panne.cs` | 2 | **Risque** : shaders absents dans un .exe | Conserver, matériaux de particules URP | — | P2 |

## 3. Résumé chiffré

| Famille | Nombre | Décision |
|---|---|---|
| Modèles importés | 5 personnages | Conserver et corriger |
| Animations | 0 | Créer (Mixamo) |
| Objets générés à remplacer par des modèles | ~4 500 (véhicules, végétation, props) | Remplacer par ~25 modèles réutilisés |
| Objets générés à garder avec de nouveaux matériaux | ~6 700 (routes, sols, maisons) | Matériaux PBR |
| Matériaux PBR à créer | 0 aujourd'hui → environ 15 | Textures CC0 |
