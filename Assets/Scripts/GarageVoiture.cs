using UnityEngine;
using System.Collections.Generic;

// Contrebande Tunisie - le GARAGE de personnalisation (bouton GARAGE dans le menu)
// La voiture tourne sur un plateau lumineux dans un garage. A droite, 4 onglets :
//   PERFORMANCE : moteur Normal / Sport / Turbo
//   PEINTURE    : couleur de la carrosserie
//   VITRES & JANTES : vitres claires / teintees / noires, jantes chrome / noires / dorees
//   ACCESSOIRES : au retroviseur (tasbi7, khomsa), drapeau tunisien sur l'antenne
//   CACHETTE    : cacher la sel3a pour que la police ne la voie pas
//                 BACHE = une bache bleue sur les bidons, DOUBLE FOND = les bidons sous un faux plancher
//                 (avec des caisses de tomates par-dessus). Moins de chance d'etre fouille au barrage,
//                 et la police garee au bord de la route te laisse parfois passer.
// Les choix sont sauvegardes et appliques a chaque partie.
// MAGASIN : chaque objet a un prix en dinars. On l'achete une fois, ensuite on peut le remettre gratuitement.
// (Case a cocher GenerateurRoutes -> Options Jeu -> Avec Argent : decochee = tout est gratuit.)
// Ajoute automatiquement par GestionMissions : rien a placer dans la scene.
public class GarageVoiture : MonoBehaviour
{
    public static bool Ouvert { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reinitialiser() { Ouvert = false; }

    // ------------------------------------------------------------------ Les choix possibles

    static readonly string[] nomsMoteurs = { "NORMAL", "SPORT", "TURBO" };
    static readonly string[] pourcentsMoteurs = { "normal", "+15 %", "+30 %" };
    // le texte du garage suit le reglage Options Jeu -> Vitesse Voiture
    static string[] DetailsMoteurs()
    {
        string[] t = new string[3];
        for (int i = 0; i < 3; i++) t[i] = pourcentsMoteurs[i] + " - " + Mathf.RoundToInt(vitessesMax[i] * OptionsJeu.Actuel.vitesseVoiture) + " km/h";
        return t;
    }
    static readonly float[] puissances = { 1f, 1.15f, 1.3f };
    static readonly float[] vitessesMax = { 120f, 128f, 138f };

    static readonly string[] nomsPeintures = { "BLANC", "NOIR", "GRIS", "ROUGE", "JAUNE", "BLEU", "VERT", "SABLE" };
    static readonly Color[] peintures =
    {
        new Color(0.95f, 0.95f, 0.94f), new Color(0.06f, 0.06f, 0.07f), new Color(0.55f, 0.57f, 0.60f),
        new Color(0.70f, 0.08f, 0.08f), new Color(0.85f, 0.65f, 0.08f), new Color(0.10f, 0.25f, 0.60f),
        new Color(0.16f, 0.36f, 0.20f), new Color(0.78f, 0.67f, 0.48f),
    };

    static readonly string[] nomsVitres = { "CLAIRES", "TEINTEES", "NOIRES" };
    static readonly Color[] vitres =
    {
        new Color(0.45f, 0.60f, 0.70f, 0.30f), new Color(0.12f, 0.14f, 0.16f, 0.62f), new Color(0.02f, 0.02f, 0.03f, 0.88f),
    };
    static readonly string[] nomsJantes = { "CHROME", "NOIRES", "DOREES" };
    static readonly Color[] jantes = { new Color(0.80f, 0.81f, 0.84f), new Color(0.07f, 0.07f, 0.08f), new Color(0.80f, 0.62f, 0.22f) };

    static readonly string[] nomsRetro = { "RIEN", "TASBI7", "KHOMSA" };
    static readonly string[] nomsAntenne = { "RIEN", "DRAPEAU" };
    // (la bache bleue sur les bidons est enlevee : il reste RIEN ou DOUBLE FOND)
    static readonly string[] nomsCachette = { "RIEN", "DOUBLE FOND" };
    // Chance que la police GAREE au bord de la route ne remarque rien (0 % sans cachette)
    static readonly float[] chanceIgnoree = { 0f, 0.35f, 0.7f };

    // Les prix (en DT). Le premier de chaque liste est gratuit.
    static readonly int[] prixMoteurs = { 0, 150, 300 };
    static readonly int[] prixPeintures = { 0, 30, 30, 30, 30, 30, 30, 30 };
    static readonly int[] prixVitres = { 0, 40, 60 };
    static readonly int[] prixJantes = { 0, 50, 80 };
    static readonly int[] prixRetro = { 0, 20, 20 };
    static readonly int[] prixAntenne = { 0, 15 };
    static readonly int[] prixCachette = { 0, 250 };

    string messageMagasin = "";
    Color couleurMagasin = Color.white;
    float finMessageMagasin;

    static int Choix(string cle, int max) { return Mathf.Clamp(PlayerPrefs.GetInt("garage_" + cle, 0), 0, max - 1); }
    static void Garder(string cle, int v) { PlayerPrefs.SetInt("garage_" + cle, v); }

    // ------------------------------------------------------------------ La cachette (lue par la police)

    // 0 = rien, 1 = bache, 2 = double fond
    // (ancienne sauvegarde "bache" = double fond offert)
    public static int Cachette { get { return PlayerPrefs.GetInt("garage_cachette", 0) > 0 ? 2 : 0; } }

    // Chance que la police VOIE la sel3a quand tu passes un barrage calmement
    public static float ChanceVue()
    {
        OptionsJeu o = OptionsJeu.Actuel;
        if (!o.avecFouille) return 0f;
        switch (Cachette)
        {
            case 1: return o.fouilleBache;
            case 2: return o.fouilleDoubleFond;
            default: return o.fouilleSansCachette;
        }
    }

    // Chance que la police garee ne remarque rien quand tu passes devant elle
    public static float ChanceIgnoree() { return chanceIgnoree[Cachette]; }

    // Pieces de la carrosserie a repeindre (construites par ApparenceVoiture)
    static readonly HashSet<string> piecesCarrosserie = new HashSet<string>
    {
        "Caisse", "Capot", "Bossage capot", "Ceinture cabine", "Toit", "Montant A", "Montant B", "Montant C",
        "Ridelle", "Hayon", "Cadre lunette", "Paroi avant benne",
    };
    static readonly HashSet<string> piecesVitres = new HashSet<string> { "Pare-brise", "Vitre avant", "Vitre arriere", "Lunette arriere" };

    // ------------------------------------------------------------------ Appliquer les choix a la voiture

    public static void Appliquer(ApparenceVoiture app, VoitureController voiture)
    {
        if (voiture != null)
        {
            int m = Choix("moteur", 3);
            // Options Jeu -> Voiture du joueur : vitesse et acceleration (pour un jeu plus realiste)
            voiture.forceMoteur = 2500f * puissances[m] * OptionsJeu.Actuel.accelerationVoiture;
            voiture.vitesseMaxKmh = vitessesMax[m] * OptionsJeu.Actuel.vitesseVoiture;
        }
        if (app == null) return;
        Transform a = app.transform.Find("Apparence");
        if (a == null) return;

        Material peinture = Mat(peintures[Choix("peinture", peintures.Length)], 0.6f);
        Material verre = Verre(vitres[Choix("vitres", vitres.Length)]);
        Material jante = Mat(jantes[Choix("jantes", jantes.Length)], 0.8f);
        foreach (Renderer r in a.GetComponentsInChildren<Renderer>(true))
        {
            if (r.transform.parent != null && r.transform.parent.name == "Chargement") continue;
            if (piecesCarrosserie.Contains(r.name)) r.sharedMaterial = peinture;
            else if (piecesVitres.Contains(r.name)) r.sharedMaterial = verre;
        }
        foreach (Renderer r in app.GetComponentsInChildren<Renderer>(true))
            if (r.name == "Jante") r.sharedMaterial = jante;

        ConstruireAccessoires(a);
    }

    // Retroviseur interieur + accessoire suspendu + drapeau sur l'antenne
    static void ConstruireAccessoires(Transform a)
    {
        Transform ancien = a.Find("Accessoires");
        if (ancien != null)
        {
            ancien.name = "Ancien";
            Object.Destroy(ancien.gameObject);
        }
        Transform acc = new GameObject("Accessoires").transform;
        acc.SetParent(a, false);

        Material noir = Mat(new Color(0.05f, 0.05f, 0.05f), 0.5f);
        Material miroir = Mat(new Color(0.75f, 0.80f, 0.85f), 0.95f);
        Piece(acc, "Pied retro", new Vector3(0f, 1.93f, 0.74f), new Vector3(0.03f, 0.08f, 0.03f), noir);
        Piece(acc, "Retroviseur interieur", new Vector3(0f, 1.87f, 0.74f), new Vector3(0.28f, 0.08f, 0.03f), noir);
        Piece(acc, "Miroir interieur", new Vector3(0f, 1.87f, 0.725f), new Vector3(0.25f, 0.06f, 0.005f), miroir);

        switch (Choix("retro", nomsRetro.Length))
        {
            case 1:   // Tasbi7 : chapelet de perles
            {
                Material perle = Mat(new Color(0.35f, 0.12f, 0.08f), 0.8f);
                Material or = Mat(new Color(0.85f, 0.65f, 0.2f), 0.8f);
                for (int i = 0; i < 16; i++)
                {
                    float t = i / 16f * Mathf.PI * 2f;
                    Vector3 p = new Vector3(Mathf.Sin(t) * 0.035f, 1.74f - (1f - Mathf.Cos(t)) * 0.05f, 0.74f);
                    Piece(acc, "Perle", p, Vector3.one * 0.018f, perle, PrimitiveType.Sphere);
                }
                Piece(acc, "Pompon", new Vector3(0f, 1.61f, 0.74f), new Vector3(0.02f, 0.05f, 0.02f), or, PrimitiveType.Cylinder);
                Piece(acc, "Fil", new Vector3(0f, 1.8f, 0.74f), new Vector3(0.004f, 0.06f, 0.004f), perle);
                break;
            }
            case 2:   // Khomsa (main de Fatma)
            {
                Material bleu = Mat(new Color(0.15f, 0.35f, 0.75f), 0.7f);
                Material argent = Mat(new Color(0.85f, 0.85f, 0.88f), 0.9f);
                Piece(acc, "Fil", new Vector3(0f, 1.79f, 0.74f), new Vector3(0.004f, 0.08f, 0.004f), argent);
                Piece(acc, "Paume", new Vector3(0f, 1.69f, 0.74f), new Vector3(0.07f, 0.07f, 0.01f), argent);
                for (int i = 0; i < 5; i++)
                {
                    float x = -0.028f + i * 0.014f;
                    float h = (i == 0 || i == 4) ? 0.03f : 0.045f;
                    Piece(acc, "Doigt", new Vector3(x, 1.65f - h / 2f + 0.005f, 0.74f), new Vector3(0.011f, h, 0.01f), argent);
                }
                Piece(acc, "Oeil", new Vector3(0f, 1.69f, 0.733f), new Vector3(0.03f, 0.03f, 0.005f), bleu, PrimitiveType.Sphere);
                break;
            }
        }

        if (Choix("antenne", nomsAntenne.Length) == 1)
        {
            // Petit drapeau tunisien en haut de l'antenne
            Material rouge = Mat(new Color(0.85f, 0.05f, 0.08f), 0.3f);
            Material blanc = Mat(Color.white, 0.3f);
            Piece(acc, "Drapeau", new Vector3(0.7f, 2.42f, 0.48f), new Vector3(0.01f, 0.16f, 0.24f), rouge);
            Piece(acc, "Disque blanc", new Vector3(0.706f, 2.42f, 0.48f), new Vector3(0.11f, 0.004f, 0.11f), blanc, PrimitiveType.Cylinder)
                .localRotation = Quaternion.Euler(0f, 0f, 90f);
            Piece(acc, "Croissant", new Vector3(0.709f, 2.42f, 0.485f), new Vector3(0.07f, 0.004f, 0.07f), rouge, PrimitiveType.Cylinder)
                .localRotation = Quaternion.Euler(0f, 0f, 90f);
            Piece(acc, "Disque blanc 2", new Vector3(0.711f, 2.42f, 0.49f), new Vector3(0.055f, 0.004f, 0.055f), blanc, PrimitiveType.Cylinder)
                .localRotation = Quaternion.Euler(0f, 0f, 90f);
        }

        ConstruireCachette(acc, a);
    }

    // La cachette dans la benne : bache bleue, ou double fond avec des caisses de tomates
    static void ConstruireCachette(Transform acc, Transform a)
    {
        int c = Cachette;
        Transform chargement = a.Find("Chargement");
        // Double fond : les bidons sont sous le faux plancher, on ne les voit plus
        if (chargement != null) chargement.gameObject.SetActive(c != 2);

        // La benne va de z = -0.12 a z = -2.24, le haut des ridelles est a 1.35 m
        const float zc = -1.18f, lg = 2.08f;
        if (c == 1)
        {
            Material bache = Mat(new Color(0.12f, 0.32f, 0.72f), 0.35f);
            Material corde = Mat(new Color(0.70f, 0.55f, 0.30f), 0.2f);
            Piece(acc, "Bache", new Vector3(0f, 1.68f, zc), new Vector3(1.62f, 0.62f, lg), bache);
            Piece(acc, "Bache dessus", new Vector3(0f, 1.99f, zc), new Vector3(1.5f, lg / 2f, 0.22f), bache, PrimitiveType.Cylinder)
                .localRotation = Quaternion.Euler(90f, 0f, 0f);
            for (int k = 0; k < 3; k++)
            {
                float z = -0.5f - k * 0.68f;
                Piece(acc, "Corde bache", new Vector3(0f, 2.1f, z), new Vector3(1.64f, 0.025f, 0.025f), corde);
                for (int cote = -1; cote <= 1; cote += 2)
                    Piece(acc, "Corde bache cote", new Vector3(cote * 0.82f, 1.72f, z), new Vector3(0.025f, 0.76f, 0.025f), corde);
            }
        }
        else if (c == 2)
        {
            Material plancher = Mat(new Color(0.10f, 0.10f, 0.10f), 0.3f);
            Material bois = Mat(new Color(0.62f, 0.45f, 0.25f), 0.15f);
            Material tomate = Mat(new Color(0.85f, 0.12f, 0.08f), 0.6f);
            Piece(acc, "Faux plancher", new Vector3(0f, 1.12f, zc), new Vector3(1.52f, 0.04f, lg), plancher);
            // 4 caisses de tomates pour faire croire qu'on est agriculteur
            for (int i = 0; i < 4; i++)
            {
                float x = (i % 2 == 0) ? -0.36f : 0.36f;
                float z = (i < 2) ? -0.7f : -1.6f;
                Piece(acc, "Caisse tomates", new Vector3(x, 1.27f, z), new Vector3(0.62f, 0.26f, 0.48f), bois);
                for (int t = 0; t < 6; t++)
                    Piece(acc, "Tomate", new Vector3(x - 0.2f + (t % 3) * 0.2f, 1.42f, z - 0.1f + (t / 3) * 0.2f),
                          Vector3.one * 0.15f, tomate, PrimitiveType.Sphere);
            }
        }
    }

    // ------------------------------------------------------------------ Le garage

    VoitureController voiture;
    ApparenceVoiture apparence;
    Rigidbody rb;
    System.Action quandFini;
    Transform salle;
    Vector3 posAvant;
    Quaternion rotAvant;
    bool cinematiqueAvant;
    float angle = 30f;
    float rotationManuelle;
    int onglet = 1;
    Vector3 centre;
    float hauteurVoiture;
    CameraClearFlags fondAvant;
    Color couleurFondAvant;
    bool brumeAvant;

    static readonly Vector3 POSITION_GARAGE = new Vector3(0f, 0.3f, -420f);

    public void Ouvrir(VoitureController v, ApparenceVoiture app, System.Action fin)
    {
        voiture = v;
        apparence = app;
        quandFini = fin;
        rb = v.GetComponent<Rigidbody>();
        Ouvert = true;
        CameraJeu.Pause = true;

        posAvant = v.transform.position;
        rotAvant = v.transform.rotation;
        cinematiqueAvant = rb.isKinematic;

        // Hauteur de la voiture au-dessus du sol (pour la poser pareil sur le plateau)
        hauteurVoiture = 0.8f;
        float plusProche = float.MaxValue;
        foreach (RaycastHit h in Physics.RaycastAll(posAvant + Vector3.up * 2f, Vector3.down, 10f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (h.collider.attachedRigidbody == rb) continue;
            if (h.distance < plusProche) { plusProche = h.distance; hauteurVoiture = posAvant.y - h.point.y; }
        }
        hauteurVoiture = Mathf.Clamp(hauteurVoiture, 0.2f, 1.5f);

        centre = POSITION_GARAGE;
        ConstruireSalle();
        rb.isKinematic = true;
        PlacerVoiture();

        Camera c = CameraJeu.Principale;
        if (c != null)
        {
            fondAvant = c.clearFlags;
            couleurFondAvant = c.backgroundColor;
            c.clearFlags = CameraClearFlags.SolidColor;
            c.backgroundColor = new Color(0.05f, 0.05f, 0.06f);
            c.fieldOfView = 50f;
        }
        brumeAvant = RenderSettings.fog;
        RenderSettings.fog = false;
    }

    void Fermer()
    {
        Garder("ok", 1);
        PlayerPrefs.Save();
        rb.isKinematic = cinematiqueAvant;
        voiture.transform.SetPositionAndRotation(posAvant, rotAvant);
        rb.position = posAvant;
        rb.rotation = rotAvant;
        Camera c = CameraJeu.Principale;
        if (c != null) { c.clearFlags = fondAvant; c.backgroundColor = couleurFondAvant; }
        RenderSettings.fog = brumeAvant;
        if (salle != null) Destroy(salle.gameObject);
        Ouvert = false;
        CameraJeu.Pause = false;
        quandFini?.Invoke();
        Destroy(this);
    }

    void PlacerVoiture()
    {
        Vector3 p = centre + Vector3.up * (0.12f + hauteurVoiture);
        Quaternion r = Quaternion.Euler(0f, angle, 0f);
        voiture.transform.SetPositionAndRotation(p, r);
        rb.position = p;
        rb.rotation = r;
    }

    void Update()
    {
        // Le plateau tourne doucement (plus vite avec les fleches)
        angle += (12f + rotationManuelle) * Time.deltaTime;
        rotationManuelle = Mathf.MoveTowards(rotationManuelle, 0f, 120f * Time.deltaTime);
        PlacerVoiture();
        if (plateau != null) plateau.localRotation = Quaternion.Euler(0f, angle, 0f);
    }

    void LateUpdate()
    {
        Camera c = CameraJeu.Principale;
        if (c == null) return;
        Vector3 pos = centre + new Vector3(-0.6f, 2.3f, -7.8f);
        c.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(centre + new Vector3(1.4f, 0.7f, 0f) - pos));
    }

    // ------------------------------------------------------------------ Construction de la salle

    Transform plateau;

    void ConstruireSalle()
    {
        salle = new GameObject("Garage").transform;
        salle.position = centre;
        Material sol = Mat(new Color(0.16f, 0.16f, 0.17f), 0.75f);
        Material mur = Mat(new Color(0.62f, 0.63f, 0.66f), 0.3f);
        Material murFonce = Mat(new Color(0.30f, 0.31f, 0.33f), 0.3f);
        Material porte = Mat(new Color(0.22f, 0.23f, 0.25f), 0.5f);
        Material bande = Mat(new Color(0.85f, 0.75f, 0.1f), 0.3f);
        Material neon = Lumineux(new Color(0.15f, 0.85f, 1f), 3f);
        Material blancLumiere = Lumineux(new Color(1f, 1f, 0.95f), 2.5f);
        Material plateauMat = Mat(new Color(0.10f, 0.10f, 0.11f), 0.9f);

        // Sol, murs, plafond
        Bloc("Sol", new Vector3(0f, -0.25f, 0f), new Vector3(24f, 0.5f, 24f), sol);
        Bloc("Mur fond", new Vector3(0f, 3.5f, 9f), new Vector3(24f, 7.5f, 0.4f), mur);
        Bloc("Mur gauche", new Vector3(-10f, 3.5f, 0f), new Vector3(0.4f, 7.5f, 24f), mur);
        Bloc("Mur droit", new Vector3(10f, 3.5f, 0f), new Vector3(0.4f, 7.5f, 24f), mur);
        Bloc("Mur derriere", new Vector3(0f, 3.5f, -11f), new Vector3(24f, 7.5f, 0.4f), murFonce);
        Bloc("Plafond", new Vector3(0f, 7.2f, 0f), new Vector3(24f, 0.3f, 24f), murFonce);
        Bloc("Plinthe", new Vector3(0f, 0.3f, 8.75f), new Vector3(20f, 0.6f, 0.1f), murFonce);

        // Deux portes de garage a lames (rideaux metalliques)
        for (int c = -1; c <= 1; c += 2)
        {
            float x = c * 4.5f;
            Bloc("Rideau", new Vector3(x, 2.5f, 8.75f), new Vector3(5f, 5f, 0.1f), porte);
            for (int k = 0; k < 16; k++)
                Bloc("Lame", new Vector3(x, 0.2f + k * 0.31f, 8.68f), new Vector3(5f, 0.04f, 0.05f), murFonce);
            Bloc("Caisson", new Vector3(x, 5.3f, 8.6f), new Vector3(5.4f, 0.6f, 0.5f), murFonce);
            Bloc("Bande jaune", new Vector3(x, 0.1f, 8.6f), new Vector3(5f, 0.2f, 0.12f), bande);
        }

        // Grand texte sur le mur
        Texte("GARAGE", new Vector3(0f, 6.4f, 8.75f), 0.1f, new Color(0.9f, 0.95f, 1f));
        Texte("CONTREBANDE", new Vector3(0f, 2.6f, 8.75f), 0.035f, new Color(0.15f, 0.85f, 1f));

        // Plateau tournant avec anneau lumineux
        Bloc("Anneau lumineux", new Vector3(0f, 0.02f, 0f), new Vector3(7.4f, 0.04f, 7.4f), neon, PrimitiveType.Cylinder);
        Bloc("Plateau", new Vector3(0f, 0.06f, 0f), new Vector3(7f, 0.06f, 7f), plateauMat, PrimitiveType.Cylinder);
        plateau = new GameObject("Rayures tournantes").transform;
        plateau.SetParent(salle, false);
        plateau.localPosition = new Vector3(0f, 0.125f, 0f);
        for (int k = 0; k < 4; k++)
        {
            GameObject rayure = GameObject.CreatePrimitive(PrimitiveType.Cube);
            rayure.name = "Rayure";
            Destroy(rayure.GetComponent<Collider>());
            rayure.transform.SetParent(plateau, false);
            rayure.transform.localRotation = Quaternion.Euler(0f, k * 45f, 0f);
            rayure.transform.localScale = new Vector3(0.05f, 0.01f, 6.6f);
            rayure.GetComponent<Renderer>().sharedMaterial = neon;
        }
        // Lignes au sol (bandes de parking)
        for (int c = -1; c <= 1; c += 2)
            Bloc("Ligne", new Vector3(c * 5.5f, 0.01f, 0f), new Vector3(0.15f, 0.02f, 16f), bande);

        // Neons au plafond + vraies lumieres
        for (int k = -1; k <= 1; k++)
            Bloc("Neon", new Vector3(k * 4f, 7.0f, 0f), new Vector3(0.25f, 0.08f, 10f), blancLumiere);
        Lumiere(new Vector3(0f, 6f, -2f), LightType.Spot, 10f, 18f, new Color(1f, 0.97f, 0.9f), 70f);
        Lumiere(new Vector3(-5f, 4f, -4f), LightType.Point, 3.5f, 14f, new Color(1f, 0.95f, 0.85f));
        Lumiere(new Vector3(5f, 4f, -4f), LightType.Point, 3.5f, 14f, new Color(1f, 0.95f, 0.85f));
        Lumiere(new Vector3(0f, 0.6f, 0f), LightType.Point, 2.5f, 6f, new Color(0.2f, 0.8f, 1f));
        Lumiere(new Vector3(0f, 4f, 6f), LightType.Point, 2f, 12f, new Color(0.8f, 0.85f, 1f));

        // Pneus et bidons ranges dans un coin
        Material pneu = Mat(new Color(0.05f, 0.05f, 0.05f), 0.2f);
        for (int k = 0; k < 4; k++)
            Bloc("Pneu", new Vector3(-8.5f, 0.15f + k * 0.3f, 6.5f), new Vector3(0.75f, 0.14f, 0.75f), pneu, PrimitiveType.Cylinder);
        Material bidon = Mat(new Color(0.12f, 0.33f, 0.70f), 0.4f);
        for (int k = 0; k < 6; k++)
            Bloc("Bidon", new Vector3(7.6f + (k % 3) * 0.25f, 0.2f + (k / 3) * 0.42f, 7f), new Vector3(0.18f, 0.4f, 0.33f), bidon);
    }

    GameObject Bloc(string nom, Vector3 local, Vector3 taille, Material m, PrimitiveType type = PrimitiveType.Cube)
    {
        GameObject g = GameObject.CreatePrimitive(type);
        g.name = nom;
        Destroy(g.GetComponent<Collider>());
        g.transform.SetParent(salle, false);
        g.transform.localPosition = local;
        g.transform.localScale = taille;
        g.GetComponent<Renderer>().sharedMaterial = m;
        return g;
    }

    void Lumiere(Vector3 local, LightType type, float intensite, float portee, Color c, float angleSpot = 60f)
    {
        GameObject g = new GameObject("Lumiere garage");
        g.transform.SetParent(salle, false);
        g.transform.localPosition = local;
        g.transform.localRotation = Quaternion.Euler(70f, 0f, 0f);
        Light l = g.AddComponent<Light>();
        l.type = type;
        l.intensity = intensite;
        l.range = portee;
        l.color = c;
        l.spotAngle = angleSpot;
        l.shadows = type == LightType.Spot ? LightShadows.Soft : LightShadows.None;
    }

    void Texte(string texte, Vector3 local, float taille, Color c)
    {
        GameObject t = new GameObject("Texte " + texte);
        t.transform.SetParent(salle, false);
        t.transform.localPosition = local - new Vector3(0f, 0f, 0.1f);
        TextMesh tm = t.AddComponent<TextMesh>();
        tm.text = texte;
        tm.fontSize = 90;
        tm.characterSize = taille;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.color = c;
        tm.fontStyle = FontStyle.Bold;
        Font f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (f != null) { tm.font = f; t.GetComponent<MeshRenderer>().sharedMaterial = f.material; }
    }

    // ------------------------------------------------------------------ Ecran du garage

    void OnGUI()
    {
        // Titre
        GUIStyle titre = new GUIStyle(GUI.skin.label) { fontSize = 40, fontStyle = FontStyle.Bold };
        titre.normal.textColor = Color.white;
        Ombre(new Rect(24, 16, 700, 54), OptionsJeu.Actuel.avecArgent ? "MAGASIN DU GARAGE" : "PERSONNALISATION", titre);
        if (OptionsJeu.Actuel.avecArgent)
        {
            GUIStyle dt = new GUIStyle(GUI.skin.label) { fontSize = 30, fontStyle = FontStyle.Bold };
            dt.normal.textColor = new Color(0.4f, 1f, 0.5f);
            Ombre(new Rect(24, 70, 500, 40), "Ton argent : " + Argent.Texte(Argent.Total), dt);
        }
        if (Time.time < finMessageMagasin)
        {
            GUIStyle mm = new GUIStyle(GUI.skin.label) { fontSize = 24, fontStyle = FontStyle.Bold };
            mm.normal.textColor = couleurMagasin;
            Ombre(new Rect(24, Screen.height - 70, Screen.width - 420, 40), messageMagasin, mm);
        }

        // Fleches pour tourner la voiture
        GUIStyle fleche = new GUIStyle(GUI.skin.button) { fontSize = 40, fontStyle = FontStyle.Bold };
        float yF = Screen.height * 0.45f;
        if (GUI.RepeatButton(new Rect(24, yF, 70, 70), "<", fleche)) rotationManuelle = -90f;
        if (GUI.RepeatButton(new Rect(Screen.width - 380 - 90, yF, 70, 70), ">", fleche)) rotationManuelle = 90f;

        // Panneau de droite
        float lp = 360f;
        Rect panneau = new Rect(Screen.width - lp - 10, 10, lp, Screen.height - 20);
        Color avant = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.82f);
        GUI.DrawTexture(panneau, Texture2D.whiteTexture);
        GUI.color = avant;

        float x = panneau.x + 12, l = lp - 24, y = panneau.y + 12;
        string[] onglets = { "PERFORMANCE", "PEINTURE", "VITRES & JANTES", "ACCESSOIRES", "CACHETTE" };
        GUIStyle tab = new GUIStyle(GUI.skin.button) { fontSize = 17, fontStyle = FontStyle.Bold };
        for (int i = 0; i < onglets.Length; i++)
        {
            Color b = GUI.backgroundColor;
            GUI.backgroundColor = i == onglet ? new Color(0.35f, 1f, 0.3f) : new Color(0.55f, 0.55f, 0.58f);
            if (GUI.Button(new Rect(x, y, l, 38), onglets[i], tab)) onglet = i;
            GUI.backgroundColor = b;
            y += 44;
        }
        y += 10;

        bool change = false;
        switch (onglet)
        {
            case 0:
                change |= Liste(ref y, x, l, "MOTEUR", "moteur", nomsMoteurs, DetailsMoteurs(), null, prixMoteurs);
                Info(ref y, x, l, "Plus de puissance : plus facile de semer la police.");
                break;
            case 1:
                change |= Liste(ref y, x, l, "COULEUR", "peinture", nomsPeintures, null, peintures, prixPeintures);
                break;
            case 2:
                change |= Liste(ref y, x, l, "VITRES", "vitres", nomsVitres, null, vitres, prixVitres);
                change |= Liste(ref y, x, l, "JANTES", "jantes", nomsJantes, null, jantes, prixJantes);
                break;
            case 3:
                change |= Liste(ref y, x, l, "AU RETROVISEUR", "retro", nomsRetro, null, null, prixRetro);
                change |= Liste(ref y, x, l, "SUR L'ANTENNE", "antenne", nomsAntenne, null, null, prixAntenne);
                Info(ref y, x, l, "Regarde-les en vue interieure (touche C) pendant la course.");
                break;
            case 4:
            {
                OptionsJeu o = OptionsJeu.Actuel;
                float[] vue = { o.fouilleSansCachette, o.fouilleDoubleFond };
                string[] details = new string[nomsCachette.Length];
                for (int i = 0; i < details.Length; i++)
                    details[i] = o.avecFouille ? "Police te voit : " + Mathf.RoundToInt(vue[i] * 100f) + " %" : "Pas de fouille";
                change |= Liste(ref y, x, l, "CACHER LA SEL3A", "cachette", nomsCachette, details, null, prixCachette);
                Info(ref y, x, l, "Au barrage, la police peut fouiller : si elle voit la sel3a, elle te poursuit !");
                break;
            }
        }
        if (change) Appliquer(apparence, voiture);

        // Bouton retour
        GUIStyle retour = new GUIStyle(GUI.skin.button) { fontSize = 20, fontStyle = FontStyle.Bold };
        Color bg = GUI.backgroundColor;
        GUI.backgroundColor = new Color(0.3f, 0.9f, 0.4f);
        if (GUI.Button(new Rect(x, panneau.yMax - 62, l, 50), "ENREGISTRER ET RETOUR", retour)) Fermer();
        GUI.backgroundColor = bg;
    }

    // Une liste de choix (2 par ligne) ; renvoie true si le joueur a change quelque chose
    bool Liste(ref float y, float x, float l, string titre, string cle, string[] noms, string[] details, Color[] couleurs, int[] prix)
    {
        GUIStyle t = new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold };
        t.normal.textColor = Color.white;
        GUI.Label(new Rect(x, y, l, 26), titre, t);
        y += 28;

        int actuel = Choix(cle, noms.Length);
        bool change = false;
        float lb = (l - 10) / 2f, hb = details != null ? 58f : 44f;
        GUIStyle b = new GUIStyle(GUI.skin.button) { fontSize = 15, fontStyle = FontStyle.Bold, wordWrap = true, richText = true };
        for (int i = 0; i < noms.Length; i++)
        {
            Rect r = new Rect(x + (i % 2) * (lb + 10), y + (i / 2) * (hb + 8), lb, hb);
            Color avant = GUI.backgroundColor;
            GUI.backgroundColor = i == actuel ? new Color(0.6f, 0.2f, 1f) : new Color(0.35f, 0.35f, 0.38f);
            bool magasin = OptionsJeu.Actuel.avecArgent && prix != null && i < prix.Length;
            bool achete = !magasin || i == actuel || Argent.EstAchete(cle, i);
            string etiquette = i == actuel ? "\n<size=11>EQUIPE</size>"
                             : (achete ? "" : "\n<size=12><color=#7CFF7C>" + prix[i] + " DT</color></size>");
            string texte = noms[i] + (details != null ? "\n<size=12>" + details[i] + "</size>" : "") + etiquette;
            if (GUI.Button(r, texte, b) && i != actuel)
            {
                if (achete) { Garder(cle, i); change = true; }
                else if (Argent.Payer(prix[i]))
                {
                    Argent.MarquerAchete(cle, i);
                    Garder(cle, i);
                    change = true;
                    DireMagasin("Achete : " + noms[i] + "  -" + prix[i] + " DT", new Color(0.4f, 1f, 0.5f));
                    SonsJeu.Effet("bip_fort", 0.6f);
                }
                else DireMagasin("Pas assez d'argent : il te faut " + prix[i] + " DT (tu as " + Argent.Total + " DT)", new Color(1f, 0.4f, 0.3f));
            }
            GUI.backgroundColor = avant;
            if (couleurs != null)
            {
                Color c = GUI.color;
                Color pastille = couleurs[i];
                pastille.a = 1f;
                GUI.color = pastille;
                GUI.DrawTexture(new Rect(r.x + 6, r.y + 6, 14, 14), Texture2D.whiteTexture);
                GUI.color = c;
            }
        }
        y += Mathf.CeilToInt(noms.Length / 2f) * (hb + 8) + 10;
        return change;
    }

    void DireMagasin(string texte, Color c)
    {
        messageMagasin = texte;
        couleurMagasin = c;
        finMessageMagasin = Time.time + 3f;
    }

    void Info(ref float y, float x, float l, string texte)
    {
        GUIStyle s = new GUIStyle(GUI.skin.label) { fontSize = 14, wordWrap = true, fontStyle = FontStyle.Italic };
        s.normal.textColor = new Color(1f, 1f, 1f, 0.7f);
        GUI.Label(new Rect(x, y, l, 40), texte, s);
        y += 44;
    }

    static void Ombre(Rect r, string t, GUIStyle st)
    {
        Color c = st.normal.textColor;
        st.normal.textColor = new Color(0f, 0f, 0f, 0.8f);
        GUI.Label(new Rect(r.x + 2, r.y + 2, r.width, r.height), t, st);
        st.normal.textColor = c;
        GUI.Label(r, t, st);
    }

    // ------------------------------------------------------------------ Outils

    static Transform Piece(Transform parent, string nom, Vector3 pos, Vector3 taille, Material mat,
                           PrimitiveType type = PrimitiveType.Cube)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = nom;
        Object.Destroy(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = taille;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go.transform;
    }

    static Material Mat(Color c, float brillance)
    {
        Shader s = Shader.Find("Universal Render Pipeline/Lit");
        if (s == null) s = Shader.Find("Standard");
        Material m = new Material(s);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
        m.color = c;
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", brillance);
        if (m.HasProperty("_Glossiness")) m.SetFloat("_Glossiness", brillance);
        return m;
    }

    static Material Lumineux(Color c, float intensite)
    {
        Material m = Mat(c, 0.5f);
        m.EnableKeyword("_EMISSION");
        if (m.HasProperty("_EmissionColor")) m.SetColor("_EmissionColor", c * intensite);
        return m;
    }

    static Material Verre(Color c)
    {
        Material m = Mat(c, 0.95f);
        if (m.HasProperty("_Surface"))
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        }
        else
        {
            m.SetFloat("_Mode", 3f);
            m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetInt("_ZWrite", 0);
            m.EnableKeyword("_ALPHABLEND_ON");
        }
        m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        return m;
    }
}
