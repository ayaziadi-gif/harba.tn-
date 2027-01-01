# ART DIRECTION BIBLE — CONTREBANDE TUNISIE

Référence artistique officielle du jeu Unity, valable pour tout le développement jusqu'au 15 janvier 2027.
Toute création ou modification (asset, scène, script visuel) doit respecter cette charte.

Version du 25 décembre 2026, définie par aya.

---

## Identité

- Jeu tunisien inspiré de Ben Guerdane et du sud tunisien.
- Réalisme cinématographique.
- Architecture nord-africaine authentique.
- Ambiance méditerranéenne chaleureuse.
- Univers immersif et cohérent.

## Palette

- Beige sable
- Blanc cassé
- Terre cuite
- Brun désertique
- Vert olive
- Bleu traditionnel tunisien

## Environnements

Créer des bâtiments variés, des rues réalistes, des commerces, des cafés, des garages, des routes rurales et des paysages désertiques.

## Personnages

Créer des personnages visuellement distincts, avec des vêtements détaillés et des animations naturelles.

## Véhicules

Utiliser des modèles réalistes avec des matériaux PBR, des roues détaillées et une carrosserie cohérente.

## Éclairage

Créer une lumière méditerranéenne naturelle, particulièrement en fin d'après-midi.

## Contraintes

- Unity URP uniquement.
- Optimisation pour Radeon intégrée.
- Éviter les textures inutilement lourdes.
- Préserver les systèmes existants.
- Respecter les licences des assets.

## Important

- Avant chaque nouvel asset, vérifier sa cohérence avec cette charte.
- Ne pas mélanger des modèles cartoon, low-poly et photoréalistes dans une même scène sans justification artistique.

---

# Annexe — Détails d'application

Ces précisions complètent la charte ci-dessus. Elles viennent de l'audit du projet (`PROJECT_AUDIT.md`) et de la charte de direction artistique du 25 décembre. En cas de doute, c'est la charte ci-dessus qui fait foi.

## A. Références visuelles par zone

| Zone | Ce qu'on doit voir | À éviter |
|---|---|---|
| Ben Guerdane (départ, marché) | Rues commerçantes animées, étals, mosquée au minaret carré, maisons basses à toit plat, murs blanc cassé ou crépi ocre, portes métalliques bleues ou vertes, citernes et paraboles sur les toits, pick-up blancs | Kasbahs marocaines en pisé rouge, souks couverts de tentures |
| Médenine, Tataouine (montagne) | Ksour à ghorfas, pierre sèche ocre, routes de gravier | Villages verts d'Europe |
| Désert et piste | Sable beige, dunes, touffes d'alfa, palmiers isolés, ornières | Sahara de cinéma sans route |
| Gabès, oasis | Palmeraie dense, murets en terre, canaux | Jungle tropicale |
| Route vers Sfax | Oliveraies en rangées, figuiers de Barbarie, asphalte usé et rapiécé | Routes neuves, herbe verte partout |
| Boutique, menu, garage | Touches de Sidi Bou Saïd : portes bleues cloutées, zellige, lanternes en cuivre | — |

## B. Véhicules

- **Pick-up du joueur** : compact, **simple cabine, 2 portes, benne longue, blanc**, usé (poussière, petites bosses). Bidons bleus et jaunes, bâche bleue, autocollants en derja.
- **Police** : voitures blanches à bande **bleue** (« الشرطة / POLICE »). **Garde nationale** : bande **verte** (« الحرس الوطني / GARDE NATIONALE »).
- **Civils** : vieilles berlines des années 70-90, louages blancs, camions de livraison.
- **À éviter** : gros pick-up américains à double cabine, SUV de police américains, logos et marques réels, filigranes de sites de vente.

## C. Personnages

| Personnage | Tenue | Détail signature |
|---|---|---|
| Zgaw | Bleu dengri, kofiya noir et blanc | Lunettes noires, moustache |
| Ba5ana | Tenue colorée de Médenine | Main sur la hanche |
| Mehdi « El Flech » | Survêtement, baskets | Téléphone |
| Rym | Tenue moderne simple, queue de cheval | Montre, sac à dos |
| Khalti Mongia | Sefseri, foulard | Couffin |
| 3am Hedi | Jebba, chéchia rouge | Canne, barbe blanche |
| Policiers | Bleu marine (police) ou vert olive (Garde nationale) | Gilet réfléchissant aux barrages |

Les identifiants des personnages dans le code (`ba5ano`, `ba5ana`, `mehdi`, `rym`, `mongia`, `hedi`) ne doivent pas changer, pour ne pas perdre les sauvegardes.

## D. Éclairage dans le jeu actuel

La charte privilégie la fin d'après-midi. Le scénario actuel se joue la nuit et à l'aube (intro à 3 h, puis lever du soleil, mission ratée quand le soleil est haut : `LeverSoleil.cs`). Les deux heures dorées donnent la même lumière chaude et rasante. Les mêmes réglages servent donc aux deux :

- une seule lumière principale avec ombres, ombres douces sur 60 à 80 m, 2 cascades ;
- tonemapping ACES, Bloom léger, étalonnage chaud dans la lumière et froid dans les ombres ;
- brouillard de hauteur léger, vignette discrète, SSAO léger ;
- grain et profondeur de champ seulement dans les cinématiques, pas de flou de mouvement en jeu.

## E. Budgets techniques (Radeon intégrée)

Objectif : 30 images par seconde en 1080p, échelle de rendu 0,85 avec upscaling FSR.

| Élément | Triangles | Textures |
|---|---|---|
| Pick-up du joueur | 30 000 à 60 000 | 2K |
| Autres véhicules | 10 000 à 25 000 + LOD | 1K |
| Personnage principal | 20 000 à 30 000 | 2K |
| Figurants | 5 000 à 15 000 | 1K |
| Bâtiment modulaire | 1 000 à 5 000, 2 ou 3 LOD | 1K partagées |
| Palmier, olivier | 2 000 à 8 000, LOD jusqu'au billboard | 1K |
| Petits objets | 200 à 1 500, modèle réutilisé | 512 à 1K |
| Sol, routes | Terrain ou meshes simples | 4 à 6 matériaux PBR 2K |

Limites globales indicatives : environ 1,5 million de triangles à l'écran, 1 000 à 2 000 appels de dessin, 1,5 Go de textures. À vérifier avec le Profiler sur un build .exe.

## F. Cohérence des styles

Aujourd'hui, le monde est fait de formes simples générées par le code, alors que les personnages Mixamo sont réalistes. La transition se fait **par ensembles complets**, pour ne pas mélanger les styles dans une même vue :

1. d'abord ce qui est toujours à l'écran : pick-up, conducteur, route et bas-côtés ;
2. puis la police et les barrages ;
3. puis la végétation et les bâtiments.

Chaque vrai modèle remplace une forme simple du code, qui reste en secours si le modèle manque (principe « prefab si présent, sinon forme simple »).

## G. Checklist avant chaque nouvel asset

- [ ] Cohérent avec l'identité tunisienne (pas marocain, pas moyen-oriental, pas américain) ?
- [ ] Dans la palette ?
- [ ] Même niveau de réalisme que ce qui l'entoure ?
- [ ] Dans le budget de triangles et de textures ?
- [ ] Textures PBR compatibles URP ?
- [ ] LOD présents, ou objet assez simple ?
- [ ] Licence compatible avec un jeu (Asset Store, CC0, CC-BY crédité dans le générique) ?
- [ ] Aucune marque, aucun logo, aucun élément d'un autre jeu ?
- [ ] Remplace une forme simple précise sans casser les systèmes existants ?

**Sources possibles** : Unity Asset Store (packs URP), Poly Haven et ambientCG (textures et ciels CC0), Mixamo (animations), Sketchfab en vérifiant chaque licence.
