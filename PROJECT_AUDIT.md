# AUDIT DU PROJET — CONTREBANDE TUNISIE (Zgaw)

Date : 25 décembre 2026
Dossier audité : `C:\Users\user\Desktop\jeux\ContrebandeTunisie`
Règle suivie : **aucun fichier du projet n'a été modifié, déplacé, renommé ou supprimé.** Ce rapport est le seul fichier créé.

Dans tout le rapport :
- **[LU]** = je l'ai lu directement dans un fichier du projet (chemin donné).
- **[DÉDUIT]** = c'est ma conclusion à partir de ce que j'ai lu, pas une vérification dans Unity. À confirmer en ouvrant le projet.

---

## 0. Résumé en 10 lignes

1. **[LU]** Unity **6000.6.5f1** (Unity 6.6), **URP 17.6.0**, rendu **Forward+**, espace couleur **Linear**. Le pipeline URP est bien actif via les niveaux de qualité.
2. **[LU]** Il n'y a **qu'une seule vraie scène** : `Assets/Settings/Scenes/TestVoiture.unity` (51 Mo). C'est la seule dans la liste de build.
3. **[LU]** Les dossiers **`Models`, `Prefabs` et `Audio` sont vides**. Tout le monde du jeu est fabriqué par le code avec des formes simples (cubes, cylindres, sphères).
4. **[LU]** Les seuls vrais modèles 3D sont **5 personnages Mixamo** dans `Resources/Personnages` (Zgaw, Ba5ana, Ba5ano, Zarga, Serpent). Ils sont importés en **Generic** et non en **Humanoid**, donc **aucune animation ne marche**. Il n'y a d'ailleurs aucun fichier d'animation dans le projet.
5. **[LU]** Les scripts du PC sont **exactement ceux de `Zgaw_JEU_COMPLET_FINAL.zip` (16 décembre)**. Les livraisons suivantes (FINAL2 du 18/12, FINAL3 du 25/12) **n'ont pas été installées** : 14 scripts diffèrent et 4 scripts manquent.
6. **[LU]** Le fichier `ZgawCiel.shader` **n'est pas dans le projet**. Unity l'écrit dans ses logs : le jeu utilise le ciel par défaut.
7. **[LU]** La scène contient un niveau généré et sauvegardé dans une **ancienne version** : à chaque Play, `GenerateurRoutes` **détruit et reconstruit** environ 17 000 objets (7 fois dans le log d'aujourd'hui).
8. **[LU]** Machine : **AMD Radeon intégrée (ID 0x1638, famille Ryzen 5000 « Cezanne »)**, 3,7 Go de mémoire vidéo partagée, **7,5 Go de RAM**, Direct3D 11.
9. **[DÉDUIT]** Un rendu « photoréaliste façon GTA V » n'est **pas atteignable d'ici le 15 janvier 2027** sur cette machine. Ce qui est réaliste : un **gros saut visuel** (vrais modèles de voiture, sol texturé, personnages animés, lumière et post-traitement réglés), avec un réglage graphique adapté à une carte intégrée.
10. **[DÉDUIT]** Le monde semi-ouvert est un **chantier de plusieurs mois**. Ce rapport propose une architecture pour le préparer sans casser le jeu actuel.

---

## 1. Les scènes

| Scène | Taille | Dans le build ? | Contenu |
|---|---|---|---|
| `Assets/Settings/Scenes/TestVoiture.unity` | 51,3 Mo | **Oui (la seule)** | Le jeu complet |
| `Assets/_Recovery/0.unity` | 46 Ko | Non | Petite scène de secours ancienne |
| `Assets/_Recovery/0 (1).unity` à `0 (5).unity` | ~51 Mo chacune | Non | Copies de secours créées par Unity après des plantages. La dernière date d'aujourd'hui (25/12, vers 15 h 26 UTC) |

**[LU]** Contenu de `TestVoiture.unity` (comptage des objets dans le fichier) :

| Élément | Nombre |
|---|---|
| GameObjects | **17 288** |
| MeshRenderer (objets visibles) | **16 597** |
| BoxCollider | 5 895 |
| MeshCollider | 62 |
| CapsuleCollider | 120 |
| Rigidbody | 67 |
| Lumières | 31 |
| Textes 3D (TextMesh) | 91 |
| Meshes enregistrés dans la scène | 546 (Tube ×530, Couronne ×8, Boule ×8) |
| Matériaux enregistrés dans la scène | 127, **tous en `Universal Render Pipeline/Lit`**, **aucune texture** |
| Objets à la racine | 4 : `GenerateurRoutes`, `Directional Light`, `Global Volume`, `Voiture` |

Noms d'objets les plus fréquents **[LU]** : Bas-côté (2 234), Feuillage (1 433), Bidon (1 122), Colline (1 113), Poignée (1 008), Piste (968), Ornière (768), Raquette (650), Pierres bord (640), Asphalte (488), Fruit, Branche, Dattes, Palmier, Olivier, Maison, Citerne, Parabole…

Scripts posés dans la scène **[LU]** : PoliceChasseur (30), AmbianceThe (13), ZoneBarrage (6), CheminRoute (3), ZoneDepot (2), GenerateurRoutes, OptionsJeu, ApparenceVoiture, VoitureController, PoussiereVoiture, StabiliteVoiture (1 chacun) + 5 composants Unity/URP (Volume, données caméra/lumière URP).

Réglages de la scène **[LU]** : ciel = matériau par défaut d'Unity (`Skybox/Procedural`), brouillard Unity désactivé, lumière ambiante depuis le ciel.

**Ce que ça veut dire [DÉDUIT]** :
- Tout le reste (menu, intro, garage, boutique, police, cinématiques) **se crée tout seul au lancement** grâce aux `RuntimeInitializeOnLoadMethod` (27 scripts en ont un).
- Le champ `versionNiveau` n'existe pas dans le `GenerateurRoutes` enregistré dans la scène. Le code le lit donc comme 0, alors que la version actuelle est 5 (`GenerateurRoutes.cs` ligne 126). Résultat : **chaque Play reconstruit tout le niveau**, ce qui ralentit le démarrage. Le log `Logs/Editor.log` le confirme 7 fois. Le code donne la solution : menu ⋮ de GenerateurRoutes → « Generer les routes », puis Ctrl+S. **Je ne l'ai pas fait, puisque tu as demandé de ne rien modifier.**
- 16 600 objets visibles, chacun avec son propre MeshRenderer, c'est **lourd pour une carte intégrée**, même avec le SRP Batcher.

---

## 2. Les scripts et leurs dépendances

### 2.1 Inventaire [LU]

45 scripts dans `Assets/Scripts`, environ 21 000 lignes. Les plus gros :

| Script | Lignes | Rôle |
|---|---|---|
| GenerateurRoutes.cs | 2 272 | Génère tout le niveau : cour de départ, 3 routes, barrages, décor, police garée |
| GestionMissions.cs | 1 076 | Menu + déroulement de la partie (le « chef d'orchestre ») |
| IntroCinema.cs | 1 029 | Intro jouable (bâche, plaque, groupe) |
| BoutiqueTenues.cs | 959 | Boutique de 3am Bechir |
| ApparenceVoiture.cs | 919 | Le pick-up construit en formes simples |
| ModeleHeros.cs | 877 | Personnages en formes simples (ancien système) |
| GestionMissionsMenu.cs | 867 | Nouveau menu (suite de GestionMissions) |
| DecorMenu.cs | 815 | Décor 3D du menu |
| AnimationsRoute.cs | 778 | Tremplins, chèvre, moutons, camion de pastèques |
| GarageVoiture.cs | 698 | Garage de personnalisation |
| HerosVivant.cs | 676 | Personnage vivant (respiration, regard) |
| AutocollantsImages.cs | 664 | Images des autocollants (PNG encodés dans le code) |
| GroupeDiscussion.cs | 616 | Discussion de groupe sur le téléphone |
| Introduction.cs | 620 | Ancienne intro au dépôt |
| GraphismesHD.cs | 590 | Post-traitement, ciel, qualité |
| ModeleReel.cs | 540 | Charge les personnages Mixamo |

### 2.2 Qui dépend de qui [LU, comptage par recherche de noms : peut inclure quelques mentions dans des commentaires]

Les scripts les plus « centraux », c'est-à-dire cités par le plus d'autres scripts :

| Script | Cité par N autres scripts |
|---|---|
| **GestionMissions** | 25 |
| **GenerateurRoutes** | 21 |
| **VoitureController** | 20 |
| SonsJeu | 18 |
| OptionsJeu | 16 |
| CameraJeu | 14 |
| Heros | 13 |
| JournalPartie, ApparenceVoiture | 10 |

`GestionMissions` cite **28 scripts**, quasiment tout le jeu. Les scripts sans dépendance : `Argent`, `AutocollantsImages`, `StabiliteVoiture`, `StyleUI`.

### 2.3 Les manières de travailler du code [LU]

- **Tout est créé par le code** : `GameObject.CreatePrimitive` dans 13 scripts, `new Material(Shader.Find(...))` dans 14 scripts.
- **Interface en `OnGUI`** (ancien système IMGUI) dans 19 scripts. Il n'y a pas d'UI Canvas.
- **Sauvegardes avec `PlayerPrefs`**, réparties dans 10 scripts (Argent, Heros, Tenues, GarageVoiture, ApparenceVoiture, BoutiqueTenues, GestionMissions, GestionMissionsMenu, IntroCinema, MusiqueJeu).
- **Clavier** : nouveau Input System uniquement (`activeInputHandler: 1` dans `ProjectSettings.asset`). 16 scripts utilisent `UnityEngine.InputSystem`. C'est cohérent.
- Seuls 3 scripts sont des singletons (`Instance`) : GraphismesHD, MusiqueJeu, SonsJeu. Les autres se retrouvent avec `FindAnyObjectByType` et `FindObjectsByType` (surtout GestionMissions et AnimationsRoute).

### 2.4 Écart entre le PC et les zips livrés [LU]

J'ai comparé les 45 scripts du PC (sans tenir compte des fins de ligne) avec chaque zip du dossier projet :

| Zip | Scripts identiques au PC | Différents |
|---|---|---|
| **Zgaw_JEU_COMPLET_FINAL (16/12)** | **45 / 45** | **0** |
| Zgaw_JEU_COMPLET_FINAL2 (18/12) | 39 | 6 |
| Zgaw_JEU_COMPLET_FINAL3 (25/12, le dernier) | 31 | 14 |

**Le PC est donc sur FINAL (16/12).** Par rapport au **dernier zip, FINAL3** :

- **4 scripts absents du PC** : `Essence.cs`, `ManetteClavier.cs`, `RadioVintage.cs`, `Texte3D.cs`
- **2 shaders absents du PC** : `Resources/ZgawCiel.shader`, `Resources/ZgawTexte3D.shader`
- **14 scripts différents** (lignes sur le PC → dans FINAL3) : AutocollantsImages (664 → 1347), GenerateurRoutes (2272 → 2607), IntroCinema (1029 → 905), ModeleReel (540 → 659), MusiqueJeu (480 → 538), GestionMissionsMenu (867 → 845), BoutiqueTenues, FinCinematique, GarageVoiture, GestionMissions, Panne, TableauDeBord, Tenues, VoitureController.

**[DÉDUIT]** C'est pour ça que tes captures montraient une version plus ancienne. Avant toute amélioration, il faut décider **quelle version est la base** (ma recommandation : installer FINAL3 complet, puis vérifier que le jeu tourne).

---

## 3. Les modèles 3D

### 3.1 `Assets/Models` [LU]
**Vide.**

### 3.2 `Assets/Resources/Personnages` [LU]

| Fichier | Taille | Type de rig |
|---|---|---|
| Ba5ana.fbx | 87,3 Mo | Generic |
| Ba5ano.fbx | 54,0 Mo | Generic |
| Serpent.fbx | 53,0 Mo | Generic |
| Zarga.fbx | 50,0 Mo | Generic |
| Zgaw.fbx | 54,9 Mo | Generic |

Analyse détaillée de **Zgaw.fbx** (j'ai lu le fichier) :
- Exporté depuis **Mixamo** (squelette `mixamorig12:`, 65 os), FBX version 7700.
- **5 meshes, environ 21 800 sommets, environ 29 000 triangles**. Ce n'est **pas du low-poly**, c'est une qualité correcte pour un jeu.
- **Textures intégrées dans le FBX** : `Ch01_1001_Diffuse`, `Normal`, `Specular`, `Glossiness`. C'est le personnage de base Mixamo « Ch01 », en flux **Spéculaire/Brillance**, alors qu'URP Lit attend du **Métallique/Lissé**. Ça explique en grande partie la taille du fichier.
- Une seule prise d'animation « Take 001 », pas de vraie animation.

**[DÉDUIT]** Les 4 autres FBX sont probablement construits de la même façon (mêmes réglages d'import), mais je n'ai ouvert que Zgaw.fbx.

**[LU] Problème confirmé par le log Unity** :
> `[Personnages] Trouves : Ba5ana, Ba5ano, Serpent, Zarga, Zgaw | Animations : aucune (ils restent debout, bras baisses)`
> `Modele reel Zgaw : le Rig n'est pas Humanoid -> le personnage s'affiche, mais SANS animation.`

Il faut deux choses : (1) passer chaque FBX en **Rig → Humanoid**, (2) ajouter les FBX d'animation attendus par `ModeleReel.cs` (Idle, Walking, Driving, Picking Up, Texting, Victory, Waving).

**[LU]** `Heros.cs` définit 6 personnages (Zgaw, Ba5ana, Mehdi, Rym, Khalti Mongia, 3am Hedi), alors que les FBX s'appellent Zgaw, Ba5ana, Ba5ano, Zarga, Serpent. `ModeleReel` fait la correspondance (le log montre par exemple « 3am Bechir → Zarga.fbx »). Il faut garder ça en tête si on renomme quoi que ce soit.

### 3.3 Les « modèles » faits par le code [LU]
Le pick-up (`ApparenceVoiture`), les voitures de police (`VoiturePoliceTunisie`), les personnages de l'ancien système (`ModeleHeros`, `Personnage`), les maisons, palmiers, oliviers, bidons, barrages (`GenerateurRoutes`), le garage, la boutique et le décor du menu sont **tous faits de primitives** Unity assemblées par le code.

---

## 4. Les Prefabs

**[LU]** `Assets/Prefabs` est **vide**. Le projet n'a **aucun prefab**.

**[DÉDUIT]** C'est le point le plus important pour la suite : sans prefabs, on ne peut pas remplacer un objet par un vrai modèle 3D dans l'éditeur. Il faut d'abord modifier le code pour qu'il **charge un prefab s'il existe, sinon garde la forme simple actuelle**. C'est exactement ce que `ModeleReel` fait déjà pour les personnages, et c'est le modèle à suivre.

---

## 5. Le pipeline graphique réellement utilisé

### 5.1 Ce qui est actif [LU]

| Réglage | Valeur | Fichier |
|---|---|---|
| Pipeline | URP 17.6.0 | `Packages/manifest.json` |
| Pipeline par défaut (Graphics) | aucun (`m_CustomRenderPipeline: 0`) | `ProjectSettings/GraphicsSettings.asset` |
| Pipeline par niveau de qualité | **PC → `PC_RPAsset`**, Mobile → `Mobile_RPAsset` | `ProjectSettings/QualitySettings.asset` |
| Niveau utilisé sur Windows | **PC** (Standalone: 1) | idem |
| Chemin de rendu | **Forward+** (`m_RenderingMode: 2`) | `Assets/Settings/PC_Renderer.asset` |
| Effet du renderer | SSAO (occlusion ambiante) | idem |
| Espace couleur | Linear | `ProjectSettings.asset` |
| HDR | activé | `PC_RPAsset.asset` |
| Ombres | 2048 px, 4 cascades, ombres douces qualité haute, distance 50 m | idem |
| Depth Texture / Opaque Texture | toutes les deux activées | idem |
| GPU Resident Drawer | activé | idem |
| MSAA (dans l'asset) | désactivé | idem |
| Post-traitement de la scène | `Global Volume` avec Bloom, Vignette, Tonemapping | `SampleSceneProfile.asset` |

**Conclusion [LU]** : le jeu utilise bien **URP**, via le niveau de qualité « PC ». Le pipeline est fixé par la qualité, pas par Graphics Settings. Ça marche, mais si quelqu'un change de niveau de qualité, le pipeline change aussi.

### 5.2 Ce que `GraphismesHD.cs` change au lancement [LU]
- Il crée un Volume de post-traitement par le code (Bloom, tonemapping ACES, étalonnage, vignette, profondeur de champ, grain, flou de mouvement en Ultra).
- Il **modifie directement l'asset URP** (lignes 207 à 267) : MSAA jusqu'à 4×, échelle de rendu, distance d'ombre **jusqu'à 260 m** en Ultra.
- Il remet les valeurs d'origine en sortant (lignes 251 à 267).

**[DÉDUIT]** Deux risques :
1. Dans l'éditeur, si Unity plante pendant le Play, les valeurs modifiées peuvent **rester enregistrées dans `PC_RPAsset.asset`**. Les 6 fichiers `_Recovery` montrent qu'il y a déjà eu des plantages.
2. Sur une Radeon intégrée, **MSAA 4× + ombres à 260 m + 4 cascades + SSAO + profondeur de champ** est beaucoup trop lourd. Le niveau « Ultra » ne devrait pas être proposé par défaut sur cette machine.

---

## 6. Matériaux et shaders

### 6.1 Matériaux [LU]
- **Aucun fichier `.mat`** dans le projet.
- Les 127 matériaux de la scène sont tous en **URP/Lit**, **sans aucune texture**, en couleur unie. 3 seulement ont l'émission (`_EMISSION`).
- Les autres matériaux sont créés au lancement par le code.

### 6.2 Shaders demandés par le code (`Shader.Find`) [LU]

| Shader demandé | Nombre | Inclus dans un .exe ? **[DÉDUIT]** |
|---|---|---|
| `Universal Render Pipeline/Lit` | 9 | **Oui**, car utilisé par des matériaux de la scène |
| `Standard` (secours) | 9 | Non, mais on n'y arrive que si URP/Lit manque. Et il serait **rose** sous URP |
| `Universal Render Pipeline/Unlit` | 2 | **Risque** : aucun matériau de la scène ne l'utilise |
| `Universal Render Pipeline/Particles/Unlit` | 2 | **Risque**, même raison |
| `Sprites/Default` | 2 | Oui (shaders toujours inclus) |
| `Zgaw/Ciel` + `Resources.Load("ZgawCiel")` | 1 | **Absent du projet** (log : « le fichier ZgawCiel.shader n'est pas dans Assets/Resources ») |
| `Skybox/Procedural` | 1 | Oui, car le ciel de la scène l'utilise |
| `Unlit/Transparent Cutout`, `Unlit/Texture`, `Particles/Standard Unlit` | 1 chacun | Shaders de l'ancien pipeline, roses sous URP s'ils sont utilisés |

**Variantes de shaders [LU + DÉDUIT]** : le code active des mots-clés au lancement (`_EMISSION` ×6, `_SURFACE_TYPE_TRANSPARENT` ×2, `_ALPHABLEND_ON` ×2, `_ALPHATEST_ON` ×1). Le projet supprime les variantes inutilisées au build (`m_StripUnusedVariants: 1` dans les réglages URP). **Aucun matériau de la scène n'est transparent ou en alpha-test.** Donc, dans un .exe :
- les **vitres transparentes** de la voiture et du garage, et les **autocollants** (alpha-test) **risquent de s'afficher opaques ou mal** ;
- les objets créés avec URP/Unlit ou Particles/Unlit (boutique, fumée de panne, poussière) **risquent d'être invisibles ou roses**.

**Solution conseillée (non appliquée)** : créer quelques matériaux de référence (`.mat`) dans `Resources` ou les ajouter à « Always Included Shaders » / une Shader Variant Collection. Le mieux à terme : les **prefabs avec de vrais matériaux** (voir §10).

**À vérifier [DÉDUIT]** : je n'ai pas vu de build .exe. Il faut en faire un et regarder la voiture, la poussière, la fumée et la boutique.

---

## 7. Assets low-poly à remplacer

Comme il n'y a aucun modèle importé à part les personnages, « low-poly » veut dire ici « **fait de cubes et de cylindres** ». Par ordre d'impact visuel **[DÉDUIT]** :

| Priorité | Élément | Script qui le fabrique | Combien dans la scène [LU] | Remplacement |
|---|---|---|---|---|
| 1 | **Pick-up du joueur** | ApparenceVoiture | 1 (vu tout le temps) | Modèle de pick-up simple cabine (ou prefab avec intérieur) |
| 2 | **Sol, routes, bas-côtés** | GenerateurRoutes | Bas-côté 2 234, Piste 968, Asphalte 488, Ornière 768 | Textures PBR sable/asphalte/gravier + Terrain pour le désert |
| 3 | **Voitures de police** | VoiturePoliceTunisie | 30 PoliceChasseur | Modèle de SUV blanc + bandes bleue et verte |
| 4 | **Collines** | GenerateurRoutes | 1 113 | Terrain Unity ou meshes de dunes |
| 5 | **Palmiers, oliviers, buissons** | GenerateurRoutes | 129 palmiers, 115 oliviers, 262 buissons, 1 433 feuillages | Arbres avec LOD (SpeedTree ou équivalent) |
| 6 | **Maisons, dépôts** | GenerateurRoutes | 72 maisons, 104 murs, 77 toits | Kit modulaire de maisons du sud tunisien |
| 7 | **Bidons, palettes, citernes** | GenerateurRoutes | 1 122 bidons, 81 citernes | Un modèle de bidon instancié (gros gain de performance) |
| 8 | **Personnages de l'ancien système** | ModeleHeros, Personnage | buveurs de thé, policiers… | Les Mixamo (déjà là) une fois en Humanoid |
| 9 | Garage, boutique, décor du menu | GarageVoiture, BoutiqueTenues, DecorMenu | (créés au lancement) | Plus tard |

---

## 8. Scripts par domaine

| Domaine | Scripts |
|---|---|
| **Missions / partie** | GestionMissions, GestionMissionsMenu, ZoneBarrage, ZoneDepot, CheminRoute, AnimationsRoute, Panne, PointPolice, Argent, JournalPartie, OptionsJeu, LeverSoleil |
| **Personnages** | Heros, HerosVivant, ModeleHeros, ModeleReel, Personnage, Tenues, BoutiqueTenues, AmbianceThe, AmiBavard |
| **Véhicules** | VoitureController, StabiliteVoiture, ApparenceVoiture, AutocollantsVoiture, AutocollantsImages, GarageVoiture, PoussiereVoiture, CameraJeu, TableauDeBord |
| **Police / IA** | PoliceChasseur, VoiturePoliceTunisie, ControlePolice, RivalContrebandier |
| **Cinématiques** | IntroCinema, Introduction, ControlePolice, FinCinematique, GeneriqueFin, GroupeDiscussion, DecorMenu (présentation des personnages) |
| **Monde / niveau** | GenerateurRoutes, CheminRoute, AmbianceThe, AnimationsRoute |
| **Rendu / ambiance** | GraphismesHD, LeverSoleil |
| **Son** | SonsJeu, MusiqueJeu (+ RadioVintage dans FINAL3, absent du PC) |
| **Interface** | StyleUI + les `OnGUI` de 19 scripts |

---

## 9. Risques de régression

| # | Risque | Gravité | Pourquoi |
|---|---|---|---|
| R1 | **Versions mélangées** | Haute | PC = FINAL (16/12), dernier zip = FINAL3 (25/12). Mélanger des fichiers des deux casse la compilation : 4 classes manquent, des méthodes ont changé. Il faut copier **tout le dossier Scripts d'un coup**. |
| R2 | **Modifier GenerateurRoutes** | Haute | Cité par 21 scripts. Il pose la police, les barrages, les dépôts, la voiture et `OptionsJeu`. Les positions servent à CheminRoute, aux missions et à la police. |
| R3 | **Modifier GestionMissions** | Haute | Dépend de 28 scripts et sert à 25. C'est le cœur du jeu. |
| R4 | **Remplacer la voiture du joueur** | Haute | `VoitureController` est cité par 20 scripts. Caméra intérieure, conducteur assis, autocollants, cachette du garage et poussière supposent les dimensions et les noms d'enfants du pick-up actuel. |
| R5 | **Régénération à chaque Play** | Moyenne | Démarrage lent. Si quelqu'un modifie le niveau à la main dans la scène, c'est **effacé au Play**. |
| R6 | **Shaders absents du build** | Moyenne | Voir §6 : vitres, autocollants, fumée, poussière. |
| R7 | **GraphismesHD modifie l'asset URP** | Moyenne | Valeurs Ultra qui peuvent rester enregistrées après un plantage. |
| R8 | **Sauvegardes PlayerPrefs dispersées** | Moyenne | Renommer un personnage, une tenue ou une clé fait perdre la progression des joueurs. Les ids (`ba5ano`, `ba5ana`, `mehdi`…) ne doivent pas changer. |
| R9 | **Copies du projet dans `Packages/` et `ProjectSettings/`** | Moyenne | **[LU]** `Packages\` et `ProjectSettings\` contiennent chacun un dossier `.git` et une **copie complète** du projet (`Assets`, `Packages`, `ProjectSettings`, `.slnx`). C'est sans doute une copie faite par erreur. Unity les ignore en grande partie, mais c'est source de confusion et de conflits Git. **Je n'y ai pas touché.** |
| R10 | **6 scènes `_Recovery` dans Assets** | Faible | ~250 Mo importés pour rien. Unity les crée après un plantage. Tu peux les sortir du projet après avoir vérifié que TestVoiture est correcte. |
| R11 | **Mémoire** | Moyenne | 7,5 Go de RAM partagés avec la carte graphique. 5 FBX de 50 à 87 Mo + 17 000 objets + l'éditeur : les plantages récents viennent peut-être de là **[DÉDUIT]**. |
| R12 | **Rig Humanoid** | Faible | Passer les FBX en Humanoid change l'orientation et la hauteur. `ModeleReel` le gère déjà, mais il faut vérifier chaque personnage au volant. |

---

## 10. Architecture proposée pour le futur monde semi-ouvert

L'idée : **ne rien casser, ajouter à côté**. Le jeu actuel (3 routes linéaires avec barrages) reste jouable pendant toute la transition.

### 10.1 Principe : « prefab si présent, sinon forme simple »
Généraliser ce que `ModeleReel` fait déjà :
```
Resources/  (ou Addressables plus tard)
  Vehicules/PickupJoueur.prefab      -> sinon ApparenceVoiture construit le pick-up actuel
  Vehicules/Police.prefab            -> sinon VoiturePoliceTunisie
  Decor/Palmier.prefab, Olivier.prefab, Maison_A.prefab, Bidon.prefab ...
  Materiaux/Sable.mat, Asphalte.mat, Gravier.mat ...
```
Un petit script `CatalogueAssets` (nouveau) : `GameObject Obtenir("Decor/Palmier", Func<GameObject> formeSimple)`. GenerateurRoutes et ApparenceVoiture l'appellent **au lieu de** créer leurs primitives. On remplace objet par objet, sans tout casser.

### 10.2 Découpage en scènes
```
Scenes/
  00_Demarrage.unity      -> services permanents : SonsJeu, MusiqueJeu, GraphismesHD, Sauvegarde, Entrées
  01_Menu.unity           -> DecorMenu, garage, boutique
  10_Monde_Persistant.unity -> lumière, ciel, joueur, caméra, police globale
  Monde/Zone_BenGuerdane.unity
  Monde/Zone_Medenine.unity
  Monde/Zone_Gabes.unity
  Monde/Zone_Sfax.unity    -> chargées en additif selon la position du joueur
  Missions/Mission_01.unity (déclencheurs, barrages, PNJ de la mission)
```
Un `GestionnaireZones` charge ou décharge les zones (`SceneManager.LoadSceneAsync(..., Additive)`) autour du joueur. Sur une carte intégrée : **2 à 3 zones chargées en même temps au maximum**.

### 10.3 Monde
- **Terrain Unity** par zone (désert, oasis, montagne), avec textures PBR et détails (herbes sèches) à distance courte.
- Les routes actuelles de `GenerateurRoutes` deviennent des **routes « cuites »** : on génère une fois dans l'éditeur, on sauvegarde en prefabs ou meshes, et on ne régénère plus au Play.
- **LOD Group** sur arbres, maisons et véhicules. **Static batching** pour le décor fixe. **Occlusion culling** dans les villages.

### 10.4 Missions pilotées par des données
- Une `MissionData` (ScriptableObject) : départ, arrivée, barrages, niveau de police, récompense, dialogues.
- `GestionMissions` lit ces données au lieu de tout coder. On le découpe peu à peu : `EtatJeu` (menu / partie / cinématique), `DeroulementMission`, `Recompenses`.
- Les barrages (`ZoneBarrage`) et les dépôts (`ZoneDepot`) deviennent des prefabs posés dans les zones.

### 10.5 Systèmes transverses
- **Sauvegarde** : un seul script `Sauvegarde` (fichier JSON) qui reprend toutes les clés `PlayerPrefs` actuelles, en lisant les anciennes la première fois pour ne pas perdre la progression.
- **Événements** : un petit bus (`Evenements.BarrageForce`, `PoliceSemee`, `Livraison`…) pour que JournalPartie, AmiBavard, MusiqueJeu et SonsJeu écoutent au lieu d'être appelés par tout le monde.
- **Police** : un niveau de recherche global (étoiles) qui commande PoliceChasseur, au lieu d'une police seulement liée à la route.
- **Interface** : rester en `OnGUI` pour l'instant (ça marche). Passer à UI Toolkit ou Canvas plus tard, écran par écran.

---

## 11. Ce qui est réaliste d'ici le 15 janvier 2027

**Le matériel [LU dans `Logs/Editor.log`]** : AMD Radeon intégrée (Vega, Ryzen 5000), 3,7 Go de mémoire vidéo **prise sur les 7,5 Go de RAM**, Direct3D 11.

**[DÉDUIT] Franchement :**
- **« Photoréaliste façon GTA V » : non.** GTA V, c'est des centaines de personnes pendant des années, et il faut une carte graphique dédiée pour le jouer en qualité haute. Sur une Radeon intégrée, viser **30 images par seconde en 1080p avec échelle de rendu à 0,75 à 0,85** est déjà un bon objectif.
- **Monde semi-ouvert jouable : non**, pas en 3 semaines. On peut **préparer** l'architecture (§10) et faire **une première zone** en prototype.
- **Réaliste en 3 semaines** (une personne, avec des assets gratuits ou achetés) :
  1. Base propre : FINAL3 installé, niveau régénéré et sauvegardé, build .exe testé.
  2. Personnages Mixamo en Humanoid avec 5 ou 6 animations.
  3. Un vrai modèle de pick-up et un vrai modèle de voiture de police.
  4. Sol, routes et collines texturés (PBR) + un ciel correct.
  5. Lumière et post-traitement réglés pour l'aube tunisienne, avec un niveau « Élevé » adapté à la carte intégrée.

Ça donne un jeu **nettement plus beau et cohérent**, de type « réaliste stylisé ». C'est un bon objectif pour le 15 janvier.

---

## 12. Les 10 améliorations les plus importantes

Classées par **impact visuel** (★ = faible, ★★★★★ = énorme) et **difficulté technique** (● = facile, ●●●●● = très difficile). L'ordre conseillé tient compte des deux.

| # | Amélioration | Impact visuel | Difficulté | Pourquoi / comment |
|---|---|---|---|---|
| 1 | **Installer FINAL3 complet, régénérer le niveau, faire un build .exe de test** | ★★ | ● | Base stable avant tout. Corrige le ciel manquant (ZgawCiel), le démarrage lent et les écarts de version. |
| 2 | **Personnages Mixamo en Humanoid + animations** (Idle, Walking, Driving, Picking Up, Texting, Waving) | ★★★★ | ● | Juste des réglages d'import et des fichiers de Mixamo. Le code `ModeleReel` est déjà prêt. |
| 3 | **Textures PBR sur le sol et les routes** (sable, asphalte abîmé, gravier, piste) | ★★★★★ | ●● | 127 matériaux sans texture aujourd'hui. Gros changement pour peu de code (dans `CreerMateriaux` de GenerateurRoutes). |
| 4 | **Vrai modèle 3D du pick-up** (prefab chargé si présent, sinon l'actuel) | ★★★★★ | ●●● | Le joueur le voit tout le temps. Attention au risque R4 : il faut garder les points d'attache (conducteur, bidons, caméra intérieure, autocollants). |
| 5 | **Lumière et post-traitement réglés pour une carte intégrée** (une seule lumière principale avec ombres, ombres 60 à 80 m, 2 cascades, SSAO léger, pas de MSAA 4×, échelle 0,85 + upscaling FSR) | ★★★★ | ●● | Plus beau **et** plus fluide. À faire dans `GraphismesHD` + `PC_RPAsset`. |
| 6 | **Vraies voitures de police** (prefab Police / Garde nationale) | ★★★ | ●●● | 30 dans la scène. Même principe que le pick-up. |
| 7 | **Palmiers, oliviers et buissons en vrais modèles avec LOD** | ★★★★ | ●● | Remplace environ 3 000 objets primitifs. Gain visuel **et** de performance. |
| 8 | **Terrain pour les collines et le désert** | ★★★★ | ●●● | 1 113 « collines » en primitives. Un Terrain avec dunes donne immédiatement l'échelle. |
| 9 | **Matériaux de référence pour les shaders** (Unlit, Particles, transparent, alpha-test) + vérification dans le .exe | ★★ | ● | Évite les objets roses ou invisibles dans le build (risque R6). |
| 10 | **Préparer le monde semi-ouvert** : catalogue de prefabs, scène de démarrage, une première zone en additif, sauvegarde JSON | ★★ (plus tard ★★★★★) | ●●●●● | Après le 15 janvier pour la partie jouable. On peut commencer la structure avant. |

**Ordre conseillé pour les 3 semaines** : 1 → 2 → 9 → 5 → 3 → 4 → 7 → 6 → 8, puis 10 après le 15 janvier.

---

## Annexe — fichiers lus pour ce rapport

`ProjectSettings/ProjectVersion.txt`, `GraphicsSettings.asset`, `QualitySettings.asset`, `EditorBuildSettings.asset`, `ProjectSettings.asset`, `TagManager.asset`, `URPProjectSettings.asset` ; `Packages/manifest.json`, `packages-lock.json` ; `Assets/Settings/*` (PC_RPAsset, PC_Renderer, Mobile_RPAsset, DefaultVolumeProfile, SampleSceneProfile, UniversalRenderPipelineGlobalSettings) ; `Assets/Settings/Scenes/TestVoiture.unity` ; `Assets/_Recovery/0.unity` et `0 (5).unity` ; les 45 scripts `Assets/Scripts/*.cs` et leurs `.meta` ; les 5 `.meta` des FBX et le fichier `Zgaw.fbx` ; `Logs/Editor.log` et `Editor-prev.log` ; la liste des dossiers `Packages/` et `ProjectSettings/`. Comparaison avec les zips du dossier projet (FINAL, FINAL2, FINAL3, HD, HD_v2 à v4).

**Non vérifié** : je n'ai pas ouvert Unity, pas lancé de Play et pas fait de build. Je n'ai pas lu l'historique Git (l'outil n'était pas disponible sur le PC pendant l'audit). Je n'ai pas ouvert le contenu des 4 autres FBX.
