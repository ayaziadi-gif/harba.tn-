using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

// Contrebande Tunisie - L'INTRODUCTION JOUABLE (version 4)
// Le pick-up est cache sous une BACHE, dans un abri en palmes (la cachette), a 3 h du matin.
//   1. Ecran noir : "Ben Guerdane, 3 h du matin"
//   2. Plan de grue au-dessus de la cachette : CONTREBANDE
//   3. LE GROUPE : le telephone vibre, les messages arrivent UN PAR UN, en grand au milieu de l'ecran
//      (comme dans les series), avec la traduction en francais dessous
//   4. A TOI : E = tirer la bache
//   5. A TOI : E = arracher la plaque
//   6. A TOI : LA RADIO. Molette (ou fleches) = changer de station, ENTREE = choisir. On l'entend tout de suite.
//      La station choisie est la musique de toute la route.
//   7. A TOI : Z (ou fleche haut) = demarrer. Phares eteints.
//   8. La carte "TA MISSION" + YALLA !
// ESPACE = tout passer. Les textes : blancs avec contour noir, grands.
// L'ancienne introduction (le the) existe toujours : GenerateurRoutes -> Options Jeu -> Introduction
// -> decoche "Intro Courte". Lancee par GestionMissions : rien a placer dans la scene.
public class IntroCinema : MonoBehaviour
{
    public static bool EnCours { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reinitialiser() { EnCours = false; }

    // Les infos de la nuit (route, barrages, police). Donne par GestionMissions.
    public GroupeDiscussion.InfosDepart Infos;

    VoitureController voiture;
    ApparenceVoiture apparence;
    AmbianceThe groupe;
    System.Action quandFini;
    Camera camJeu, cam;
    Light soleil;
    float intensiteSoleil, ambianceAvant = 1f;
    Color couleurSoleil;
    float t;
    int planActuel = -1;
    bool fini;

    // les plans
    const int NOIR = 0, TITRE = 1, GROUPE = 2, BACHE = 3, PLAQUE = 4, RADIO = 5, DEMARRER = 6, MISSION = 7;
    const int NOMBRE_PLANS = 8;
    const float DUREE_MESSAGE = 2.8f;
    const float ATTENTE = 0.6f;   // dans les plans "a toi", le film s'arrete ici tant que le joueur n'a pas appuye
    static readonly float[] durees = { 3.5f, 3f, 4 * DUREE_MESSAGE, ATTENTE + 1.6f, ATTENTE + 5f, ATTENTE + 0.8f, ATTENTE + 2.6f, 5f };
    static readonly bool[] aToi = { false, false, false, true, true, true, true, false };
    float[] debuts;
    float DUREE;
    readonly bool[] fait = new bool[NOMBRE_PLANS];

    Personnage heros;
    Transform telephone, autoradio, bache, abri;
    Vector3 bacheDepart;
    string nom = "Zgaw";
    bool plaqueArriereEnlevee, plaqueAvantEnlevee, monte;
    int dernierMessage = -1;
    int station = 1;

    // Un message du groupe (en tunisien + la traduction en francais)
    class Msg { public string auteur, texte, fr; public Color couleur; public bool moi; }
    readonly List<Msg> messages = new List<Msg>();

    struct Texte { public string titre, phrase, tunisien; }


    public void Jouer(VoitureController v, ApparenceVoiture app, AmbianceThe the, System.Action fin)
    {
        voiture = v;
        apparence = app;
        groupe = the;
        quandFini = fin;
        EnCours = true;
        debuts = new float[NOMBRE_PLANS];
        float d = 0f;
        for (int i = 0; i < NOMBRE_PLANS; i++) { debuts[i] = d; d += durees[i]; }
        DUREE = d;

        // Camera de cinema (copie de la camera du jeu)
        camJeu = Camera.main;
        if (camJeu == null && voiture != null) camJeu = voiture.GetComponentInChildren<Camera>();
        cam = new GameObject("Camera intro").AddComponent<Camera>();
        if (camJeu != null) { cam.CopyFrom(camJeu); camJeu.enabled = false; }
        cam.fieldOfView = 45f;
        CameraJeu.Pause = true;

        // Nuit : 3 h du matin
        foreach (Light l in FindObjectsByType<Light>(FindObjectsSortMode.None))
            if (l.type == LightType.Directional && soleil == null)
            {
                soleil = l;
                intensiteSoleil = l.intensity;
                couleurSoleil = l.color;
                l.intensity *= 0.2f;
                l.color = new Color(0.55f, 0.62f, 0.95f);
            }
        ambianceAvant = RenderSettings.ambientIntensity;
        RenderSettings.ambientIntensity = ambianceAvant * 0.4f;

        SonsJeu.MoteurAllume = false;
        MusiqueJeu.Silence = true;      // 3 h du matin : le silence... jusqu'a la radio
        MusiqueJeu.RadioRoute = false;
        MusiqueJeu.Ecoute = -1;
        station = Mathf.Clamp(PlayerPrefs.GetInt("radio_station", MusiqueJeu.Station), 0, Mathf.Max(0, MusiqueJeu.NombreStations - 1));
        nom = Heros.NomHistoire;   // le personnage choisi
        if (apparence != null) { apparence.MontrerChauffeur(false); apparence.RemettrePlaques(); apparence.EteindreFeux(); }
        if (voiture != null)
            foreach (Transform x in voiture.GetComponentsInChildren<Transform>(true))
                if (x.name == "Autoradio") { autoradio = x; break; }

        try { CreerCachette(); } catch (System.Exception e) { Debug.LogException(e); }
        PreparerMessages();
    }

    // ------------------------------------------------------------------ La cachette : abri en palmes + bache

    void CreerCachette()
    {
        if (voiture == null) return;
        Bounds b = new Bounds(voiture.transform.position, Vector3.one);
        bool premier = true;
        foreach (Renderer r in voiture.GetComponentsInChildren<Renderer>())
        {
            if (premier) { b = r.bounds; premier = false; } else b.Encapsulate(r.bounds);
        }
        Transform vt = voiture.transform;
        Vector3 taille = vt.InverseTransformVector(b.size);
        taille = new Vector3(Mathf.Abs(taille.x), Mathf.Abs(taille.y), Mathf.Abs(taille.z));
        taille = Vector3.Min(Vector3.Max(taille, new Vector3(2f, 1.8f, 4.5f)), new Vector3(3f, 2.6f, 6.5f));
        Vector3 centre = vt.InverseTransformPoint(b.center);

        // la bache (sans collision), un peu plus grande que le pick-up
        bache = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
        bache.name = "Bache";
        Destroy(bache.GetComponent<Collider>());
        bache.SetParent(vt, false);
        bache.localPosition = centre + Vector3.up * 0.05f;
        bache.localScale = taille + new Vector3(0.25f, 0.1f, 0.3f);
        bache.GetComponent<Renderer>().material = ModeleHeros.Creer(new Color(0.24f, 0.28f, 0.18f), 0.05f, 0f);
        bacheDepart = bache.localPosition;

        // LA CACHETTE : un filet de camouflage tendu entre des poteaux, sous 3 palmiers, avec une lanterne
        abri = null;
        GameObject existant = GameObject.Find("Cachette (abri en palmes)");
        if (existant != null) Destroy(existant);
        abri = new GameObject("Cachette (abri en palmes)").transform;
        abri.SetPositionAndRotation(vt.position, Quaternion.Euler(0f, vt.eulerAngles.y, 0f));
        float lx = taille.x / 2f + 2.2f, lz = taille.z / 2f + 2.0f, h = 3.3f;
        Vector3 sol = abri.InverseTransformPoint(SolSous(vt.position));
        Material metal = ModeleHeros.Creer(new Color(0.30f, 0.28f, 0.24f), 0.4f, 0.6f);
        Material sac = ModeleHeros.Creer(new Color(0.66f, 0.58f, 0.40f), 0.05f, 0f);
        Material corde = ModeleHeros.Creer(new Color(0.55f, 0.45f, 0.28f), 0.1f, 0f);
        // les 4 poteaux + le grand poteau du milieu (le filet fait une tente)
        for (int i = -1; i <= 1; i += 2)
            for (int j = -1; j <= 1; j += 2)
            {
                Morceau(abri, sol + new Vector3(i * lx, h / 2f, j * lz), Vector3.zero, new Vector3(0.10f, h / 2f, 0.10f), metal, PrimitiveType.Cylinder);
                for (int k = 0; k < 3; k++)   // sacs de sable au pied
                    Morceau(abri, sol + new Vector3(i * lx + Mathf.Cos(k * 2.1f) * 0.35f, 0.14f, j * lz + Mathf.Sin(k * 2.1f) * 0.35f),
                            new Vector3(0f, k * 60f, 0f), new Vector3(0.5f, 0.26f, 0.32f), sac);
                // la corde qui tend le filet vers le sol
                Vector3 haut = sol + new Vector3(i * lx, h, j * lz), bas = sol + new Vector3(i * (lx + 1.6f), 0f, j * (lz + 1.0f));
                Transform cr = Morceau(abri, (haut + bas) / 2f, Vector3.zero, new Vector3(0.025f, 0.025f, Vector3.Distance(haut, bas)), corde);
                cr.localRotation = Quaternion.LookRotation(bas - haut);
            }
        // le filet de camouflage (couleurs du desert, avec des trous)
        Material filet = MateriauFilet();
        int nx = 7, nz = 8;
        System.Func<float, float, float> hauteur = (u, w) =>
        {
            // plus haut au milieu, il pend un peu entre les poteaux
            float milieu = 1f - Mathf.Clamp01(Mathf.Sqrt(u * u + w * w));
            float creux = 0.25f * Mathf.Sin(Mathf.Abs(u) * Mathf.PI) * (1f - Mathf.Abs(w)) + 0.18f * Mathf.Sin(Mathf.Abs(w) * Mathf.PI);
            return h + 0.6f * milieu - creux;
        };
        for (int ia = 0; ia < nx; ia++)
            for (int ib = 0; ib < nz; ib++)
            {
                float u0 = -1f + 2f * ia / nx, u1 = -1f + 2f * (ia + 1) / nx, w0 = -1f + 2f * ib / nz, w1 = -1f + 2f * (ib + 1) / nz;
                Vector3 p00 = new Vector3(u0 * (lx + 0.4f), hauteur(u0, w0), w0 * (lz + 0.4f));
                Vector3 p10 = new Vector3(u1 * (lx + 0.4f), hauteur(u1, w0), w0 * (lz + 0.4f));
                Vector3 p01 = new Vector3(u0 * (lx + 0.4f), hauteur(u0, w1), w1 * (lz + 0.4f));
                Vector3 p11 = new Vector3(u1 * (lx + 0.4f), hauteur(u1, w1), w1 * (lz + 0.4f));
                Vector3 c = (p00 + p10 + p01 + p11) / 4f;
                Vector3 dx = ((p10 + p11) - (p00 + p01)) / 2f, dz = ((p01 + p11) - (p00 + p10)) / 2f;
                Vector3 n = Vector3.Cross(dz, dx).normalized;
                Transform q = GameObject.CreatePrimitive(PrimitiveType.Quad).transform;
                Destroy(q.GetComponent<Collider>());
                q.name = "Filet";
                q.SetParent(abri, false);
                q.localPosition = sol + c;
                q.localRotation = Quaternion.LookRotation(-n, dz.normalized);
                q.localScale = new Vector3(dx.magnitude * 1.08f, dz.magnitude * 1.08f, 1f);
                q.GetComponent<Renderer>().sharedMaterial = filet;
                q.gameObject.layer = 2;
            }
        // des pans de filet qui tombent sur les cotes et derriere
        for (int i = -1; i <= 1; i += 2)
        {
            Transform pan = GameObject.CreatePrimitive(PrimitiveType.Quad).transform;
            Destroy(pan.GetComponent<Collider>());
            pan.SetParent(abri, false);
            pan.localPosition = sol + new Vector3(i * (lx + 0.45f), h - 1.0f, 0f);
            pan.localRotation = Quaternion.Euler(0f, 90f, i * 8f);
            pan.localScale = new Vector3(lz * 2f + 0.6f, 2.0f, 1f);
            pan.GetComponent<Renderer>().sharedMaterial = filet;
        }
        Transform fond = GameObject.CreatePrimitive(PrimitiveType.Quad).transform;
        Destroy(fond.GetComponent<Collider>());
        fond.SetParent(abri, false);
        fond.localPosition = sol + new Vector3(0f, h - 1.1f, -lz - 0.45f);
        fond.localScale = new Vector3(lx * 2f + 0.6f, 2.2f, 1f);
        fond.GetComponent<Renderer>().sharedMaterial = filet;

        // 3 palmiers autour
        Palmier(abri, sol + new Vector3(-lx - 2.2f, 0f, -lz + 0.5f), 7.5f, 8f);
        Palmier(abri, sol + new Vector3(lx + 2.6f, 0f, -lz - 1.5f), 8.5f, -10f);
        Palmier(abri, sol + new Vector3(lx + 1.8f, 0f, lz + 1.2f), 6.5f, 14f);

        // la lanterne accrochee au poteau, avec une vraie lumiere chaude
        Vector3 pl = sol + new Vector3(-lx + 0.25f, 2.3f, lz - 0.1f);
        Material verre = ModeleHeros.Lumineux(new Color(1f, 0.70f, 0.30f), 2.5f);
        Morceau(abri, pl, Vector3.zero, new Vector3(0.18f, 0.26f, 0.18f), verre);
        Morceau(abri, pl + Vector3.up * 0.16f, Vector3.zero, new Vector3(0.22f, 0.04f, 0.22f), metal);
        Morceau(abri, pl - Vector3.up * 0.15f, Vector3.zero, new Vector3(0.22f, 0.04f, 0.22f), metal);
        Light lampe = new GameObject("Lanterne").AddComponent<Light>();
        lampe.type = LightType.Point;
        lampe.color = new Color(1f, 0.68f, 0.32f);
        lampe.range = 10f;
        lampe.intensity = 3f;
        lampe.shadows = LightShadows.Soft;
        lampe.transform.SetParent(abri, false);
        lampe.transform.localPosition = pl + new Vector3(0.3f, 0f, -0.3f);
        lanterne = lampe;

        // le materiel du contrebandier : bidons, pneu, tapis
        Material jaune = ModeleHeros.Creer(new Color(0.92f, 0.70f, 0.10f), 0.4f, 0f);
        Material bleu = ModeleHeros.Creer(new Color(0.12f, 0.32f, 0.70f), 0.4f, 0f);
        for (int k = 0; k < 7; k++)
        {
            int rang = k < 4 ? 0 : 1;
            float x = lx - 0.6f - (k % 4) * 0.42f + rang * 0.2f;
            Morceau(abri, sol + new Vector3(x, 0.25f + rang * 0.5f, -lz + 0.5f), new Vector3(0f, Random.Range(-10f, 10f), 0f),
                    new Vector3(0.34f, 0.5f, 0.24f), k % 3 == 0 ? bleu : jaune);
        }
        Transform pneu = Morceau(abri, sol + new Vector3(-lx + 0.8f, 0.36f, -lz + 0.7f), new Vector3(0f, 0f, 90f), new Vector3(0.72f, 0.14f, 0.72f),
                                 ModeleHeros.Creer(new Color(0.06f, 0.06f, 0.06f), 0.2f, 0f), PrimitiveType.Cylinder);
        Material tapis = ModeleHeros.Creer(new Color(0.60f, 0.12f, 0.10f), 0.05f, 0f);
        Morceau(abri, sol + new Vector3(-lx + 0.9f, 0.01f, lz - 1.2f), Vector3.zero, new Vector3(1.4f, 0.02f, 2f), tapis);
        Morceau(abri, sol + new Vector3(-lx + 0.9f, 0.012f, lz - 1.2f), Vector3.zero, new Vector3(1.1f, 0.02f, 1.7f), ModeleHeros.Creer(new Color(0.85f, 0.65f, 0.2f), 0.05f, 0f));
    }

    Light lanterne;

    // Un palmier : tronc courbe + couronne de palmes qui retombent + dattes
    static void Palmier(Transform parent, Vector3 pied, float hauteur, float penche)
    {
        Material tronc = ModeleHeros.Creer(new Color(0.42f, 0.30f, 0.18f), 0.1f, 0f);
        Material vert = ModeleHeros.Creer(new Color(0.22f, 0.42f, 0.14f), 0.25f, 0f);
        Material vertClair = ModeleHeros.Creer(new Color(0.36f, 0.52f, 0.18f), 0.25f, 0f);
        Material dattes = ModeleHeros.Creer(new Color(0.80f, 0.42f, 0.08f), 0.4f, 0f);
        Transform p = new GameObject("Palmier").transform;
        p.SetParent(parent, false);
        p.localPosition = pied;
        p.localRotation = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f);
        int seg = 8;
        Vector3 bas = Vector3.zero;
        for (int i = 0; i < seg; i++)
        {
            float t0 = (float)i / seg, t1 = (float)(i + 1) / seg;
            Vector3 a = new Vector3(Mathf.Sin(t0 * 1.2f) * penche * 0.06f, t0 * hauteur, 0f);
            Vector3 b = new Vector3(Mathf.Sin(t1 * 1.2f) * penche * 0.06f, t1 * hauteur, 0f);
            Transform s = GameObject.CreatePrimitive(PrimitiveType.Cylinder).transform;
            Destroy(s.GetComponent<Collider>());
            s.SetParent(p, false);
            s.localPosition = (a + b) / 2f;
            s.localRotation = Quaternion.FromToRotation(Vector3.up, b - a);
            float r = Mathf.Lerp(0.42f, 0.28f, t0);
            s.localScale = new Vector3(r, Vector3.Distance(a, b) / 2f + 0.02f, r);
            s.GetComponent<Renderer>().sharedMaterial = tronc;
            bas = b;
        }
        // la couronne
        for (int f = 0; f < 11; f++)
        {
            float ang = f * 360f / 11f + Random.Range(-8f, 8f);
            float longueur = Random.Range(2.6f, 3.4f);
            Quaternion dir = Quaternion.Euler(0f, ang, 0f);
            Vector3 prec = bas;
            for (int k = 0; k < 4; k++)
            {
                float t = (k + 1) / 4f;
                Vector3 pt = bas + dir * new Vector3(0f, 0.5f * Mathf.Sin(t * Mathf.PI * 0.8f) - t * t * 1.3f, t * longueur);
                Transform fe = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
                Destroy(fe.GetComponent<Collider>());
                fe.SetParent(p, false);
                fe.localPosition = (prec + pt) / 2f;
                fe.localRotation = Quaternion.LookRotation(pt - prec) * Quaternion.Euler(0f, 0f, (f % 2 == 0 ? 12f : -12f));
                fe.localScale = new Vector3(Mathf.Lerp(0.75f, 0.25f, t), 0.03f, Vector3.Distance(prec, pt) + 0.08f);
                fe.GetComponent<Renderer>().sharedMaterial = f % 3 == 0 ? vertClair : vert;
                prec = pt;
            }
        }
        for (int d = 0; d < 3; d++)
        {
            Transform dt = GameObject.CreatePrimitive(PrimitiveType.Sphere).transform;
            Destroy(dt.GetComponent<Collider>());
            dt.SetParent(p, false);
            dt.localPosition = bas + Quaternion.Euler(0f, d * 120f, 0f) * new Vector3(0f, -0.45f, 0.32f);
            dt.localScale = new Vector3(0.3f, 0.45f, 0.3f);
            dt.GetComponent<Renderer>().sharedMaterial = dattes;
        }
    }

    // Le filet de camouflage : taches beige / sable / olive, et des trous (alpha)
    static Material filetCache;
    static Material MateriauFilet()
    {
        if (filetCache != null) return filetCache;
        int n = 128;
        Texture2D t = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Repeat };
        Color[] px = new Color[n * n];
        Color[] teintes = { new Color(0.76f, 0.66f, 0.46f), new Color(0.58f, 0.50f, 0.32f), new Color(0.42f, 0.40f, 0.24f), new Color(0.66f, 0.55f, 0.36f) };
        System.Random r = new System.Random(3);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float v = Mathf.PerlinNoise(x * 0.06f + 3.1f, y * 0.06f + 7.7f) + 0.5f * Mathf.PerlinNoise(x * 0.15f, y * 0.15f);
                Color c = teintes[Mathf.Clamp((int)(v * 2.7f), 0, 3)];
                // les trous du filet (mailles) + des lambeaux
                bool maille = (x % 8 == 0) || (y % 8 == 0);
                bool trou = !maille && Mathf.PerlinNoise(x * 0.11f + 20f, y * 0.11f) < 0.33f;
                px[y * n + x] = new Color(c.r, c.g, c.b, trou ? 0f : 1f);
            }
        t.SetPixels(px);
        t.Apply(true);
        Material m = ModeleHeros.Creer(Color.white, 0.05f, 0f);
        m.mainTexture = t;
        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", t);
        m.mainTextureScale = new Vector2(3f, 3f);
        if (m.HasProperty("_BaseMap")) m.SetTextureScale("_BaseMap", new Vector2(3f, 3f));
        m.SetFloat("_AlphaClip", 1f);
        m.SetFloat("_Cutoff", 0.5f);
        m.EnableKeyword("_ALPHATEST_ON");
        if (m.HasProperty("_Cull")) m.SetFloat("_Cull", 0f);   // visible des deux cotes
        m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
        filetCache = m;
        return m;
    }

    static Vector3 SolSous(Vector3 p)
    {
        if (Physics.Raycast(p + Vector3.up * 0.5f, Vector3.down, out RaycastHit h, 6f, ~(1 << 2), QueryTriggerInteraction.Ignore))
            return h.point;
        return p - Vector3.up * 0.5f;
    }

    static Transform Morceau(Transform parent, Vector3 local, Vector3 rot, Vector3 taille, Material m, PrimitiveType type = PrimitiveType.Cube)
    {
        Transform t = GameObject.CreatePrimitive(type).transform;
        Destroy(t.GetComponent<Collider>());
        t.SetParent(parent, false);
        t.localPosition = local;
        t.localRotation = Quaternion.Euler(rot);
        t.localScale = taille;
        t.GetComponent<Renderer>().sharedMaterial = m;
        t.gameObject.layer = 2;
        return t;
    }

    // ------------------------------------------------------------------ Les messages du groupe

    // UNE information par message
    void PreparerMessages()
    {
        GroupeDiscussion.InfosDepart i = Infos ?? new GroupeDiscussion.InfosDepart();
        string[] membres = OptionsJeu.Actuel.membresGroupe;
        string M(int k, string defaut) { return (membres != null && membres.Length > k && !string.IsNullOrEmpty(membres[k])) ? membres[k] : defaut; }
        string chef = M(0, "El Chef"), guetteur = M(1, "Lassa3");
        messages.Add(new Msg { auteur = chef, couleur = StyleUI.Or, texte = "Ellila 58 bidoun l " + i.arrivee + ". Enti tsou9.", fr = "Cette nuit : 58 bidons pour " + i.arrivee + ". C'est toi qui conduis." });
        messages.Add(new Msg { auteur = guetteur, couleur = StyleUI.BleuClair,
            texte = i.barrages.Count > 0 ? "Barrage fi " + string.Join(" w ", i.barrages) + ". Passi ta7t 30 !" : "Fama barrageet. Passi ta7t 30 !",
            fr = i.barrages.Count > 0 ? "Barrage a " + string.Join(" et ", i.barrages) + ". Passe sous 30 km/h !" : "Il y a des barrages. Passe sous 30 km/h !" });
        messages.Add(new Msg { auteur = guetteur, couleur = StyleUI.BleuClair, texte = "El police tjri " + i.policeKmh + " max. Ken tab3etek, zid !", fr = "La police roule a " + i.policeKmh + " km/h max. Si elle te suit, accelere !" });
        string moi = OptionsJeu.Actuel.texteStoryDebut;
        bool defaut = string.IsNullOrEmpty(moi) || moi == "cc les babies, tw inchallah bech netwaklou 3ala allah";
        if (string.IsNullOrEmpty(moi)) moi = "cc les babies, tw inchallah bech netwaklou 3ala allah";
        messages.Add(new Msg { auteur = nom, couleur = StyleUI.Vert, moi = true, texte = moi, fr = defaut ? "Salut tout le monde. On y va, a la grace de Dieu." : "" });
    }

    Vector3 Local(float x, float y, float z) { return voiture.transform.TransformPoint(new Vector3(x, y, z)); }

    // ------------------------------------------------------------------ Deroulement

    void Update()
    {
        if (!EnCours || fini) return;
        if (voiture == null) { Terminer(); return; }
        var kb = Keyboard.current;
        var souris = Mouse.current;
        int plan = Mathf.Max(0, planActuel);
        if (t > 0.5f && kb != null && kb.spaceKey.wasPressedThisFrame) { Terminer(); return; }

        bool entree = kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame);
        bool clic = souris != null && souris.leftButton.wasPressedThisFrame;
        bool toucheE = kb != null && kb.eKey.wasPressedThisFrame;
        bool toucheZ = kb != null && (kb.wKey.wasPressedThisFrame || kb.zKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame);

        if (t > 0.5f && planActuel >= 0)
        {
            if (aToi[plan] && !fait[plan])
            {
                // le joueur doit faire l'action
                if (plan == RADIO) { }   // la radio (RadioVintage) gere la souris et le clavier
                else if (plan == DEMARRER) { if (toucheZ || entree) Action(plan); }
                else if (toucheE || entree || clic) Action(plan);
            }
            else if (entree || clic)
            {
                // ENTREE / clic : la suite
                if (plan == GROUPE)
                {
                    int m = Mathf.FloorToInt((t - debuts[GROUPE]) / DUREE_MESSAGE) + 1;
                    float suivantT = debuts[GROUPE] + m * DUREE_MESSAGE;
                    t = suivantT < debuts[GROUPE + 1] - 0.1f ? suivantT : debuts[GROUPE + 1];
                }
                else if (plan + 1 >= NOMBRE_PLANS) { Terminer(); return; }
                else if (!aToi[plan]) t = debuts[plan + 1];
            }
        }

        // le film avance (sauf s'il attend le joueur)
        float tPlan = t - debuts[plan];
        bool bloque = planActuel >= 0 && aToi[plan] && !fait[plan] && tPlan >= ATTENTE;
        if (!bloque) t += Time.deltaTime;
        else t = debuts[plan] + ATTENTE;

        int p = 0;
        for (int i = 0; i < NOMBRE_PLANS; i++) if (t >= debuts[i]) p = i;
        if (p != planActuel) { planActuel = p; NouveauPlan(p); }
        float tp = t - debuts[p];
        if (p == GROUPE)
        {
            int m = Mathf.Min(messages.Count - 1, Mathf.FloorToInt(tp / DUREE_MESSAGE));
            if (m != dernierMessage) { dernierMessage = m; SonsJeu.Effet(messages[m].moi ? "like" : "notif", 0.6f); }
        }
        if (lanterne != null) lanterne.intensity = 3f + 0.4f * Mathf.PerlinNoise(Time.time * 6f, 0.3f) - 0.2f;   // la flamme bouge
        if (p == BACHE && fait[BACHE]) SceneBache(tp - ATTENTE);
        if (p == PLAQUE && fait[PLAQUE]) ScenePlaque(tp - ATTENTE);

        if (t >= DUREE) Terminer();
    }

    float tPlanActuel() { return planActuel < 0 ? 0f : t - debuts[planActuel]; }

    void Action(int plan)
    {
        fait[plan] = true;
        switch (plan)
        {
            case BACHE:
                SonsJeu.Effet("portiere", 0.5f, voiture.transform.position);
                if (heros != null) heros.Pose(0.6f, 40f, 0f);
                break;
            case RADIO:
                station = MusiqueJeu.Station;
                MusiqueJeu.Silence = false;
                MusiqueJeu.Ecoute = station;
                break;
            case DEMARRER:
                SonsJeu.Effet("demarrage", 0.9f);
                SonsJeu.MoteurAllume = true;
                break;
        }
    }

    void NouveauPlan(int plan)
    {
        switch (plan)
        {
            case TITRE: if (groupe != null) groupe.Saluer(3f); break;
            case GROUPE:
                // le heros a cote du pick-up bache, le telephone a la main
                CreerHeros(Local(-1.9f, 0f, -0.6f), voiture.transform.rotation * Quaternion.Euler(0f, -120f, 0f));
                if (heros != null)
                {
                    telephone = GameObject.CreatePrimitive(PrimitiveType.Cube).transform;
                    telephone.name = "Telephone";
                    Destroy(telephone.GetComponent<Collider>());
                    telephone.localScale = new Vector3(0.075f, 0.15f, 0.012f);
                    telephone.GetComponent<Renderer>().material = ModeleHeros.Lumineux(new Color(0.55f, 0.75f, 1f), 1.5f);
                    heros.Tenir(telephone, new Vector3(0f, 0f, 0.06f));
                    heros.Pose(0f, 70f, 0f, true);
                }
                break;
            case BACHE:
                if (telephone != null) { Destroy(telephone.gameObject); telephone = null; }
                CreerHeros(Local(-1.6f, 0f, -2.6f), voiture.transform.rotation);
                if (heros != null) { heros.Placer(Local(-1.6f, 0f, -2.6f), voiture.transform.rotation * Quaternion.Euler(0f, 60f, 0f)); heros.Pose(0f, 0f, 0f); }
                break;
            case PLAQUE:
                if (bache != null) bache.gameObject.SetActive(false);
                if (heros == null) CreerHeros(Local(0f, 0f, -3.15f), voiture.transform.rotation);
                if (heros != null) { heros.Placer(Local(0f, 0f, -3.15f), voiture.transform.rotation); heros.Pose(0f, 0f, 0f); }
                break;
            case RADIO:
                if (bache != null) bache.gameObject.SetActive(false);
                Monter();
                // la radio est ETEINTE : elle s'ouvre EN GRAND, le joueur l'allume et choisit
                MusiqueJeu.Silence = true;
                MusiqueJeu.Ecoute = -1;
                RadioVintage.Ouvrir(true, () => { if (!fait[RADIO]) Action(RADIO); });
                break;
            case DEMARRER:
                Monter();
                if (apparence != null) apparence.MontrerChauffeur(true);
                if (!fait[RADIO]) { fait[RADIO] = true; MusiqueJeu.Station = station; }
                MusiqueJeu.Silence = false;
                MusiqueJeu.Ecoute = station;
                break;
        }
    }

    void CreerHeros(Vector3 p, Quaternion r)
    {
        if (heros != null) return;
        try
        {
            Personnage.Sorte s = ApparenceVoiture.Femme ? Personnage.Sorte.Chauffeuse : Personnage.Sorte.Chauffeur;
            heros = Personnage.Creer(s, p, r, apparence, voiture.transform);
        }
        catch (System.Exception e) { Debug.LogException(e); }
    }

    // La bache glisse vers l'arriere et tombe par terre
    void SceneBache(float tp)
    {
        if (bache == null) return;
        float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(tp / 1.1f));
        bache.localPosition = bacheDepart + new Vector3(0f, -1.1f * k * k, -4.5f * k);
        bache.localRotation = Quaternion.Euler(-25f * k, 0f, 0f);
        if (heros != null && tp > 0.6f) heros.Pose(0f, 0f, 0f);
    }

    // Le heros enleve la plaque arriere : accroupi, il l'arrache, la montre, puis la plaque avant disparait
    void ScenePlaque(float tp)
    {
        if (heros == null || apparence == null) { if (!plaqueArriereEnlevee) { plaqueArriereEnlevee = true; apparence?.EnleverPlaques(); } return; }
        if (tp < 0.7f) heros.Pose(Mathf.SmoothStep(0f, 1f, tp / 0.7f), 60f * Mathf.SmoothStep(0f, 1f, tp / 0.7f), 0f);
        else if (tp < 1.3f) { }
        else if (!plaqueArriereEnlevee)
        {
            plaqueArriereEnlevee = true;
            Transform p = apparence.Plaque(true);
            if (p != null) { SonsJeu.Effet("plaque", 1f, p.position); heros.Tenir(p, new Vector3(0f, -0.12f, 0.05f)); }
        }
        else if (tp < 2.0f) { float k = (tp - 1.3f) / 0.7f; heros.Pose(1f - k, 60f * (1f - k), 0f); }
        else if (tp < 2.6f) { float k = (tp - 2.0f) / 0.6f; heros.Pose(0f, 0f, 150f * Mathf.SmoothStep(0f, 1f, k), true); }
        else if (tp < 4.0f) heros.Pose(0f, 0f, 150f, true);   // il montre la plaque
        else if (!plaqueAvantEnlevee)
        {
            plaqueAvantEnlevee = true;
            heros.Pose(0f, 0f, 0f);
            Transform p = heros.Main != null ? heros.Main.Find("Plaque") : null;
            if (p != null) p.gameObject.SetActive(false);   // dans la boite a gants
            Transform av = apparence.Plaque(false);
            if (av != null) { av.gameObject.SetActive(false); SonsJeu.Effet("plaque", 0.8f, av.position); }
        }
    }


    // ------------------------------------------------------------------

    // Il monte dans le pick-up (on ne le voit pas marcher : le fondu au noir le cache)
    void Monter()
    {
        if (monte) return;
        monte = true;
        plaqueArriereEnlevee = plaqueAvantEnlevee = true;
        EnleverHeros();
        if (apparence != null) { apparence.MontrerChauffeur(true); apparence.EnleverPlaques(); }
        if (voiture != null) SonsJeu.Effet("portiere", 1f, voiture.transform.position);
    }

    void LateUpdate()
    {
        if (!EnCours || fini || cam == null || voiture == null || debuts == null) return;
        int plan = Mathf.Max(0, planActuel);
        float fin = plan + 1 < NOMBRE_PLANS ? debuts[plan + 1] : DUREE;
        float p = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(debuts[plan], fin, t));
        // dans les plans "a toi", la camera bouge doucement meme quand le film attend
        float lent = Mathf.PingPong(Time.time * 0.08f, 1f);

        Vector3 a, b, regardA, regardB;
        switch (plan)
        {
            case NOIR:
            case TITRE:   // grue : on descend vers la cachette
                a = Local(-16f, 14f, -20f); b = Local(-8f, 6f, -12f);
                regardA = regardB = Local(0f, 1f, 0f);
                if (plan == NOIR) { b = a; }
                break;
            case GROUPE:  // on s'approche doucement du heros et de son telephone (zoom de serie)
                if (heros != null)
                {
                    Transform h = heros.transform;
                    a = h.position + h.forward * 3.4f + h.right * 1.2f + Vector3.up * 1.7f;
                    b = h.position + h.forward * 1.6f + h.right * 0.55f + Vector3.up * 1.6f;
                    regardA = h.position + Vector3.up * 1.3f;
                    regardB = h.position + Vector3.up * 1.45f;
                }
                else { a = Local(-4.2f, 1.7f, 0.8f); b = Local(-3.4f, 1.6f, -0.2f); regardA = regardB = Local(-1.7f, 1.5f, -0.6f); }
                break;
            case BACHE:   // le pick-up sous la bache, vu de cote
                a = Local(-5.5f, 2.2f, -6f); b = Local(-5.0f, 2.0f, -5.2f);
                regardA = regardB = Local(0f, 0.9f, -0.5f);
                p = fait[BACHE] ? p : lent;
                break;
            case PLAQUE:  // il enleve la plaque arriere
                a = Local(1.8f, 1.4f, -6.2f); b = Local(0.9f, 1.1f, -5f);
                regardA = regardB = Local(0f, 0.8f, -2.8f);
                p = fait[PLAQUE] ? p : lent * 0.3f;
                break;
            case RADIO:   // (la radio s'affiche en grand par-dessus) : la cabine en fond
                {
                    Vector3 r = autoradio != null ? autoradio.position : Local(0f, 1.12f, 0.765f);
                    a = Local(0.3f, 1.42f, 0.2f); b = Local(0.18f, 1.3f, 0.42f);
                    regardA = regardB = r;
                    p = 0.6f + lent * 0.4f;
                    break;
                }
            case DEMARRER:  // plan bas, devant : phares eteints
                a = Local(1.2f, 0.5f, 6.5f); b = Local(0.4f, 0.6f, 5f);
                regardA = regardB = Local(0f, 1f, 1.5f);
                p = fait[DEMARRER] ? p : lent * 0.3f;
                break;
            default:      // on passe derriere le pick-up : la vue du jeu
                a = Local(4f, 2.2f, -4f); b = Local(0f, 3f, -7.5f);
                regardA = Local(0f, 1.2f, 0f); regardB = Local(0f, 1.3f, 4f);
                break;
        }
        Vector3 pos = Vector3.Lerp(a, b, p);
        cam.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(Vector3.Lerp(regardA, regardB, p) - pos));
        cam.nearClipPlane = plan == RADIO ? 0.02f : 0.1f;
        cam.fieldOfView = plan == TITRE ? 40f : (plan == MISSION ? Mathf.Lerp(45f, 60f, p) : (plan == GROUPE ? Mathf.Lerp(45f, 38f, p) : 45f));
    }

    // Le heros disparait (il est monte). La plaque qu'il tenait est rangee (cachee) dans la voiture.
    void EnleverHeros()
    {
        if (telephone != null) { Destroy(telephone.gameObject); telephone = null; }
        if (heros == null) return;
        Transform p = heros.Main != null ? heros.Main.Find("Plaque") : null;
        if (p != null && voiture != null) { p.SetParent(voiture.transform, true); p.gameObject.SetActive(false); }
        Destroy(heros.gameObject);
        heros = null;
    }

    void Remettre()
    {
        EnleverHeros();
        if (bache != null) { Destroy(bache.gameObject); bache = null; }
        if (soleil != null) { soleil.intensity = intensiteSoleil; soleil.color = couleurSoleil; }
        RenderSettings.ambientIntensity = ambianceAvant;
        if (camJeu != null) camJeu.enabled = true;
        if (cam != null) Destroy(cam.gameObject);
        CameraJeu.Pause = false;
        MusiqueJeu.Silence = false;
        MusiqueJeu.RadioRoute = false;
        RadioVintage.FermerSiOuvert();
        // l'abri en palmes disparait : la camera du jeu ne reste pas coincee sous le toit
        if (abri != null) { Destroy(abri.gameObject); abri = null; }
        MusiqueJeu.Ecoute = -1;   // en jeu : la station choisie continue (MusiqueJeu.Station)
    }

    void Terminer()
    {
        if (fini) return;
        fini = true;
        if (!fait[RADIO]) MusiqueJeu.Station = station;
        Remettre();
        if (apparence != null) { apparence.MontrerChauffeur(true); apparence.EnleverPlaques(); apparence.EteindreFeux(); }
        if (!SonsJeu.MoteurAllume) SonsJeu.Effet("demarrage", 0.9f);
        SonsJeu.MoteurAllume = true;
        EnCours = false;
        System.Action f = quandFini;
        quandFini = null;
        f?.Invoke();
        Destroy(this);
    }

    void OnDestroy()
    {
        if (!fini) Remettre();
        EnCours = false;
    }

    // ------------------------------------------------------------------ Les textes de l'histoire

    // UNE idee par plan. Change les phrases ici si tu veux modifier l'histoire.
    Texte TexteDuPlan(int plan)
    {
        switch (plan)
        {
            case GROUPE: return new Texte { titre = "LE GROUPE HARBA", phrase = "", tunisien = "" };
            case BACHE: return new Texte { titre = "LA CACHETTE", phrase = "Le pick-up dort sous la bache. Reveille-le.", tunisien = nom + " : \"Yalla ya 7bibti, 5edma.\"" };
            case PLAQUE: return new Texte { titre = "LA REGLE", phrase = "Pas de plaques : personne ne doit savoir qui tu es.", tunisien = nom + " : \"Na7i leblaka... ma3adch bekri.\"" };
            case RADIO: return new Texte { titre = "LA RADIO", phrase = "D'abord la musique. Ensuite, la route.", tunisien = nom + " : \"Chghol 7aja tfara7...\"" };
            case DEMARRER: return new Texte { titre = "LE DEPART", phrase = "Phares eteints. On roule dans le noir.", tunisien = nom + " : \"Tafi edhaw. Yalla, bismillah.\"" };
            default: return new Texte();
        }
    }

    // La touche a appuyer dans les plans "a toi"
    void Consigne(int plan, out string touche, out string quoi)
    {
        touche = ""; quoi = "";
        switch (plan)
        {
            case BACHE: touche = "E"; quoi = "Tirer la bache"; break;
            case PLAQUE: touche = "E"; quoi = "Arracher la plaque"; break;
            case RADIO:
                if (RadioVintage.Ouvert) return;
                break;
            case DEMARRER: touche = "Z"; quoi = "Demarrer le pick-up"; break;
        }
    }

    // ------------------------------------------------------------------ Dessin

    void OnGUI()
    {
        if (!EnCours || fini || debuts == null || RadioVintage.Ouvert) return;
        GUI.depth = -30;
        float W = Screen.width, H = Screen.height, u = StyleUI.Unite;
        float contour = Mathf.Max(2f, u * 0.22f);
        Color avant = GUI.color;
        int plan = Mathf.Max(0, planActuel);
        float fin = plan + 1 < NOMBRE_PLANS ? debuts[plan + 1] : DUREE;
        float tp = t - debuts[plan];
        bool attend = aToi[plan] && !fait[plan];
        float apparition = attend ? Mathf.Clamp01(tp / 0.5f) : Mathf.Clamp01(tp / 0.5f) * Mathf.Clamp01((fin - t) / 0.35f);

        // Plan 1 : ecran noir + le lieu et l'heure, qui s'ecrivent lettre par lettre
        if (plan == NOIR)
        {
            StyleUI.Rectangle(new Rect(0, 0, W, H), Color.black);
            GUIStyle s0 = StyleUI.Texte(4.2f, Color.white, TextAnchor.MiddleCenter, true);
            StyleUI.TexteContour(new Rect(0, H * 0.40f, W, H * 0.1f), StyleUI.Machine("Ben Guerdane, 3 h du matin", t - 0.3f, 22f), s0, contour);
            GUIStyle s1 = StyleUI.Texte(2.2f, StyleUI.A(StyleUI.Or, Mathf.Clamp01((t - 1.6f) / 0.6f)), TextAnchor.MiddleCenter);
            StyleUI.TexteContour(new Rect(0, H * 0.51f, W, H * 0.06f), "Une cachette sous les palmiers, pres de la frontiere libyenne", s1, contour * 0.7f);
        }
        else
        {
            // fondu au noir court a chaque changement de plan
            bool dernier = plan == NOMBRE_PLANS - 1;
            float noir = 1f - tp / 0.35f;
            if (!attend) noir = Mathf.Max(noir, (t - (fin - 0.25f)) / 0.25f * (dernier ? 1f : 0.6f));
            if (noir > 0f) StyleUI.Rectangle(new Rect(0, 0, W, H), new Color(0f, 0f, 0f, Mathf.Clamp01(noir)));
        }

        // Bandes noires de cinema : le texte de l'histoire est ecrit DANS la bande du bas
        float b = H * 0.13f;
        StyleUI.Rectangle(new Rect(0, 0, W, b), Color.black);
        StyleUI.Rectangle(new Rect(0, H - b, W, b), Color.black);

        if (plan == TITRE)
        {
            float a = Mathf.Clamp01((tp - 0.4f) / 0.7f) * Mathf.Clamp01((fin - t - 0.2f) / 0.5f);
            GUIStyle s = StyleUI.Texte(11f, StyleUI.A(StyleUI.Or, a), TextAnchor.MiddleCenter, false, true);
            StyleUI.TexteContour(new Rect(0, H * 0.30f, W, H * 0.18f), "CONTREBANDE", s, contour * 1.5f);
            GUIStyle s2 = StyleUI.Texte(3f, StyleUI.A(Color.white, a), TextAnchor.MiddleCenter, true);
            StyleUI.TexteContour(new Rect(0, H * 0.49f, W, H * 0.06f), "T  U  N  I  S  I  E", s2, contour);
        }
        else if (plan >= GROUPE && plan <= DEMARRER)
        {
            Texte tx = TexteDuPlan(plan);
            float y = H - b;
            bool seulTitre = string.IsNullOrEmpty(tx.phrase);
            GUIStyle st = StyleUI.Texte(seulTitre ? 2.6f : 1.8f, StyleUI.A(StyleUI.Or, apparition), TextAnchor.MiddleCenter, true);
            StyleUI.TexteContour(seulTitre ? new Rect(0, y, W, b) : new Rect(0, y + b * 0.04f, W, b * 0.24f), tx.titre, st, contour * 0.6f);
            if (!seulTitre)
            {
                GUIStyle sp = StyleUI.Texte(3.3f, StyleUI.A(Color.white, apparition), TextAnchor.MiddleCenter, true, false, true);
                StyleUI.TexteContour(new Rect(W * 0.05f, y + b * 0.27f, W * 0.9f, b * 0.42f), tx.phrase, sp, contour);
                GUIStyle sd = StyleUI.Texte(1.9f, StyleUI.A(StyleUI.Creme, 0.85f * apparition), TextAnchor.MiddleCenter);
                sd.fontStyle = FontStyle.Italic;
                StyleUI.TexteContour(new Rect(0, y + b * 0.71f, W, b * 0.24f), tx.tunisien, sd, contour * 0.6f);
            }
            if (plan == GROUPE) MessagesGroupe(W, H, u, contour, tp, fin);

            if (attend) Touche(W, H, u, b, contour, plan, tp);
        }
        else if (plan == MISSION) CarteMission(W, H, u, b, contour, tp, fin);

        // En haut : ou on en est (les points) et les touches
        float d = u * 1.1f;
        for (int i = 0; i < NOMBRE_PLANS; i++)
            StyleUI.Panneau(new Rect(u * 2f + i * d * 1.8f, b * 0.5f - d / 2f, d, d),
                i == plan ? StyleUI.Or : (i < plan ? StyleUI.A(Color.white, 0.75f) : StyleUI.A(Color.white, 0.25f)), 0.5f);
        GUIStyle aide = StyleUI.Texte(1.5f, StyleUI.A(Color.white, 0.85f), TextAnchor.MiddleRight);
        StyleUI.TexteContour(new Rect(0, 0, W - u * 2f, b), attend ? "A TOI DE JOUER      ESPACE : passer l'intro" : "ENTREE / clic : suivant      ESPACE : passer l'intro", aide, contour * 0.5f);
        GUI.color = avant;
    }

    // La grosse touche a appuyer (elle "respire" pour qu'on la voie)
    void Touche(float W, float H, float u, float b, float contour, int plan, float tp)
    {
        Consigne(plan, out string touche, out string quoi);
        if (touche == "") return;
        float a = Mathf.Clamp01((tp - 0.3f) / 0.3f);
        float pulse = 1f + 0.06f * Mathf.Sin(Time.unscaledTime * 6f);
        GUIStyle sq = StyleUI.Texte(2.6f, StyleUI.A(Color.white, a), TextAnchor.MiddleLeft, true);
        GUIStyle stouche = StyleUI.Texte(3.4f, StyleUI.A(StyleUI.Nuit, a), TextAnchor.MiddleCenter, true);
        float lq = sq.CalcSize(new GUIContent(quoi)).x;
        float lt = Mathf.Max(u * 7f, stouche.CalcSize(new GUIContent(touche)).x + u * 3f);
        float l = lt + u * 2f + lq + u * 3f, h = u * 8f;
        Rect r = StyleUI.Net(new Rect((W - l) / 2f, H - b - h - u * 3f, l, h));
        StyleUI.Panneau(r, StyleUI.A(StyleUI.Nuit, 0.85f * a));
        Rect rt = new Rect(r.x + u * 1.2f, r.y + u * 1.2f, lt, h - u * 2.4f);
        Matrix4x4 m = GUI.matrix;
        GUIUtility.ScaleAroundPivot(new Vector2(pulse, pulse), rt.center);
        StyleUI.Panneau(rt, StyleUI.A(StyleUI.Or, a), 0.8f);
        GUI.Label(rt, touche, stouche);
        GUI.matrix = m;
        StyleUI.TexteContour(new Rect(rt.xMax + u * 2f, r.y, lq + u, h), quoi, sq, contour * 0.6f);
    }

    // Les messages du groupe : UN SEUL a la fois, en tres grand, au milieu, avec un zoom (comme dans les series)
    void MessagesGroupe(float W, float H, float u, float contour, float tp, float fin)
    {
        int actif = Mathf.Min(messages.Count - 1, Mathf.FloorToInt(tp / DUREE_MESSAGE));
        Msg m = messages[actif];
        float age = tp - actif * DUREE_MESSAGE;
        float k = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(age / 0.3f));
        float sortie = Mathf.Clamp01((DUREE_MESSAGE - age) / 0.25f);
        if (actif == messages.Count - 1) sortie = Mathf.Clamp01((fin - t) / 0.3f);
        float alpha = k * sortie;
        float zoom = Mathf.Lerp(1.35f, 1f, k);
        float l = Mathf.Min(W * 0.72f, u * 120f), h = u * 21f;
        Rect r = new Rect((W - l) / 2f, H * 0.44f - h / 2f, l, h);

        Matrix4x4 avant = GUI.matrix;
        GUIUtility.ScaleAroundPivot(new Vector2(zoom, zoom), r.center);
        StyleUI.Panneau(new Rect(r.x + u * 0.6f, r.y + u * 0.7f, r.width, r.height), StyleUI.A(Color.black, 0.5f * alpha));
        StyleUI.Panneau(r, StyleUI.A(StyleUI.Nuit, 0.86f * alpha));
        StyleUI.Rectangle(new Rect(r.x, r.y + u * 1.4f, u * 0.7f, r.height - u * 2.8f), StyleUI.A(m.couleur, alpha));

        // l'avatar rond avec l'initiale + "nom · groupe HARBA"
        Rect av = new Rect(r.x + u * 2.4f, r.y + u * 1.6f, u * 4.4f, u * 4.4f);
        StyleUI.Panneau(av, StyleUI.A(m.couleur, alpha), 3f);
        GUI.Label(av, m.auteur.Length > 0 ? m.auteur.Substring(0, 1).ToUpper() : "?", StyleUI.Texte(2.6f, StyleUI.A(StyleUI.Nuit, alpha), TextAnchor.MiddleCenter, true));
        GUIStyle sn = StyleUI.Texte(2.4f, StyleUI.A(m.couleur, alpha), TextAnchor.MiddleLeft, true);
        StyleUI.TexteContour(new Rect(av.xMax + u * 1.6f, av.y, r.width - u * 10f, av.height), m.auteur + "   ·   groupe HARBA", sn, contour * 0.5f);

        // le message (tunisien), tres grand et blanc
        GUIStyle st = StyleUI.Texte(3.8f, StyleUI.A(Color.white, alpha), TextAnchor.UpperLeft, true, false, true);
        StyleUI.TexteContour(new Rect(r.x + u * 2.4f, r.y + u * 7.2f, r.width - u * 4.8f, u * 6.5f), "\"" + m.texte + "\"", st, contour * 0.8f);
        // la traduction en francais, juste dessous
        if (!string.IsNullOrEmpty(m.fr))
        {
            GUIStyle sf = StyleUI.Texte(2.8f, StyleUI.A(new Color(1f, 0.9f, 0.55f), alpha), TextAnchor.UpperLeft, false, false, true);
            sf.fontStyle = FontStyle.Italic;
            StyleUI.TexteContour(new Rect(r.x + u * 2.4f, r.y + u * 14.2f, r.width - u * 4.8f, u * 5.5f), m.fr, sf, contour * 0.6f);
        }
        // les petits points : quel message on lit (1 / 4)
        for (int i = 0; i < messages.Count; i++)
            StyleUI.Panneau(new Rect(r.xMax - u * 2.2f - (messages.Count - i) * u * 1.6f, r.y + u * 2.2f, u * 1f, u * 1f),
                            StyleUI.A(i == actif ? m.couleur : Color.white, (i == actif ? 1f : 0.3f) * alpha), 0.5f);
        GUI.matrix = avant;
    }

    // Le dernier plan : un petit resume de la mission (3 lignes), puis YALLA !
    void CarteMission(float W, float H, float u, float b, float contour, float tp, float fin)
    {
        float a = Mathf.Clamp01((tp - 0.3f) / 0.4f) * Mathf.Clamp01((fin - t) / 0.3f);
        if (a <= 0f) return;
        GroupeDiscussion.InfosDepart i = Infos ?? new GroupeDiscussion.InfosDepart();
        string[] lignes =
        {
            "Livre les bidons a " + i.arrivee + ".",
            i.barrages.Count > 0 ? "Barrage a " + string.Join(" et ", i.barrages) + " : passe sous 30 km/h." : "Aux barrages : passe sous 30 km/h.",
            "Raccourcis : les pistes de sable a cote de la route.",
        };
        float l = Mathf.Min(W * 0.66f, u * 100f), h = u * 21f;
        Rect r = new Rect((W - l) / 2f, H * 0.5f - h / 2f - u * 2f, l, h);
        StyleUI.Panneau(new Rect(r.x + u * 0.4f, r.y + u * 0.5f, r.width, r.height), StyleUI.A(Color.black, 0.4f * a));
        StyleUI.Panneau(r, StyleUI.A(StyleUI.Nuit, 0.82f * a));
        StyleUI.Rectangle(new Rect(r.x + u * 2f, r.y, u * 10f, u * 0.4f), StyleUI.A(StyleUI.Or, a));
        GUIStyle tt = StyleUI.Texte(3f, StyleUI.A(StyleUI.Or, a), TextAnchor.MiddleLeft, false, true);
        StyleUI.TexteContour(new Rect(r.x + u * 2.5f, r.y + u * 1.2f, r.width, u * 4f), "TA MISSION", tt, contour);
        for (int k = 0; k < lignes.Length; k++)
        {
            float ak = a * Mathf.Clamp01((tp - 0.5f - k * 0.35f) / 0.3f);
            StyleUI.Panneau(new Rect(r.x + u * 2.5f, r.y + u * (7.3f + k * 4.3f), u * 1.2f, u * 1.2f), StyleUI.A(StyleUI.Or, ak), 0.5f);
            GUIStyle sl = StyleUI.Texte(2.4f, StyleUI.A(Color.white, ak), TextAnchor.MiddleLeft, true);
            StyleUI.TexteContour(new Rect(r.x + u * 5f, r.y + u * (6.1f + k * 4.3f), r.width - u * 6f, u * 3.6f), lignes[k], sl, contour * 0.7f);
        }
        // YALLA ! dans la bande du bas
        float ay = Mathf.Clamp01((tp - 2.2f) / 0.3f) * Mathf.Clamp01((fin - t) / 0.3f);
        GUIStyle sy = StyleUI.Texte(5.5f, StyleUI.A(Color.white, ay), TextAnchor.MiddleCenter, false, true);
        StyleUI.TexteContour(new Rect(0, H - b, W, b), "YALLA !", sy, contour * 1.3f);
    }
}
