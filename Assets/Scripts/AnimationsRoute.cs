using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

// Contrebande Tunisie - une ROUTE PLUS AMUSANTE
// Pose sur la route choisie, au lancement de la partie :
//  - des TREMPLINS de sable : saute ! (WOW + bonus en dinars)
//  - des RACCOURCIS : coupe les virages par le sable (pancarte + pierres blanches)
//  - la CHEVRE TETUE au milieu de la route : klaxonne (K) ou arrete-toi pour qu'elle parte
//  - un TROUPEAU de moutons qui traverse, avec le berger qui crie
//  - le CAMION DE PASTEQUES tres lent : double-le... si tu le touches, les pasteques tombent !
//  - le POLICIER QUI DORT (Zzz) : passe doucement, sinon il se reveille. Ne klaxonne pas a cote !
//  - l'ANE qui te double si tu roules trop lentement
// Touche K : klaxon.
// Cases a cocher : GenerateurRoutes -> Options Jeu -> "Route amusante".
// Ajoute automatiquement par GestionMissions : rien a placer dans la scene.
public class AnimationsRoute : MonoBehaviour
{
    public static float TempsKlaxon = -10f;
    public static Vector3 PositionKlaxon;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reinitialiser() { TempsKlaxon = -10f; }

    CheminRoute chemin;
    VoitureController voiture;
    Rigidbody rb;
    WheelCollider[] roues;
    Transform racine;
    readonly List<Vector2> zonesInterdites = new List<Vector2>();   // z debut / fin : barrages et cours
    readonly List<float> placesPrises = new List<float>();
    readonly Dictionary<Color, Material> materiaux = new Dictionary<Color, Material>();

    // Messages a l'ecran
    string message = "";
    Color couleurMessage = Color.white;
    float finMessage;

    // Saut
    float tempsEnLair;
    float hauteurMax;
    float yDepartSaut;
    bool sautNote;      // le saut est deja dans la story
    float prochainKlaxon;

    // ------------------------------------------------------------------ Preparation

    public void Preparer(CheminRoute c, VoitureController v, StyleRoute style, int niveau)
    {
        chemin = c;
        voiture = v;
        rb = v.GetComponent<Rigidbody>();
        roues = v.GetComponentsInChildren<WheelCollider>(true);
        if (chemin == null) return;
        OptionsJeu o = OptionsJeu.Actuel;

        racine = new GameObject("Route amusante").transform;

        foreach (ZoneBarrage b in FindObjectsByType<ZoneBarrage>(FindObjectsSortMode.None))
            zonesInterdites.Add(new Vector2(b.z - 50f, b.z + 25f));
        foreach (ZoneDepot d in FindObjectsByType<ZoneDepot>(FindObjectsSortMode.None))
            zonesInterdites.Add(new Vector2(d.zEntree - 40f, d.zSortie + 40f));

        Random.State avant = Random.state;
        Random.InitState(1234 + niveau * 7 + (int)style * 31);

        // Tremplins de sable : SUPPRIMES (aya : on monte, on redescend, ca ne sert a rien).
        // Pour les remettre : enlever "false &&" ci-dessous.
        if (false && o.avecTremplins)
        {
            int n = style == StyleRoute.Piste ? 4 : 3;
            for (int i = 0; i < n; i++) { float s = Place(i, n, 0.08f, 0.92f); if (s > 0f) Tremplin(s); }
        }
        if (o.avecRaccourcis) Raccourcis();
        if (o.avecAnimaux)
        {
            float s = Place(0, 1, 0.15f, 0.35f); if (s > 0f) Chevre(s);
            s = Place(0, 1, 0.45f, 0.65f); if (s > 0f) Troupeau(s);
            s = Place(0, 1, 0.55f, 0.85f); if (s > 0f) Ane(s);
        }
        if (o.avecCamionPasteques) { float s = Place(0, 1, 0.25f, 0.5f); if (s > 0f) Camion(s); }
        if (o.avecPolicierQuiDort) PolicierQuiDort();

        Random.state = avant;
    }

    // Trouve une place libre (route plate, loin des barrages, des cours et des autres objets)
    // entre debut et fin (0 = depart, 1 = arrivee), pour l'objet i sur n
    float Place(int i, int n, float debut, float fin)
    {
        float L = chemin.Longueur;
        float a = Mathf.Lerp(debut, fin, (float)i / n) * L;
        float b = Mathf.Lerp(debut, fin, (float)(i + 1) / n) * L;
        for (int essai = 0; essai < 40; essai++)
        {
            float s = Random.Range(a, b);
            if (!Libre(s)) continue;
            placesPrises.Add(s);
            return s;
        }
        return -1f;
    }

    bool Libre(float s)
    {
        if (s < 40f || s > chemin.Longueur - 40f) return false;
        chemin.Evaluer(s, out Vector3 p, out Vector3 t);
        foreach (Vector2 z in zonesInterdites) if (p.z > z.x && p.z < z.y) return false;
        foreach (float autre in placesPrises) if (Mathf.Abs(autre - s) < 45f) return false;
        // route plate et pas dans un virage serre
        for (float d = -8f; d <= 8f; d += 4f)
        {
            chemin.Evaluer(s + d, out Vector3 q, out Vector3 tq);
            if (Mathf.Abs(q.y - p.y) > 0.3f || Vector3.Angle(t, tq) > 12f) return false;
        }
        return true;
    }

    Vector3 Point(float s, float lateral, out Quaternion rot)
    {
        chemin.Evaluer(s, out Vector3 p, out Vector3 t);
        t.y = 0f;
        t.Normalize();
        rot = Quaternion.LookRotation(t);
        return p + Vector3.Cross(Vector3.up, t).normalized * lateral;
    }

    // ------------------------------------------------------------------ Tremplins

    void Tremplin(float s)
    {
        float cote = Random.value < 0.5f ? -1f : 1f;
        float lat = cote * Mathf.Max(0.6f, chemin.largeur / 2f - 1.6f);
        Vector3 p = Point(s, lat, out Quaternion rot);
        Transform t = new GameObject("Tremplin").transform;
        t.SetParent(racine, false);
        t.SetPositionAndRotation(p, rot);

        const float longueur = 7f, angle = 11f;
        float h = Mathf.Sin(angle * Mathf.Deg2Rad) * longueur;
        GameObject rampe = Bloc(t, "Rampe", new Vector3(0f, h / 2f - 0.12f, 0f), new Vector3(2.8f, 0.3f, longueur),
                                new Color(0.85f, 0.70f, 0.45f), new Vector3(-angle, 0f, 0f), true);
        rampe.layer = 0;
        // Bandes jaunes et noires sur le bord haut
        for (int k = -2; k <= 2; k++)
            Bloc(t, "Bande", new Vector3(k * 0.56f, h + 0.04f, longueur / 2f - 0.25f), new Vector3(0.28f, 0.05f, 0.5f),
                 k % 2 == 0 ? new Color(0.95f, 0.8f, 0.1f) : new Color(0.05f, 0.05f, 0.05f), Vector3.zero, false);
        // Sable de chaque cote
        for (int c = -1; c <= 1; c += 2)
            Bloc(t, "Sable", new Vector3(c * 1.6f, h / 3f, 0f), new Vector3(0.6f, h * 0.7f, longueur * 0.8f),
                 new Color(0.86f, 0.72f, 0.50f), new Vector3(-angle, 0f, 0f), false);
        // Pancarte ecrite a la main, un peu avant
        Pancarte(s - 30f, lat > 0 ? 1f : -1f, "SAUT !", new Color(0.95f, 0.8f, 0.1f));
    }

    void SurveillerSaut()
    {
        if (roues == null || roues.Length == 0 || rb == null) return;
        bool auSol = false;
        foreach (WheelCollider w in roues) if (w != null && w.isGrounded) { auSol = true; break; }

        if (!auSol)
        {
            if (tempsEnLair == 0f) yDepartSaut = voiture.transform.position.y;
            tempsEnLair += Time.deltaTime;
            hauteurMax = Mathf.Max(hauteurMax, voiture.transform.position.y - yDepartSaut);
            if (!sautNote && tempsEnLair > 0.45f && !voiture.EstRetournee)
            {
                sautNote = true;   // photo EN L'AIR
                JournalPartie.Noter("saut", "ENVOL !", "Le pick-up a des ailes... 58 bidons dans le ciel", true);
            }
            return;
        }
        if (tempsEnLair > 0.55f && !voiture.EstRetournee)
        {
            int points = Mathf.Clamp(Mathf.RoundToInt(tempsEnLair * 60f), 30, 150);
            string[] cris = { "WOW !", "YA RABBI !", "TAYARA !", "3ASSFOUR !" };
            PointPolice.AjouterBonus(points, cris[Random.Range(0, cris.Length)] + "  Saut de " + tempsEnLair.ToString("0.0") +
                                     " s  +" + Mathf.RoundToInt(points / 10f) + " DT");
            SonsJeu.Effet("bip_fort", 0.6f);
        }
        tempsEnLair = 0f;
        hauteurMax = 0f;
        sautNote = false;
    }

    // ------------------------------------------------------------------ Raccourcis (couper les virages par le sable)

    void Raccourcis()
    {
        float debut = -1f;
        int faits = 0;
        for (float s = 0f; s < chemin.Longueur && faits < 3; s += 2.5f)
        {
            bool virage = chemin.Facteur(s) < 0.8f && chemin.Facteur(s) > 0.72f;   // zigzag
            if (virage && debut < 0f) debut = s;
            if (!virage && debut >= 0f)
            {
                if (s - debut > 80f) { Raccourci(debut, s); faits++; }
                debut = -1f;
            }
        }
    }

    void Raccourci(float s0, float s1)
    {
        chemin.Evaluer(s0, out Vector3 a, out _);
        chemin.Evaluer(s1, out Vector3 b, out _);
        Pancarte(s0 - 25f, 1f, "RACCOURCI\n-->", new Color(0.95f, 0.95f, 0.9f));
        // Pierres blanches le long du raccourci (seulement dans le sable)
        float L = Vector3.Distance(a, b);
        for (float d = 6f; d < L - 6f; d += 7f)
        {
            Vector3 p = Vector3.Lerp(a, b, d / L);
            chemin.Projeter(p, out _, out float dist);
            if (dist < chemin.largeur / 2f + 1f) continue;
            Vector3 dir = (b - a).normalized;
            Vector3 cote = Vector3.Cross(Vector3.up, dir).normalized;
            for (int c = -1; c <= 1; c += 2)
            {
                Vector3 q = p + cote * c * 2.2f;
                q.y = 0.12f;
                Bloc(racine, "Pierre blanche", q, new Vector3(0.45f, 0.25f, 0.4f), new Color(0.95f, 0.95f, 0.92f), Vector3.zero, false);
            }
        }
    }

    // ------------------------------------------------------------------ Animaux

    // Un animal a 4 pattes fait de formes simples (chevre, mouton, ane)
    Transform Animal(string nom, Color corps, Color tete, float taille, float oreilles, bool cornes)
    {
        Transform a = new GameObject(nom).transform;
        a.SetParent(racine, false);
        float h = 0.55f * taille;
        Prim(a, PrimitiveType.Sphere, new Vector3(0f, h + 0.25f * taille, 0f), new Vector3(0.5f, 0.5f, 0.95f) * taille, corps);
        Prim(a, PrimitiveType.Cube, new Vector3(0f, h + 0.5f * taille, 0.55f * taille), new Vector3(0.14f, 0.35f, 0.14f) * taille, corps);
        Prim(a, PrimitiveType.Sphere, new Vector3(0f, h + 0.7f * taille, 0.68f * taille), new Vector3(0.24f, 0.24f, 0.38f) * taille, tete);
        for (int c = -1; c <= 1; c += 2)
        {
            Prim(a, PrimitiveType.Cube, new Vector3(c * 0.1f * taille, h + (0.85f + oreilles * 0.5f) * taille, 0.6f * taille),
                 new Vector3(0.05f, oreilles, 0.08f) * taille, tete);
            if (cornes)
                Prim(a, PrimitiveType.Cube, new Vector3(c * 0.06f * taille, h + 0.95f * taille, 0.58f * taille),
                     new Vector3(0.04f, 0.22f, 0.04f) * taille, new Color(0.85f, 0.8f, 0.7f)).localRotation = Quaternion.Euler(-30f, 0f, 0f);
        }
        for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
                Prim(a, PrimitiveType.Cube, new Vector3(x * 0.14f * taille, h / 2f, z * 0.3f * taille), new Vector3(0.07f, h, 0.07f) * taille, tete);

        BoxCollider bc = a.gameObject.AddComponent<BoxCollider>();
        bc.isTrigger = true;
        bc.center = new Vector3(0f, h, 0f);
        bc.size = new Vector3(0.7f, 1.2f, 1.4f) * taille;
        Rigidbody r = a.gameObject.AddComponent<Rigidbody>();
        r.isKinematic = true;
        a.gameObject.layer = 2;
        return a;
    }

    void Chevre(float s)
    {
        Vector3 p = Point(s, Random.Range(-0.8f, 0.8f), out Quaternion rot);
        Transform a = Animal("Chevre tetue", new Color(0.30f, 0.22f, 0.16f), new Color(0.15f, 0.12f, 0.10f), 1f, 0.12f, true);
        a.SetPositionAndRotation(p, rot * Quaternion.Euler(0f, 90f + Random.Range(-30f, 30f), 0f));   // en travers de la route
        Bulle b = Bulle.Creer(a, 1.9f, "");
        AnimalRoute ar = a.gameObject.AddComponent<AnimalRoute>();
        ar.Initialiser(this, voiture, AnimalRoute.Genre.Chevre, b, chemin, s);
        Pancarte(s - 50f, 1f, "ATTENTION\nCHEVRE TETUE", new Color(0.95f, 0.8f, 0.1f));
    }

    void Troupeau(float s)
    {
        Transform berger = new GameObject("Berger").transform;
        berger.SetParent(racine, false);
        Vector3 pb = Point(s + 4f, chemin.largeur / 2f + 4f, out Quaternion rotB);
        berger.SetPositionAndRotation(pb, rotB * Quaternion.Euler(0f, -90f, 0f));
        Personnage(berger, new Color(0.45f, 0.33f, 0.22f));
        Bulle bulle = Bulle.Creer(berger, 2.4f, "");
        for (int i = 0; i < 7; i++)
        {
            Transform m = Animal("Mouton", new Color(0.90f, 0.87f, 0.78f), new Color(0.10f, 0.10f, 0.10f), 0.9f, 0.1f, false);
            AnimalRoute ar = m.gameObject.AddComponent<AnimalRoute>();
            ar.Initialiser(this, voiture, AnimalRoute.Genre.Mouton, i == 0 ? bulle : null, chemin, s + Random.Range(-5f, 5f));
            ar.phase = i / 7f;
            ar.largeurTraversee = chemin.largeur / 2f + 5f;
        }
        Pancarte(s - 50f, 1f, "ATTENTION\nTROUPEAU", new Color(0.95f, 0.8f, 0.1f));
    }

    void Ane(float s)
    {
        float lat = chemin.largeur / 2f + 1.2f;
        Vector3 p = Point(s, lat, out Quaternion rot);
        Transform a = Animal("Ane", new Color(0.50f, 0.48f, 0.46f), new Color(0.35f, 0.33f, 0.32f), 1.25f, 0.32f, false);
        a.SetPositionAndRotation(p, rot);
        Bulle b = Bulle.Creer(a, 2.4f, "");
        AnimalRoute ar = a.gameObject.AddComponent<AnimalRoute>();
        ar.Initialiser(this, voiture, AnimalRoute.Genre.Ane, b, chemin, s);
        ar.lateral = lat;
    }

    // ------------------------------------------------------------------ Camion de pasteques

    void Camion(float s)
    {
        Transform c = new GameObject("Camion de pasteques").transform;
        c.SetParent(racine, false);
        Color bleu = new Color(0.15f, 0.30f, 0.60f);
        Prim(c, PrimitiveType.Cube, new Vector3(0f, 1.2f, 2.3f), new Vector3(2.2f, 1.6f, 1.8f), bleu);
        Prim(c, PrimitiveType.Cube, new Vector3(0f, 1.6f, 3.21f), new Vector3(1.8f, 0.6f, 0.02f), new Color(0.1f, 0.12f, 0.15f));
        Prim(c, PrimitiveType.Cube, new Vector3(0f, 0.75f, -1f), new Vector3(2.3f, 0.3f, 4.8f), new Color(0.35f, 0.25f, 0.15f));
        for (int k = -1; k <= 1; k += 2)
            Prim(c, PrimitiveType.Cube, new Vector3(k * 1.12f, 1.2f, -1f), new Vector3(0.06f, 0.7f, 4.8f), new Color(0.45f, 0.32f, 0.2f));
        // Montagne de pasteques
        Color vert = new Color(0.15f, 0.45f, 0.15f);
        for (int i = 0; i < 26; i++)
            Prim(c, PrimitiveType.Sphere, new Vector3(Random.Range(-0.8f, 0.8f), 1.15f + (i / 9) * 0.35f, Random.Range(-3f, 1f)),
                 new Vector3(0.45f, 0.4f, 0.55f), i % 3 == 0 ? new Color(0.2f, 0.55f, 0.2f) : vert);
        for (int x = -1; x <= 1; x += 2)
            foreach (float z in new[] { 2.2f, -2.4f })
                Prim(c, PrimitiveType.Cylinder, new Vector3(x * 1.05f, 0.45f, z), new Vector3(0.9f, 0.15f, 0.9f), new Color(0.05f, 0.05f, 0.05f))
                    .localRotation = Quaternion.Euler(0f, 0f, 90f);
        Bulle bulle = Bulle.Creer(c, 3.6f, "");

        BoxCollider bc = c.gameObject.AddComponent<BoxCollider>();
        bc.center = new Vector3(0f, 1.2f, 0.3f);
        bc.size = new Vector3(2.3f, 2f, 6.6f);
        Rigidbody r = c.gameObject.AddComponent<Rigidbody>();
        r.isKinematic = true;
        r.interpolation = RigidbodyInterpolation.Interpolate;

        CamionLent cl = c.gameObject.AddComponent<CamionLent>();
        cl.Initialiser(this, voiture, chemin, s, Mathf.Max(0.5f, chemin.largeur / 2f - 1.5f), bulle, zonesInterdites);
    }

    // ------------------------------------------------------------------ Policier qui dort

    void PolicierQuiDort()
    {
        PoliceChasseur meilleur = null;
        foreach (PoliceChasseur pc in FindObjectsByType<PoliceChasseur>(FindObjectsSortMode.None))
        {
            if (pc.chemin != chemin || pc.seulementSiForce || !pc.gameObject.activeInHierarchy) continue;
            if (meilleur == null || pc.s < meilleur.s) meilleur = pc;   // la premiere voiture de police garee
        }
        if (meilleur == null) return;
        meilleur.endormi = true;
        Bulle b = Bulle.Creer(meilleur.transform, 2.6f, "Zzz...");
        b.endormi = true;
        PoliceChasseur.QuandReveil = pc =>
        {
            Bulle bu = pc.GetComponentInChildren<Bulle>();
            if (bu != null) { bu.endormi = false; bu.Dire("Hein ?! Chkoun ?!", 3f); }
            Dire("Tu as reveille le policier !", new Color(1f, 0.3f, 0.2f), 3f);
            JournalPartie.Noter("reveil", "J'AI REVEILLE LE POLICIER", "Il dormait si bien... et j'ai klaxonne", true, 0.3f);
        };
    }

    // ------------------------------------------------------------------ Pendant la course

    void Update()
    {
        if (!GestionMissions.EnJeu || voiture == null) return;
        SurveillerSaut();

        var kb = Keyboard.current;
        if (kb != null && kb.kKey.wasPressedThisFrame && Time.time > prochainKlaxon)
        {
            prochainKlaxon = Time.time + 0.4f;
            TempsKlaxon = Time.time;
            PositionKlaxon = voiture.transform.position;
            SonsJeu.Effet("klaxon", 0.9f);
        }
    }

    void OnDestroy()
    {
        PoliceChasseur.QuandReveil = null;
        if (racine != null) Destroy(racine.gameObject);
    }

    public void Dire(string texte, Color c, float duree)
    {
        message = texte;
        couleurMessage = c;
        finMessage = Time.time + duree;
    }

    void OnGUI()
    {
        if (!GestionMissions.EnJeu || Time.time > finMessage || message == "") return;
        GUIStyle m = new GUIStyle(GUI.skin.label) { fontSize = 28, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        Rect r = new Rect(0, Screen.height * 0.38f, Screen.width, 46);
        m.normal.textColor = new Color(0f, 0f, 0f, 0.8f);
        GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), message, m);
        m.normal.textColor = couleurMessage;
        GUI.Label(r, message, m);
    }

    // ------------------------------------------------------------------ Outils

    void Pancarte(float s, float cote, string texte, Color fond)
    {
        if (s < 5f) return;
        Vector3 p = Point(s, cote * (chemin.largeur / 2f + 1.6f), out Quaternion rot);
        p.y = Mathf.Max(0f, p.y - 0.3f);
        Transform t = new GameObject("Pancarte " + texte).transform;
        t.SetParent(racine, false);
        t.SetPositionAndRotation(p, rot * Quaternion.Euler(0f, Random.Range(-8f, 8f), Random.Range(-4f, 4f)));
        Prim(t, PrimitiveType.Cube, new Vector3(0f, 0.9f, 0f), new Vector3(0.1f, 1.8f, 0.1f), new Color(0.45f, 0.32f, 0.2f));
        Prim(t, PrimitiveType.Cube, new Vector3(0f, 1.9f, 0f), new Vector3(1.9f, 0.9f, 0.06f), fond);
        GameObject go = new GameObject("Texte");
        go.transform.SetParent(t, false);
        go.transform.localPosition = new Vector3(0f, 1.9f, -0.05f);
        TextMesh tm = go.AddComponent<TextMesh>();
        tm.text = texte;
        tm.fontSize = 80;
        tm.characterSize = 0.035f;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.color = new Color(0.1f, 0.1f, 0.1f);
        Font f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (f != null) { tm.font = f; go.GetComponent<MeshRenderer>().sharedMaterial = f.material; }
    }

    void Personnage(Transform p, Color habit)
    {
        for (int c = -1; c <= 1; c += 2)
            Prim(p, PrimitiveType.Cube, new Vector3(c * 0.1f, 0.45f, 0f), new Vector3(0.15f, 0.9f, 0.16f), habit);
        Prim(p, PrimitiveType.Cube, new Vector3(0f, 1.25f, 0f), new Vector3(0.46f, 0.7f, 0.28f), habit);
        Prim(p, PrimitiveType.Sphere, new Vector3(0f, 1.75f, 0f), new Vector3(0.22f, 0.26f, 0.22f), new Color(0.70f, 0.50f, 0.36f));
        Prim(p, PrimitiveType.Cylinder, new Vector3(0f, 1.9f, 0f), new Vector3(0.2f, 0.07f, 0.2f), new Color(0.72f, 0.12f, 0.10f));
        Prim(p, PrimitiveType.Cylinder, new Vector3(0.35f, 0.9f, 0.1f), new Vector3(0.04f, 0.9f, 0.04f), new Color(0.33f, 0.27f, 0.21f));
    }

    public Transform Prim(Transform parent, PrimitiveType type, Vector3 local, Vector3 taille, Color c)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = local;
        go.transform.localScale = taille;
        go.GetComponent<Renderer>().sharedMaterial = Mat(c);
        go.layer = 2;
        return go.transform;
    }

    GameObject Bloc(Transform parent, string nom, Vector3 local, Vector3 taille, Color c, Vector3 rotation, bool solide)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = nom;
        if (!solide) Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = local;
        go.transform.localRotation = Quaternion.Euler(rotation);
        go.transform.localScale = taille;
        go.GetComponent<Renderer>().sharedMaterial = Mat(c);
        if (!solide) go.layer = 2;
        return go;
    }

    public Material Mat(Color c)
    {
        if (materiaux.TryGetValue(c, out Material m) && m != null) return m;
        Shader s = Shader.Find("Universal Render Pipeline/Lit");
        if (s == null) s = Shader.Find("Standard");
        m = new Material(s);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        m.color = c;
        materiaux[c] = m;
        return m;
    }
}

// ---------------------------------------------------------------------- Bulle de texte au-dessus d'un objet
public class Bulle : MonoBehaviour
{
    public bool endormi;
    TextMesh texte;
    float fin;

    public static Bulle Creer(Transform parent, float hauteur, string t)
    {
        GameObject go = new GameObject("Bulle");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(0f, hauteur, 0f);
        TextMesh tm = go.AddComponent<TextMesh>();
        tm.fontSize = 80;
        tm.characterSize = 0.05f;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.fontStyle = FontStyle.Bold;
        tm.color = Color.white;
        Font f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (f != null) { tm.font = f; go.GetComponent<MeshRenderer>().sharedMaterial = f.material; }
        Bulle b = go.AddComponent<Bulle>();
        b.texte = tm;
        tm.text = t;
        b.fin = string.IsNullOrEmpty(t) ? 0f : float.MaxValue;
        return b;
    }

    public void Dire(string t, float duree)
    {
        texte.text = t;
        fin = Time.time + duree;
    }

    void LateUpdate()
    {
        Camera c = Camera.main;
        if (c != null) transform.rotation = Quaternion.LookRotation(transform.position - c.transform.position);
        if (endormi)
        {
            // "Z", "Zz", "Zzz" qui montent doucement
            int n = 1 + (int)(Time.time * 1.5f) % 3;
            texte.text = "Z" + new string('z', n - 1) + "...";
            texte.color = new Color(0.7f, 0.85f, 1f);
            return;
        }
        texte.color = Color.white;
        if (Time.time > fin) texte.text = "";
    }
}

// ---------------------------------------------------------------------- Animaux qui bougent
public class AnimalRoute : MonoBehaviour
{
    public enum Genre { Chevre, Mouton, Ane }

    public float phase;               // moutons : decalage dans la traversee
    public float largeurTraversee = 8f;
    public float lateral;

    AnimationsRoute animations;
    VoitureController voiture;
    Rigidbody rbVoiture;
    Genre genre;
    Bulle bulle;
    CheminRoute chemin;
    float s;
    bool vole;          // touche par la voiture : il s'envole !
    bool part;          // la chevre s'en va
    float tempsArrete;
    float prochainCri;
    bool dejaDouble;    // l'ane a deja double le joueur
    bool joueurDevant;
    bool court;         // l'ane court
    float distanceCourue;
    Vector3 departPart, dirPart;

    public void Initialiser(AnimationsRoute a, VoitureController v, Genre g, Bulle b, CheminRoute c, float sPos)
    {
        animations = a;
        voiture = v;
        rbVoiture = v.GetComponent<Rigidbody>();
        genre = g;
        bulle = b;
        chemin = c;
        s = sPos;
        if (genre == Genre.Mouton) PlacerMouton(0f);
    }

    void Update()
    {
        if (vole || voiture == null || !GestionMissions.EnJeu) return;
        Vector3 d = voiture.transform.position - transform.position;
        float dist = new Vector2(d.x, d.z).magnitude;
        float kmh = rbVoiture != null ? rbVoiture.linearVelocity.magnitude * 3.6f : 0f;
        bool klaxon = Time.time - AnimationsRoute.TempsKlaxon < 0.3f && dist < 35f;

        switch (genre)
        {
            case Genre.Chevre:
                if (part)
                {
                    // Elle marche tranquillement vers le bord de la route
                    transform.position = Vector3.MoveTowards(transform.position, departPart + dirPart * (chemin.largeur / 2f + 4f), 1.6f * Time.deltaTime);
                    break;
                }
                if (dist < 40f && Time.time > prochainCri)
                {
                    prochainCri = Time.time + Random.Range(2.5f, 4f);
                    string[] t = { "Meeee !", "Meeee ?!", "La ! Meeee.", "Ma n7allech !" };
                    if (bulle != null) bulle.Dire(t[Random.Range(0, t.Length)], 2f);
                    SonsJeu.Effet("chevre", 0.8f, transform.position);
                }
                if (dist < 18f && kmh < 5f) tempsArrete += Time.deltaTime; else tempsArrete = 0f;
                if (klaxon || tempsArrete > 2f)
                {
                    part = true;
                    departPart = transform.position;
                    dirPart = transform.forward;   // elle regarde en travers de la route : elle avance vers le bord
                    dirPart.y = 0f;
                    dirPart.Normalize();
                    if (bulle != null) bulle.Dire(klaxon ? "Meee... ca va, ca va !" : "Bon... Meee.", 3f);
                    animations.Dire(klaxon ? "La chevre part en boudant" : "Patience recompensee : la chevre s'en va", new Color(0.9f, 0.9f, 0.6f), 2.5f);
                    JournalPartie.Noter("chevre", "LA CHEVRE TETUE", klaxon ? "Elle est partie en boudant apres mon klaxon" : "J'ai attendu... elle a fini par bouger", true);
                }
                break;

            case Genre.Mouton:
                PlacerMouton(Time.deltaTime);
                if (bulle != null && dist < 22f && kmh > 40f && Time.time > prochainCri)
                {
                    prochainCri = Time.time + 4f;
                    bulle.Dire("Chwaya ya wlidi !!", 2.5f);
                    SonsJeu.Effet("mouton", 0.8f, transform.position);
                }
                break;

            case Genre.Ane:
                float sJ = chemin.Projeter(voiture.transform.position, out _, out _);
                if (!court && sJ > s - 25f && sJ < s + 5f)
                {
                    court = true;
                    if (bulle != null) bulle.Dire("Hi-haaan !", 2f);
                    SonsJeu.Effet("ane", 0.8f, transform.position);
                }
                if (court && distanceCourue < 350f)
                {
                    float v = 8f;   // 29 km/h
                    s += v * Time.deltaTime;
                    distanceCourue += v * Time.deltaTime;
                    chemin.Evaluer(s, out Vector3 p, out Vector3 tan);
                    tan.y = 0f;
                    transform.SetPositionAndRotation(p + Vector3.Cross(Vector3.up, tan.normalized) * lateral, Quaternion.LookRotation(tan));
                    // petits sauts du galop
                    transform.position += Vector3.up * Mathf.Abs(Mathf.Sin(Time.time * 10f)) * 0.15f;

                    if (sJ > s + 2f) joueurDevant = true;
                    if (joueurDevant && !dejaDouble && s > sJ + 4f)
                    {
                        dejaDouble = true;
                        if (bulle != null) bulle.Dire("Hi-haaan ! Bye bye !", 3f);
                        SonsJeu.Effet("ane", 0.9f, transform.position);
                        animations.Dire("L'ANE T'A DEPASSE !  Hhhhh", new Color(1f, 0.85f, 0.2f), 3.5f);
                        JournalPartie.Noter("ane", "UN ANE M'A DEPASSE", "Oui. Un ane. Pas de commentaire.", true);
                    }
                }
                break;
        }
    }

    // Les moutons traversent la route, puis reviennent, sans arret
    void PlacerMouton(float dt)
    {
        phase += dt * 0.06f;
        float t = Mathf.PingPong(phase * 2f, 1f);
        float lat = Mathf.Lerp(-largeurTraversee, largeurTraversee, t);
        chemin.Evaluer(s, out Vector3 p, out Vector3 tan);
        tan.y = 0f;
        tan.Normalize();
        Vector3 droite = Vector3.Cross(Vector3.up, tan).normalized;
        float sens = Mathf.Repeat(phase * 2f, 2f) < 1f ? 1f : -1f;
        transform.SetPositionAndRotation(p + droite * lat, Quaternion.LookRotation(droite * sens));
    }

    // Touche par la voiture : il s'envole (comme dans un dessin anime)
    void OnTriggerEnter(Collider other)
    {
        if (vole || other.attachedRigidbody == null || other.attachedRigidbody.GetComponent<VoitureController>() == null) return;
        float kmh = other.attachedRigidbody.linearVelocity.magnitude * 3.6f;
        if (kmh < 15f) return;
        vole = true;
        Rigidbody r = GetComponent<Rigidbody>();
        r.isKinematic = false;
        r.mass = 30f;
        r.linearVelocity = other.attachedRigidbody.linearVelocity * 0.6f + Vector3.up * 8f;
        r.angularVelocity = Random.insideUnitSphere * 8f;
        string[] t = genre == Genre.Chevre ? new[] { "Pardon ya 3anza !", "La chevre vole !" }
                   : genre == Genre.Mouton ? new[] { "Le berger va te tuer !", "Mouton volant !" }
                   : new[] { "L'ane est vexe !" };
        string phrase = t[Random.Range(0, t.Length)];
        animations.Dire(phrase, new Color(1f, 0.6f, 0.2f), 2.5f);
        JournalPartie.Noter("animal", genre == Genre.Chevre ? "LA CHEVRE VOLE !" : genre == Genre.Mouton ? "MOUTON VOLANT !" : "L'ANE EST VEXE",
                            phrase + " (aucun animal n'a ete blesse... presque)", true, 0.35f);
        SonsJeu.Effet(genre == Genre.Chevre ? "chevre" : genre == Genre.Mouton ? "mouton" : "ane", 1f, transform.position);
        Destroy(gameObject, 6f);
    }
}

// ---------------------------------------------------------------------- Le camion de pasteques, tres lent
public class CamionLent : MonoBehaviour
{
    AnimationsRoute animations;
    VoitureController voiture;
    CheminRoute chemin;
    Rigidbody rb;
    Bulle bulle;
    float s, lateral, vitesse;
    bool roule, garee, touche;
    float prochainCri;
    List<Vector2> zones;

    const float VITESSE = 7f;   // 25 km/h

    public void Initialiser(AnimationsRoute a, VoitureController v, CheminRoute c, float sPos, float lat, Bulle b, List<Vector2> zonesInterdites)
    {
        animations = a;
        voiture = v;
        chemin = c;
        s = sPos;
        lateral = lat;
        bulle = b;
        zones = zonesInterdites;
        rb = GetComponent<Rigidbody>();
        Placer(true);
    }

    void FixedUpdate()
    {
        if (voiture == null || !GestionMissions.EnJeu) return;
        if (garee)
        {
            // Il se range doucement sur le bas-cote et attend
            lateral = Mathf.MoveTowards(lateral, chemin.largeur / 2f + 2.5f, 1.5f * Time.fixedDeltaTime);
            Placer(false);
            return;
        }
        float sJ = chemin.Projeter(voiture.transform.position, out _, out _);
        if (!roule && sJ > s - 120f) roule = true;
        if (!roule) return;

        vitesse = Mathf.MoveTowards(vitesse, VITESSE, 3f * Time.fixedDeltaTime);
        s += vitesse * Time.fixedDeltaTime;

        // Avant un barrage ou l'arrivee : il se gare sur le bas-cote
        chemin.Evaluer(s + 30f, out Vector3 devant, out _);
        foreach (Vector2 z in zones)
            if (devant.z > z.x && devant.z < z.y) garee = true;
        if (s > chemin.Longueur - 60f) garee = true;
        Placer(false);

        if (bulle != null && sJ > s - 25f && sJ < s && Time.time > prochainCri)
        {
            prochainCri = Time.time + 5f;
            string[] t = { "Dellaa ! Dellaa bnina !", "Chbik mezrou9 ?!", "Ma t3addich, el triq dhay9a !" };
            bulle.Dire(t[Random.Range(0, t.Length)], 3f);
            SonsJeu.Effet("klaxon", 0.5f, transform.position);
        }
    }

    void Placer(bool directement)
    {
        chemin.Evaluer(s, out Vector3 p, out Vector3 tan);
        tan.y = 0f;
        tan.Normalize();
        Vector3 pos = p + Vector3.Cross(Vector3.up, tan).normalized * lateral;
        Quaternion r = Quaternion.LookRotation(tan);
        if (directement) { transform.SetPositionAndRotation(pos, r); if (rb != null) { rb.position = pos; rb.rotation = r; } }
        else { rb.MovePosition(pos); rb.MoveRotation(r); }
    }

    // Si tu touches le camion : des pasteques tombent sur la route
    void OnCollisionEnter(Collision c)
    {
        if (touche || c.rigidbody == null || c.rigidbody.GetComponent<VoitureController>() == null) return;
        touche = true;
        for (int i = 0; i < 8; i++)
        {
            GameObject p = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            p.name = "Pasteque";
            p.transform.position = transform.TransformPoint(new Vector3(Random.Range(-0.8f, 0.8f), 2.2f, -3.2f + Random.Range(-0.3f, 0.3f)));
            p.transform.localScale = new Vector3(0.45f, 0.4f, 0.55f);
            p.GetComponent<Renderer>().sharedMaterial = animations.Mat(new Color(0.15f, 0.45f, 0.15f));
            p.layer = 2;
            Rigidbody r = p.AddComponent<Rigidbody>();
            r.mass = 6f;
            r.linearVelocity = -transform.forward * Random.Range(1f, 3f) + Vector3.up * 2f + transform.right * Random.Range(-1.5f, 1.5f);
            Destroy(p, 10f);
        }
        if (bulle != null) bulle.Dire("Ya wlidi ! El dellaa !!", 3f);
        animations.Dire("Les pasteques tombent sur la route !", new Color(1f, 0.5f, 0.3f), 3f);
        JournalPartie.Noter("pasteques", "PLUIE DE PASTEQUES", "J'ai touche le camion de dellaa...", true, 0.5f);
    }
}
