using UnityEngine;
using System.Collections.Generic;

// Les types de routes secondaires qu'on peut enchainer dans une voie
public enum TypeSection { Droite, Zigzag, Montagne, Rampe, Pente, Oued }

// L'aspect d'une route : vieux goudron abime, piste de sable, route de montagne en gravier
public enum StyleRoute { Goudron, Piste, Montagne }

// Contrebande Tunisie - generateur du niveau
// - Depart : grande cour avec plusieurs depots (hangars) l'un a cote de l'autre,
//   des hommes qui boivent le the autour du kanoun, des palettes de bidons.
// - 3 routes au choix, cote a cote, jusqu'a l'arrivee :
//     Route nationale (beaucoup de police), Piste du desert (trous, oued), Route de montagne (virages, pentes)
// - Le trajet est coupe en ETAPES par des BARRAGES DE POLICE (plots, chicane, cabine, policier).
//   Passer a moins de 30 km/h = controle passe. Plus vite = barrage force, la police te poursuit.
// - Arrivee : cour avec plusieurs depots a Sfax.
// - La police garee sur les routes depend du NIVEAU (1, 2, 3) choisi dans le menu.
// Utilisation : script sur un objet vide en 0,0,0 ->
// clic droit sur le titre du composant -> "Generer les routes".
[DefaultExecutionOrder(-1000)]   // regenere (si besoin) le niveau AVANT tous les autres scripts
public class GenerateurRoutes : MonoBehaviour
{
    [System.Serializable]
    public class Voie
    {
        public string nom = "Voie";
        public float x = 0f;
        public float largeur = 7f;
        public Color couleur = new Color(0.25f, 0.25f, 0.27f);
        public int trous = 0;
        public int policeParEtape = 2;      // voitures de police garees par etape (au niveau 3)
        public int pointsParPolice = 100;
        public bool lignesBlanches = true;   // ligne du milieu usee (en pointilles)
        public StyleRoute style = StyleRoute.Goudron;
        public string[] villages = new string[0];   // un village par etape (traverse par la route)
    }

    [Header("Les 3 routes (le joueur choisit la sienne dans le menu)")]
    public List<Voie> voies = new List<Voie>
    {
        new Voie { nom = "Route nationale", x = -70f, largeur = 6.5f, couleur = new Color(0.27f, 0.27f, 0.28f),
                   trous = 8, policeParEtape = 3, pointsParPolice = 100, lignesBlanches = true, style = StyleRoute.Goudron,
                   villages = new[] { "Koutine", "Mareth", "Mahres" } },
        new Voie { nom = "Piste du desert", x = 0f, largeur = 5.5f, couleur = new Color(0.66f, 0.50f, 0.32f),
                   trous = 16, policeParEtape = 1, pointsParPolice = 250, lignesBlanches = false, style = StyleRoute.Piste,
                   villages = new[] { "Douar Ouled Mhamed", "Douar Bir Ali", "Douar El Hencha" } },
        new Voie { nom = "Route de montagne", x = 70f, largeur = 6f, couleur = new Color(0.52f, 0.47f, 0.40f),
                   trous = 8, policeParEtape = 2, pointsParPolice = 150, lignesBlanches = false, style = StyleRoute.Montagne,
                   villages = new[] { "Beni Kheddache", "Matmata", "Mezzouna" } },
    };

    [System.Serializable]
    public class Etape
    {
        public string barrageFin = "Barrage";                       // barrage a la fin de l'etape (pas pour la derniere)
        public List<TypeSection> nationale = new List<TypeSection>();
        public List<TypeSection> piste = new List<TypeSection>();
        public List<TypeSection> montagne = new List<TypeSection>();
    }

    [Header("Le trajet : etapes separees par des barrages de police")]
    public string depotDepart = "Ben Guerdane";
    public string depotArrivee = "Sfax";
    public List<Etape> etapesTrajet = new List<Etape>
    {
        new Etape { barrageFin = "Medenine",
            nationale = new List<TypeSection> { TypeSection.Zigzag },
            piste     = new List<TypeSection> { TypeSection.Oued },
            montagne  = new List<TypeSection> { TypeSection.Rampe, TypeSection.Pente } },
        new Etape { barrageFin = "Gabes",
            nationale = new List<TypeSection> { TypeSection.Rampe, TypeSection.Zigzag, TypeSection.Pente },
            piste     = new List<TypeSection> { TypeSection.Oued, TypeSection.Zigzag, TypeSection.Oued },
            montagne  = new List<TypeSection> { TypeSection.Montagne } },
        new Etape { barrageFin = "",
            nationale = new List<TypeSection> { TypeSection.Zigzag, TypeSection.Montagne },
            piste     = new List<TypeSection> { TypeSection.Montagne, TypeSection.Oued, TypeSection.Zigzag },
            montagne  = new List<TypeSection> { TypeSection.Montagne, TypeSection.Zigzag, TypeSection.Montagne } },
    };

    [Header("Longueur de chaque route secondaire (metres)")]
    public float longueurDroite = 60f;
    public float longueurZigzag = 120f;
    public float longueurMontagne = 150f;
    public float longueurRampe = 50f;
    public float longueurPente = 50f;
    public float longueurOued = 70f;

    [Header("Forme des routes secondaires")]
    public float courbeDroite = 6f;          // les "lignes droites" tournent doucement (pas une autoroute)
    public float amplitudeZigzag = 5f;
    public int nombreZigzags = 3;
    public float hauteurMontagne = 8f;
    public float bossesMontagne = 0.6f;
    public float courbesMontagne = 6f;
    public float hauteurRampe = 5f;
    [HideInInspector] public bool avecDosDAne = false;   // bosses (dos d'ane) dans les villages : supprimees
    public float profondeurOued = 3.5f;
    public float hauteurMuret = 1f;
    public int graine = 42;

    [Header("Police derriere toi : moins de trous = plus de police")]
    public int policeMax = 6;
    public int trousParPoliceEnMoins = 4;
    public int policeMin = 2;
    public float vitessePolice = 20f;          // m/s, vitesse maximum (elle reste toujours un peu moins vite que toi)
    public float distanceSansPolice = 100f;    // pas de police sur les premiers metres

    [Header("Arbres au bord des routes (palmiers et oliviers)")]
    public bool avecArbres = true;
    public float espacementArbres = 9f;      // un arbre tous les 9 m de chaque cote
    public float distanceArbres = 2.5f;      // distance entre le muret et les arbres
    public float largeurAccotement = 10f;    // bande de terre de chaque cote de la route
    [Range(0f, 1f)] public float partPalmiers = 0.55f;
    [Range(0f, 1f)] public float partOliviers = 0.35f;   // le reste : figuiers de Barbarie (hendi)
    public float densiteBuissons = 1f;

    [Header("Le bord de la route (version 3)")]
    public bool avecVillages = false;          // decoche = pas de maisons, cafes, kiosques ni mosquees : juste la route
    public bool avecPanneauxDroles = true;     // les panneaux en derja pour faire rire
    public float espacementPanneaux = 110f;    // un panneau tous les 110 m environ
    public bool avecRaccourcis = true;
    public bool avecRoutesDeFuite = true;
    [Tooltip("Coche = un talus de sable (sater) entre les routes : on ne passe plus d'une route a l'autre par le desert.")]
    public bool avecSaterEntreRoutes = true;      // une piste qui contourne CHAQUE police garee (tu la vois de loin : tu prends la piste)
    [Tooltip("Coche = si le niveau a ete genere avec une ancienne version, il est regenere tout seul au Play.")]
    public bool regenererSiAncien = true;
    public const int VERSION_NIVEAU = 9;   // 8 = Phase 5 : couleurs de la charte, textures, palmiers varies
    [SerializeField, HideInInspector] int versionNiveau;         // des pistes secondaires qui quittent la route et la rejoignent plus loin
    [TextArea(2, 3)]
    public string[] panneauxDroles =           // ligne 1 = derja (gros), ligne 2 = francais (petit)
    {
        "SFAX : BA3ID...\nW EL POLICE : 9RIB|Sfax : loin. La police : tout pres.",
        "RALENTI !\nHAMMA YCHOUF FIK|Ralentis ! Hamma te regarde.",
        "ATTENTION :\n3ANZA 3AL TRIQ, HIYA EL BOSS|Attention : chevre sur la route. C'est elle la patronne.",
        "KEN TETCHED,\nMA TA3REFNICH|Si tu te fais arreter, on ne se connait pas.",
        "EL BIDOUN MOUCH\nLEL BI3 HNA|Les bidons ne se vendent pas ici.",
        "MA TETLEFTCH...\nEL TRIQ WE7DA|Ne te perds pas... il n'y a qu'une route.",
        "PNEU CREVE ?\nSABR W FLOUS|Pneu creve ? Patience et argent.",
        "HNA EL RESEAU\nYO5REJ W YED5OL|Ici le reseau va et vient.",
        "ZID CHWAYA...\nLA, MOUCH HAKKA !|Accelere un peu... non, pas comme ca !",
        "KARHBA BLA BLAKA =\nKARHBA BLA ESM|Voiture sans plaque = voiture sans nom.",
        "LBLAKA ?\nCHNOWA LBLAKA ?|La plaque ? Quelle plaque ?",
        "DERNIER CAFE\nAVANT 200 KM DE SABLE|Dernier cafe avant 200 km de sable.",
    };

    [Header("Contrebandiers concurrents")]
    public bool avecConcurrents = true;
    public float vitesseRivalRouge = 19f;      // m/s sur route droite
    public float vitesseRivalVert = 17f;

    const float Y0 = 0.3f;        // hauteur de la route au depart
    const float SOL = 0f;         // le dessus du sable : la route depasse juste de 30 cm (plus de remblais)
    const float PAS = 2.5f;       // longueur des morceaux de route
    const float EPAISSEUR = 0.5f;
    const float Z_DEBUT = 10f;
    const float Z_ARRIERE = -40f;
    const float HAUT_MAX = 10f;
    const float BAS_MIN = 0f;     // la route ne descend jamais sous le sable
    const float CREUX_OUED = 0.22f; // le gue de l'oued est juste un peu plus bas que la route

    Material matSol, matDepart, matArrivee, matPolice, matRadar, matTerre, matMuret, matBlanc;
    Material matOued, matEau, matNoir, matBache;
    Material matMurHangar, matTole, matPorte, matEnseigne, matBois, matFutBleu, matFutRouge;
    Material matChaux, matEncadrement, matEnseigneBoutique;   // Phase 5 : murs chaules, encadrements, enseignes
    Material matRapiecage, matLigne, matSable, matOrniere, matGalet, matGravier, matColline, matPierreRouge, matSoubassement;
    Material matFenetreAllumee, matAuvent, matEnseigneVerte, matBleuTunisie, matEssence, matVertPorte, matNeonVert, matPeau;
    Material matLaine, matChameau, matRouille, matBleuPanneau, matRocher, matFleurRose;
    Material[] matBasCote, matMursMaison, matHabits;
    Material matTronc, matTroncFonce, matPalme, matPalmeClaire, matDattes, matDattesMures, matOlivier, matOlivierClair;

    class Trace
    {
        public List<Vector3> points = new List<Vector3>();
        public List<float> facteurs = new List<float>();
        public List<TypeSection> types = new List<TypeSection>();
        public List<int> debuts = new List<int>();
        public List<TypeSection> typesDebut = new List<TypeSection>();
        public List<int> milieuxOued = new List<int>();
        public List<bool> depot = new List<bool>();     // point a l'interieur d'une cour (pas de route a construire)
        public List<bool> barrage = new List<bool>();   // point dans la zone d'un barrage (pas de police garee, pas de trou)
        public List<int> etape = new List<int>();       // numero de l'etape de ce point
        public int etapeCourante;
        public float z;
        public float h;
    }

    // ------------------------------------------------------------------ Generation

    [ContextMenu("Generer les routes")]
    public void Generer()
    {
        Effacer();
        Random.InitState(graine);
        CreerMateriaux();
        PreparerFormes();
        occupe.Clear();
        policeGaree.Clear();
        pointsPistes.Clear();
        versionNiveau = VERSION_NIVEAU;

        Transform racine = new GameObject("Routes").transform;
        racine.SetParent(transform, false);

        if (voies.Count == 0 || etapesTrajet.Count == 0) return;

        // 1. Tracer les 3 routes etape par etape
        List<Trace> traces = new List<Trace>();
        foreach (Voie v in voies)
        {
            Trace t = new Trace { z = Z_DEBUT, h = 0f };
            Point(t, new Vector3(v.x, Y0, Z_DEBUT), 1f, TypeSection.Droite, false);
            traces.Add(t);
        }

        List<float> zBarrages = new List<float>();
        zBarragesNiveau = zBarrages;
        List<string> nomsBarrages = new List<string>();
        Vector2 courFinale = Vector2.zero;
        for (int ei = 0; ei < etapesTrajet.Count; ei++)
        {
            Etape e = etapesTrajet[ei];
            for (int i = 0; i < traces.Count; i++)
            {
                Trace t = traces[i];
                Voie v = voies[i];
                t.etapeCourante = ei + 1;
                List<TypeSection> routes = (i == 0 ? e.nationale : i == 1 ? e.piste : e.montagne) ?? new List<TypeSection>();
                AjouterSection(t, v, TypeSection.Droite, -1f);
                foreach (TypeSection type in routes) AjouterSection(t, v, type, -1f);
                if (Mathf.Abs(t.h) > 0.05f)   // revenir a plat avant le barrage
                    AjouterSection(t, v, t.h > 0f ? TypeSection.Pente : TypeSection.Rampe, Mathf.Abs(t.h));
                AjouterSection(t, v, TypeSection.Droite, -1f);
            }

            // Les routes arrivent au barrage (ou a l'arrivee) au meme endroit
            float z0 = 0f;
            foreach (Trace t in traces) z0 = Mathf.Max(z0, t.z);
            for (int i = 0; i < traces.Count; i++)
            {
                Trace t = traces[i];
                while (t.z < z0 - 0.01f)
                {
                    t.z = Mathf.Min(z0, t.z + PAS);
                    Point(t, new Vector3(voies[i].x, Y0, t.z), 1f, TypeSection.Droite, false);
                }
            }

            bool derniere = ei == etapesTrajet.Count - 1;
            float z1 = z0 + (derniere ? 50f : 40f);
            for (int i = 0; i < traces.Count; i++)
            {
                Trace t = traces[i];
                while (t.z < z1 - 0.01f)
                {
                    t.z = Mathf.Min(z1, t.z + PAS);
                    // Zone du barrage : route droite construite / Arrivee : cour en beton
                    Point(t, new Vector3(voies[i].x, Y0, t.z), derniere ? 0.6f : 1f, TypeSection.Droite, derniere, !derniere);
                }
                t.h = 0f;
            }
            if (derniere) courFinale = new Vector2(z0, z1);
            else
            {
                zBarrages.Add(z0 + 20f);
                nomsBarrages.Add(string.IsNullOrEmpty(e.barrageFin) ? "Barrage " + (ei + 1) : e.barrageFin);
            }
        }
        float zFin = courFinale.y;

        // 2. Largeur du niveau
        float xmin = float.MaxValue, xmax = float.MinValue;
        foreach (Voie v in voies)
        {
            xmin = Mathf.Min(xmin, v.x - v.largeur / 2f - 8f);
            xmax = Mathf.Max(xmax, v.x + v.largeur / 2f + 8f);
        }
        float cx = (xmin + xmax) / 2f;
        float lx = xmax - xmin;

        // 3. Sol du desert, cour de depart et cour d'arrivee (plusieurs depots chacune)
        Bloc(racine, "Sol desert", new Vector3(cx, SOL - 0.5f, zFin / 2f), new Vector3(lx + 300f, 1f, zFin + 300f), matSol);
        CreerCour(racine, 0, depotDepart, xmin, xmax, Z_ARRIERE, Z_DEBUT, true);
        CreerCour(racine, 1, depotArrivee, xmin, xmax, courFinale.x, courFinale.y, false);

        // 4. Construire les routes (avec la police garee)
        List<CheminRoute> chemins = new List<CheminRoute>();
        for (int i = 0; i < voies.Count; i++)
            chemins.Add(ConstruireVoie(racine, voies[i], traces[i]));

        // 5. Barrages de police sur chaque route
        for (int i = 0; i < voies.Count; i++)
            for (int b = 0; b < zBarrages.Count; b++)
                CreerBarrage(chemins[i].transform, chemins[i], voies[i], zBarrages[b], b + 1, nomsBarrages[b]);

        // 6. La vie au bord des routes : villages, cafes, kiosques d'essence, moutons, dunes...
        List<Vector2> cours = new List<Vector2> { new Vector2(Z_ARRIERE, Z_DEBUT), courFinale };
        if (avecVillages)
            for (int i = 0; i < voies.Count; i++)
                for (int e = 1; e <= etapesTrajet.Count; e++)
                    CreerVillage(racine, voies[i], chemins[i], traces[i], e, chemins);
        // Version 3 : des raccourcis (pistes secondaires), des panneaux droles et le portique d'arrivee
        try
        {
            if (avecRoutesDeFuite)
                foreach (Vector4 pg in policeGaree)
                    PassageForet(racine, chemins, (int)pg.z, pg.x, -(int)pg.y, cours);
            // (les petites pistes a cote de la route sont enlevees : on fuit la police par la FORET)
            if (avecPanneauxDroles)
                for (int i = 0; i < voies.Count; i++)
                    PanneauxDroles(racine, voies[i], chemins[i], i, cours, chemins);
            for (int i = 0; i < voies.Count; i++) PortiqueArrivee(racine, voies[i], chemins[i], courFinale.x);
        }
        catch (System.Exception ex) { Debug.LogException(ex); }
        try { if (avecSaterEntreRoutes) Sater(racine, chemins, Z_DEBUT + 18f, courFinale.x - 12f); }
        catch (System.Exception ex) { Debug.LogException(ex); }
        for (int i = 0; i < voies.Count; i++)
            DecorBordDeRoute(racine, voies[i], chemins[i], traces[i], chemins, cours);
        DecorDesert(racine, chemins, xmin, xmax, zFin, cours);

        // 7. Arbres au bord des routes (pas dans les cours, pas dans les villages)
        AjouterArbres(racine, chemins, zFin, cours);

        // 7b. L'ARRIVEE A SFAX : remparts de la medina, maisons blanches, palmiers, cafe, port au lever du soleil
        try { ArriveeSfax(racine, xmin, xmax, courFinale.x, courFinale.y); }
        catch (System.Exception ex) { Debug.LogException(ex); }

        // 8. Placer la voiture du joueur au depart (route du milieu)
        PreparerJoueur(new Vector3(voies[voies.Count / 2].x, Y0 + 1f, Z_DEBUT - 20f));

#if UNITY_EDITOR
        if (!Application.isPlaying)
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(gameObject.scene);
#endif
    }

    // Le niveau a ete genere avec une ancienne version du code (pas de panneaux, pas de routes de fuite) :
    // on le regenere tout seul au debut du Play. (Pour aller plus vite : "Generer les routes" + Ctrl+S, une fois.)
    void Awake()
    {
        if (!Application.isPlaying || !regenererSiAncien || versionNiveau >= VERSION_NIVEAU) return;
        Transform ancien = transform.Find("Routes");
        if (ancien == null) return;
        Debug.Log("[Routes] Niveau d'une ancienne version : je le regenere (panneaux droles, routes de fuite...). "
                + "Pour que ce soit instantane : GenerateurRoutes > 3 points > Generer les routes, puis Ctrl+S.");
        ancien.name = "Routes (ancienne version)";
        ancien.gameObject.SetActive(false);
        Destroy(ancien.gameObject);
        try { Generer(); } catch (System.Exception e) { Debug.LogException(e); }
    }

    [ContextMenu("Effacer les routes")]
    public void Effacer()
    {
        Transform r = transform.Find("Routes");
        if (r == null) return;
        if (Application.isPlaying) Destroy(r.gameObject);
        else DestroyImmediate(r.gameObject);
    }

    int NombrePolice(int trous)
    {
        int moins = trousParPoliceEnMoins > 0 ? trous / trousParPoliceEnMoins : 0;
        return Mathf.Max(policeMin, policeMax - moins);
    }

    // ------------------------------------------------------------------ Trace d'une voie

    static void Point(Trace t, Vector3 p, float facteur, TypeSection type, bool dansDepot, bool dansBarrage = false)
    {
        t.points.Add(p);
        t.facteurs.Add(facteur);
        t.types.Add(type);
        t.depot.Add(dansDepot);
        t.barrage.Add(dansBarrage);
        t.etape.Add(t.etapeCourante);
    }

    float LongueurSection(TypeSection type)
    {
        switch (type)
        {
            case TypeSection.Zigzag: return longueurZigzag;
            case TypeSection.Montagne: return longueurMontagne;
            case TypeSection.Rampe: return longueurRampe;
            case TypeSection.Pente: return longueurPente;
            case TypeSection.Oued: return longueurOued;
            default: return longueurDroite;
        }
    }

    float FacteurVitesse(TypeSection type)
    {
        switch (type)
        {
            case TypeSection.Zigzag: return 0.75f;
            case TypeSection.Montagne: return 0.7f;
            case TypeSection.Rampe: return 0.85f;
            case TypeSection.Pente: return 0.9f;
            case TypeSection.Oued: return 0.65f;
            default: return 1f;
        }
    }

    static float Lisse(float t) { return t * t * (3f - 2f * t); }

    // forceHauteur >= 0 : section de retour (rampe ou pente d'exactement cette hauteur)
    void AjouterSection(Trace tr, Voie v, TypeSection type, float forceHauteur)
    {
        float L = LongueurSection(type);
        float delta = 0f;
        float D = 0f;

        if (forceHauteur >= 0f)
        {
            L = Mathf.Max(30f, forceHauteur * 10f);
            delta = type == TypeSection.Rampe ? forceHauteur : -forceHauteur;
        }
        else if (type == TypeSection.Rampe) delta = Mathf.Max(0f, Mathf.Min(hauteurRampe, HAUT_MAX - tr.h));
        else if (type == TypeSection.Pente) delta = -Mathf.Max(0f, Mathf.Min(hauteurRampe, tr.h - BAS_MIN));
        else if (type == TypeSection.Oued) D = Mathf.Min(profondeurOued, CREUX_OUED + Mathf.Max(0f, tr.h - BAS_MIN));
        float sensCourbe = Random.value < 0.5f ? -1f : 1f;

        tr.debuts.Add(tr.points.Count - 1);
        tr.typesDebut.Add(type);

        int n = Mathf.Max(2, Mathf.CeilToInt(L / PAS));
        for (int k = 1; k <= n; k++)
        {
            float t = (float)k / n;
            float lat = 0f, dy = 0f;
            switch (type)
            {
                case TypeSection.Droite:   // virage doux, comme une vraie route de campagne
                    if (L > 30f) lat = sensCourbe * courbeDroite * Mathf.Sin(Mathf.PI * t) * Mathf.Sin(Mathf.PI * t);
                    break;
                case TypeSection.Zigzag:
                    lat = amplitudeZigzag * Mathf.Sin(2f * Mathf.PI * nombreZigzags * t) * Mathf.Sin(Mathf.PI * t);
                    break;
                case TypeSection.Montagne:
                    lat = courbesMontagne * Mathf.Sin(2f * Mathf.PI * t) * Mathf.Sin(Mathf.PI * t);
                    dy = hauteurMontagne * (1f - Mathf.Cos(2f * Mathf.PI * t)) / 2f
                       + bossesMontagne * Mathf.Sin(4f * Mathf.PI * t) * Mathf.Sin(Mathf.PI * t);
                    break;
                case TypeSection.Rampe:
                case TypeSection.Pente:
                    dy = delta * Lisse(t);
                    break;
                case TypeSection.Oued:
                    dy = -D * (1f - Mathf.Cos(2f * Mathf.PI * t)) / 2f;
                    break;
            }

            Point(tr, new Vector3(v.x + lat, Y0 + tr.h + dy, tr.z + L * t), FacteurVitesse(type), type, false);
            if (type == TypeSection.Oued && k == n / 2) tr.milieuxOued.Add(tr.points.Count - 1);
        }

        tr.z += L;
        tr.h += delta;
    }

    // ------------------------------------------------------------------ Construction d'une voie

    CheminRoute ConstruireVoie(Transform racine, Voie v, Trace tr)
    {
        Transform route = new GameObject(v.nom).transform;
        route.SetParent(racine, false);

        CheminRoute chemin = route.gameObject.AddComponent<CheminRoute>();
        chemin.largeur = v.largeur;
        chemin.points = new List<Vector3>(tr.points);
        chemin.facteurs = new List<float>(tr.facteurs);
        chemin.Calculer();

        int N = tr.points.Count;
        Material matVoie = MatVoie(v);

        // Points libres : pas dans une cour ni un barrage, pas juste apres (40 m) ni juste avant (15 m)
        int apresZone = Mathf.RoundToInt(distanceSansPolice * 0.4f / PAS);
        List<int> libres = new List<int>();
        int depuisZone = 0;
        for (int i = 0; i < N - 1; i++)
        {
            if (tr.depot[i] || tr.barrage[i] || i == 0) { depuisZone = 0; continue; }
            depuisZone++;
            bool avantZone = false;
            for (int k = 1; k <= 6 && i + k < N; k++) if (tr.depot[i + k] || tr.barrage[i + k]) avantZone = true;
            if (depuisZone > apresZone && !avantZone) libres.Add(i);
        }

        // Police garee : v.policeParEtape voitures par etape, chacune avec un niveau minimum
        List<int> polices = new List<int>();
        List<int> niveaux = new List<int>();
        int nbEtapes = etapesTrajet.Count;
        for (int e = 1; e <= nbEtapes; e++)
        {
            List<int> ici = libres.FindAll(i => tr.etape[i] == e);
            int c = v.policeParEtape;
            for (int k = 0; k < c && ici.Count > 0; k++)
            {
                polices.Add(ici[Mathf.Clamp(Mathf.RoundToInt((k + 0.5f) / c * ici.Count), 0, ici.Count - 1)]);
                niveaux.Add(c == 1 ? 2 : c == 2 ? (k == 0 ? 1 : 3) : 1 + k % 3);
            }
        }

        // Trous (pas trop pres de la police, pas dans un depot)
        HashSet<int> trous = new HashSet<int>();
        int essais = 0;
        while (trous.Count < v.trous && essais < 2000 && libres.Count > 0)
        {
            essais++;
            int i = libres[Random.Range(0, libres.Count)];
            if (PresDe(i, polices, 6)) continue;
            trous.Add(i);
        }

        // Chaussee, remblai, murets
        for (int i = 0; i < N - 1; i++)
        {
            if (tr.depot[i + 1]) continue;   // dans la cour du depot : pas de route
            Vector3 a = tr.points[i];
            Vector3 b = tr.points[i + 1];
            Vector3 dir = b - a;
            float len = dir.magnitude;
            if (len < 0.01f) continue;

            Quaternion rot = Quaternion.LookRotation(dir);
            Quaternion lacet = Quaternion.Euler(0f, rot.eulerAngles.y, 0f);
            Vector3 milieu = (a + b) / 2f;
            Vector3 avant = rot * Vector3.forward;
            bool oued = tr.types[i + 1] == TypeSection.Oued;
            Material m = oued ? matOued : matVoie;
            Vector3 centre = milieu + rot * Vector3.down * (EPAISSEUR / 2f);
            string nomBloc = v.style == StyleRoute.Goudron && !oued ? "Asphalte " : "Piste ";

            if (trous.Contains(i))
            {
                float trou = 1.1f;
                float morceau = (len - trou) / 2f;
                float dec = morceau / 2f + trou / 2f;
                Bloc(route, nomBloc + i + "a", centre - avant * dec, new Vector3(v.largeur, EPAISSEUR, morceau), m, rot);
                Bloc(route, nomBloc + i + "b", centre + avant * dec, new Vector3(v.largeur, EPAISSEUR, morceau), m, rot);
                // Bord du nid-de-poule plus sombre
                Deco(route, PrimitiveType.Cube, "Bord trou", milieu + rot * Vector3.up * 0.005f,
                     new Vector3(v.largeur * 0.55f, 0.01f, trou + 0.5f), v.style == StyleRoute.Goudron ? matRapiecage : matOrniere, rot);   // (Phase 5) pas de goudron noir sur une piste
            }
            else
            {
                Bloc(route, nomBloc + i, centre, new Vector3(v.largeur, EPAISSEUR, len + 0.3f), m, rot);
            }

            // Ligne du milieu usee : des pointilles, avec des morceaux effaces
            if (v.lignesBlanches && !oued && i % 3 == 0 && Random.value < 0.7f)
                Deco(route, PrimitiveType.Cube, "Ligne usee", milieu + rot * Vector3.up * 0.01f,
                     new Vector3(0.13f, 0.02f, len * 0.5f), matLigne, rot);

            // L'usure : rapiecages, sable qui recouvre le goudron, ornieres de la piste, gravier
            if (!oued) DecorChaussee(route, v, milieu, rot, len);

            // Ce qu'il y a sous la route et a cote
            float hauteur = Mathf.Min(a.y, b.y) - SOL;   // hauteur du dessus de la route au-dessus du sable
            if (hauteur < 0.6f)
            {
                // Bas-cotes en pente douce : la route sort du sable, on peut rouler a cote
                float larg = 1.8f;
                float ang = Mathf.Atan2(hauteur, larg) * Mathf.Rad2Deg;
                Material mb = oued ? matOued : matBasCote[(int)v.style];
                for (int cote = -1; cote <= 1; cote += 2)
                {
                    Vector3 p = milieu + rot * new Vector3(cote * (v.largeur / 2f + larg / 2f - 0.05f), -hauteur / 2f - 0.08f, 0f);
                    Bloc(route, "Bas-cote " + i, p, new Vector3(Mathf.Sqrt(larg * larg + hauteur * hauteur) + 0.1f, 0.16f, len + 0.3f),
                         mb, rot * Quaternion.Euler(0f, 0f, -cote * ang));
                }
            }
            else
            {
                // Route en hauteur : une colline de terre en gradins (pas un mur d'autoroute)
                float hR = hauteur - 0.06f;
                for (int g = 0; g < 3; g++)
                {
                    float hg = hR * (1f - g * 0.33f);
                    float lg = v.largeur + 2f * (largeurAccotement * 0.6f + g * 7f);
                    Bloc(route, "Colline " + i, new Vector3(milieu.x, SOL + hg / 2f, milieu.z),
                         new Vector3(lg, hg, len + 0.6f), g == 0 ? matTerre : matColline, lacet);
                }
                // Au bord du ravin : des pierres peintes en rouge et blanc, comme en Tunisie
                if (hauteur > 1.5f)
                    for (int cote = -1; cote <= 1; cote += 2)
                    {
                        Vector3 p = milieu + rot * new Vector3(cote * (v.largeur / 2f + 0.35f), 0.25f, 0f);
                        Bloc(route, "Pierres bord " + i, p, new Vector3(0.5f, 0.5f, len + 0.3f),
                             (i / 2) % 2 == 0 ? matBlanc : matPierreRouge, rot);
                    }
            }
        }

        // Eau au fond des oueds
        foreach (int i in tr.milieuxOued)
        {
            if (i + 1 >= N) continue;
            Quaternion rot = Quaternion.LookRotation(tr.points[i + 1] - tr.points[i]);
            GameObject eau = Bloc(route, "Eau", tr.points[i] + Vector3.up * 0.03f,
                                  new Vector3(v.largeur - 0.3f, 0.04f, 7f), matEau, rot);
            eau.GetComponent<Collider>().enabled = false;

            // Le lit de l'oued traverse le desert : sable clair, galets, lauriers-roses
            Vector3 c0 = tr.points[i];
            Quaternion lacetO = Quaternion.Euler(0f, rot.eulerAngles.y, 0f);
            Deco(route, PrimitiveType.Cube, "Lit de l'oued", new Vector3(c0.x, SOL + 0.012f, c0.z),
                 new Vector3(70f, 0.02f, 14f), matOued, lacetO);
            for (int k = 0; k < 18; k++)
            {
                float lat = Random.Range(v.largeur / 2f + 2f, 34f) * (Random.value < 0.5f ? -1f : 1f);
                float lon = Random.Range(-8f, 8f);
                Vector3 p = new Vector3(c0.x, SOL, c0.z) + lacetO * new Vector3(lat, 0f, lon);
                if (Mathf.Abs(lon) > 5f) LaurierRose(route, p);
                else Deco(route, PrimitiveType.Sphere, "Galet", p + Vector3.up * 0.05f,
                          new Vector3(Random.Range(0.3f, 0.8f), 0.2f, Random.Range(0.3f, 0.7f)), matGalet, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            }
            Occuper(new Vector3(c0.x, 0f, c0.z), 9f);
        }

        // Police garee au bord de la route (une fois a droite, une fois a gauche)
        float bord = Mathf.Max(0f, v.largeur / 2f - 1.2f);
        for (int k = 0; k < polices.Count; k++)
            policeGaree.Add(new Vector4(chemin.distances[polices[k]], k % 2 == 0 ? 1f : -1f, voies.IndexOf(v), 0f));
        for (int k = 0; k < polices.Count; k++)
            CreerVoiturePolice(route, chemin, chemin.distances[polices[k]], k % 2 == 0 ? bord : -bord, v.pointsParPolice,
                               niveaux[k], false);

        return chemin;
    }

    bool PresDe(int i, List<int> liste, int ecart)
    {
        foreach (int j in liste) if (Mathf.Abs(i - j) <= ecart) return true;
        return false;
    }

    // ------------------------------------------------------------------ Plateformes, panneaux

    // Une cour (depart ou arrivee) : beton, plusieurs depots l'un a cote de l'autre,
    // palettes de bidons, hommes qui boivent le the, lampadaires
    void CreerCour(Transform racine, int index, string nom, float xmin, float xmax, float z0, float z1, bool depart)
    {
        Transform cour = new GameObject((depart ? "Cour de depart - " : "Cour d'arrivee - ") + nom).transform;
        cour.SetParent(racine, false);

        float cx = (xmin + xmax) / 2f;
        float zc = (z0 + z1) / 2f;
        Bloc(cour, "Beton", new Vector3(cx, (Y0 + SOL) / 2f, zc), new Vector3(xmax - xmin, Y0 - SOL, z1 - z0), matDepart);

        // Murets : fond ferme, cote des routes ouvert
        float hm = hauteurMuret;
        float yM = Y0 + hm / 2f;
        Bloc(cour, "Muret G", new Vector3(xmin + 0.2f, yM, zc), new Vector3(0.4f, hm, z1 - z0), matMuret);
        Bloc(cour, "Muret D", new Vector3(xmax - 0.2f, yM, zc), new Vector3(0.4f, hm, z1 - z0), matMuret);
        BordCour(cour, xmin, xmax, z0 + 0.2f, depart, yM, hm);
        BordCour(cour, xmin, xmax, z1 - 0.2f, !depart, yM, hm);

        // Rangee de depots (hangars) le long du fond, portes tournees vers la cour
        float profondeur = 12f, largeur = 11f;
        // A Sfax : plus de rangee de depots (voir ArriveeSfax : remparts, medina, cafe, port, UN petit garage)
        int n = depart ? Mathf.Max(1, Mathf.FloorToInt((xmax - xmin - 4f) / 15f)) : 0;
        float pas = (xmax - xmin) / n;
        float zHangar = depart ? z0 + 1.5f + profondeur / 2f : z1 - 1.5f - profondeur / 2f;
        float sens = depart ? 1f : -1f;   // la porte regarde vers +z (depart) ou -z (arrivee)
        Color[] murs = { new Color(0.88f, 0.85f, 0.78f), new Color(0.82f, 0.80f, 0.72f), new Color(0.90f, 0.88f, 0.84f) };
        Color[] portes = { new Color(0.28f, 0.36f, 0.42f), new Color(0.45f, 0.20f, 0.16f), new Color(0.22f, 0.38f, 0.26f) };
        for (int k = 0; k < n; k++)
        {
            float hx = xmin + pas * (k + 0.5f);
            Hangar(cour, new Vector3(hx, Y0, zHangar), depart ? 0f : 180f, largeur, profondeur,
                   "DEPOT " + nom.ToUpper() + " " + (k + 1), Mat(murs[k % murs.Length]), Mat(portes[k % portes.Length]));
            // Palettes de bidons devant chaque porte
            for (int c = -1; c <= 1; c += 2)
                Palette(cour, new Vector3(hx + c * 3.2f, Y0, zHangar + sens * (profondeur / 2f + 2.5f)));
            // Lampadaire entre deux depots
            Vector3 pl = new Vector3(hx + pas / 2f, Y0, zHangar + sens * (profondeur / 2f + 1f));
            if (k < n - 1)
            {
                Deco(cour, PrimitiveType.Cylinder, "Poteau", pl + Vector3.up * 3f, new Vector3(0.15f, 3f, 0.15f), matMuret, Quaternion.identity);
                Deco(cour, PrimitiveType.Cube, "Lampe", pl + new Vector3(0f, 6f, sens * 0.5f), new Vector3(0.35f, 0.15f, 1.1f), matNoir, Quaternion.identity);
            }
        }

        // Des hommes qui boivent le the autour du kanoun : un groupe pres de chaque route au depart
        if (depart)
        {
            foreach (Voie v in voies)
                GroupeThe(cour, new Vector3(v.x + 9f, Y0, Z_DEBUT - 26f));
        }

        // Zone de la cour (invisible) : arrivee = livraison
        GameObject zone = Bloc(cour, "Zone", new Vector3(cx, Y0 + 2f, zc), new Vector3(xmax - xmin, 4f, z1 - z0), matDepart);
        zone.GetComponent<Renderer>().enabled = false;
        zone.GetComponent<BoxCollider>().isTrigger = true;
        zone.layer = 2;
        ZoneDepot zd = zone.AddComponent<ZoneDepot>();
        zd.index = index;
        zd.nom = nom;
        zd.zEntree = z0;
        zd.zSortie = z1;
        zd.depart = new Vector3(voies[voies.Count / 2].x, Y0 + 1f, Z_DEBUT - 20f);
        zd.chargement = zd.depart;
    }

    // ------------------------------------------------------------------ ARRIVEE A SFAX
    // Tu entres sur une grande place pavee devant les remparts de la medina (Bab Diwan).
    // A gauche : des maisons blanches aux portes bleues. Au milieu : des palmiers.
    // A droite : le cafe, puis le port et la mer avec le soleil qui se leve.
    // Le client t'attend devant UN petit garage discret pres des remparts.
    public static Vector3 GarageSfax;   // lu par la cinematique de fin (le client qui paie)

    void ArriveeSfax(Transform racine, float xmin, float xmax, float z0, float z1)
    {
        Transform t = new GameObject("Arrivee Sfax (medina, cafe, port)").transform;
        t.SetParent(racine, false);
        float cx = (xmin + xmax) / 2f;
        Material pierre = Mat(new Color(0.80f, 0.68f, 0.48f));
        Material pierreOmbre = Mat(new Color(0.66f, 0.54f, 0.37f));
        Material chaux = Mat(new Color(0.95f, 0.94f, 0.90f));
        Material chaux2 = Mat(new Color(0.90f, 0.88f, 0.82f));
        Material pave = Mat(new Color(0.72f, 0.66f, 0.56f));
        Material noirPorte = Mat(new Color(0.05f, 0.04f, 0.04f));
        Material vertMinaret = Mat(new Color(0.15f, 0.45f, 0.30f));
        Material soleil = Mat(new Color(1f, 0.62f, 0.25f));
        if (soleil.HasProperty("_EmissionColor"))
        {
            soleil.EnableKeyword("_EMISSION");
            soleil.SetColor("_EmissionColor", new Color(3.5f, 1.6f, 0.45f));
        }

        // la place pavee (par-dessus le beton)
        Deco(t, PrimitiveType.Cube, "Place pavee", new Vector3(cx, Y0 + 0.015f, (z0 + z1) / 2f), new Vector3(xmax - xmin - 1f, 0.02f, z1 - z0 - 1f), pave, Quaternion.identity);
        for (float x = xmin + 6f; x < xmax - 4f; x += 6f)
            Deco(t, PrimitiveType.Cube, "Joint", new Vector3(x, Y0 + 0.03f, (z0 + z1) / 2f), new Vector3(0.12f, 0.01f, z1 - z0 - 2f), pierreOmbre, Quaternion.identity);

        // LES REMPARTS (au fond de la place)
        float zr = z1 + 2.5f, hR = 8f;
        float xa = xmin - 25f, xb = xmax - 6f;
        Bloc(t, "Rempart", new Vector3((xa + xb) / 2f, hR / 2f, zr), new Vector3(xb - xa, hR, 3f), pierre);
        Deco(t, PrimitiveType.Cube, "Rempart bas", new Vector3((xa + xb) / 2f, 0.6f, zr - 1.55f), new Vector3(xb - xa, 1.2f, 0.25f), pierreOmbre, Quaternion.identity);
        for (float x = xa + 1f; x < xb; x += 2.4f)
            Deco(t, PrimitiveType.Cube, "Creneau", new Vector3(x, hR + 0.6f, zr - 1.2f), new Vector3(1.2f, 1.2f, 0.6f), pierre, Quaternion.identity);
        for (float x = xa + 8f; x < xb - 4f; x += 28f)
        {
            if (Mathf.Abs(x - cx) < 14f) continue;
            Tour(t, new Vector3(x, 0f, zr), 5f, hR + 3f, pierre, pierreOmbre);
        }
        // BAB DIWAN : la grande porte de la medina
        for (int c = -1; c <= 1; c += 2) Tour(t, new Vector3(cx + c * 7.5f, 0f, zr), 6.5f, hR + 5f, pierre, pierreOmbre);
        Deco(t, PrimitiveType.Cube, "Porte (passage)", new Vector3(cx, 2.8f, zr - 1.45f), new Vector3(6f, 5.6f, 0.2f), noirPorte, Quaternion.identity);
        Deco(t, PrimitiveType.Cylinder, "Arc de la porte", new Vector3(cx, 5.6f, zr - 1.4f), new Vector3(6f, 0.1f, 6f), noirPorte, Quaternion.Euler(90f, 0f, 0f));
        Deco(t, PrimitiveType.Cube, "Encadrement", new Vector3(cx, 4.6f, zr - 1.6f), new Vector3(8.4f, 9.2f, 0.12f), pierreOmbre, Quaternion.identity);
        Deco(t, PrimitiveType.Cube, "Plaque", new Vector3(cx, hR + 2.2f, zr - 1.75f), new Vector3(9f, 1.6f, 0.12f), matBleuTunisie, Quaternion.identity);
        TexteL(t, "BAB DIWAN  -  SFAX", new Vector3(cx, hR + 2.45f, zr - 1.85f), 0f, 0.075f);
        TexteL(t, "La medina de Sfax", new Vector3(cx, hR + 1.75f, zr - 1.85f), 0f, 0.035f);
        Drapeau(t, new Vector3(cx, hR + 5f, zr));

        // la medina derriere les remparts : maisons blanches, coupoles, minaret
        for (int k = 0; k < 26; k++)
        {
            float x = Mathf.Lerp(xa + 6f, xb - 4f, Random.value);
            float z = zr + 6f + Random.Range(0f, 35f);
            float h = Random.Range(7f, 13f);
            Vector3 tt = new Vector3(Random.Range(6f, 12f), h, Random.Range(6f, 10f));
            Deco(t, PrimitiveType.Cube, "Maison medina", new Vector3(x, h / 2f, z), tt, Random.value < 0.6f ? chaux : chaux2, Quaternion.identity);
            if (Random.value < 0.3f)
                Deco(t, PrimitiveType.Sphere, "Coupole", new Vector3(x, h, z), new Vector3(4f, 3.2f, 4f), chaux, Quaternion.identity);
        }
        Vector3 pm = new Vector3(cx - 22f, 0f, zr + 16f);
        Deco(t, PrimitiveType.Cube, "Minaret", pm + Vector3.up * 11f, new Vector3(3.4f, 22f, 3.4f), pierre, Quaternion.identity);
        Deco(t, PrimitiveType.Cube, "Minaret haut", pm + Vector3.up * 23.5f, new Vector3(2.2f, 3f, 2.2f), pierre, Quaternion.identity);
        Deco(t, PrimitiveType.Cube, "Bande verte", pm + Vector3.up * 21.6f, new Vector3(3.6f, 0.5f, 3.6f), vertMinaret, Quaternion.identity);
        Deco(t, PrimitiveType.Sphere, "Boule minaret", pm + Vector3.up * 25.6f, Vector3.one * 1.4f, vertMinaret, Quaternion.identity);

        // A GAUCHE : des maisons blanches aux portes et fenetres bleues
        for (float z = z0 + 6f; z < z1 - 6f; z += 11f)
        {
            float h = Random.Range(5f, 7.5f);
            Transform m = new GameObject("Maison blanche").transform;
            m.SetParent(t, false);
            m.SetPositionAndRotation(new Vector3(xmin - 5f, Y0, z), Quaternion.Euler(0f, 90f, 0f));
            BlocL(m, "Murs", new Vector3(0f, h / 2f, 0f), new Vector3(9.5f, h, 8f), chaux, Vector3.zero, true);
            BlocL(m, "Acrotere", new Vector3(0f, h + 0.3f, 3.9f), new Vector3(9.7f, 0.6f, 0.25f), chaux, Vector3.zero, false);
            BlocL(m, "Porte bleue", new Vector3(Random.Range(-2f, 2f), 1.2f, 4.05f), new Vector3(1.4f, 2.4f, 0.1f), matBleuTunisie, Vector3.zero, false);
            for (int c = -1; c <= 1; c += 2)
            {
                BlocL(m, "Fenetre bleue", new Vector3(c * 3.2f, h * 0.62f, 4.05f), new Vector3(1.1f, 1.3f, 0.1f), matBleuTunisie, Vector3.zero, false);
                BlocL(m, "Moucharabieh", new Vector3(c * 3.2f, h * 0.62f, 4.12f), new Vector3(1.2f, 0.1f, 0.12f), chaux2, Vector3.zero, false);
            }
            if (Random.value < 0.5f)
                BlocL(m, "Bougainvillier", new Vector3(Random.Range(-3.5f, 3.5f), h * 0.8f, 4.2f), new Vector3(2.4f, 1.8f, 0.5f), matFleurRose, Vector3.zero, false, PrimitiveType.Sphere);
        }

        // AU MILIEU : deux rangees de palmiers (entre les routes, pour ne pas gener l'arrivee)
        for (float z = z0 + 8f; z < z1 - 4f; z += 10f)
            for (int c = -1; c <= 1; c += 2)
            {
                Palmier(t, new Vector3(cx + c * 35f, Y0, z));
                Deco(t, PrimitiveType.Cylinder, "Bac palmier", new Vector3(cx + c * 35f, Y0 + 0.25f, z), new Vector3(2.2f, 0.25f, 2.2f), chaux, Quaternion.identity);
            }

        // LE PETIT GARAGE DISCRET (le seul "depot" de Sfax) : le client t'y attend
        Vector3 pg = new Vector3(cx - 22f, Y0, z1 - 6f);
        Hangar(t, pg, 180f, 9f, 8f, "GARAGE 3AM SALAH", chaux2, matBleuTunisie);
        GarageSfax = pg + new Vector3(0f, 0f, -7f);
        Palette(t, pg + new Vector3(4f, 0f, -6f));

        // A DROITE : le cafe avec sa terrasse
        Vector3 pc = new Vector3(xmax - 14f, Y0, (z0 + z1) / 2f + 4f);
        Transform cafe = new GameObject("Cafe El Medina").transform;
        cafe.SetParent(t, false);
        cafe.SetPositionAndRotation(pc, Quaternion.Euler(0f, -90f, 0f));
        BlocL(cafe, "Murs", new Vector3(0f, 2.6f, 0f), new Vector3(12f, 5.2f, 7f), chaux, Vector3.zero, true);
        BlocL(cafe, "Auvent", new Vector3(0f, 3.4f, 4.6f), new Vector3(12f, 0.12f, 2.6f), matAuvent, new Vector3(-12f, 0f, 0f), false);
        BlocL(cafe, "Enseigne", new Vector3(0f, 4.6f, 3.6f), new Vector3(8f, 0.9f, 0.12f), matBleuTunisie, Vector3.zero, false);
        TexteL(cafe, "CAFE EL MEDINA", new Vector3(0f, 4.6f, 3.68f), 180f, 0.065f);
        BlocL(cafe, "Porte", new Vector3(0f, 1.2f, 3.55f), new Vector3(2f, 2.4f, 0.1f), matBleuTunisie, Vector3.zero, false);
        for (int k = 0; k < 4; k++)
        {
            Vector3 pt = new Vector3(-4.5f + k * 3f, 0f, 7.5f);
            BlocL(cafe, "Table", pt + Vector3.up * 0.75f, new Vector3(0.9f, 0.04f, 0.9f), chaux2, Vector3.zero, false, PrimitiveType.Cylinder);
            BlocL(cafe, "Pied table", pt + Vector3.up * 0.37f, new Vector3(0.08f, 0.37f, 0.08f), matNoir, Vector3.zero, false, PrimitiveType.Cylinder);
            for (int c = -1; c <= 1; c += 2)
                BlocL(cafe, "Chaise", pt + new Vector3(c * 0.8f, 0.45f, 0f), new Vector3(0.45f, 0.06f, 0.45f), matBois, Vector3.zero, false);
        }
        GroupeThe(t, pc + new Vector3(-9f, 0f, 2f));

        // LE PORT : quai, mer, barques de pecheurs, grues, et le soleil qui se leve sur la mer
        float xq = xmax + 1f;
        Deco(t, PrimitiveType.Cube, "Quai", new Vector3(xq + 6f, Y0 * 0.5f + 0.05f, z1 + 60f), new Vector3(12f, Y0 + 0.1f, (z1 + 200f) - (z0 - 10f)), pierreOmbre, Quaternion.identity);
        Deco(t, PrimitiveType.Cube, "Mer", new Vector3(xq + 12f + 400f, SOL + 0.06f, z1 + 150f), new Vector3(800f, 0.02f, 900f), matEau, Quaternion.identity);
        for (int k = 0; k < 7; k++)
        {
            Vector3 pb = new Vector3(xq + 18f + Random.Range(0f, 40f), SOL + 0.3f, z0 + Random.Range(0f, 90f));
            Quaternion rb = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            Material coque = k % 2 == 0 ? matBleuTunisie : chaux;
            Deco(t, PrimitiveType.Cube, "Barque", pb, new Vector3(1.8f, 0.6f, 5.5f), coque, rb);
            Deco(t, PrimitiveType.Cube, "Bord barque", pb + Vector3.up * 0.32f, new Vector3(1.9f, 0.08f, 5.6f), matFutRouge, rb);
            if (k % 3 == 0) Deco(t, PrimitiveType.Cylinder, "Mat", pb + Vector3.up * 2.5f, new Vector3(0.1f, 2.2f, 0.1f), matBois, rb);
        }
        Material jaune = Mat(new Color(0.95f, 0.70f, 0.12f));
        for (int k = 0; k < 2; k++)
        {
            Vector3 pgr = new Vector3(xq + 8f, 0f, z1 + 40f + k * 30f);
            Deco(t, PrimitiveType.Cube, "Grue", pgr + Vector3.up * 9f, new Vector3(1f, 18f, 1f), jaune, Quaternion.identity);
            Deco(t, PrimitiveType.Cube, "Fleche grue", pgr + new Vector3(7f, 17.5f, 0f), new Vector3(16f, 0.8f, 0.8f), jaune, Quaternion.identity);
        }
        Deco(t, PrimitiveType.Sphere, "Soleil levant", new Vector3(xq + 520f, 22f, z1 + 160f), Vector3.one * 55f, soleil, Quaternion.identity);
        TexteL(t, "PORT DE SFAX", new Vector3(xq + 2f, Y0 + 2.6f, z0 + 4f), 90f, 0.05f);
        Deco(t, PrimitiveType.Cube, "Poteau port", new Vector3(xq + 2f, Y0 + 1.2f, z0 + 4f), new Vector3(0.15f, 2.4f, 0.15f), matNoir, Quaternion.identity);
    }

    void Tour(Transform t, Vector3 sol, float c, float h, Material m, Material ombre)
    {
        Bloc(t, "Tour", sol + Vector3.up * h / 2f, new Vector3(c, h, c), m);
        for (int k = -1; k <= 1; k++)
            for (int s2 = -1; s2 <= 1; s2 += 2)
            {
                Deco(t, PrimitiveType.Cube, "Creneau tour", sol + new Vector3(k * c * 0.38f, h + 0.55f, s2 * c * 0.45f), new Vector3(c * 0.22f, 1.1f, c * 0.12f), m, Quaternion.identity);
                Deco(t, PrimitiveType.Cube, "Creneau tour", sol + new Vector3(s2 * c * 0.45f, h + 0.55f, k * c * 0.38f), new Vector3(c * 0.12f, 1.1f, c * 0.22f), m, Quaternion.identity);
            }
        Deco(t, PrimitiveType.Cube, "Meurtriere", sol + new Vector3(0f, h * 0.65f, -c / 2f - 0.02f), new Vector3(0.3f, 1.4f, 0.05f), ombre, Quaternion.identity);
    }

    void Drapeau(Transform t, Vector3 pied)
    {
        Deco(t, PrimitiveType.Cylinder, "Mat drapeau", pied + Vector3.up * 2.5f, new Vector3(0.12f, 2.5f, 0.12f), matBlanc, Quaternion.identity);
        Deco(t, PrimitiveType.Cube, "Drapeau", pied + new Vector3(1.1f, 4.3f, 0f), new Vector3(2.2f, 1.4f, 0.04f), matFutRouge, Quaternion.identity);
        Deco(t, PrimitiveType.Sphere, "Cercle drapeau", pied + new Vector3(1.1f, 4.3f, -0.03f), new Vector3(0.75f, 0.75f, 0.02f), matBlanc, Quaternion.identity);
    }

    void GroupeThe(Transform parent, Vector3 p)
    {
        GameObject the = new GameObject("Pause the");
        the.transform.SetParent(parent, false);
        the.transform.position = p;
        the.transform.rotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
        the.AddComponent<AmbianceThe>();
    }

    // Bord d'une cour : ferme, ou ouvert la ou arrivent les routes
    void BordCour(Transform cour, float xmin, float xmax, float z, bool ferme, float yM, float hm)
    {
        if (ferme)
        {
            Bloc(cour, "Muret bord", new Vector3((xmin + xmax) / 2f, yM, z), new Vector3(xmax - xmin, hm, 0.4f), matMuret);
            return;
        }
        List<Voie> triees = new List<Voie>(voies);
        triees.Sort((p, q) => p.x.CompareTo(q.x));
        float x = xmin;
        foreach (Voie v in triees)
        {
            float g = v.x - v.largeur / 2f;
            if (g - x > 0.1f)
                Bloc(cour, "Muret bord", new Vector3((x + g) / 2f, yM, z), new Vector3(g - x, hm, 0.4f), matMuret);
            x = v.x + v.largeur / 2f;
        }
        if (xmax - x > 0.1f)
            Bloc(cour, "Muret bord", new Vector3((x + xmax) / 2f, yM, z), new Vector3(xmax - x, hm, 0.4f), matMuret);
    }

    // Hangar (depot) : murs blanchis, toit en tole a deux pentes, grande porte et enseigne.
    // Construit en coordonnees locales : la porte est sur la face +z, puis on tourne le tout.
    void Hangar(Transform parent, Vector3 sol, float angleY, float larg, float prof, string enseigne, Material mur, Material porte)
    {
        Transform h = new GameObject("Hangar " + enseigne).transform;
        h.SetParent(parent, false);
        h.SetPositionAndRotation(sol, Quaternion.Euler(0f, angleY, 0f));
        float haut = 5.5f;

        BlocL(h, "Murs", new Vector3(0f, haut / 2f, 0f), new Vector3(larg, haut, prof), mur, Vector3.zero, true);
        BlocL(h, "Soubassement", new Vector3(0f, 0.4f, 0f), new Vector3(larg + 0.1f, 0.8f, prof + 0.1f), matTerre, Vector3.zero, false);
        for (int c = -1; c <= 1; c += 2)
        {
            BlocL(h, "Toit", new Vector3(c * larg / 4f, haut + 0.8f, 0f), new Vector3(larg / 2f + 0.9f, 0.18f, prof + 0.8f),
                  matTole, new Vector3(0f, 0f, -c * 17f), false);
            BlocL(h, "Pignon", new Vector3(0f, haut + 0.55f, c * prof / 2f), new Vector3(larg * 0.72f, 1.1f, 0.2f), mur, Vector3.zero, false);
        }
        BlocL(h, "Faitage", new Vector3(0f, haut + 1.62f, 0f), new Vector3(0.4f, 0.2f, prof + 0.8f), matTole, Vector3.zero, false);

        // Grande porte coulissante et enseigne sur la face avant (+z)
        float zf = prof / 2f + 0.06f;
        float lp = Mathf.Min(6.5f, larg - 3f);
        BlocL(h, "Porte", new Vector3(0f, 2.2f, zf), new Vector3(lp, 4.4f, 0.12f), porte, Vector3.zero, false);
        for (int k = -3; k <= 3; k++)
            BlocL(h, "Rainure", new Vector3(k * lp / 7f, 2.2f, zf + 0.07f), new Vector3(0.06f, 4.3f, 0.02f), matNoir, Vector3.zero, false);
        BlocL(h, "Enseigne", new Vector3(0f, 4.95f, zf + 0.05f), new Vector3(larg * 0.85f, 0.9f, 0.15f), matEnseigne, Vector3.zero, false);
        TexteL(h, enseigne, new Vector3(0f, 4.95f, zf + 0.14f), 180f, 0.07f);
        for (int c = -1; c <= 1; c += 2)
            BlocL(h, "Fenetre", new Vector3(c * (larg / 2f + 0.01f), 3.4f, 0f), new Vector3(0.1f, 0.9f, 1.6f), matNoir, Vector3.zero, false);

        // Futs le long du mur
        for (int k = 0; k < 3; k++)
            BlocL(h, "Fut", new Vector3(larg / 2f - 0.8f - k * 0.75f, 0.45f, zf + 0.6f), new Vector3(0.6f, 0.45f, 0.6f),
                  k % 2 == 0 ? matFutBleu : matFutRouge, Vector3.zero, false, PrimitiveType.Cylinder);
    }

    // Barrage de police sur une route : 2 voitures en chicane, plots, cabine, policier, panneau STOP 30
    void CreerBarrage(Transform parent, CheminRoute chemin, Voie v, float z, int index, string nom)
    {
        Transform b = new GameObject("Barrage " + index + " - " + nom).transform;
        b.SetParent(parent, false);

        float s = chemin.Projeter(new Vector3(v.x, Y0, z), out _, out _);
        float bord = Mathf.Max(0f, v.largeur / 2f - 1.2f);
        float xr = v.x;   // la zone du barrage est en ligne droite

        List<PoliceChasseur> policiers = new List<PoliceChasseur>
        {
            CreerVoiturePolice(b, chemin, s - 3f, -(bord + 0.3f), 300, 1, true),
            CreerVoiturePolice(b, chemin, s + 6f, bord + 0.3f, 300, 1, true),
        };

        // Plots qui forment la chicane
        Material plot = Mat(new Color(1f, 0.45f, 0.05f));
        for (int k = 0; k < 6; k++)
        {
            float t = k / 5f;
            Vector3 p = new Vector3(xr + Mathf.Lerp(v.largeur / 2f - 0.5f, 1.1f, t), Y0 + 0.35f, z - 16f + t * 8f);
            GameObject cone = Bloc(b, "Plot", p, new Vector3(0.35f, 0.7f, 0.35f), plot);
            Deco(b, PrimitiveType.Cube, "Bande", p + Vector3.up * 0.1f, new Vector3(0.37f, 0.08f, 0.37f), matBlanc, Quaternion.identity);
            cone.AddComponent<Rigidbody>().mass = 3f;
        }

        // Cabine de police et policier, sur le bas-cote droit
        Vector3 cab = new Vector3(xr + v.largeur / 2f + 4f, SOL, z - 2f);
        Bloc(b, "Cabine", cab + Vector3.up * 1.2f, new Vector3(2.2f, 2.4f, 2.2f), matBlanc);
        Deco(b, PrimitiveType.Cube, "Bande cabine", cab + Vector3.up * 1.5f, new Vector3(2.24f, 0.3f, 2.24f), matPolice, Quaternion.identity);
        Deco(b, PrimitiveType.Cube, "Toit cabine", cab + Vector3.up * 2.5f, new Vector3(2.6f, 0.15f, 2.6f), matPolice, Quaternion.identity);
        Deco(b, PrimitiveType.Cube, "Vitre", cab + new Vector3(-1.11f, 1.7f, 0f), new Vector3(0.05f, 0.7f, 1.4f), matNoir, Quaternion.identity);
        Policier(b, cab + new Vector3(-1.8f, 0f, -2f));

        // Panneau avant le barrage
        Vector3 pan = new Vector3(xr + v.largeur / 2f + 1f, Y0, z - 30f);
        Deco(b, PrimitiveType.Cylinder, "Poteau", pan + Vector3.up * 1.2f, new Vector3(0.1f, 1.2f, 0.1f), matMuret, Quaternion.identity);
        Deco(b, PrimitiveType.Cube, "Panneau", pan + Vector3.up * 2.6f, new Vector3(1.8f, 1.1f, 0.08f), matRadar, Quaternion.identity);
        TexteL(b, "BARRAGE\nSTOP 30", pan + new Vector3(0f, 2.6f, -0.06f) - b.position, 0f, 0.05f);

        // Talus de sable de chaque cote (comme le "sater" de la frontiere) : on ne contourne pas le barrage par le desert
        int iv = voies.IndexOf(v);
        for (int cote = -1; cote <= 1; cote += 2)
        {
            bool voisine = false;
            foreach (Voie autre in voies) if (autre != v && Mathf.Sign(autre.x - v.x) == cote) voisine = true;
            float longueurTalus = voisine ? 30f : 70f;
            float x0 = xr + cote * (v.largeur / 2f + 2.2f + longueurTalus / 2f);
            GameObject talus = Bloc(b, "Talus de sable", new Vector3(x0, SOL + 1.1f, z + 10f), new Vector3(longueurTalus, 2.2f, 3.5f), matSable);
            talus.GetComponent<Renderer>().enabled = false;   // collision gardee, forme arrondie visible a la place
            for (float d0 = -longueurTalus / 2f; d0 < longueurTalus / 2f - 0.1f; d0 += 14f)
            {
                float lg = Mathf.Min(14f, longueurTalus / 2f - d0);
                TalusVisible(b, new Vector3(x0 + d0 + lg / 2f, SOL, z + 10f), Quaternion.Euler(0f, 90f, 0f), lg + 4f, Mathf.RoundToInt(d0));
            }
            for (float d = 0f; d < longueurTalus; d += 9f)   // fils barbeles
                Deco(b, PrimitiveType.Cylinder, "Piquet", new Vector3(x0 - cote * longueurTalus / 2f + cote * d, SOL + 3f, z + 10f),
                     new Vector3(0.08f, 0.6f, 0.08f), matNoir, Quaternion.identity);
        }
        Occuper(new Vector3(xr, 0f, z), 32f);

        // Detection : on passe le controle a moins de 30 km/h, sinon barrage force
        GameObject zone = Bloc(b, "Controle", new Vector3(xr, Y0 + 2f, z), new Vector3(v.largeur + 4f, 4f, 2f), matPolice);
        zone.GetComponent<Renderer>().enabled = false;
        zone.GetComponent<BoxCollider>().isTrigger = true;
        zone.layer = 2;
        ZoneBarrage zb = zone.AddComponent<ZoneBarrage>();
        zb.index = index;
        zb.voie = iv;
        zb.nom = nom;
        zb.z = z;
        zb.policiers = policiers;
    }

    void Policier(Transform parent, Vector3 sol)
    {
        Material uniforme = Mat(new Color(0.12f, 0.16f, 0.30f));
        Material peau = Mat(new Color(0.70f, 0.50f, 0.36f));
        for (int c = -1; c <= 1; c += 2)
            Deco(parent, PrimitiveType.Cube, "Jambe", sol + new Vector3(c * 0.1f, 0.45f, 0f), new Vector3(0.15f, 0.9f, 0.16f), uniforme, Quaternion.identity);
        Deco(parent, PrimitiveType.Cube, "Corps", sol + new Vector3(0f, 1.25f, 0f), new Vector3(0.44f, 0.65f, 0.25f), uniforme, Quaternion.identity);
        Deco(parent, PrimitiveType.Cube, "Gilet", sol + new Vector3(0f, 1.3f, 0f), new Vector3(0.46f, 0.3f, 0.27f), Mat(new Color(0.9f, 0.85f, 0.1f)), Quaternion.identity);
        for (int c = -1; c <= 1; c += 2)
            Deco(parent, PrimitiveType.Cube, "Bras", sol + new Vector3(c * 0.28f, 1.2f, 0f), new Vector3(0.11f, 0.6f, 0.11f), uniforme, Quaternion.identity);
        Deco(parent, PrimitiveType.Sphere, "Tete", sol + new Vector3(0f, 1.72f, 0f), new Vector3(0.22f, 0.26f, 0.22f), peau, Quaternion.identity);
        Deco(parent, PrimitiveType.Cylinder, "Casquette", sol + new Vector3(0f, 1.86f, 0f), new Vector3(0.26f, 0.04f, 0.26f), uniforme, Quaternion.identity);
    }

    // Bloc en coordonnees locales (pour les objets tournes comme les hangars)
    GameObject BlocL(Transform parent, string nom, Vector3 pos, Vector3 taille, Material mat, Vector3 rotation, bool solide,
                     PrimitiveType type = PrimitiveType.Cube)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = nom;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localRotation = Quaternion.Euler(rotation);
        go.transform.localScale = taille;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        if (!solide)
        {
            Collider col = go.GetComponent<Collider>();
            col.enabled = false;
            if (Application.isPlaying) Destroy(col); else DestroyImmediate(col);
            go.layer = 2;
        }
        return go;
    }

    // Texte 3D en coordonnees locales (angleY = 180 : lisible depuis l'avant +z)
    void TexteL(Transform parent, string texte, Vector3 pos, float angleY, float taille)
    {
        GameObject t = new GameObject("Texte " + texte);
        t.transform.SetParent(parent, false);
        t.transform.localPosition = pos;
        t.transform.localRotation = Quaternion.Euler(0f, angleY, 0f);
        TextMesh tm = t.AddComponent<TextMesh>();
        tm.text = texte;
        tm.fontSize = 80;
        tm.characterSize = taille;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.color = Color.white;
        Font f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (f != null)
        {
            tm.font = f;
            t.GetComponent<MeshRenderer>().sharedMaterial = f.material;
        }
    }

    // Palette en bois avec des jerricans empiles
    void Palette(Transform parent, Vector3 sol)
    {
        Transform p = new GameObject("Palette").transform;
        p.SetParent(parent, false);
        p.position = sol;
        Deco(p, PrimitiveType.Cube, "Bois", sol + Vector3.up * 0.08f, new Vector3(1.2f, 0.15f, 1.0f), matBois, Quaternion.identity);
        int etages = Random.Range(1, 3);
        for (int e = 0; e < etages; e++)
            for (int i = 0; i < 6; i++)
                for (int j = 0; j < 3; j++)
                {
                    Vector3 b = sol + new Vector3(-0.5f + i * 0.2f, 0.16f + e * 0.45f, -0.33f + j * 0.33f);
                    Material m = (i + j + e) % 4 == 0 ? matFutRouge : matFutBleu;
                    Deco(p, PrimitiveType.Cube, "Bidon", b + Vector3.up * 0.2f, new Vector3(0.17f, 0.4f, 0.31f), m, Quaternion.identity);
                    Deco(p, PrimitiveType.Cube, "Poignee", b + new Vector3(0f, 0.43f, -0.03f), new Vector3(0.04f, 0.04f, 0.16f), m, Quaternion.identity);
                }
    }

    void Texte(Transform parent, string texte, Vector3 positionMonde, Quaternion rotation, float taille, Vector3? local = null)
    {
        GameObject t = new GameObject("Texte " + texte);
        t.transform.SetParent(parent, false);
        if (local.HasValue) t.transform.localPosition = local.Value;
        else t.transform.SetPositionAndRotation(positionMonde, rotation);

        TextMesh tm = t.AddComponent<TextMesh>();
        tm.text = texte;
        tm.fontSize = 80;
        tm.characterSize = taille;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.color = Color.white;
        Font f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (f != null)
        {
            tm.font = f;
            t.GetComponent<MeshRenderer>().sharedMaterial = f.material;
        }
    }

    // ------------------------------------------------------------------ La vie au bord des routes

    // Endroits deja pris (x, rayon, z) : maisons, kiosques, barrages... pour ne rien poser dessus
    readonly List<Vector3> occupe = new List<Vector3>();
    // la police garee : x = position le long de la route, y = cote (+1 droite / -1 gauche), z = numero de la route
    readonly List<Vector4> policeGaree = new List<Vector4>();
    readonly List<Vector3> pointsPistes = new List<Vector3>();
    List<float> zBarragesNiveau = new List<float>();   // les pistes (le sater ne les coupe pas)

    bool Libre(Vector3 p, float r)
    {
        foreach (Vector3 o in occupe)
        {
            float dx = p.x - o.x, dz = p.z - o.z;
            if (dx * dx + dz * dz < (r + o.y) * (r + o.y)) return false;
        }
        return true;
    }

    void Occuper(Vector3 p, float r) { occupe.Add(new Vector3(p.x, r, p.z)); }

    // Usure de la chaussee : rapiecages et sable sur le goudron, ornieres sur la piste, gravier en montagne
    void DecorChaussee(Transform route, Voie v, Vector3 milieu, Quaternion rot, float len)
    {
        Vector3 haut = rot * Vector3.up * 0.012f;
        switch (v.style)
        {
            case StyleRoute.Goudron:
                if (Random.value < 0.2f)
                    Deco(route, PrimitiveType.Cube, "Rapiecage", milieu + haut + rot * Vector3.right * Random.Range(-v.largeur / 3f, v.largeur / 3f),
                         new Vector3(Random.Range(0.8f, 2.4f), 0.02f, Random.Range(1f, 3f)), matRapiecage, rot);
                if (Random.value < 0.35f)
                {
                    float cote = Random.value < 0.5f ? -1f : 1f;
                    float l = Random.Range(0.6f, 1.8f);
                    Deco(route, PrimitiveType.Cube, "Sable sur la route", milieu + haut + rot * Vector3.right * cote * (v.largeur / 2f - l / 2f),
                         new Vector3(l, 0.02f, len * Random.Range(0.8f, 2f)), matSable, rot);
                }
                break;
            case StyleRoute.Piste:
                for (int c = -1; c <= 1; c += 2)   // deux ornieres laissees par les pick-up
                    Deco(route, PrimitiveType.Cube, "Orniere", milieu + haut + rot * Vector3.right * c * 0.95f,
                         new Vector3(0.45f, 0.02f, len + 0.2f), matOrniere, rot);
                if (Random.value < 0.15f)
                    Deco(route, PrimitiveType.Sphere, "Caillou", milieu + rot * new Vector3(Random.Range(-v.largeur / 2.5f, v.largeur / 2.5f), 0.04f, 0f),
                         new Vector3(0.3f, 0.12f, 0.25f), matGalet, rot);
                break;
            case StyleRoute.Montagne:
                if (Random.value < 0.3f)
                    Deco(route, PrimitiveType.Cube, "Gravier", milieu + haut + rot * Vector3.right * Random.Range(-v.largeur / 3f, v.largeur / 3f),
                         new Vector3(Random.Range(1f, 2.5f), 0.02f, Random.Range(1f, 2.5f)), matGravier, rot);
                break;
        }
    }

    // ------------------------------------------------------------------ Version 3 : raccourcis et panneaux droles

    // Un RACCOURCI : une piste de sable qui quitte la route, fait un detour dans le desert et la rejoint plus loin.
    // Le joueur choisit : la route (sure) ou la piste (bosses, mais pas de police garee).
    void Raccourci(Transform racine, Voie v, CheminRoute c, Trace tr, int etape, int indexVoie, List<CheminRoute> chemins)
    {
        float centre = MilieuPlat(c, tr, etape, out float longueur);
        if (centre < 0f || longueur < 70f) return;
        float demi = Mathf.Min(70f, longueur / 2f - 4f);
        // cote : vers l'exterieur pour les routes du bord, alterne pour celle du milieu
        int cote = indexVoie == 0 ? -1 : (indexVoie == voies.Count - 1 ? 1 : (etape % 2 == 0 ? 1 : -1));
        float ecart = 17f, larg = 4.2f;
        Transform t = new GameObject("Raccourci " + v.nom + " " + etape).transform;
        t.SetParent(racine, false);
        Vector3 avant = Vector3.zero;
        bool premier = true;
        for (float d = -demi; d <= demi + 0.01f; d += PAS * 1.2f)
        {
            float k = (d + demi) / (2f * demi);
            float lat = cote * ecart * Mathf.Pow(Mathf.Sin(k * Mathf.PI), 0.6f);
            Vector3 p = ACote(c, centre + d, lat, out _, out _);
            p.y = Y0;
            if (!premier)
            {
                Vector3 dir = p - avant;
                if (dir.sqrMagnitude > 0.01f)
                {
                    Quaternion rot = Quaternion.LookRotation(dir);
                    Vector3 m = (p + avant) / 2f + Vector3.down * (EPAISSEUR / 2f);
                    Bloc(t, "Piste raccourci", m, new Vector3(larg, EPAISSEUR, dir.magnitude + 0.4f), matSable, rot);
                    // bas-cotes en pente douce (on monte et on descend facilement)
                    for (int o = -1; o <= 1; o += 2)
                        Bloc(t, "Bord piste", (p + avant) / 2f + rot * new Vector3(o * (larg / 2f + 0.85f), -0.2f, 0f),
                             new Vector3(1.9f, 0.16f, dir.magnitude + 0.4f), matSable, rot * Quaternion.Euler(0f, 0f, -o * 9f));
                }
            }
            if (Mathf.Abs(lat) > 3f) { Occuper(new Vector3(p.x, 0f, p.z), 4f); pointsPistes.Add(p); }
            avant = p;
            premier = false;
        }
        // le panneau a l'entree du raccourci
        Vector3 tan, droite;
        Vector3 pp = ACote(c, centre - demi - 6f, cote * (v.largeur / 2f + 2.5f), out tan, out droite);
        Panneau(t, pp, tan, "RACCOURCI ? 7OT ROU7EK...|Raccourci ? A tes risques...", new Color(0.85f, 0.45f, 0.05f));
    }

    // LE SATER : un long talus de sable entre les routes (et sur les bords).
    // Chaque route est un couloir : pour eviter la police, on prend LES PISTES de sa route, pas la route d'a cote.
    void Sater(Transform racine, List<CheminRoute> chemins, float z0, float z1)
    {
        if (chemins.Count == 0 || z1 <= z0) return;
        Transform t = new GameObject("Sater entre les routes").transform;
        t.SetParent(racine, false);
        List<int> ordre = new List<int>();
        for (int i = 0; i < chemins.Count; i++) ordre.Add(i);
        ordre.Sort((a, b) => voies[a].x.CompareTo(voies[b].x));
        // les lignes du sater : entre 2 routes voisines, et 45 m a l'exterieur des routes du bord
        List<System.Func<float, float>> lignes = new List<System.Func<float, float>>();
        int premiere = ordre[0], derniere = ordre[ordre.Count - 1];
        lignes.Add(z => XA(chemins[premiere], z) - 45f);
        lignes.Add(z => XA(chemins[derniere], z) + 45f);
        for (int k = 0; k + 1 < ordre.Count; k++)
        {
            int a = ordre[k], b = ordre[k + 1];
            lignes.Add(z => (XA(chemins[a], z) + XA(chemins[b], z)) / 2f);
        }
        Material sable = matSable;   // Phase 5 : meme sable texture que le desert
        const float PAS_SATER = 14f;
        int n = 0;
        foreach (System.Func<float, float> ligne in lignes)
        {
            for (float z = z0; z < z1; z += PAS_SATER)
            {
                float za = z, zb = Mathf.Min(z1, z + PAS_SATER);
                Vector3 a = new Vector3(ligne(za), SOL, za), b = new Vector3(ligne(zb), SOL, zb);
                Vector3 m = (a + b) / 2f;
                bool surPiste = false;
                foreach (Vector3 pp in pointsPistes) if ((new Vector2(pp.x - m.x, pp.z - m.z)).sqrMagnitude < 81f) { surPiste = true; break; }
                if (surPiste) continue;
                Vector3 dir = b - a;
                Quaternion rot = Quaternion.LookRotation(dir);
                // Le bloc garde la collision (on ne passe pas d'une route a l'autre) mais il est invisible ;
                // on voit a la place un talus de sable arrondi, a la crete irreguliere.
                GameObject bloc = Bloc(t, "Sater", m + Vector3.up * 1.1f, new Vector3(4.5f, 2.2f, dir.magnitude + 1f), sable, rot);
                bloc.GetComponent<Renderer>().enabled = false;
                TalusVisible(t, m, rot, dir.magnitude + 4f, n);
                if (n++ % 2 == 0)
                    Deco(t, PrimitiveType.Cylinder, "Piquet", m + Vector3.up * 3f, new Vector3(0.08f, 0.6f, 0.08f), matNoir, Quaternion.identity);
            }
        }
    }

    // x de la route a la hauteur z
    static float XA(CheminRoute c, float z)
    {
        List<Vector3> p = c.points;
        if (p.Count == 0) return 0f;
        if (z <= p[0].z) return p[0].x;
        for (int i = 0; i + 1 < p.Count; i++)
            if (p[i + 1].z >= z && p[i].z <= z)
            {
                float k = Mathf.Approximately(p[i + 1].z, p[i].z) ? 0f : (z - p[i].z) / (p[i + 1].z - p[i].z);
                return Mathf.Lerp(p[i].x, p[i + 1].x, k);
            }
        return p[p.Count - 1].x;
    }

    // PASSAGE PAR LA FORET : tu vois la police garee de loin ? Un chemin de sable quitte ta route AVANT elle,
    // traverse une petite foret (palmiers, oliviers) et ressort sur la ROUTE D'A COTE. Tu continues par la.
    void PassageForet(Transform racine, List<CheminRoute> chemins, int i, float sPolice, int cote, List<Vector2> cours)
    {
        // la route voisine (vers le cote libre)
        List<int> ordre = new List<int>();
        for (int k = 0; k < chemins.Count; k++) ordre.Add(k);
        ordre.Sort((a, b) => voies[a].x.CompareTo(voies[b].x));
        int pos = ordre.IndexOf(i);
        int j = -1;
        if (cote > 0 && pos + 1 < ordre.Count) j = ordre[pos + 1];
        else if (cote < 0 && pos - 1 >= 0) j = ordre[pos - 1];
        else if (pos + 1 < ordre.Count) j = ordre[pos + 1];
        else if (pos - 1 >= 0) j = ordre[pos - 1];
        if (j < 0) return;
        CheminRoute ci = chemins[i], cj = chemins[j];
        float s0 = sPolice - 125f;
        if (s0 < 40f) return;
        ci.Evaluer(s0, out Vector3 depart, out _);
        float z0 = depart.z;
        // on cherche une sortie a plat sur l'autre route, pas trop pres d'un barrage
        float z1 = -1f;
        foreach (float essai in new[] { 95f, 125f, 155f })
        {
            float zz = z0 + essai;
            float sj = cj.Projeter(new Vector3(XA(cj, zz), 0f, zz), out _, out _);
            cj.Evaluer(sj, out Vector3 arrivee, out _);
            if (Mathf.Abs(arrivee.y - Y0) < 0.4f) { z1 = zz; break; }
        }
        if (z1 < 0f) return;
        foreach (float zb in zBarragesNiveau) if (zb > z0 - 45f && zb < z1 + 45f) return;
        if (DansDepot(z0, cours, 30f) || DansDepot(z1, cours, 30f)) return;
        // le depart doit etre a plat aussi
        if (Mathf.Abs(depart.y - Y0) > 0.4f) return;

        Transform t = new GameObject("Passage foret " + voies[i].nom + " -> " + voies[j].nom).transform;
        t.SetParent(racine, false);
        float larg = 5f;
        Vector3 prec = Vector3.zero;
        bool premier = true;
        List<Vector3> pts = new List<Vector3>();
        for (float z = z0; z <= z1 + 0.01f; z += PAS * 1.2f)
        {
            float k = Mathf.SmoothStep(0f, 1f, (z - z0) / (z1 - z0));
            Vector3 p = new Vector3(Mathf.Lerp(XA(ci, z), XA(cj, z), k), Y0, z);
            pts.Add(p);
            if (!premier)
            {
                Vector3 dir = p - prec;
                if (dir.sqrMagnitude > 0.01f)
                {
                    Quaternion rot = Quaternion.LookRotation(dir);
                    Bloc(t, "Chemin de foret", (p + prec) / 2f + Vector3.down * (EPAISSEUR / 2f), new Vector3(larg, EPAISSEUR, dir.magnitude + 0.6f), matSable, rot);
                    for (int o = -1; o <= 1; o += 2)
                        Bloc(t, "Bord chemin", (p + prec) / 2f + rot * new Vector3(o * (larg / 2f + 0.85f), -0.2f, 0f),
                             new Vector3(1.9f, 0.16f, dir.magnitude + 0.4f), matSable, rot * Quaternion.Euler(0f, 0f, -o * 9f));
                }
            }
            Occuper(new Vector3(p.x, 0f, p.z), 4.5f);
            pointsPistes.Add(p);
            prec = p;
            premier = false;
        }
        // LA FORET : des palmiers et des oliviers serres des deux cotes du chemin
        for (int n = 2; n < pts.Count - 2; n += 2)
        {
            Vector3 a = pts[n], b = pts[Mathf.Min(pts.Count - 1, n + 1)];
            Vector3 dr = Vector3.Cross(Vector3.up, (b - a).normalized);
            for (int o = -1; o <= 1; o += 2)
                for (int rang = 0; rang < 2; rang++)
                {
                    Vector3 arbre = a + dr * o * (larg / 2f + 3f + rang * 4.5f + Random.Range(0f, 1.5f)) + (b - a).normalized * Random.Range(-1.5f, 1.5f);
                    arbre.y = SOL;
                    bool loin = true;
                    foreach (CheminRoute c in chemins) { c.Projeter(arbre, out _, out float dd); if (dd < c.largeur / 2f + 2.5f) { loin = false; break; } }
                    if (!loin) continue;
                    float r = Random.value;
                    if (r < 0.45f) Palmier(t, arbre);
                    else if (r < 0.85f) Olivier(t, arbre);
                    else Buisson(t, arbre);
                    Occuper(arbre, 1.5f);
                }
        }
        // les panneaux : avant l'entree (sur ta route) et a la sortie (sur l'autre route)
        Vector3 tan;
        Vector3 pp = ACote(ci, s0 - 30f, cote * (voies[i].largeur / 2f + 2.5f), out tan, out _);
        string fleche = voies[j].x > voies[i].x ? "-->" : "<--";
        Panneau(t, pp, tan, "POLICE 9DAMEK !\n" + fleche + " OD5OL LEL GHABA|Police devant ! Passe par la foret vers : " + voies[j].nom,
                new Color(0.75f, 0.10f, 0.08f));
        float sj1 = cj.Projeter(new Vector3(XA(cj, z1), 0f, z1), out _, out _);
        Vector3 ps = ACote(cj, sj1 + 18f, (voies[i].x > voies[j].x ? 1 : -1) * (voies[j].largeur / 2f + 2.5f), out Vector3 tan2, out _);
        Panneau(t, ps, tan2, "SALKT !\nMAR7BA FI " + voies[j].nom.ToUpper() + "|Tu t'en es sorti ! Continue sur cette route", new Color(0.05f, 0.42f, 0.22f));
    }

    // ROUTE DE FUITE (ancienne version, plus utilisee) : la police est garee au bord de la route. Tu la vois de loin ?
    // Une piste de sable part AVANT elle, passe loin dans le desert (elle ne te voit pas) et revient APRES.
    void RouteDeFuite(Transform racine, Voie v, CheminRoute c, float sPolice, int cote, List<Vector2> cours, List<CheminRoute> chemins)
    {
        float avant = 95f, apres = 55f, ecart = v.largeur / 2f + 20f, larg = 4.6f;
        float d0 = sPolice - avant, d1 = sPolice + apres;
        if (d0 < 30f || d1 > c.Longueur - 30f) return;
        // la route doit etre a plat (pas de colline / pont) sur toute la longueur
        for (float d = d0; d <= d1; d += 5f)
        {
            c.Evaluer(d, out Vector3 r, out _);
            if (Mathf.Abs(r.y - Y0) > 0.5f) return;
            Vector3 loin = ACote(c, d, cote * ecart, out _, out _);
            if (DansDepot(loin.z, cours, 15f)) return;
            foreach (CheminRoute autre in chemins)
                if (autre != c && autre.Projeter(loin, out _, out float dist) >= 0f && dist < autre.largeur / 2f + 8f) return;
        }
        Transform t = new GameObject("Route de fuite " + v.nom + " " + Mathf.RoundToInt(sPolice)).transform;
        t.SetParent(racine, false);
        Vector3 prec = Vector3.zero;
        bool premier = true;
        float total = d1 - d0;
        for (float d = d0; d <= d1 + 0.01f; d += PAS * 1.2f)
        {
            float k = (d - d0) / total;
            // on s'ecarte vite (sortie franche), on longe, on revient
            float f = k < 0.3f ? Mathf.SmoothStep(0f, 1f, k / 0.3f) : (k > 0.75f ? Mathf.SmoothStep(1f, 0f, (k - 0.75f) / 0.25f) : 1f);
            Vector3 p = ACote(c, d, cote * ecart * f, out _, out _);
            p.y = Y0;
            if (!premier)
            {
                Vector3 dir = p - prec;
                if (dir.sqrMagnitude > 0.01f)
                {
                    Quaternion rot = Quaternion.LookRotation(dir);
                    Vector3 m = (p + prec) / 2f + Vector3.down * (EPAISSEUR / 2f);
                    Bloc(t, "Piste de fuite", m, new Vector3(larg, EPAISSEUR, dir.magnitude + 0.5f), matSable, rot);
                    for (int o = -1; o <= 1; o += 2)
                        Deco(t, PrimitiveType.Cube, "Orniere", (p + prec) / 2f + rot * new Vector3(o * 0.85f, 0.01f, 0f),
                             new Vector3(0.38f, 0.02f, dir.magnitude), matOrniere, rot);
                    for (int o = -1; o <= 1; o += 2)
                        Bloc(t, "Bord piste", (p + prec) / 2f + rot * new Vector3(o * (larg / 2f + 0.85f), -0.2f, 0f),
                             new Vector3(1.9f, 0.16f, dir.magnitude + 0.4f), matSable, rot * Quaternion.Euler(0f, 0f, -o * 9f));
                }
            }
            if (Mathf.Abs(cote * ecart * f) > 3f) { Occuper(new Vector3(p.x, 0f, p.z), 4.5f); pointsPistes.Add(p); }
            prec = p;
            premier = false;
        }
        // des palmiers secs le long de la piste : la police ne te voit pas
        Material palmes = Mat(new Color(0.50f, 0.42f, 0.22f));
        for (float d = d0 + total * 0.35f; d < d0 + total * 0.75f; d += 9f)
        {
            Vector3 cache = ACote(c, d, cote * (ecart - 5f), out Vector3 tg, out _);
            Deco(t, PrimitiveType.Cube, "Haie de palmes", cache + Vector3.up * 0.9f, new Vector3(1.2f, 1.8f, 6f), palmes, Quaternion.LookRotation(tg));
        }
        // LE PANNEAU, bien avant : on a le temps de choisir
        Vector3 tan;
        Vector3 pp = ACote(c, d0 - 25f, cote * (v.largeur / 2f + 2.5f), out tan, out _);
        string fleche = cote > 0 ? "-->" : "<--";
        Panneau(t, pp, tan, "POLICE 9DAMEK !\n" + fleche + " 7OWED MEL PISTE|Police devant ! Contourne par la piste " + (cote > 0 ? "a droite" : "a gauche"),
                new Color(0.75f, 0.10f, 0.08f));
    }

    // Les panneaux droles en derja tout le long de la route (avec la traduction en petit)
    void PanneauxDroles(Transform racine, Voie v, CheminRoute c, int indexVoie, List<Vector2> cours, List<CheminRoute> chemins)
    {
        if (panneauxDroles == null || panneauxDroles.Length == 0) return;
        Transform t = new GameObject("Panneaux droles - " + v.nom).transform;
        t.SetParent(racine, false);
        int n = indexVoie * 4;   // chaque route commence a un endroit different de la liste
        int cote = 1;
        for (float s = 60f; s < c.Longueur - 60f; s += espacementPanneaux * Random.Range(0.8f, 1.2f))
        {
            c.Evaluer(s, out Vector3 route, out _);
            if (route.y - SOL > 0.6f) continue;   // pas sur les collines
            Vector3 p = ACote(c, s, cote * (v.largeur / 2f + 2.5f), out Vector3 tan, out _);
            if (DansDepot(p.z, cours, 25f) || !Libre(p, 1.5f) || TropPresDUneRoute(p, chemins, 1f)) continue;
            Occuper(p, 2f);
            Panneau(t, p, tan, panneauxDroles[n % panneauxDroles.Length], new Color(0.05f, 0.42f, 0.22f));
            n++;
            cote = -cote;
        }
    }

    // Un grand panneau vert (comme sur les routes tunisiennes) : "derja|francais"
    void Panneau(Transform parent, Vector3 sol, Vector3 tan, string texte, Color fond)
    {
        string[] parts = texte.Split('|');
        string gros = parts[0].Replace("\\n", "\n");
        string petit = parts.Length > 1 ? parts[1] : "";
        Transform t = new GameObject("Panneau drole").transform;
        t.SetParent(parent, false);
        t.SetPositionAndRotation(sol, Quaternion.LookRotation(tan));
        float l = 4.6f, h = 2.1f, y = 3f;
        for (int c = -1; c <= 1; c += 2)
            BlocL(t, "Poteau", new Vector3(c * l * 0.38f, y / 2f, 0f), new Vector3(0.12f, y, 0.12f), matMuret, Vector3.zero, false);
        BlocL(t, "Cadre", new Vector3(0f, y + h / 2f - 0.3f, 0.02f), new Vector3(l + 0.16f, h + 0.16f, 0.05f), matBlanc, Vector3.zero, false);
        BlocL(t, "Plaque", new Vector3(0f, y + h / 2f - 0.3f, 0f), new Vector3(l, h, 0.06f), Mat(fond), Vector3.zero, false);
        // (Phase 5) le texte reste dans la plaque : plus petit si la ligne est longue
        TexteL(t, gros, new Vector3(0f, y + h * 0.62f - 0.3f, -0.05f), 0f, TailleTexte(gros, l - 0.4f, 0.05f));
        if (petit != "")
        {
            TexteL(t, petit, new Vector3(0f, y + h * 0.16f - 0.3f, -0.05f), 0f, TailleTexte(petit, l - 0.4f, 0.022f));
            Transform tm = t.Find("Texte " + petit);
            if (tm != null) tm.GetComponent<TextMesh>().color = new Color(1f, 0.92f, 0.6f);
        }
    }

    // Taille d'un TextMesh (police 80) pour que la plus longue ligne tienne dans "largeur" metres
    static float TailleTexte(string texte, float largeur, float maxi)
    {
        int lg = 1;
        foreach (string ligne in texte.Split('\n')) lg = Mathf.Max(lg, ligne.Length);
        return Mathf.Min(maxi, largeur / (lg * 8f * 0.62f));
    }

    // Le portique a l'entree de Sfax : "MAR7BA BIK FI SFAX"
    void PortiqueArrivee(Transform racine, Voie v, CheminRoute c, float zArrivee)
    {
        float s = c.Longueur;
        for (int i = c.points.Count - 1; i > 0; i--) if (c.points[i].z < zArrivee - 12f) { s = c.distances[i]; break; }
        Vector3 p = ACote(c, s, 0f, out Vector3 tan, out _);
        Transform t = new GameObject("Portique " + depotArrivee).transform;
        t.SetParent(racine, false);
        t.SetPositionAndRotation(p, Quaternion.LookRotation(tan));
        float l = v.largeur + 3f, h = 6f;
        for (int k = -1; k <= 1; k += 2)
            BlocL(t, "Pilier", new Vector3(k * l / 2f, h / 2f, 0f), new Vector3(0.7f, h, 0.7f), matBlanc, Vector3.zero, true);
        BlocL(t, "Arche", new Vector3(0f, h + 0.6f, 0f), new Vector3(l + 1.4f, 1.6f, 0.4f), matBleuPanneau, Vector3.zero, false);
        TexteL(t, "MAR7BA BIK FI " + depotArrivee.ToUpper() + " !", new Vector3(0f, h + 0.85f, -0.22f), 0f, 0.07f);
        TexteL(t, "Bienvenue a " + depotArrivee + " (et bravo, la police n'a rien vu)", new Vector3(0f, h + 0.22f, -0.22f), 0f, 0.025f);
    }

    // Le milieu du plus long morceau plat d'une etape (pour y poser un village)
    float MilieuPlat(CheminRoute c, Trace tr, int etape, out float longueur)
    {
        int meilleurDebut = -1, meilleurN = 0, debut = -1;
        for (int i = 0; i <= tr.points.Count; i++)
        {
            bool ok = i < tr.points.Count && tr.etape[i] == etape && !tr.depot[i] && !tr.barrage[i]
                      && Mathf.Abs(tr.points[i].y - Y0) < 0.12f;
            if (ok) { if (debut < 0) debut = i; }
            else if (debut >= 0)
            {
                if (i - debut > meilleurN) { meilleurN = i - debut; meilleurDebut = debut; }
                debut = -1;
            }
        }
        longueur = 0f;
        if (meilleurDebut < 0 || meilleurN < 2) return -1f;
        float s0 = c.distances[meilleurDebut], s1 = c.distances[meilleurDebut + meilleurN - 1];
        longueur = s1 - s0;
        return (s0 + s1) / 2f;
    }

    // Position a cote de la route : d = distance le long de la route, lat = a droite (+) ou a gauche (-)
    Vector3 ACote(CheminRoute c, float d, float lat, out Vector3 tan, out Vector3 droite)
    {
        c.Evaluer(d, out Vector3 pos, out tan);
        tan.y = 0f;
        tan.Normalize();
        droite = Vector3.Cross(Vector3.up, tan).normalized;
        Vector3 p = pos + droite * lat;
        p.y = SOL;
        return p;
    }

    // Un village (ou un douar sur la piste) traverse par la route
    void CreerVillage(Transform racine, Voie v, CheminRoute c, Trace tr, int etape, List<CheminRoute> chemins)
    {
        string nom = v.villages != null && etape - 1 < v.villages.Length ? v.villages[etape - 1] : "";
        if (string.IsNullOrEmpty(nom)) return;
        float centre = MilieuPlat(c, tr, etape, out float longueur);
        if (centre < 0f || longueur < 60f) return;
        float demi = Mathf.Min(55f, longueur / 2f - 6f);
        bool douar = v.style == StyleRoute.Piste;

        Transform village = new GameObject("Village " + nom).transform;
        village.SetParent(racine, false);

        // Panneaux a l'entree et a la sortie, ralentisseurs (dos d'ane)
        PanneauVillage(village, c, v, centre - demi, nom, false);
        PanneauVillage(village, c, v, centre + demi, nom, true);
        if (!douar && avecDosDAne)
        {
            DosDAne(village, c, v, centre - demi + 6f);
            DosDAne(village, c, v, centre + demi - 6f);
        }

        // Le cafe avec les hommes qui boivent le the devant
        Vector3 tan, droite;
        Vector3 pc = ACote(c, centre, v.largeur / 2f + 12f, out tan, out droite);
        if (!TropPresDUneRoute(pc, chemins, 7f))
        {
            Occuper(pc, 6f);
            Maison(village, pc, Quaternion.LookRotation(-droite).eulerAngles.y, 9f, 7f, false, true);
            Vector3 pt = ACote(c, centre, v.largeur / 2f + 4.5f, out _, out _);
            Occuper(pt, 2.2f);
            GroupeThe(village, pt);
        }

        // Le kiosque d'essence de contrebande, de l'autre cote
        Vector3 pk = ACote(c, centre + 6f, -(v.largeur / 2f + 3f), out tan, out droite);
        if (Libre(pk, 2f) && !TropPresDUneRoute(pk, chemins, 2f))
        {
            Occuper(pk, 2f);
            Kiosque(village, pk, Quaternion.LookRotation(droite).eulerAngles.y);
        }

        // La mosquee (village) ou le marabout blanc (douar), derriere les maisons
        Vector3 pm = ACote(c, centre - 14f, -(v.largeur / 2f + 22f), out tan, out droite);
        if (Libre(pm, 5f) && !TropPresDUneRoute(pm, chemins, 6f))
        {
            Occuper(pm, 5f);
            if (douar) Marabout(village, pm);
            else Mosquee(village, pm, Quaternion.LookRotation(droite).eulerAngles.y);
        }

        // Les maisons des deux cotes de la route
        for (float d = -demi + 8f; d <= demi - 8f; d += Random.Range(9f, 13f))
        {
            for (int cote = -1; cote <= 1; cote += 2)
            {
                if (Random.value > (douar ? 0.45f : 0.85f)) continue;
                float larg = Random.Range(6f, 9f), prof = Random.Range(6f, 8.5f);
                float recul = v.largeur / 2f + 4f + prof / 2f + Random.Range(0f, douar ? 10f : 3f);
                Vector3 p = ACote(c, centre + d, cote * recul, out tan, out droite);
                float r = Mathf.Max(larg, prof) * 0.6f;
                if (!Libre(p, r) || TropPresDUneRoute(p, chemins, r + 1f)) continue;
                Occuper(p, r);
                Maison(village, p, Quaternion.LookRotation(-droite * cote).eulerAngles.y, larg, prof, Random.value < 0.3f, false);
            }
        }

        // Un troupeau de moutons a la sortie du douar
        if (douar)
        {
            Vector3 pt = ACote(c, centre + demi + 15f, v.largeur / 2f + 9f, out _, out _);
            if (Libre(pt, 6f) && !TropPresDUneRoute(pt, chemins, 6f)) { Occuper(pt, 6f); Troupeau(village, pt); }
        }
    }

    // Maison tunisienne : murs blanchis a la chaux, toit plat avec acrotere, porte et fenetres bleues,
    // citerne d'eau noire sur le toit, parabole. La facade (+z) regarde la route.
    void Maison(Transform parent, Vector3 sol, float angleY, float larg, float prof, bool etage, bool cafe)
    {
        Transform h = new GameObject(cafe ? "Cafe" : "Maison").transform;
        h.SetParent(parent, false);
        h.SetPositionAndRotation(sol, Quaternion.Euler(0f, angleY, 0f));
        Material mur = matMursMaison[Random.Range(0, matMursMaison.Length)];
        float haut = etage ? 6.2f : 3.3f;

        BlocL(h, "Murs", new Vector3(0f, haut / 2f, 0f), new Vector3(larg, haut, prof), mur, Vector3.zero, true);
        BlocL(h, "Soubassement", new Vector3(0f, 0.3f, 0f), new Vector3(larg + 0.06f, 0.6f, prof + 0.06f), matSoubassement, Vector3.zero, false);
        // Acrotere (petit muret sur le toit plat)
        BlocL(h, "Acrotere", new Vector3(0f, haut + 0.25f, prof / 2f - 0.1f), new Vector3(larg, 0.5f, 0.2f), mur, Vector3.zero, false);
        BlocL(h, "Acrotere", new Vector3(0f, haut + 0.25f, -prof / 2f + 0.1f), new Vector3(larg, 0.5f, 0.2f), mur, Vector3.zero, false);
        BlocL(h, "Acrotere", new Vector3(larg / 2f - 0.1f, haut + 0.25f, 0f), new Vector3(0.2f, 0.5f, prof), mur, Vector3.zero, false);
        BlocL(h, "Acrotere", new Vector3(-larg / 2f + 0.1f, haut + 0.25f, 0f), new Vector3(0.2f, 0.5f, prof), mur, Vector3.zero, false);
        if (etage)   // fers a beton qui depassent : la maison n'est jamais finie !
            for (int k = -1; k <= 1; k += 2)
                BlocL(h, "Fers", new Vector3(k * (larg / 2f - 0.3f), haut + 0.9f, prof / 2f - 0.3f), new Vector3(0.05f, 1.3f, 0.05f), matNoir, Vector3.zero, false);

        // Citerne et parabole sur le toit
        BlocL(h, "Citerne", new Vector3(larg / 4f, haut + 0.55f, -prof / 4f), new Vector3(0.9f, 0.55f, 0.9f), matNoir, Vector3.zero, false, PrimitiveType.Cylinder);
        if (Random.value < 0.6f)
            BlocL(h, "Parabole", new Vector3(-larg / 4f, haut + 0.7f, -prof / 5f), new Vector3(0.8f, 0.8f, 0.12f), matMuret, new Vector3(-30f, 0f, 0f), false, PrimitiveType.Sphere);

        // Facade : porte bleue, fenetres bleues (certaines allumees la nuit)
        float zf = prof / 2f + 0.05f;
        if (cafe)
        {
            BlocL(h, "Entree cafe", new Vector3(0f, 1.2f, zf), new Vector3(2.4f, 2.4f, 0.1f), matNoir, Vector3.zero, false);
            BlocL(h, "Lumiere cafe", new Vector3(0f, 1.2f, zf + 0.01f), new Vector3(2.2f, 2.2f, 0.05f), matFenetreAllumee, Vector3.zero, false);
            BlocL(h, "Auvent", new Vector3(0f, 2.8f, zf + 1.4f), new Vector3(larg, 0.1f, 2.8f), matAuvent, new Vector3(-8f, 0f, 0f), false);
            for (int k = -1; k <= 1; k += 2)
                BlocL(h, "Poteau auvent", new Vector3(k * (larg / 2f - 0.2f), 1.3f, zf + 2.7f), new Vector3(0.1f, 2.6f, 0.1f), matNoir, Vector3.zero, false);
            BlocL(h, "Enseigne", new Vector3(0f, haut - 0.1f, zf + 0.06f), new Vector3(3.2f, 0.7f, 0.1f), matEnseigneVerte, Vector3.zero, false);
            TexteL(h, "CAFE", new Vector3(0f, haut - 0.1f, zf + 0.13f), 180f, 0.07f);
            // Chaises en plastique et tables sous l'auvent
            for (int k = 0; k < 4; k++)
            {
                float x = -larg / 2f + 1.2f + k * (larg - 2.4f) / 3f;
                if (Mathf.Abs(x) < 1.4f) continue;
                BlocL(h, "Table", new Vector3(x, 0.7f, zf + 1.6f), new Vector3(0.7f, 0.05f, 0.7f), matBlanc, Vector3.zero, false);
                BlocL(h, "Pied table", new Vector3(x, 0.35f, zf + 1.6f), new Vector3(0.06f, 0.7f, 0.06f), matBlanc, Vector3.zero, false);
                for (int c = -1; c <= 1; c += 2)
                {
                    BlocL(h, "Chaise", new Vector3(x + c * 0.55f, 0.45f, zf + 1.6f), new Vector3(0.45f, 0.06f, 0.45f), matBlanc, Vector3.zero, false);
                    BlocL(h, "Dossier", new Vector3(x + c * 0.78f, 0.75f, zf + 1.6f), new Vector3(0.05f, 0.55f, 0.45f), matBlanc, Vector3.zero, false);
                }
            }
        }
        else
        {
            float xPorte = Random.Range(-larg / 4f, larg / 4f);
            BlocL(h, "Porte", new Vector3(xPorte, 1.1f, zf), new Vector3(1.1f, 2.2f, 0.1f), matBleuTunisie, Vector3.zero, false);
            for (int k = -1; k <= 1; k += 2)
            {
                Material f = Random.value < 0.35f ? matFenetreAllumee : matBleuTunisie;
                BlocL(h, "Fenetre", new Vector3(k * larg * 0.33f, 1.7f, zf), new Vector3(0.9f, 1f, 0.08f), f, Vector3.zero, false);
                if (etage)
                    BlocL(h, "Fenetre etage", new Vector3(k * larg * 0.3f, 4.7f, zf), new Vector3(0.9f, 1f, 0.08f),
                          Random.value < 0.3f ? matFenetreAllumee : matBleuTunisie, Vector3.zero, false);
            }
            DetailsFacade(h, larg, prof, haut, zf, xPorte, etage, sol);
        }
    }

    // Details de facade (Phase 5) : encadrements, grilles en fer forge, petit auvent au-dessus de la porte,
    // bande peinte en bas du mur, parfois une boutique (hanout) avec rideau de fer et enseigne.
    // Tirage a part (System.Random) : la place des routes, de la police et des missions ne change pas.
    void DetailsFacade(Transform h, float larg, float prof, float haut, float zf, float xPorte, bool etage, Vector3 sol)
    {
        System.Random alea = new System.Random(Mathf.RoundToInt(sol.x * 31.7f) ^ (Mathf.RoundToInt(sol.z * 11.3f) << 6) ^ (graine * 7));
        float Tirage() { return (float)alea.NextDouble(); }
        bool boutique = Tirage() < 0.25f && larg >= 6.5f;
        float xb = xPorte > 0f ? -larg / 4f - 0.3f : larg / 4f + 0.3f;

        // Encadrement de la porte (pierre claire) et marche
        BlocL(h, "Encadrement porte", new Vector3(xPorte, 1.2f, zf - 0.02f), new Vector3(1.45f, 2.5f, 0.12f), matEncadrement, Vector3.zero, false);
        BlocL(h, "Marche", new Vector3(xPorte, 0.08f, zf + 0.25f), new Vector3(1.6f, 0.16f, 0.5f), matSoubassement, Vector3.zero, false);

        // Petit auvent en tole ou en bois au-dessus de la porte
        if (Tirage() < 0.5f)
            BlocL(h, "Auvent porte", new Vector3(xPorte, 2.55f, zf + 0.35f), new Vector3(1.8f, 0.07f, 0.75f),
                  Tirage() < 0.5f ? matTole : matBois, new Vector3(-12f, 0f, 0f), false);

        // Grilles des fenetres (3 barreaux) et encadrements
        for (int k = -1; k <= 1; k += 2)
        {
            float xf = k * larg * 0.33f;
            if (boutique && Mathf.Sign(xf) == Mathf.Sign(xb)) continue;   // cette fenetre est derriere le rideau de la boutique
            BlocL(h, "Encadrement fenetre", new Vector3(xf, 1.7f, zf - 0.02f), new Vector3(1.15f, 1.25f, 0.1f), matEncadrement, Vector3.zero, false);
            for (int g = -1; g <= 1; g++)
                BlocL(h, "Grille", new Vector3(xf + g * 0.27f, 1.7f, zf + 0.07f), new Vector3(0.04f, 1.0f, 0.04f), matNoir, Vector3.zero, false);
        }

        // Bande peinte en bas du mur (bleu ou ocre), sur une maison sur trois
        float t = Tirage();
        if (t < 0.33f)
            BlocL(h, "Bande peinte", new Vector3(0f, 0.9f, zf - 0.03f), new Vector3(larg, 0.25f, 0.06f),
                  t < 0.18f ? matBleuTunisie : matTerre, Vector3.zero, false);

        // Une maison sur quatre a une boutique au rez-de-chaussee
        if (boutique)
        {
            BlocL(h, "Rideau de fer", new Vector3(xb, 1.15f, zf + 0.02f), new Vector3(2.4f, 2.3f, 0.08f), matTole, Vector3.zero, false);
            BlocL(h, "Coffre rideau", new Vector3(xb, 2.4f, zf + 0.08f), new Vector3(2.5f, 0.25f, 0.2f), matTole, Vector3.zero, false);
            string[] noms = { "ALIMENTATION GENERALE", "HANOUT", "TABAC - JOURNAUX", "QUINCAILLERIE", "TAXIPHONE" };
            string nom = noms[alea.Next(noms.Length)];
            BlocL(h, "Enseigne boutique", new Vector3(xb, 2.85f, zf + 0.06f), new Vector3(2.8f, 0.55f, 0.08f),
                  Tirage() < 0.5f ? matEnseigneBoutique : matBleuTunisie, Vector3.zero, false);
            TexteL(h, nom, new Vector3(xb, 2.85f, zf + 0.12f), 180f, nom.Length > 12 ? 0.022f : 0.035f);
            // Quelques caisses et bidons devant
            for (int i = 0; i < 3; i++)
                if (Tirage() < 0.6f)
                    BlocL(h, "Caisse", new Vector3(xb - 0.9f + i * 0.9f, 0.22f, zf + 0.5f), new Vector3(0.55f, 0.44f, 0.4f),
                          i == 1 ? matFutBleu : matBois, new Vector3(0f, Tirage() * 20f - 10f, 0f), false);
        }
    }

    // Kiosque d'essence de contrebande : table, bidons, bouteilles jaunes, entonnoir, parasol, vendeur
    void Kiosque(Transform parent, Vector3 sol, float angleY)
    {
        Transform k = new GameObject("Kiosque essence").transform;
        k.SetParent(parent, false);
        k.SetPositionAndRotation(sol, Quaternion.Euler(0f, angleY, 0f));

        BlocL(k, "Table", new Vector3(0f, 0.85f, 0f), new Vector3(2.2f, 0.08f, 0.9f), matBois, Vector3.zero, true);
        for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
                BlocL(k, "Pied", new Vector3(x * 1f, 0.42f, z * 0.38f), new Vector3(0.07f, 0.85f, 0.07f), matBois, Vector3.zero, false);
        // Bouteilles d'essence jaunes sur la table
        for (int i = 0; i < 8; i++)
            BlocL(k, "Bouteille", new Vector3(-0.9f + i * 0.25f, 1.08f, 0.15f), new Vector3(0.1f, 0.17f, 0.1f), matEssence, Vector3.zero, false, PrimitiveType.Cylinder);
        // Bidons par terre devant et a cote
        for (int i = 0; i < 6; i++)
            BlocL(k, "Bidon", new Vector3(-1f + (i % 3) * 0.35f + (i / 3) * 1.4f, 0.25f, 0.75f), new Vector3(0.22f, 0.5f, 0.36f),
                  i % 3 == 1 ? matFutRouge : matFutBleu, Vector3.zero, false);
        BlocL(k, "Entonnoir", new Vector3(0.9f, 1.05f, -0.2f), new Vector3(0.22f, 0.12f, 0.22f), matEssence, Vector3.zero, false, PrimitiveType.Cylinder);
        BlocL(k, "Tuyau", new Vector3(0.9f, 0.95f, -0.2f), new Vector3(0.05f, 0.1f, 0.05f), matNoir, Vector3.zero, false, PrimitiveType.Cylinder);
        // Parasol
        BlocL(k, "Mat parasol", new Vector3(-1.3f, 1.25f, -0.2f), new Vector3(0.06f, 1.25f, 0.06f), matMuret, Vector3.zero, false, PrimitiveType.Cylinder);
        BlocL(k, "Parasol", new Vector3(-1.3f, 2.5f, -0.2f), new Vector3(2.6f, 0.08f, 2.6f), matAuvent, Vector3.zero, false, PrimitiveType.Cylinder);
        // Pancarte ecrite a la main
        BlocL(k, "Pancarte", new Vector3(0f, 1.6f, 0.5f), new Vector3(1.2f, 0.45f, 0.05f), matBlanc, new Vector3(-10f, 0f, 0f), false);
        TexteL(k, "ESSENCE", new Vector3(0f, 1.6f, 0.54f), 180f, 0.035f);
        // Le vendeur assis sur une chaise en plastique
        BlocL(k, "Chaise", new Vector3(0.3f, 0.45f, -1f), new Vector3(0.45f, 0.06f, 0.45f), matBlanc, Vector3.zero, false);
        Personne(k, new Vector3(0.3f, 0f, -1f), 0f, matHabits[Random.Range(0, matHabits.Length)], true);
    }

    // Mosquee : salle de priere blanche, minaret carre, neon vert en haut (visible la nuit)
    void Mosquee(Transform parent, Vector3 sol, float angleY)
    {
        Transform m = new GameObject("Mosquee").transform;
        m.SetParent(parent, false);
        m.SetPositionAndRotation(sol, Quaternion.Euler(0f, angleY, 0f));
        BlocL(m, "Salle", new Vector3(0f, 2.5f, 0f), new Vector3(10f, 5f, 8f), matChaux, Vector3.zero, true);
        BlocL(m, "Coupole", new Vector3(0f, 5f, 0f), new Vector3(4f, 3f, 4f), matChaux, Vector3.zero, false, PrimitiveType.Sphere);
        BlocL(m, "Porte", new Vector3(0f, 1.3f, 4.05f), new Vector3(1.6f, 2.6f, 0.1f), matVertPorte, Vector3.zero, false);
        BlocL(m, "Minaret", new Vector3(4f, 6.5f, -3f), new Vector3(2.4f, 13f, 2.4f), matChaux, Vector3.zero, true);
        BlocL(m, "Balcon", new Vector3(4f, 13.2f, -3f), new Vector3(3f, 0.4f, 3f), matChaux, Vector3.zero, false);
        BlocL(m, "Neon vert", new Vector3(4f, 12.6f, -3f), new Vector3(2.5f, 0.2f, 2.5f), matNeonVert, Vector3.zero, false);
        BlocL(m, "Lanterne", new Vector3(4f, 14.4f, -3f), new Vector3(1.6f, 2f, 1.6f), matChaux, Vector3.zero, false);
        BlocL(m, "Pointe", new Vector3(4f, 15.8f, -3f), new Vector3(0.9f, 0.9f, 0.9f), matNeonVert, Vector3.zero, false, PrimitiveType.Sphere);
    }

    // Marabout (zaouia) : petite maison carree blanche avec une coupole, dans le desert
    void Marabout(Transform parent, Vector3 sol)
    {
        Transform m = new GameObject("Marabout").transform;
        m.SetParent(parent, false);
        m.position = sol;
        BlocL(m, "Murs", new Vector3(0f, 1.8f, 0f), new Vector3(4.5f, 3.6f, 4.5f), matChaux, Vector3.zero, true);
        BlocL(m, "Coupole", new Vector3(0f, 3.6f, 0f), new Vector3(3.8f, 3f, 3.8f), matChaux, Vector3.zero, false, PrimitiveType.Sphere);
        BlocL(m, "Porte", new Vector3(0f, 1f, 2.27f), new Vector3(1f, 2f, 0.06f), matVertPorte, Vector3.zero, false);
        Palmier(m, sol + new Vector3(4f, 0f, 2f));
    }

    // Personnage tout simple (vendeur, berger) en coordonnees locales
    void Personne(Transform parent, Vector3 pos, float angleY, Material habit, bool assis)
    {
        Transform p = new GameObject("Personne").transform;
        p.SetParent(parent, false);
        p.localPosition = pos;
        p.localRotation = Quaternion.Euler(0f, angleY, 0f);
        float y = assis ? 0.48f : 0.9f;
        if (assis)
            for (int c = -1; c <= 1; c += 2)
            {
                BlocL(p, "Cuisse", new Vector3(c * 0.1f, 0.52f, 0.2f), new Vector3(0.15f, 0.15f, 0.42f), habit, Vector3.zero, false);
                BlocL(p, "Jambe", new Vector3(c * 0.1f, 0.25f, 0.4f), new Vector3(0.14f, 0.5f, 0.14f), habit, Vector3.zero, false);
            }
        else
            for (int c = -1; c <= 1; c += 2)
                BlocL(p, "Jambe", new Vector3(c * 0.1f, 0.45f, 0f), new Vector3(0.15f, 0.9f, 0.16f), habit, Vector3.zero, false);
        BlocL(p, "Corps", new Vector3(0f, y + 0.35f, 0f), new Vector3(0.46f, 0.7f, 0.28f), habit, Vector3.zero, false);
        for (int c = -1; c <= 1; c += 2)
            BlocL(p, "Bras", new Vector3(c * 0.29f, y + 0.3f, 0f), new Vector3(0.11f, 0.6f, 0.11f), habit, Vector3.zero, false);
        BlocL(p, "Tete", new Vector3(0f, y + 0.85f, 0f), new Vector3(0.22f, 0.26f, 0.22f), matPeau, Vector3.zero, false, PrimitiveType.Sphere);
        BlocL(p, "Chechia", new Vector3(0f, y + 1.0f, 0f), new Vector3(0.2f, 0.07f, 0.2f), matPierreRouge, Vector3.zero, false, PrimitiveType.Cylinder);
    }

    // Troupeau de moutons avec le berger
    void Troupeau(Transform parent, Vector3 centre)
    {
        Transform t = new GameObject("Troupeau").transform;
        t.SetParent(parent, false);
        t.position = centre;
        int n = Random.Range(7, 12);
        for (int i = 0; i < n; i++)
        {
            Vector3 p = new Vector3(Random.Range(-4f, 4f), 0f, Random.Range(-4f, 4f));
            Transform m = new GameObject("Mouton").transform;
            m.SetParent(t, false);
            m.localPosition = p;
            m.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
            BlocL(m, "Laine", new Vector3(0f, 0.6f, 0f), new Vector3(0.6f, 0.55f, 1f), matLaine, Vector3.zero, false, PrimitiveType.Sphere);
            BlocL(m, "Tete", new Vector3(0f, 0.75f, 0.55f), new Vector3(0.22f, 0.25f, 0.3f), matNoir, Vector3.zero, false, PrimitiveType.Sphere);
            for (int x = -1; x <= 1; x += 2)
                for (int z = -1; z <= 1; z += 2)
                    BlocL(m, "Patte", new Vector3(x * 0.15f, 0.2f, z * 0.3f), new Vector3(0.07f, 0.4f, 0.07f), matNoir, Vector3.zero, false);
        }
        Personne(t, new Vector3(5f, 0f, 1f), Random.Range(0f, 360f), matHabits[0], false);
        BlocL(t, "Baton", new Vector3(5.35f, 0.8f, 1.1f), new Vector3(0.04f, 0.8f, 0.04f), matTroncFonce, new Vector3(0f, 0f, 8f), false, PrimitiveType.Cylinder);
    }

    // Dromadaire assis dans le desert
    void Dromadaire(Transform parent, Vector3 sol)
    {
        Transform d = new GameObject("Dromadaire").transform;
        d.SetParent(parent, false);
        d.SetPositionAndRotation(sol, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
        BlocL(d, "Corps", new Vector3(0f, 1.5f, 0f), new Vector3(0.9f, 0.9f, 1.8f), matChameau, Vector3.zero, false, PrimitiveType.Sphere);
        BlocL(d, "Bosse", new Vector3(0f, 2.05f, -0.1f), new Vector3(0.6f, 0.6f, 0.8f), matChameau, Vector3.zero, false, PrimitiveType.Sphere);
        BlocL(d, "Cou", new Vector3(0f, 2f, 1f), new Vector3(0.25f, 0.8f, 0.25f), matChameau, new Vector3(35f, 0f, 0f), false);
        BlocL(d, "Tete", new Vector3(0f, 2.45f, 1.4f), new Vector3(0.25f, 0.25f, 0.55f), matChameau, Vector3.zero, false);
        for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
                BlocL(d, "Patte", new Vector3(x * 0.25f, 0.6f, z * 0.6f), new Vector3(0.12f, 1.2f, 0.12f), matChameau, Vector3.zero, false);
    }

    // Vieille voiture abandonnee, rouillee, sans roues
    void Carcasse(Transform parent, Vector3 sol, float angleY)
    {
        Transform c = new GameObject("Carcasse").transform;
        c.SetParent(parent, false);
        c.SetPositionAndRotation(sol, Quaternion.Euler(0f, angleY, Random.Range(-6f, 6f)));
        BlocL(c, "Caisse", new Vector3(0f, 0.5f, 0f), new Vector3(1.7f, 0.7f, 4f), matRouille, Vector3.zero, true);
        BlocL(c, "Toit", new Vector3(0f, 1.1f, -0.2f), new Vector3(1.5f, 0.5f, 1.9f), matRouille, Vector3.zero, false);
        BlocL(c, "Pare-brise", new Vector3(0f, 1.1f, 0.78f), new Vector3(1.4f, 0.45f, 0.05f), matNoir, new Vector3(-25f, 0f, 0f), false);
        BlocL(c, "Pneu", new Vector3(1.4f, 0.12f, 1f), new Vector3(0.7f, 0.12f, 0.7f), matNoir, Vector3.zero, false, PrimitiveType.Cylinder);
    }

    // Panneau de village (bleu, comme en Tunisie). Sortie : le nom est barre en rouge.
    void PanneauVillage(Transform parent, CheminRoute c, Voie v, float d, string nom, bool sortie)
    {
        Vector3 p = ACote(c, d, v.largeur / 2f + 1.5f, out Vector3 tan, out _);
        Transform t = new GameObject("Panneau " + nom).transform;
        t.SetParent(parent, false);
        t.SetPositionAndRotation(p, Quaternion.LookRotation(tan));
        BlocL(t, "Poteau", new Vector3(0f, 1.1f, 0f), new Vector3(0.08f, 2.2f, 0.08f), matMuret, Vector3.zero, false);
        BlocL(t, "Plaque", new Vector3(0f, 2.3f, 0f), new Vector3(Mathf.Max(2f, nom.Length * 0.2f), 0.7f, 0.06f), matBleuPanneau, Vector3.zero, false);
        TexteL(t, nom.ToUpper(), new Vector3(0f, 2.3f, -0.05f), 0f, 0.04f);
        if (sortie)
            BlocL(t, "Barre", new Vector3(0f, 2.3f, -0.06f), new Vector3(Mathf.Max(2f, nom.Length * 0.2f) * 1.05f, 0.07f, 0.02f), matRadar,
                  new Vector3(0f, 0f, 12f), false);
    }

    // Ralentisseur (dos d'ane) : une bosse en travers de la route
    void DosDAne(Transform parent, CheminRoute c, Voie v, float d)
    {
        c.Evaluer(d, out Vector3 pos, out Vector3 tan);
        Quaternion rot = Quaternion.LookRotation(tan);
        Bloc(parent, "Dos d'ane", pos + rot * Vector3.up * 0.05f, new Vector3(v.largeur, 0.1f, 0.9f), matRapiecage, rot);
        for (int k = -2; k <= 2; k++)   // bandes peintes jaunes et noires
            Deco(parent, PrimitiveType.Cube, "Bande", pos + rot * new Vector3(k * v.largeur / 5f, 0.105f, 0f),
                 new Vector3(v.largeur / 10f, 0.01f, 0.9f), matEssence, rot);
    }

    // Le long de chaque route : poteaux electriques, bornes, kiosques, carcasses, dromadaires, rochers
    void DecorBordDeRoute(Transform racine, Voie v, CheminRoute c, Trace tr, List<CheminRoute> chemins, List<Vector2> cours)
    {
        Transform decor = new GameObject("Bord de route - " + v.nom).transform;
        decor.SetParent(racine, false);
        Vector3 tan, droite;
        Vector3? posteAvant = null;
        float prochainPoteau = 30f, prochaineBorne = 60f, prochainKiosque = 90f, prochainObjet = 50f;
        for (float s = 20f; s < c.Longueur - 20f; s += 5f)
        {
            Vector3 p0 = ACote(c, s, 0f, out tan, out droite);
            if (DansDepot(p0.z, cours, 8f)) { posteAvant = null; continue; }
            c.Evaluer(s, out Vector3 route, out _);
            bool plat = route.y - SOL < 0.6f;

            // Poteaux electriques en bois avec les fils (route nationale)
            if (v.style == StyleRoute.Goudron && s >= prochainPoteau)
            {
                prochainPoteau = s + 40f;
                Vector3 p = ACote(c, s, -(v.largeur / 2f + 5f), out _, out _);
                if (plat && Libre(p, 0.5f) && !TropPresDUneRoute(p, chemins, 3f))
                {
                    Deco(decor, PrimitiveType.Cylinder, "Poteau electrique", p + Vector3.up * 4f, new Vector3(0.22f, 4f, 0.22f), matTroncFonce, Quaternion.identity);
                    Vector3 haut = p + Vector3.up * 7.6f;
                    Deco(decor, PrimitiveType.Cube, "Traverse", haut, new Vector3(1.4f, 0.1f, 0.1f), matTroncFonce, Quaternion.LookRotation(tan));
                    if (posteAvant.HasValue)
                    {
                        Vector3 a = posteAvant.Value, ab = haut - a;
                        if (ab.magnitude < 60f)
                            Deco(decor, PrimitiveType.Cube, "Fil", (a + haut) / 2f + Vector3.down * 0.3f, new Vector3(0.03f, 0.03f, ab.magnitude),
                                 matNoir, Quaternion.LookRotation(ab));
                    }
                    posteAvant = haut;
                }
                else posteAvant = null;
            }

            // Bornes kilometriques (blanches, haut rouge) avec la distance jusqu'a Sfax
            if (v.style != StyleRoute.Piste && s >= prochaineBorne)
            {
                prochaineBorne = s + 120f;
                Vector3 p = ACote(c, s, v.largeur / 2f + 1.3f, out tan, out _);
                if (!plat) p.y = route.y - 0.06f;
                if (Libre(p, 0.5f))
                {
                    Transform b = new GameObject("Borne").transform;
                    b.SetParent(decor, false);
                    b.SetPositionAndRotation(p, Quaternion.LookRotation(tan));
                    BlocL(b, "Borne", new Vector3(0f, 0.35f, 0f), new Vector3(0.45f, 0.7f, 0.25f), matBlanc, Vector3.zero, false);
                    BlocL(b, "Haut rouge", new Vector3(0f, 0.8f, 0f), new Vector3(0.45f, 0.22f, 0.25f), matPierreRouge, Vector3.zero, false);
                    int km = Mathf.Max(1, Mathf.RoundToInt((c.Longueur - s) / 8f));
                    TexteL(b, depotArrivee.ToUpper() + "\n" + km, new Vector3(0f, 0.4f, -0.13f), 0f, 0.012f);
                }
            }

            // Kiosques d'essence au bord de la nationale et de la piste (c'est la que la sel3a se vend)
            if (avecVillages && v.style != StyleRoute.Montagne && plat && s >= prochainKiosque)
            {
                prochainKiosque = s + Random.Range(110f, 200f);
                int cote = Random.value < 0.5f ? -1 : 1;
                Vector3 p = ACote(c, s, cote * (v.largeur / 2f + 3f), out tan, out droite);
                if (Libre(p, 2.5f) && !TropPresDUneRoute(p, chemins, 2f))
                {
                    Occuper(p, 2.5f);
                    Kiosque(decor, p, Quaternion.LookRotation(-droite * cote).eulerAngles.y);
                }
            }

            // Un objet de temps en temps : carcasse, dromadaire (piste), gros rochers (montagne), pneus
            if (s >= prochainObjet)
            {
                prochainObjet = s + Random.Range(40f, 90f);
                int cote = Random.value < 0.5f ? -1 : 1;
                float lat = cote * (v.largeur / 2f + Random.Range(4f, 16f));
                Vector3 p = ACote(c, s, lat, out tan, out droite);
                if (!plat || !Libre(p, 3f) || TropPresDUneRoute(p, chemins, 3f)) continue;
                Occuper(p, 3f);
                float r = Random.value;
                if (v.style == StyleRoute.Montagne) Rocher(decor, p, Random.Range(1.5f, 4f));
                else if (v.style == StyleRoute.Piste && r < 0.4f) Dromadaire(decor, p);
                else if (r < 0.65f) Carcasse(decor, p, Random.Range(0f, 360f));
                else
                    for (int k = 0; k < 3; k++)
                        Deco(decor, PrimitiveType.Cylinder, "Vieux pneu", p + new Vector3(k * 0.3f, 0.1f + k * 0.18f, 0f),
                             new Vector3(0.75f, 0.09f, 0.75f), matNoir, Quaternion.identity);
            }
        }
    }

    // Le desert entre les routes : dunes, rochers, taches de sable plus clair ou plus fonce
    void DecorDesert(Transform racine, List<CheminRoute> chemins, float xmin, float xmax, float zFin, List<Vector2> cours)
    {
        Transform desert = new GameObject("Desert").transform;
        desert.SetParent(racine, false);
        for (int k = 0; k < 160; k++)
        {
            Vector3 p = new Vector3(Random.Range(xmin - 60f, xmax + 60f), SOL, Random.Range(Z_DEBUT + 10f, zFin - 10f));
            if (DansDepot(p.z, cours, 12f)) continue;
            float r = Random.value;
            if (r < 0.45f)
            {
                // Tache de sable (decor plat, sans collision)
                if (TropPresDUneRoute(p, chemins, 3f)) continue;
                Deco(desert, PrimitiveType.Cylinder, "Tache de sable", p + Vector3.up * 0.01f,
                     new Vector3(Random.Range(8f, 25f), 0.01f, Random.Range(8f, 25f)), Random.value < 0.5f ? matSable : matColline, Quaternion.identity);
            }
            else if (r < 0.8f)
            {
                float taille = Random.Range(6f, 16f);
                if (!Libre(p, taille * 0.6f) || TropPresDUneRoute(p, chemins, taille * 0.6f + 4f)) continue;
                Occuper(p, taille * 0.5f);
                Dune(desert, p, taille);
            }
            else
            {
                float taille = Random.Range(1f, 3.5f);
                if (!Libre(p, taille) || TropPresDUneRoute(p, chemins, taille + 4f)) continue;
                Rocher(desert, p, taille);
            }
        }
    }

    // Dune de sable (solide : on peut monter dessus... ou rester coince)
    void Dune(Transform parent, Vector3 sol, float taille)
    {
        int iForme = Random.Range(0, boules.Count);   // meme tirage qu'avant
        Mesh m = formesDunes.Count > 0 ? formesDunes[iForme % formesDunes.Count] : boules[iForme];
        GameObject d = MeshObjet(parent, "Dune", m, matSable, sol + Vector3.down * taille * 0.05f,
                                 Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), new Vector3(taille * 1.2f, taille * 0.22f, taille * 0.9f));
        d.AddComponent<MeshCollider>().sharedMesh = m;
        d.layer = 0;
        PoserAuSol(d);
    }

    // Une forme ne doit jamais flotter : on la descend jusqu'au sable
    static void PoserAuSol(GameObject g)
    {
        Renderer r = g.GetComponent<Renderer>();
        if (r == null) return;
        float bas = r.bounds.min.y;
        if (bas > SOL - 0.05f) g.transform.position += Vector3.down * (bas - SOL + 0.15f);
    }

    void Rocher(Transform parent, Vector3 sol, float taille)
    {
        Mesh m = boules[Random.Range(0, boules.Count)];
        GameObject r = MeshObjet(parent, "Rocher", m, matRocher, sol + Vector3.up * taille * 0.15f,
                                 Quaternion.Euler(Random.Range(-15f, 15f), Random.Range(0f, 360f), Random.Range(-15f, 15f)),
                                 new Vector3(taille, taille * 0.7f, taille * 0.85f));
        r.AddComponent<MeshCollider>().sharedMesh = m;
        r.layer = 0;
        PoserAuSol(r);
    }

    // Laurier-rose (dans le lit des oueds) : buisson vert avec des fleurs roses
    void LaurierRose(Transform parent, Vector3 sol)
    {
        float t = Random.Range(0.9f, 1.6f);
        MeshObjet(parent, "Laurier-rose", boules[Random.Range(0, boules.Count)], matOlivier, sol + Vector3.up * t * 0.4f,
                  Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), new Vector3(t * 1.3f, t, t * 1.3f));
        for (int k = 0; k < 5; k++)
            Deco(parent, PrimitiveType.Sphere, "Fleurs", sol + new Vector3(Random.Range(-0.5f, 0.5f) * t, t * Random.Range(0.6f, 0.95f), Random.Range(-0.5f, 0.5f) * t),
                 Vector3.one * 0.22f, matFleurRose, Quaternion.identity);
    }

    Material MatLumineux(Color c, float force)
    {
        Material m = Mat(c);
        m.EnableKeyword("_EMISSION");
        if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", c * force);
        return m;
    }

    // ------------------------------------------------------------------ Arbres (maillages generes)

    // Formes reutilisees par plusieurs arbres (moins lourd pour Unity)
    List<Mesh> troncsPalmier = new List<Mesh>();
    List<Mesh> couronnesVertes = new List<Mesh>();
    List<Mesh> couronnesSeches = new List<Mesh>();
    List<Mesh> boules = new List<Mesh>();
    List<Mesh> formesDunes = new List<Mesh>();    // Phase 5 : dunes douces qui se fondent dans le sol
    List<Mesh> formesTalus = new List<Mesh>();    // Phase 5 : talus de sable arrondi (sater)
    Material matHendi, matFruitHendi, matBuisson, matBuissonSec;

    void PreparerFormes()
    {
        troncsPalmier.Clear(); couronnesVertes.Clear(); couronnesSeches.Clear(); boules.Clear();
        for (int k = 0; k < 4; k++)
        {
            troncsPalmier.Add(MeshTroncPalmier(Random.Range(0.4f, 1.6f)));
            couronnesVertes.Add(MeshCouronne(Random.Range(14, 19), false));
            couronnesSeches.Add(MeshCouronne(Random.Range(3, 6), true));
        }
        for (int k = 0; k < 8; k++) boules.Add(MeshBoule(k * 37 + graine, 0.35f));
        // (tirages a part : le reste du niveau ne change pas)
        formesDunes.Clear(); formesTalus.Clear();
        for (int k = 0; k < 6; k++) formesDunes.Add(MeshDune(new System.Random(graine * 31 + k * 7)));
        for (int k = 0; k < 4; k++) formesTalus.Add(MeshTalus(new System.Random(graine * 17 + k * 11)));

        matHendi      = Mat(new Color(0.40f, 0.55f, 0.34f));
        matFruitHendi = Mat(new Color(0.85f, 0.35f, 0.15f));
        matBuisson    = Mat(new Color(0.45f, 0.48f, 0.26f));
        matBuissonSec = Mat(new Color(0.62f, 0.56f, 0.34f));
    }

    void AjouterArbres(Transform racine, List<CheminRoute> chemins, float zFin, List<Vector2> depots)
    {
        if (!avecArbres) return;
        Transform arbres = new GameObject("Arbres").transform;
        arbres.SetParent(racine, false);

        for (int ic = 0; ic < chemins.Count; ic++)
        {
            CheminRoute c = chemins[ic];
            StyleRoute style = ic < voies.Count ? voies[ic].style : StyleRoute.Goudron;
            // Desert : peu d'arbres. Montagne : oliviers et hendi. Nationale : palmiers et oliveraies.
            float espacement = espacementArbres * (style == StyleRoute.Piste ? 3.5f : style == StyleRoute.Montagne ? 1.6f : 1f);
            float palmiers = style == StyleRoute.Montagne ? 0.15f : partPalmiers;
            float oliviers = style == StyleRoute.Piste ? 0.1f : style == StyleRoute.Montagne ? 0.55f : partOliviers;
            for (float s = 4f; s < c.Longueur; s += espacement * Random.Range(0.7f, 1.3f))
            {
                c.Evaluer(s, out Vector3 pos, out Vector3 tan);
                Vector3 droite = Vector3.Cross(Vector3.up, tan).normalized;
                float ySol = pos.y - SOL > 0.6f ? pos.y - 0.06f : SOL;   // sur la colline, ou sur le sable

                for (int cote = -1; cote <= 1; cote += 2)
                {
                    // Buissons au bord
                    if (Random.value < 0.6f * densiteBuissons)
                    {
                        Vector3 pb = pos + droite * cote * (c.largeur / 2f + 1.2f + Random.Range(0f, largeurAccotement - 2f));
                        if (pb.z > Z_DEBUT + 2f && pb.z < zFin - 2f && !DansDepot(pb.z, depots, 3f) && !TropPresDUneRoute(pb, chemins, 1f) && Libre(pb, 0.8f))
                            Buisson(arbres, new Vector3(pb.x, ySol, pb.z));
                    }

                    if (Random.value < 0.25f) continue;   // trous dans les rangees : plus naturel
                    float ecart = c.largeur / 2f + distanceArbres + Random.Range(0f, largeurAccotement - distanceArbres - 2f);
                    Vector3 p = pos + droite * cote * ecart + tan * Random.Range(-2f, 2f);
                    if (p.z < Z_DEBUT + 3f || p.z > zFin - 3f || DansDepot(p.z, depots, 4f)) continue;
                    if (TropPresDUneRoute(p, chemins, 2f) || !Libre(p, 2f)) continue;
                    p.y = ySol;

                    float r = Random.value;
                    if (r < palmiers) Palmier(arbres, p);
                    else if (r < palmiers + oliviers) Olivier(arbres, p);
                    else Hendi(arbres, p);
                }
            }
        }
    }

    static bool DansDepot(float z, List<Vector2> depots, float marge)
    {
        foreach (Vector2 d in depots) if (z > d.x - marge && z < d.y + marge) return true;
        return false;
    }

    bool TropPresDUneRoute(Vector3 p, List<CheminRoute> chemins, float marge)
    {
        foreach (CheminRoute c in chemins)
        {
            c.Projeter(p, out _, out float d);
            if (d < c.largeur / 2f + marge) return true;
        }
        return false;
    }

    // Palmier dattier : tronc courbe avec ecailles, palmes qui retombent, palmes seches, dattes
    void Palmier(Transform parent, Vector3 pied)
    {
        Transform arbre = new GameObject("Palmier").transform;
        arbre.SetParent(parent, false);
        arbre.SetPositionAndRotation(pied + Vector3.down * 0.3f, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));

        int v = Random.Range(0, troncsPalmier.Count);
        float hauteur = Random.Range(6f, 11f);
        Mesh tronc = troncsPalmier[v];
        float courbe = tronc.bounds.max.x - 0.22f;   // decalage du sommet (le tronc est penche vers +x)

        // Variete (Phase 5) : jeunes palmiers, vieux palmiers tres hauts, troncs un peu penches,
        // couronnes plus ou moins grosses, deux verts. Tirage a part : le reste du niveau ne bouge pas.
        System.Random alea = new System.Random(Mathf.RoundToInt(pied.x * 73.1f) ^ (Mathf.RoundToInt(pied.z * 19.7f) << 8) ^ graine);
        double age = alea.NextDouble();
        if (age < 0.18) hauteur = 3f + (float)alea.NextDouble() * 2.5f;            // jeune
        else if (age > 0.88) hauteur = 11f + (float)alea.NextDouble() * 2.5f;      // vieux et tres haut
        else hauteur *= 0.9f + (float)alea.NextDouble() * 0.2f;
        float echelleCouronne = Mathf.Lerp(0.85f, 1.25f, (float)alea.NextDouble()) * (hauteur < 5.5f ? 1.1f : 1f);
        float penche = ((float)alea.NextDouble() * 2f - 1f) * 5f;
        arbre.rotation = arbre.rotation * Quaternion.Euler(penche, 0f, ((float)alea.NextDouble() * 2f - 1f) * 3f);
        Material palme = alea.NextDouble() < 0.35 ? matPalmeClaire : matPalme;

        MeshObjet(arbre, "Tronc", tronc, matTronc, Vector3.zero, Quaternion.identity,
                  new Vector3(1f + (float)alea.NextDouble() * 0.25f, hauteur, 1f + (float)alea.NextDouble() * 0.25f));

        Vector3 sommet = new Vector3(courbe, hauteur, 0f);
        Quaternion tourne = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
        int vc = Random.Range(0, couronnesVertes.Count);
        float tirageCouronne = Random.Range(0.9f, 1.15f);   // garde le meme tirage qu'avant
        MeshObjet(arbre, "Palmes", couronnesVertes[vc], palme, sommet, tourne, Vector3.one * tirageCouronne * echelleCouronne);
        MeshObjet(arbre, "Palmes seches", couronnesSeches[vc], matDattes, sommet, tourne, Vector3.one * echelleCouronne);

        // Grappes de dattes
        int nbG = Random.Range(2, 5);
        for (int k = 0; k < nbG; k++)
        {
            Quaternion d = Quaternion.Euler(0f, k * 360f / nbG + Random.Range(-20f, 20f), 0f);
            Vector3 pg = sommet + d * Vector3.forward * 0.4f + Vector3.down * 0.55f;
            MeshObjet(arbre, "Dattes", boules[Random.Range(0, boules.Count)], matDattesMures, pg,
                      Quaternion.identity, new Vector3(0.38f, 0.55f, 0.38f));
        }
    }

    // Olivier : tronc tordu qui se divise en branches, feuillage gris-vert en touffes
    void Olivier(Transform parent, Vector3 pied)
    {
        Transform arbre = new GameObject("Olivier").transform;
        arbre.SetParent(parent, false);
        arbre.SetPositionAndRotation(pied + Vector3.down * 0.2f, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));

        float hTronc = Random.Range(1.0f, 1.6f);
        List<Vector3> c = new List<Vector3>();
        List<float> r = new List<float>();
        for (int i = 0; i <= 6; i++)
        {
            float t = i / 6f;
            c.Add(new Vector3(Mathf.Sin(t * 3f + pied.x) * 0.15f, t * hTronc, Mathf.Cos(t * 2.5f + pied.z) * 0.12f));
            r.Add(Mathf.Lerp(0.38f, 0.26f, t) * (1f + 0.15f * Mathf.Sin(t * 9f)));
        }
        MeshObjet(arbre, "Tronc", MeshTube(c, r, 7), matTroncFonce, Vector3.zero, Quaternion.identity, Vector3.one);

        Vector3 fourche = c[c.Count - 1];
        int nbB = Random.Range(3, 5);
        float rayon = Random.Range(2.0f, 2.8f);
        for (int b = 0; b < nbB; b++)
        {
            float ang = b * 360f / nbB + Random.Range(-25f, 25f);
            Vector3 dir = Quaternion.Euler(0f, ang, 0f) * Vector3.forward;
            Vector3 bout = fourche + dir * Random.Range(0.9f, 1.5f) + Vector3.up * Random.Range(1.0f, 1.8f);
            Vector3 milieu = (fourche + bout) / 2f + Vector3.up * 0.2f + dir * 0.1f;
            MeshObjet(arbre, "Branche", MeshTube(new List<Vector3> { fourche, milieu, bout },
                                                  new List<float> { 0.2f, 0.14f, 0.08f }, 6),
                      matTroncFonce, Vector3.zero, Quaternion.identity, Vector3.one);

            // Touffes de feuillage autour du bout de la branche
            int nbT = Random.Range(3, 5);
            for (int t = 0; t < nbT; t++)
            {
                Vector3 pt = bout + new Vector3(Random.Range(-0.6f, 0.6f), Random.Range(-0.2f, 0.6f), Random.Range(-0.6f, 0.6f));
                float taille = Random.Range(1.1f, 1.7f) * rayon / 2.4f;
                MeshObjet(arbre, "Feuillage", boules[Random.Range(0, boules.Count)], (t + b) % 3 == 0 ? matOlivierClair : matOlivier,
                          pt, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), new Vector3(taille, taille * 0.7f, taille));
            }
        }
    }

    // Figuier de Barbarie (hendi) : raquettes plates empilees avec quelques fruits
    void Hendi(Transform parent, Vector3 pied)
    {
        Transform arbre = new GameObject("Hendi").transform;
        arbre.SetParent(parent, false);
        arbre.SetPositionAndRotation(pied, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));

        int nbBase = Random.Range(3, 6);
        for (int k = 0; k < nbBase; k++)
        {
            float ang = k * 360f / nbBase + Random.Range(-20f, 20f);
            Quaternion rot = Quaternion.Euler(Random.Range(-15f, 15f), ang, Random.Range(-20f, 20f));
            Vector3 p1 = rot * new Vector3(0f, 0.45f, 0.15f);
            Deco(arbre, PrimitiveType.Sphere, "Raquette", arbre.position + arbre.rotation * p1,
                 new Vector3(0.55f, 0.8f, 0.12f), matHendi, arbre.rotation * rot);

            // Deuxieme et troisieme etages
            Vector3 p2 = p1 + rot * new Vector3(Random.Range(-0.25f, 0.25f), 0.65f, 0f);
            Quaternion rot2 = rot * Quaternion.Euler(0f, Random.Range(-30f, 30f), Random.Range(-35f, 35f));
            Deco(arbre, PrimitiveType.Sphere, "Raquette", arbre.position + arbre.rotation * p2,
                 new Vector3(0.48f, 0.7f, 0.11f), matHendi, arbre.rotation * rot2);
            if (Random.value < 0.6f)
            {
                Vector3 p3 = p2 + rot2 * new Vector3(Random.Range(-0.2f, 0.2f), 0.55f, 0f);
                Quaternion rot3 = rot2 * Quaternion.Euler(0f, 0f, Random.Range(-35f, 35f));
                Deco(arbre, PrimitiveType.Sphere, "Raquette", arbre.position + arbre.rotation * p3,
                     new Vector3(0.4f, 0.58f, 0.1f), matHendi, arbre.rotation * rot3);
                // Fruits (karmous el hendi) sur le bord
                for (int f = -1; f <= 1; f++)
                    Deco(arbre, PrimitiveType.Sphere, "Fruit", arbre.position + arbre.rotation * (p3 + rot3 * new Vector3(f * 0.12f, 0.3f, 0f)),
                         new Vector3(0.08f, 0.11f, 0.08f), matFruitHendi, Quaternion.identity);
            }
        }
    }

    void Buisson(Transform parent, Vector3 p)
    {
        float t = Random.Range(0.5f, 1.2f);
        MeshObjet(parent, "Buisson", boules[Random.Range(0, boules.Count)], Random.value < 0.5f ? matBuisson : matBuissonSec,
                  p + Vector3.up * t * 0.15f, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f), new Vector3(t, t * 0.55f, t));
    }

    // ------------------------------------------------------------------ Generation des maillages

    // Tronc de palmier : hauteur 1 (on l'etire), penche, avec des ecailles (anneaux)
    Mesh MeshTroncPalmier(float courbe)
    {
        List<Vector3> c = new List<Vector3>();
        List<float> r = new List<float>();
        int n = 40;
        for (int i = 0; i <= n; i++)
        {
            float t = (float)i / n;
            c.Add(new Vector3(courbe * t * t, t, 0f));
            float ecaille = 1f + 0.12f * Mathf.Abs(Mathf.Sin(t * Mathf.PI * 22f));
            float evase = 1f + 0.5f * Mathf.Max(0f, 0.08f - t) / 0.08f;   // pied plus large
            r.Add(Mathf.Lerp(0.3f, 0.22f, t) * ecaille * evase);
        }
        return MeshTube(c, r, 9);
    }

    // Tube le long d'une courbe (troncs, branches)
    Mesh MeshTube(List<Vector3> centres, List<float> rayons, int cotes)
    {
        List<Vector3> v = new List<Vector3>();
        List<int> tri = new List<int>();
        int n = centres.Count;
        for (int i = 0; i < n; i++)
        {
            Vector3 tan = i < n - 1 ? centres[i + 1] - centres[i] : centres[i] - centres[i - 1];
            if (tan.sqrMagnitude < 1e-8f) tan = Vector3.up;
            tan.Normalize();
            Vector3 ax = Vector3.Cross(tan, Mathf.Abs(tan.y) < 0.95f ? Vector3.up : Vector3.right).normalized;
            Vector3 ay = Vector3.Cross(ax, tan).normalized;
            for (int k = 0; k <= cotes; k++)
            {
                float a = k * Mathf.PI * 2f / cotes;
                v.Add(centres[i] + (ax * Mathf.Cos(a) + ay * Mathf.Sin(a)) * rayons[i]);
            }
        }
        int ligne = cotes + 1;
        for (int i = 0; i < n - 1; i++)
            for (int k = 0; k < cotes; k++)
            {
                int a = i * ligne + k, b = a + 1, c = a + ligne, d = c + 1;
                tri.Add(a); tri.Add(c); tri.Add(b);
                tri.Add(b); tri.Add(c); tri.Add(d);
            }
        // Bouchon en haut
        int centreHaut = v.Count;
        v.Add(centres[n - 1]);
        for (int k = 0; k < cotes; k++)
        {
            int a = (n - 1) * ligne + k;
            tri.Add(a); tri.Add(a + 1); tri.Add(centreHaut);
        }
        return Finir(v, tri, "Tube");
    }

    // Couronne de palmes : chaque palme = une tige qui monte puis retombe, avec des folioles
    Mesh MeshCouronne(int nbPalmes, bool seches)
    {
        List<Vector3> v = new List<Vector3>();
        List<int> tri = new List<int>();
        for (int k = 0; k < nbPalmes; k++)
        {
            float yaw = k * 360f / nbPalmes + Random.Range(-12f, 12f);
            Vector3 dirH = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            float L = seches ? Random.Range(2.2f, 2.8f) : Random.Range(2.8f, 3.8f);
            float elev = seches ? Random.Range(-70f, -50f) : Random.Range(-5f, 45f);
            float tombe = seches ? 0.1f : Random.Range(0.5f, 0.9f);
            float e = elev * Mathf.Deg2Rad;

            int pas = 14;
            Vector3 prec = Vector3.zero;
            for (int i = 1; i <= pas; i++)
            {
                float s = (float)i / pas;
                Vector3 p = dirH * (L * s * Mathf.Cos(e)) + Vector3.up * (L * s * Mathf.Sin(e) - tombe * L * s * s);
                Vector3 tan = (p - prec).normalized;
                Vector3 cote = Vector3.Cross(Vector3.up, tan).normalized;
                if (cote.sqrMagnitude < 0.01f) cote = Vector3.Cross(Vector3.forward, tan).normalized;

                // Tige
                Triangle(v, tri, prec + cote * 0.03f, prec - cote * 0.03f, p);

                // Folioles des deux cotes
                if (s > 0.12f)
                {
                    float lf = (seches ? 0.35f : 0.75f) * (1f - 0.55f * s);
                    for (int c = -1; c <= 1; c += 2)
                    {
                        Vector3 df = (cote * c * 0.75f + tan * 0.45f + Vector3.down * (seches ? 0.6f : 0.35f)).normalized;
                        Vector3 base1 = Vector3.Lerp(prec, p, 0.2f);
                        Vector3 base2 = Vector3.Lerp(prec, p, 0.6f);
                        Triangle(v, tri, base1, base2, base1 + df * lf);
                        Vector3 base3 = Vector3.Lerp(prec, p, 0.55f);
                        Triangle(v, tri, base3, p, base3 + df * lf * 0.95f);
                    }
                }
                prec = p;
            }
        }
        return Finir(v, tri, "Couronne");
    }

    // Triangle visible des deux cotes
    static void Triangle(List<Vector3> v, List<int> tri, Vector3 a, Vector3 b, Vector3 c)
    {
        int i = v.Count;
        v.Add(a); v.Add(b); v.Add(c);
        tri.Add(i); tri.Add(i + 1); tri.Add(i + 2);
        v.Add(a); v.Add(b); v.Add(c);
        tri.Add(i + 3); tri.Add(i + 5); tri.Add(i + 4);
    }

    // Boule bosselee (feuillage, buissons, dattes)
    // Talus de sable visible (Phase 5) : forme arrondie, sans bords droits, qui s'enfonce un peu dans le sol
    void TalusVisible(Transform parent, Vector3 piedMilieu, Quaternion rot, float longueur, int n)
    {
        if (formesTalus.Count == 0) return;
        int k = ((n % formesTalus.Count) + formesTalus.Count) % formesTalus.Count;
        float h = 2.6f + (k % 2) * 0.3f;
        GameObject g = new GameObject("Talus");
        g.transform.SetParent(parent, false);
        g.transform.SetPositionAndRotation(new Vector3(piedMilieu.x, SOL - 0.12f, piedMilieu.z), rot);
        g.transform.localScale = new Vector3(8f, h, longueur);
        g.AddComponent<MeshFilter>().sharedMesh = formesTalus[k];
        g.AddComponent<MeshRenderer>().sharedMaterial = matSable;
        g.AddComponent<MeshCollider>().sharedMesh = formesTalus[k];   // on monte un peu sur la pente, le bloc invisible arrete
        g.layer = 0;
    }

    // Talus : profil en cloche sur la largeur, crete qui ondule, bouts arrondis (les morceaux se chevauchent de 4 m)
    static Mesh MeshTalus(System.Random alea)
    {
        int nx = 12, nz = 10;
        float p1 = (float)alea.NextDouble() * 6.28f, p2 = (float)alea.NextDouble() * 6.28f;
        List<Vector3> v = new List<Vector3>();
        List<int> tri = new List<int>();
        for (int j = 0; j <= nz; j++)
        {
            float t = (float)j / nz;
            float bout = Mathf.Sin(Mathf.PI * t);                       // 0 aux deux bouts
            float crete = 1f + bout * 0.12f * Mathf.Sin(t * 9f + p1);   // la crete ondule
            float decal = bout * 0.06f * Mathf.Sin(t * 6f + p2);        // et serpente un peu
            for (int i = 0; i <= nx; i++)
            {
                float x = (float)i / nx - 0.5f;
                float q = Mathf.Clamp01(1f - Mathf.Pow((x - decal) * 2f, 2f));
                float fin = Mathf.Clamp01(Mathf.Min(t, 1f - t) / 0.12f);   // les bouts descendent : pas de face coupee
                fin = fin * fin * (3f - 2f * fin);
                float y = q * q * (3f - 2f * q) * crete * fin;            // cloche douce, pente nulle au pied
                v.Add(new Vector3(x, y, t - 0.5f));
            }
        }
        for (int j = 0; j < nz; j++)
            for (int i = 0; i < nx; i++)
            {
                int a = j * (nx + 1) + i, b = a + 1, c = a + nx + 1, d = c + 1;
                tri.Add(a); tri.Add(c); tri.Add(b);
                tri.Add(b); tri.Add(c); tri.Add(d);
            }
        return Finir(v, tri, "Talus");
    }

    // Dune : bord a hauteur 0 (elle se fond dans le sable), cote au vent long et doux, cote abrite plus raide
    static Mesh MeshDune(System.Random alea)
    {
        int n = 14;
        float creteX = 0.15f + (float)alea.NextDouble() * 0.25f;
        float p1 = (float)alea.NextDouble() * 6.28f;
        List<Vector3> v = new List<Vector3>();
        List<int> tri = new List<int>();
        for (int j = 0; j <= n; j++)
            for (int i = 0; i <= n; i++)
            {
                float u = (float)i / n * 2f - 1f, w = (float)j / n * 2f - 1f;
                float uu = u < creteX ? (u - creteX) / (1f + creteX) : (u - creteX) / (1f - creteX) * 1.6f;
                float r = Mathf.Sqrt(uu * uu + w * w * (1f + 0.15f * Mathf.Sin(u * 3f + p1)));
                float q = Mathf.Clamp01(1f - r);
                float y = q * q * (3f - 2f * q);
                v.Add(new Vector3(u * 0.5f, y, w * 0.5f));
            }
        for (int j = 0; j < n; j++)
            for (int i = 0; i < n; i++)
            {
                int a = j * (n + 1) + i, b = a + 1, c = a + n + 1, d = c + 1;
                tri.Add(a); tri.Add(c); tri.Add(b);
                tri.Add(b); tri.Add(c); tri.Add(d);
            }
        return Finir(v, tri, "Dune");
    }

    Mesh MeshBoule(int graineBoule, float bosses)
    {
        List<Vector3> v = new List<Vector3>();
        List<int> tri = new List<int>();
        int lon = 12, lat = 8;
        float o1 = (graineBoule * 13.37f) % 100f, o2 = (graineBoule * 7.91f) % 100f;
        for (int j = 0; j <= lat; j++)
        {
            float phi = Mathf.PI * j / lat;
            for (int i = 0; i <= lon; i++)
            {
                float th = 2f * Mathf.PI * (i % lon) / lon;
                Vector3 d = new Vector3(Mathf.Sin(phi) * Mathf.Cos(th), Mathf.Cos(phi), Mathf.Sin(phi) * Mathf.Sin(th));
                float bruit = Mathf.PerlinNoise(d.x * 1.8f + o1, d.y * 1.8f + o2) + Mathf.PerlinNoise(d.z * 1.8f + o2, d.y * 1.8f + o1) - 1f;
                float rr = 0.5f * (1f + bosses * bruit);
                Vector3 p = d * rr;
                if (p.y < -0.25f) p.y = -0.25f + (p.y + 0.25f) * 0.3f;   // dessous un peu aplati
                v.Add(p);
            }
        }
        for (int j = 0; j < lat; j++)
            for (int i = 0; i < lon; i++)
            {
                int a = j * (lon + 1) + i, b = a + 1, c = a + lon + 1, d = c + 1;
                tri.Add(a); tri.Add(b); tri.Add(c);
                tri.Add(b); tri.Add(d); tri.Add(c);
            }
        return Finir(v, tri, "Boule");
    }

    static Mesh Finir(List<Vector3> v, List<int> tri, string nom)
    {
        Mesh m = new Mesh { name = nom };
        if (v.Count > 65000) m.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        m.SetVertices(v);
        m.SetTriangles(tri, 0);
        m.RecalculateNormals();
        // Coordonnees de texture "en boite" (selon l'orientation de chaque point) pour les textures de RenduRealiste
        Vector3[] normales = m.normals;
        List<Vector2> uv = new List<Vector2>(v.Count);
        for (int i = 0; i < v.Count; i++)
        {
            Vector3 n = normales[i], p = v[i] * 3f;
            float ax = Mathf.Abs(n.x), ay = Mathf.Abs(n.y), az = Mathf.Abs(n.z);
            if (ay >= ax && ay >= az) uv.Add(new Vector2(p.x, p.z));
            else if (ax >= az) uv.Add(new Vector2(p.z, p.y));
            else uv.Add(new Vector2(p.x, p.y));
        }
        m.SetUVs(0, uv);
        m.RecalculateTangents();
        m.RecalculateBounds();
        return m;
    }

    GameObject MeshObjet(Transform parent, string nom, Mesh mesh, Material mat, Vector3 posLocale, Quaternion rotLocale, Vector3 echelle)
    {
        GameObject go = new GameObject(nom);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = posLocale;
        go.transform.localRotation = rotLocale;
        go.transform.localScale = echelle;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        go.layer = 2;
        return go;
    }

    // Objet de decor en coordonnees du monde, sans collision
    GameObject Deco(Transform parent, PrimitiveType type, string nom, Vector3 position, Vector3 taille, Material mat, Quaternion rotation)
    {
        GameObject go = Prim(parent, type, nom, position, taille, mat, rotation);
        Collider col = go.GetComponent<Collider>();
        if (col != null)
        {
            col.enabled = false;
            if (Application.isPlaying) Destroy(col); else DestroyImmediate(col);
        }
        go.layer = 2;
        return go;
    }

    // ------------------------------------------------------------------ Vehicules

    PoliceChasseur CreerVoiturePolice(Transform parent, CheminRoute chemin, float s, float lateral, int points,
                                      int niveauMin, bool barrage)
    {
        GameObject voiture = new GameObject("Voiture police");
        voiture.transform.SetParent(parent, false);
        voiture.layer = 2;

        // Zone de contact (si elle touche le joueur : arrestation)
        BoxCollider bc = voiture.AddComponent<BoxCollider>();
        bc.isTrigger = true;
        bc.center = new Vector3(0f, 0.8f, 0f);
        bc.size = new Vector3(2f, 1.6f, 4.5f);

        Rigidbody rb = voiture.AddComponent<Rigidbody>();
        rb.isKinematic = true;

        Visuel(voiture.transform, PrimitiveType.Cube, "Caisse", new Vector3(0f, 0.75f, 0f), new Vector3(2f, 1.1f, 4.5f), matPolice, Quaternion.identity);
        Visuel(voiture.transform, PrimitiveType.Cube, "Bande", new Vector3(0f, 0.75f, 0f), new Vector3(2.02f, 0.25f, 3.8f), matBlanc, Quaternion.identity);
        Visuel(voiture.transform, PrimitiveType.Cube, "Toit", new Vector3(0f, 1.5f, -0.3f), new Vector3(1.7f, 0.4f, 2.2f), matBlanc, Quaternion.identity);
        Visuel(voiture.transform, PrimitiveType.Cube, "Gyrophare", new Vector3(0f, 1.8f, -0.3f), new Vector3(0.9f, 0.2f, 0.4f), matRadar, Quaternion.identity);
        Roues(voiture.transform);

        GameObject lumiere = new GameObject("Sirene");
        lumiere.transform.SetParent(voiture.transform, false);
        lumiere.transform.localPosition = new Vector3(0f, 2.4f, 0f);
        Light l = lumiere.AddComponent<Light>();
        l.type = LightType.Point;
        l.range = 14f;
        l.intensity = 5f;
        l.color = Color.red;
        l.enabled = false;

        PoliceChasseur pc = voiture.AddComponent<PoliceChasseur>();
        pc.chemin = chemin;
        pc.s = s;
        pc.lateral = lateral;
        pc.vitesseMax = vitessePolice;
        pc.points = points;
        pc.sirene = l;
        pc.niveauMin = niveauMin;
        pc.seulementSiForce = barrage;
        if (barrage)
        {
            // Au barrage, la voiture est un vrai obstacle (on ne passe pas a travers)
            GameObject corps = new GameObject("Corps solide");
            corps.transform.SetParent(voiture.transform, false);
            BoxCollider solide = corps.AddComponent<BoxCollider>();
            solide.center = new Vector3(0f, 0.8f, 0f);
            solide.size = new Vector3(2f, 1.5f, 4.5f);
            pc.corpsSolide = solide;
        }

        chemin.Evaluer(s, out Vector3 pos, out Vector3 tan);
        voiture.transform.SetPositionAndRotation(pos + Vector3.Cross(Vector3.up, tan).normalized * lateral,
                                                 Quaternion.LookRotation(tan, Vector3.up));
        return pc;
    }

    void CreerRival(Transform parent, CheminRoute chemin, string nom, Color couleur, float vitesse, float lateral)
    {
        GameObject r = new GameObject(nom);
        r.transform.SetParent(parent, false);
        r.layer = 2;

        BoxCollider bc = r.AddComponent<BoxCollider>();
        bc.isTrigger = true;   // ne pousse jamais le joueur en l'air
        bc.center = new Vector3(0f, 0.8f, 0f);
        bc.size = new Vector3(2f, 1.6f, 4.6f);

        Rigidbody rb = r.AddComponent<Rigidbody>();
        rb.isKinematic = true;

        Material mc = Mat(couleur);
        Visuel(r.transform, PrimitiveType.Cube, "Caisse", new Vector3(0f, 0.65f, 0f), new Vector3(2f, 0.7f, 4.6f), mc, Quaternion.identity);
        Visuel(r.transform, PrimitiveType.Cube, "Cabine", new Vector3(0f, 1.35f, 1.0f), new Vector3(1.8f, 0.8f, 1.6f), mc, Quaternion.identity);
        Visuel(r.transform, PrimitiveType.Cube, "Bache", new Vector3(0f, 1.3f, -1.1f), new Vector3(1.9f, 0.7f, 2.3f), matBache, Quaternion.identity);
        Roues(r.transform);

        RivalContrebandier rc = r.AddComponent<RivalContrebandier>();
        rc.chemin = chemin;
        rc.nom = nom;
        rc.vitesseBase = vitesse;
        rc.s = 1f;
        rc.lateral = lateral;

        chemin.Evaluer(1f, out Vector3 pos, out Vector3 tan);
        r.transform.SetPositionAndRotation(pos + Vector3.Cross(Vector3.up, tan).normalized * lateral,
                                           Quaternion.LookRotation(tan, Vector3.up));
    }

    void Roues(Transform voiture)
    {
        for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
                Visuel(voiture, PrimitiveType.Cylinder, "Roue", new Vector3(x * 0.95f, 0.35f, z * 1.4f),
                       new Vector3(0.7f, 0.12f, 0.7f), matNoir, Quaternion.Euler(0f, 0f, 90f));
    }

    void PreparerJoueur(Vector3 depart)
    {
        VoitureController vc = FindAnyObjectByType<VoitureController>();
        if (vc == null) return;
        vc.transform.SetPositionAndRotation(depart, Quaternion.identity);
        if (vc.forceMoteur < 2500f) vc.forceMoteur = 2500f;   // assez de force pour les montees
        if (vc.GetComponent<StabiliteVoiture>() == null) vc.gameObject.AddComponent<StabiliteVoiture>();
        if (vc.GetComponent<PoussiereVoiture>() == null) vc.gameObject.AddComponent<PoussiereVoiture>();
        if (GetComponent<OptionsJeu>() == null) gameObject.AddComponent<OptionsJeu>();   // les cases a cocher des idees
#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(vc);
        UnityEditor.EditorUtility.SetDirty(vc.gameObject);
#endif
    }

    // ------------------------------------------------------------------ Outils

    // Couleurs : palette de la charte (ART_DIRECTION_BIBLE.md) - sable D9B887, terre B98A60, beige E8DCC5,
    // asphalte C6B9A2, vert olive 657451, bleu tunisien. Pas de couleurs trop saturees.
    // Le 2e parametre dit a RenduRealiste quelle texture poser (grain du sable, asphalte, crepi...).
    void CreerMateriaux()
    {
        matSol        = MatR(new Color(0.85f, 0.72f, 0.53f), RenduRealiste.Surface.Sable);     // sable D9B887
        matDepart     = MatR(new Color(0.66f, 0.63f, 0.58f), RenduRealiste.Surface.Beton);     // beton des depots
        matMurHangar  = MatR(new Color(0.88f, 0.85f, 0.78f), RenduRealiste.Surface.Crepi);
        matTole       = MatR(new Color(0.55f, 0.56f, 0.53f), RenduRealiste.Surface.Tole);
        matPorte      = Mat(new Color(0.30f, 0.37f, 0.42f));
        matEnseigne   = Mat(new Color(0.52f, 0.17f, 0.13f));
        matBois       = MatR(new Color(0.56f, 0.43f, 0.29f), RenduRealiste.Surface.Bois);
        matFutBleu    = Mat(new Color(0.16f, 0.32f, 0.56f));
        matFutRouge   = Mat(new Color(0.62f, 0.18f, 0.13f));
        matArrivee    = Mat(new Color(0.25f, 0.60f, 0.30f));
        matPolice     = Mat(new Color(0.10f, 0.25f, 0.85f));
        matRadar      = Mat(new Color(0.90f, 0.10f, 0.10f));
        matTerre      = MatR(new Color(0.77f, 0.62f, 0.46f), RenduRealiste.Surface.Terre);     // terre B98A60 eclaircie (sous le soleil bas elle virait au rouge-brun)
        matMuret      = MatR(new Color(0.74f, 0.72f, 0.68f), RenduRealiste.Surface.Beton);
        matBlanc      = Mat(new Color(0.92f, 0.91f, 0.88f));
        matOued       = MatR(new Color(0.84f, 0.76f, 0.59f), RenduRealiste.Surface.Sable);
        matEau        = Mat(new Color(0.24f, 0.40f, 0.50f));
        matNoir       = Mat(new Color(0.08f, 0.08f, 0.08f));
        matBache      = Mat(new Color(0.34f, 0.36f, 0.29f));
        matTronc      = MatR(new Color(0.47f, 0.39f, 0.30f), RenduRealiste.Surface.Ecorce);    // tronc de palmier
        matTroncFonce = MatR(new Color(0.34f, 0.29f, 0.23f), RenduRealiste.Surface.Ecorce);    // tronc d'olivier
        matPalme      = MatR(new Color(0.40f, 0.45f, 0.31f), RenduRealiste.Surface.Feuillage); // vert olive 657451
        matPalmeClaire= MatR(new Color(0.49f, 0.52f, 0.36f), RenduRealiste.Surface.Feuillage);
        matDattes     = MatR(new Color(0.62f, 0.52f, 0.35f), RenduRealiste.Surface.Feuillage); // palmes seches
        matDattesMures= Mat(new Color(0.55f, 0.31f, 0.13f));       // grappes de dattes
        matOlivier    = MatR(new Color(0.42f, 0.46f, 0.35f), RenduRealiste.Surface.Feuillage); // feuillage gris-vert
        matOlivierClair = MatR(new Color(0.53f, 0.56f, 0.44f), RenduRealiste.Surface.Feuillage);

        // Routes et desert
        matRapiecage  = MatR(new Color(0.22f, 0.22f, 0.22f), RenduRealiste.Surface.Asphalte);  // goudron rapiece, plus sombre
        matLigne      = Mat(new Color(0.82f, 0.80f, 0.72f));       // peinture usee
        matSable      = MatR(new Color(0.85f, 0.75f, 0.60f), RenduRealiste.Surface.Sable);
        matOrniere    = MatR(new Color(0.58f, 0.45f, 0.32f), RenduRealiste.Surface.Terre);
        matGalet      = MatR(new Color(0.72f, 0.69f, 0.62f), RenduRealiste.Surface.Gravier);
        matGravier    = MatR(new Color(0.66f, 0.61f, 0.54f), RenduRealiste.Surface.Gravier);
        matColline    = MatR(new Color(0.81f, 0.68f, 0.51f), RenduRealiste.Surface.Terre);
        matRocher     = MatR(new Color(0.62f, 0.52f, 0.42f), RenduRealiste.Surface.Roche);
        matPierreRouge= Mat(new Color(0.68f, 0.16f, 0.12f));
        matBasCote    = new[] { MatR(new Color(0.80f, 0.67f, 0.50f), RenduRealiste.Surface.Sable),
                                MatR(new Color(0.80f, 0.67f, 0.51f), RenduRealiste.Surface.Piste),
                                MatR(new Color(0.68f, 0.62f, 0.54f), RenduRealiste.Surface.Gravier) };
        matFleurRose  = Mat(new Color(0.86f, 0.50f, 0.62f));

        // Villages : murs chaules (beige E8DCC5, blanc casse, ocre), soubassement, portes bleues
        matMursMaison = new[] { MatR(new Color(0.94f, 0.93f, 0.89f), RenduRealiste.Surface.Crepi),
                                MatR(new Color(0.91f, 0.86f, 0.77f), RenduRealiste.Surface.Crepi),
                                MatR(new Color(0.85f, 0.74f, 0.60f), RenduRealiste.Surface.Crepi),
                                MatR(new Color(0.68f, 0.64f, 0.60f), RenduRealiste.Surface.Beton) };   // la derniere : pas finie (briques grises)
        matSoubassement = MatR(new Color(0.58f, 0.52f, 0.45f), RenduRealiste.Surface.Beton);
        matBleuTunisie= Mat(new Color(0.12f, 0.40f, 0.68f));
        matVertPorte  = Mat(new Color(0.14f, 0.40f, 0.28f));
        matFenetreAllumee = MatLumineux(new Color(1f, 0.82f, 0.45f), 1.6f);
        matNeonVert   = MatLumineux(new Color(0.1f, 1f, 0.35f), 2.5f);
        matEnseigneVerte = MatLumineux(new Color(0.05f, 0.55f, 0.25f), 1.2f);
        matAuvent     = Mat(new Color(0.72f, 0.32f, 0.22f));       // toile terre cuite (plus rouge vif)
        matEssence    = Mat(new Color(0.88f, 0.72f, 0.18f));
        matBleuPanneau= Mat(new Color(0.10f, 0.28f, 0.60f));
        matPeau       = Mat(new Color(0.70f, 0.50f, 0.36f));
        matHabits     = new[] { Mat(new Color(0.45f, 0.33f, 0.22f)), Mat(new Color(0.82f, 0.78f, 0.68f)),
                                Mat(new Color(0.32f, 0.33f, 0.36f)), Mat(new Color(0.22f, 0.27f, 0.40f)) };
        matLaine      = Mat(new Color(0.88f, 0.85f, 0.76f));
        matChameau    = Mat(new Color(0.70f, 0.52f, 0.32f));
        matRouille    = MatR(new Color(0.48f, 0.28f, 0.16f), RenduRealiste.Surface.Tole);
        matChaux      = MatR(new Color(0.95f, 0.94f, 0.91f), RenduRealiste.Surface.Crepi);   // mosquee, marabout
        matEncadrement= MatR(new Color(0.82f, 0.76f, 0.66f), RenduRealiste.Surface.Beton);
        matEnseigneBoutique = Mat(new Color(0.16f, 0.36f, 0.24f));
    }

    // Materiau d'une route. Si la couleur est encore celle d'origine, on prend la couleur de la charte
    // (si tu as choisi ta propre couleur dans l'Inspector, on la garde).
    Material MatVoie(Voie v)
    {
        Color c = v.couleur;
        RenduRealiste.Surface s = RenduRealiste.Surface.Asphalte;
        if (v.style == StyleRoute.Goudron)
        {
            // Asphalte C6B9A2 (goudron eclairci par le soleil), un peu assombri pour se detacher du sable
            if (Proche(c, new Color(0.27f, 0.27f, 0.28f)) || Proche(c, new Color(0.25f, 0.25f, 0.27f)))
                c = new Color(0.78f, 0.73f, 0.64f) * 0.62f;
        }
        else if (v.style == StyleRoute.Piste)
        {
            s = RenduRealiste.Surface.Piste;
            if (Proche(c, new Color(0.66f, 0.50f, 0.32f))) c = new Color(0.73f, 0.58f, 0.42f);   // terre B98A60 eclaircie
        }
        else
        {
            s = RenduRealiste.Surface.Gravier;
            if (Proche(c, new Color(0.52f, 0.47f, 0.40f))) c = new Color(0.60f, 0.55f, 0.48f);
        }
        c.a = 1f;
        return MatR(c, s);
    }

    static bool Proche(Color a, Color b)
    {
        return Mathf.Abs(a.r - b.r) < 0.02f && Mathf.Abs(a.g - b.g) < 0.02f && Mathf.Abs(a.b - b.b) < 0.02f;
    }

    Material MatR(Color c, RenduRealiste.Surface s) { return RenduRealiste.Role(Mat(c), s); }

    // Objet decoratif sans collision, place en coordonnees locales
    GameObject Visuel(Transform parent, PrimitiveType type, string nom, Vector3 localPos, Vector3 taille, Material mat, Quaternion localRot)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = nom;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = localRot;
        go.transform.localScale = taille;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        go.GetComponent<Collider>().enabled = false;
        go.layer = 2;
        return go;
    }

    GameObject Bloc(Transform parent, string nom, Vector3 position, Vector3 taille, Material mat,
                    Vector3 rotation = default)
    {
        return Prim(parent, PrimitiveType.Cube, nom, position, taille, mat, Quaternion.Euler(rotation));
    }

    GameObject Bloc(Transform parent, string nom, Vector3 position, Vector3 taille, Material mat, Quaternion rotation)
    {
        return Prim(parent, PrimitiveType.Cube, nom, position, taille, mat, rotation);
    }

    GameObject Prim(Transform parent, PrimitiveType type, string nom, Vector3 position, Vector3 taille,
                    Material mat, Quaternion rotation)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = nom;
        go.transform.SetParent(parent, false);
        go.transform.SetPositionAndRotation(position, rotation);
        go.transform.localScale = taille;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go;
    }

    Material Mat(Color c)
    {
        Shader s = Shader.Find("Universal Render Pipeline/Lit");
        if (s == null) s = Shader.Find("Standard");
        Material m = new Material(s);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        m.color = c;
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.25f);   // plus de plastique brillant
        return m;
    }
}
