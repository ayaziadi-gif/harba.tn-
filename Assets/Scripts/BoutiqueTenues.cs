using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections.Generic;

// Contrebande Tunisie - LE HANOUT DE 3AM BECHIR : la boutique artisanale (bouton GARAGE du menu)
// Une boutique tunisienne revisitee : murs blanchis a la chaux, zellige, porte en bois sculpte,
// fenetre bleue a moucharabieh, lanternes en cuivre, kilims, jarres, couffins, cage a oiseaux
// de Sidi Bou Said, etageres de chechias, portant de jebbas et de sefseris, coffre a foutas,
// table de balghas, plateau de bijoux... et un grand MIROIR devant une plateforme en zellige.
// PROMENADE : tu marches dans la boutique (ZQSD / fleches). Pres d'un meuble : E = essayer.
// ESSAYAGE  : ton personnage sur la plateforme, tu essaies les articles EN DIRECT,
//             COMPARER montre l'ancienne tenue a cote, GARDER achete et sauvegarde la tenue.
// L'ancien garage du pick-up (moteur, peinture, cachette...) reste la : bouton ATELIER DU PICK-UP.
// Ajoute par GestionMissions : rien a placer dans la scene.
public class BoutiqueTenues : MonoBehaviour
{
    public static bool Ouverte { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reinitialiser() { Ouverte = false; }

    static readonly Vector3 O = new Vector3(0f, 220f, -1000f);
    static readonly Vector3 PLATEFORME = new Vector3(0f, 0.25f, 2.4f);

    enum Mode { Promenade, Essayage }

    class Station
    {
        public string nom, invite;
        public Vector3 point;          // ou se placer (local a la boutique)
        public Tenues.Partie partie;
    }

    Mode mode = Mode.Promenade;
    System.Action quandFini, versAtelier;
    ApparenceVoiture apparence;
    Camera cam;
    CameraClearFlags fondAvant;
    Color couleurAvant;
    float fovAvant;
    bool brumeAvant;
    Vector3 posCam;
    Quaternion rotCam;
    bool camPlacee;

    Transform salle;
    HerosVivant heros, avant, artisan;
    Heros.Fiche fiche;
    Tenues.Choix sauve, essai;
    Tenues.Partie onglet = Tenues.Partie.Coiffe;
    bool comparer;
    float rotationHeros;
    float defilement;
    readonly List<Station> stations = new List<Station>();
    Station proche;
    Vector3? cibleMarche;
    Station cibleStation;
    float debutMarche;
    string parole = "";
    float debutParole;
    string message = "";
    float finMessage;
    Color couleurMessage = Color.white;
    Camera camMiroir;
    RenderTexture rtMiroir;
    float debut;

    static Heros.Fiche ficheArtisan;

    // ------------------------------------------------------------------ Ouvrir / fermer

    public void Ouvrir(ApparenceVoiture app, System.Action fin, System.Action atelier)
    {
        apparence = app;
        quandFini = fin;
        versAtelier = atelier;
        Ouverte = true;
        debut = Time.unscaledTime;
        CameraJeu.Pause = true;
        cam = CameraJeu.Principale != null ? CameraJeu.Principale : Camera.main;
        if (cam != null)
        {
            fondAvant = cam.clearFlags;
            couleurAvant = cam.backgroundColor;
            fovAvant = cam.fieldOfView;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.05f, 0.04f, 0.04f);
        }
        brumeAvant = RenderSettings.fog;
        RenderSettings.fog = false;

        Construire();
        fiche = Heros.Choisi;
        ChargerHeros();
        Dire("Ahla w sahla ! Hanout 3am Bechir : kol chay 5edmet yed.");
    }

    void Fermer(bool atelier)
    {
        if (cam != null) { cam.clearFlags = fondAvant; cam.backgroundColor = couleurAvant; cam.fieldOfView = fovAvant; }
        RenderSettings.fog = brumeAvant;
        if (salle != null) Destroy(salle.gameObject);
        if (rtMiroir != null) rtMiroir.Release();
        Ouverte = false;
        CameraJeu.Pause = false;
        // le chauffeur du pick-up porte la nouvelle tenue
        try { if (apparence != null) apparence.VerifierChauffeur(); } catch (System.Exception e) { Debug.LogException(e); }
        PlayerPrefs.Save();
        if (atelier) versAtelier?.Invoke(); else quandFini?.Invoke();
        Destroy(this);
    }

    void OnDestroy()
    {
        if (Ouverte)
        {
            Ouverte = false;
            CameraJeu.Pause = false;
            RenderSettings.fog = brumeAvant;
        }
    }

    Vector3 Monde(Vector3 local) { return O + local; }

    // ------------------------------------------------------------------ Le personnage

    void ChargerHeros()
    {
        sauve = Tenues.Charger(fiche);
        essai = sauve.Copie();
        Vector3 p = mode == Mode.Essayage ? Monde(PLATEFORME) : (heros != null ? heros.transform.position : Monde(new Vector3(0f, 0f, -2.6f)));
        Quaternion r = mode == Mode.Essayage ? Quaternion.Euler(0f, 180f + rotationHeros, 0f) : (heros != null ? heros.transform.rotation : Quaternion.identity);
        Reconstruire(p, r);
    }

    void Reconstruire(Vector3 p, Quaternion r)
    {
        HerosVivant.Anim a = heros != null && mode == Mode.Promenade ? heros.Actuelle : HerosVivant.Anim.Attente;
        if (heros != null) Destroy(heros.gameObject);
        heros = HerosVivant.Creer(fiche, p, r, salle, false, Tenues.Look(fiche, essai));
        if (mode == Mode.Essayage) heros.RegarderVers = cam != null ? cam.transform : null;
        if (a == HerosVivant.Anim.Marche) heros.Jouer(HerosVivant.Anim.Marche);
        MettreAJourAvant();
    }

    void MettreAJourAvant()
    {
        if (avant != null) Destroy(avant.gameObject);
        avant = null;
        if (!comparer || mode != Mode.Essayage) return;
        avant = HerosVivant.Creer(fiche, Monde(PLATEFORME + new Vector3(-1.25f, -0.25f, -0.2f)), Quaternion.Euler(0f, 165f, 0f), salle, false, Tenues.Look(fiche, sauve));
        avant.RegarderVers = cam != null ? cam.transform : null;
    }

    void Essayer(Tenues.Article a)
    {
        if (a.partie == Tenues.Partie.Accessoire)
        {
            int acc = essai.accessoires >= 0 ? essai.accessoires : (int)fiche.look.accessoires;
            acc ^= (int)a.accessoire;
            essai.accessoires = acc;
        }
        else essai.Mettre(a.partie, essai.De(a.partie) == a.id ? "" : a.id);
        Reconstruire(heros.transform.position, heros.transform.rotation);
        heros.Jouer(HerosVivant.Anim.Reaction, 0.5f, HerosVivant.Anim.Attente);
        SonsJeu.Effet("bip", 0.35f);
        if (Random.value < 0.45f) Dire(CommentaireArtisan(a));
    }

    bool Porte(Tenues.Article a)
    {
        if (a.partie == Tenues.Partie.Accessoire)
        {
            int acc = essai.accessoires >= 0 ? essai.accessoires : (int)fiche.look.accessoires;
            return (acc & (int)a.accessoire) != 0;
        }
        return essai.De(a.partie) == a.id;
    }

    // Les articles portes dans l'essai qui ne sont pas encore achetes
    List<Tenues.Article> AAcheter()
    {
        List<Tenues.Article> l = new List<Tenues.Article>();
        foreach (Tenues.Partie p in new[] { Tenues.Partie.Coiffe, Tenues.Partie.Haut, Tenues.Partie.Bas, Tenues.Partie.Chaussures })
        {
            Tenues.Article a = Tenues.Trouver(essai.De(p));
            if (a != null && !Tenues.Achete(a)) l.Add(a);
        }
        if (essai.accessoires >= 0)
        {
            int origine = (int)fiche.look.accessoires;
            foreach (Tenues.Article a in Tenues.De(Tenues.Partie.Accessoire, fiche))
                if ((essai.accessoires & (int)a.accessoire) != 0 && (origine & (int)a.accessoire) == 0 && !Tenues.Achete(a)) l.Add(a);
        }
        return l;
    }

    int Cout()
    {
        int c = 0;
        foreach (Tenues.Article a in AAcheter()) c += a.prix;
        return c;
    }

    void Garder()
    {
        int cout = Cout();
        if (cout > 0 && OptionsJeu.Actuel.avecArgent)
        {
            if (!Argent.Payer(cout))
            {
                Message("Pas assez d'argent : il te faut " + cout + " DT", new Color(1f, 0.45f, 0.35f));
                Dire("Ya wlidi, el flous ma tkaffich... arja3 ba3d el livraison.");
                return;
            }
            foreach (Tenues.Article a in AAcheter()) Tenues.MarquerAchete(a);
        }
        Tenues.Sauver(fiche, essai);
        sauve = essai.Copie();
        MettreAJourAvant();
        heros.Jouer(HerosVivant.Anim.Victoire, 2.2f);
        heros.Parler(1.5f);
        SonsJeu.Effet("bip_fort", 0.6f);
        Message(cout > 0 ? "Tenue achetee et gardee : -" + cout + " DT" : "Tenue gardee !", StyleUI.Or);
        Dire("Mabrouk ! Elbesha bel sa77a, ya wlidi.");
    }

    void Annuler()
    {
        essai = sauve.Copie();
        Reconstruire(heros.transform.position, heros.transform.rotation);
        Dire("Ma3lich, chouf 3la ra7tek.");
    }

    void Origine()
    {
        essai = new Tenues.Choix();
        Reconstruire(heros.transform.position, heros.transform.rotation);
        Message("Tenue d'origine de " + fiche.nom, StyleUI.Creme);
    }

    void ChangerHeros(int d)
    {
        List<Heros.Fiche> ok = new List<Heros.Fiche>();
        foreach (Heros.Fiche f in Heros.Tous) if (Heros.Debloque(f)) ok.Add(f);
        if (ok.Count <= 1) { Message("Debloque d'autres personnages pour les habiller !", StyleUI.Ocre); return; }
        int i = Mathf.Max(0, ok.IndexOf(fiche));
        fiche = ok[(i + d + ok.Count) % ok.Count];
        rotationHeros = 0f;
        ChargerHeros();
        heros.Jouer(HerosVivant.Anim.Salut, 1.4f);
        heros.Parler(1.2f);
    }

    void Essayage(Tenues.Partie p)
    {
        mode = Mode.Essayage;
        onglet = p;
        defilement = 0f;
        rotationHeros = 0f;
        cibleMarche = null;
        if (heros != null)
        {
            heros.transform.SetPositionAndRotation(Monde(PLATEFORME), Quaternion.Euler(0f, 180f, 0f));
            heros.Jouer(HerosVivant.Anim.Salut, 1.2f);
            heros.RegarderVers = cam != null ? cam.transform : null;
        }
        MettreAJourAvant();
        if (artisan != null) artisan.Jouer(HerosVivant.Anim.Salut, 1.2f);
        Dire(p == Tenues.Partie.Coiffe ? "El chechia hedhi men souk el Chaouachia, asliya !"
           : p == Tenues.Partie.Haut ? "Jebba, sefseri, keswa... kol chay mfasel 3la 9eddek."
           : p == Tenues.Partie.Accessoire ? "El dheb mta3 Djerba, ya wlidi, chouf kifech yelma3."
           : "9is, w ken ma 3jbekch, nbadlou.");
    }

    void RetourPromenade()
    {
        if (Cout() > 0 || essai.Signature != sauve.Signature) { essai = sauve.Copie(); }
        mode = Mode.Promenade;
        comparer = false;
        if (heros != null)
        {
            Reconstruire(Monde(PLATEFORME + new Vector3(0f, -0.25f, -1.4f)), Quaternion.Euler(0f, 180f, 0f));
            heros.RegarderVers = null;
        }
        MettreAJourAvant();
    }

    // ------------------------------------------------------------------ L'artisan

    void Dire(string t)
    {
        parole = t;
        debutParole = Time.unscaledTime;
        if (artisan != null) artisan.Parler(Mathf.Clamp(t.Length / 20f, 1f, 3f));
    }

    string CommentaireArtisan(Tenues.Article a)
    {
        string[] c =
        {
            "Ya3tik essa77a, tli9lek barcha !",
            "Hedhi 5edmet yed, ma tal9ahech fi blasa o5ra.",
            "Rak kima el 3aris, ya wlidi !",
            "Chouf fel mraya... chbeb wala la ?",
            "Hedha " + a.nom.ToLower() + "... asli, mouch mel Chine !",
        };
        return c[Random.Range(0, c.Length)];
    }

    static Heros.Fiche Artisan()
    {
        if (ficheArtisan != null) return ficheArtisan;
        ficheArtisan = new Heros.Fiche
        {
            id = "artisan", nom = "3am Bechir", titre = "L'ARTISAN", demarche = Heros.Demarche.Canne, theme = StyleUI.Ocre,
            look = new Heros.Look
            {
                peau = new Color(0.68f, 0.5f, 0.36f), cheveux = Heros.Cheveux.Blancs, couleurCheveux = new Color(0.85f, 0.85f, 0.83f),
                coiffe = Heros.Coiffe.Chechia, couleurCoiffe = new Color(0.62f, 0.07f, 0.08f),
                haut = Heros.Haut.ChemiseGilet, haut1 = new Color(0.92f, 0.9f, 0.84f), haut2 = new Color(0.45f, 0.28f, 0.16f),
                bas = Heros.Bas.Sarouel, couleurBas = new Color(0.4f, 0.36f, 0.3f),
                chaussures = Heros.Chaussures.Balgha, couleurChaussures = new Color(0.9f, 0.76f, 0.3f),
                accessoires = Heros.Accessoire.Lunettes, moustache = true, rides = true, ventre = 0.4f, taille = 0.95f,
            },
        };
        return ficheArtisan;
    }

    // ------------------------------------------------------------------ Deplacement et camera

    void Update()
    {
        var kb = Keyboard.current;
        if (heros == null) return;
        if (mode == Mode.Promenade)
        {
            Vector3 dir = Vector3.zero;
            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) dir.z += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) dir.z -= 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) dir.x -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) dir.x += 1f;
            }
            if (dir.sqrMagnitude > 0.01f) { cibleMarche = null; Avancer(dir.normalized); }
            else if (cibleMarche.HasValue)
            {
                Vector3 d = cibleMarche.Value - heros.transform.position;
                d.y = 0f;
                // arrive (ou bloque par un meuble depuis trop longtemps)
                if (d.magnitude < 0.15f || Time.time - debutMarche > 6f)
                {
                    cibleMarche = null;
                    heros.Jouer(HerosVivant.Anim.Attente);
                    if (cibleStation != null) { Essayage(cibleStation.partie); cibleStation = null; }
                }
                else Avancer(d.normalized);
            }
            else if (heros.Actuelle == HerosVivant.Anim.Marche) heros.Jouer(HerosVivant.Anim.Attente);

            // le meuble le plus proche
            proche = null;
            float min = 1.5f;
            foreach (Station s in stations)
            {
                float d = Vector3.Distance(Plat(heros.transform.position), Plat(Monde(s.point)));
                if (d < min) { min = d; proche = s; }
            }
            if (kb != null && kb.eKey.wasPressedThisFrame && proche != null) Essayage(proche.partie);
            if (kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) && proche != null) Essayage(proche.partie);
            if (kb != null && kb.escapeKey.wasPressedThisFrame) Fermer(false);
        }
        else
        {
            if (kb != null && kb.escapeKey.wasPressedThisFrame) RetourPromenade();
            if (kb != null && kb.leftArrowKey.wasPressedThisFrame) ChangerOnglet(-1);
            if (kb != null && kb.rightArrowKey.wasPressedThisFrame) ChangerOnglet(1);
            if (heros != null) heros.transform.rotation = Quaternion.Euler(0f, 180f + rotationHeros, 0f);
        }
        if (artisan != null && heros != null) artisan.RegarderVers = heros.Os.tete;
    }

    void ChangerOnglet(int d)
    {
        int n = System.Enum.GetValues(typeof(Tenues.Partie)).Length;
        onglet = (Tenues.Partie)(((int)onglet + d + n) % n);
        defilement = 0f;
        SonsJeu.Effet("bip", 0.3f);
    }

    static Vector3 Plat(Vector3 v) { v.y = 0f; return v; }

    // Les meubles qu'on ne traverse pas (cercles : x, z, rayon)
    static readonly Vector3[] obstacles =
    {
        new Vector3(0f, 2.4f, 1.05f),    // la plateforme
        new Vector3(2.9f, 4.1f, 1.0f),   // le comptoir
        new Vector3(-2.5f, 4.2f, 0.8f),  // la table des bijoux
        new Vector3(-5.1f, -0.9f, 0.7f), // le coffre
        new Vector3(5.0f, -0.9f, 0.7f),  // la table des balghas
    };

    void Avancer(Vector3 dir)
    {
        if (heros.Actuelle != HerosVivant.Anim.Marche) heros.Jouer(HerosVivant.Anim.Marche);
        heros.VitesseMarche = 1.8f;
        heros.transform.rotation = Quaternion.RotateTowards(heros.transform.rotation, Quaternion.LookRotation(dir), 540f * Time.deltaTime);
        Vector3 p = heros.transform.position - O + dir * 1.8f * Time.deltaTime;
        p.x = Mathf.Clamp(p.x, -5.2f, 5.2f);
        p.z = Mathf.Clamp(p.z, -3.8f, 4.2f);
        p.y = 0f;
        foreach (Vector3 o in obstacles)
        {
            Vector2 d = new Vector2(p.x - o.x, p.z - o.y);
            float r = o.z + 0.3f;
            if (d.magnitude < r && d.magnitude > 0.001f) { d = d.normalized * r; p.x = o.x + d.x; p.z = o.y + d.y; }
        }
        heros.transform.position = O + p;
    }

    void LateUpdate()
    {
        if (cam == null || heros == null) return;
        CameraJeu.Pause = true;
        Vector3 pos, vise;
        float fov;
        if (mode == Mode.Promenade)
        {
            Vector3 h = heros.transform.position;
            pos = h + new Vector3(0f, 3.1f, -4.6f);
            pos.z = Mathf.Max(pos.z, O.z - 7.5f);
            vise = h + new Vector3(0f, 1.0f, 1.2f);
            fov = 55f;
        }
        else
        {
            Vector3 p = Monde(PLATEFORME);
            float dx = comparer ? -0.55f : 0f;
            pos = p + new Vector3(-0.35f + dx, 1.35f, -4.1f);
            vise = p + new Vector3(0.95f + dx, 0.95f, 0f);
            fov = 42f;
        }
        float k = camPlacee ? 1f - Mathf.Exp(-6f * Time.unscaledDeltaTime) : 1f;
        camPlacee = true;
        posCam = Vector3.Lerp(posCam, pos, k);
        rotCam = Quaternion.Slerp(rotCam, Quaternion.LookRotation(vise - pos), k);
        cam.transform.SetPositionAndRotation(posCam, rotCam);
        cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, fov, k);
    }

    // ------------------------------------------------------------------ Construction de la boutique

    void Construire()
    {
        salle = new GameObject("Hanout de 3am Bechir").transform;
        Transform s = salle;
        ModeleHeros.Atelier a = new ModeleHeros.Atelier(false);
        Material chaux = a.Mat(new Color(0.96f, 0.94f, 0.89f), 0.05f);
        Material bois = a.Mat(new Color(0.42f, 0.26f, 0.14f), 0.25f);
        Material boisFonce = a.Mat(new Color(0.28f, 0.16f, 0.08f), 0.25f);
        Material bleu = a.Mat(new Color(0.05f, 0.36f, 0.66f), 0.3f);
        Material terre = a.Mat(new Color(0.72f, 0.38f, 0.22f), 0.15f);

        // Sol en terre cuite + joints
        P(s, "Sol", new Vector3(0f, -0.1f, 0.5f), new Vector3(12f, 0.2f, 10f), terre);
        Material joint = a.Mat(new Color(0.56f, 0.28f, 0.17f));
        for (int i = -6; i <= 6; i++) P(s, "Joint", new Vector3(i * 0.8f, 0.002f, 0.5f), new Vector3(0.025f, 0.01f, 10f), joint);
        for (int i = -5; i <= 6; i++) P(s, "Joint", new Vector3(0f, 0.002f, i * 0.8f), new Vector3(12f, 0.01f, 0.025f), joint);
        // Murs blancs, soubassement en zellige, plafond a poutres
        P(s, "Mur fond", new Vector3(0f, 2.5f, 5.2f), new Vector3(12f, 5f, 0.3f), chaux);
        P(s, "Mur gauche", new Vector3(-6.1f, 2.5f, 0.5f), new Vector3(0.3f, 5f, 10f), chaux);
        P(s, "Mur droit", new Vector3(6.1f, 2.5f, 0.5f), new Vector3(0.3f, 5f, 10f), chaux);
        Q(s, "Zellige fond", new Vector3(0f, 0.6f, 5.04f), Quaternion.identity, new Vector3(12f, 1.2f, 1f), Zellige(10f));
        Q(s, "Zellige gauche", new Vector3(-5.94f, 0.6f, 0.5f), Quaternion.Euler(0f, -90f, 0f), new Vector3(10f, 1.2f, 1f), Zellige(8.3f));
        Q(s, "Zellige droit", new Vector3(5.94f, 0.6f, 0.5f), Quaternion.Euler(0f, 90f, 0f), new Vector3(10f, 1.2f, 1f), Zellige(8.3f));
        Material frise = a.Mat(new Color(0.07f, 0.33f, 0.62f));
        P(s, "Frise fond", new Vector3(0f, 1.23f, 5.03f), new Vector3(12f, 0.06f, 0.04f), frise);
        P(s, "Frise gauche", new Vector3(-5.93f, 1.23f, 0.5f), new Vector3(0.04f, 0.06f, 10f), frise);
        P(s, "Frise droite", new Vector3(5.93f, 1.23f, 0.5f), new Vector3(0.04f, 0.06f, 10f), frise);
        P(s, "Plafond", new Vector3(0f, 4.6f, 0.5f), new Vector3(12f, 0.1f, 10f), boisFonce);
        for (int i = -2; i <= 4; i++) P(s, "Poutre", new Vector3(0f, 4.45f, i * 1.4f), new Vector3(12f, 0.2f, 0.18f), bois);

        // Porte en bois sculpte (fond, a gauche)
        Transform porte = ModeleHeros.Pivot(s, "Porte sculptee", Monde(new Vector3(-4.3f, 0f, 5.02f)));
        ModeleHeros.Piece(porte, "Encadrement", new Vector3(0f, 1.4f, 0f), new Vector3(1.8f, 2.8f, 0.06f), a.Mat(new Color(0.85f, 0.8f, 0.7f)));
        ModeleHeros.Piece(porte, "Porte", new Vector3(0f, 1.3f, -0.03f), new Vector3(1.4f, 2.6f, 0.06f), bois);
        for (int i = 0; i < 4; i++)
            for (int j = -1; j <= 1; j += 2)
            {
                ModeleHeros.Piece(porte, "Panneau sculpte", new Vector3(j * 0.33f, 0.45f + i * 0.6f, -0.07f), new Vector3(0.5f, 0.48f, 0.03f), boisFonce);
                ModeleHeros.Piece(porte, "Losange", new Vector3(j * 0.33f, 0.45f + i * 0.6f, -0.09f), new Vector3(0.22f, 0.22f, 0.02f), bois).localRotation = Quaternion.Euler(0f, 0f, 45f);
                ModeleHeros.Piece(porte, "Etoile", new Vector3(j * 0.33f, 0.45f + i * 0.6f, -0.1f), new Vector3(0.12f, 0.12f, 0.02f), boisFonce);
            }
        ModeleHeros.Piece(porte, "Arc", new Vector3(0f, 2.6f, -0.03f), new Vector3(1.4f, 0.03f, 1.4f), bois, PrimitiveType.Cylinder).localRotation = Quaternion.Euler(90f, 0f, 0f);
        ModeleHeros.Piece(porte, "Heurtoir", new Vector3(0.45f, 1.25f, -0.1f), new Vector3(0.14f, 0.01f, 0.14f), a.Or(), PrimitiveType.Cylinder).localRotation = Quaternion.Euler(90f, 0f, 0f);

        // Fenetre bleue a moucharabieh (fond, a droite)
        Transform fen = ModeleHeros.Pivot(s, "Fenetre", Monde(new Vector3(4.4f, 2.6f, 5.0f)));
        ModeleHeros.Piece(fen, "Cadre", Vector3.zero, new Vector3(1.4f, 1.6f, 0.08f), bleu);
        ModeleHeros.Piece(fen, "Arc", new Vector3(0f, 0.8f, 0f), new Vector3(1.4f, 0.04f, 1.4f), bleu, PrimitiveType.Cylinder).localRotation = Quaternion.Euler(90f, 0f, 0f);
        Material fer = a.Mat(new Color(0.03f, 0.2f, 0.4f));
        for (int i = -3; i <= 3; i++) ModeleHeros.Piece(fen, "Barreau", new Vector3(i * 0.18f, 0.1f, -0.06f), new Vector3(0.03f, 1.6f, 0.03f), fer);
        for (int i = -3; i <= 4; i++) ModeleHeros.Piece(fen, "Barreau", new Vector3(0f, i * 0.2f, -0.06f), new Vector3(1.3f, 0.03f, 0.03f), fer);
        ModeleHeros.Piece(fen, "Lumiere du dehors", new Vector3(0f, 0f, 0.03f), new Vector3(1.3f, 1.5f, 0.01f), ModeleHeros.Lumineux(new Color(0.3f, 0.45f, 0.9f), 1.2f));

        // Kilims (sol et mur)
        Material kRouge = a.Mat(new Color(0.62f, 0.12f, 0.12f)), kBleu = a.Mat(new Color(0.1f, 0.28f, 0.55f)), kOcre = a.Mat(new Color(0.9f, 0.68f, 0.28f));
        P(s, "Kilim", new Vector3(0f, 0.012f, -1.0f), new Vector3(3.6f, 0.01f, 4.2f), kRouge);
        for (int i = 0; i < 5; i++) P(s, "Kilim bande", new Vector3(0f, 0.02f, -2.6f + i * 0.8f), new Vector3(3.4f, 0.01f, 0.12f), i % 2 == 0 ? kOcre : kBleu);
        for (int i = 0; i < 4; i++) P(s, "Kilim losange", new Vector3(0f, 0.025f, -2.2f + i * 0.8f), new Vector3(0.35f, 0.01f, 0.35f), kOcre).localRotation = Quaternion.Euler(0f, 45f, 0f);
        Transform km = ModeleHeros.Pivot(s, "Kilim au mur", Monde(new Vector3(-5.92f, 2.9f, -0.8f)));
        ModeleHeros.Piece(km, "Tapis", Vector3.zero, new Vector3(0.03f, 1.6f, 2.4f), kRouge);
        for (int i = -2; i <= 2; i++) ModeleHeros.Piece(km, "Motif", new Vector3(0.02f, i * 0.28f, 0f), new Vector3(0.02f, 0.08f, 2.2f), i % 2 == 0 ? kOcre : kBleu);
        for (int i = -1; i <= 1; i++) ModeleHeros.Piece(km, "Losange", new Vector3(0.03f, 0f, i * 0.7f), new Vector3(0.02f, 0.4f, 0.4f), kOcre).localRotation = Quaternion.Euler(45f, 0f, 0f);

        // ETAGERE DES CHECHIAS ET FOULARDS (mur gauche)
        Transform et = ModeleHeros.Pivot(s, "Etagere chechias", Monde(new Vector3(-5.75f, 0f, 2.5f)));
        for (int i = 0; i < 4; i++)
        {
            float y = 0.9f + i * 0.55f;
            ModeleHeros.Piece(et, "Planche", new Vector3(0.2f, y, 0f), new Vector3(0.45f, 0.05f, 2.2f), bois);
            for (int j = 0; j < 5; j++)
            {
                bool chechia = i % 2 == 0;
                Color c = chechia ? (j % 3 == 0 ? new Color(0.5f, 0.06f, 0.1f) : new Color(0.75f, 0.08f, 0.08f))
                                  : new[] { new Color(0.55f, 0.13f, 0.3f), new Color(0.1f, 0.3f, 0.6f), new Color(0.86f, 0.36f, 0.12f), new Color(0.95f, 0.8f, 0.2f), new Color(0.2f, 0.5f, 0.35f) }[j];
                if (chechia)
                    for (int k = 0; k < 3; k++)
                        ModeleHeros.Piece(et, "Chechia", new Vector3(0.22f, y + 0.07f + k * 0.08f, -0.85f + j * 0.42f), new Vector3(0.21f, 0.04f, 0.21f), a.Mat(c), PrimitiveType.Cylinder);
                else
                    for (int k = 0; k < 3; k++)
                        ModeleHeros.Piece(et, "Foulard plie", new Vector3(0.22f, y + 0.05f + k * 0.05f, -0.85f + j * 0.42f), new Vector3(0.3f, 0.05f, 0.32f), a.Mat(c * (1f - k * 0.08f)));
            }
        }
        for (int j = -1; j <= 1; j += 2) ModeleHeros.Piece(et, "Montant", new Vector3(0.2f, 1.7f, j * 1.12f), new Vector3(0.45f, 3.4f, 0.06f), boisFonce);
        stations.Add(new Station { nom = "Chechias et foulards", invite = "les chechias, foulards et turbans", point = new Vector3(-4.6f, 0f, 2.5f), partie = Tenues.Partie.Coiffe });

        // PORTANT DES JEBBAS ET SEFSERIS (mur droit)
        Transform po = ModeleHeros.Pivot(s, "Portant", Monde(new Vector3(5.3f, 0f, 2.4f)));
        ModeleHeros.Piece(po, "Barre", new Vector3(0f, 2.1f, 0f), new Vector3(0.05f, 0.05f, 2.6f), a.Or());
        for (int j = -1; j <= 1; j += 2) ModeleHeros.Piece(po, "Pied", new Vector3(0f, 1.05f, j * 1.3f), new Vector3(0.06f, 2.1f, 0.06f), boisFonce);
        Color[] jebbas = { new Color(0.95f, 0.92f, 0.84f), new Color(0.55f, 0.56f, 0.58f), new Color(0.07f, 0.36f, 0.66f), new Color(0.98f, 0.95f, 0.9f), new Color(0.55f, 0.1f, 0.25f), new Color(0.2f, 0.33f, 0.58f) };
        for (int j = 0; j < jebbas.Length; j++)
        {
            float z = -1.1f + j * 0.44f;
            ModeleHeros.Piece(po, "Cintre", new Vector3(0f, 2.02f, z), new Vector3(0.36f, 0.025f, 0.02f), boisFonce);
            ModeleHeros.Piece(po, "Habit", new Vector3(0f, 1.45f, z), new Vector3(0.42f, 1.1f, 0.08f), a.Mat(jebbas[j]));
            ModeleHeros.Piece(po, "Broderie", new Vector3(-0.045f, 1.6f, z), new Vector3(0.02f, 0.7f, 0.085f), a.Mat(j == 2 ? Color.white : new Color(0.85f, 0.65f, 0.25f), 0.5f));
        }
        stations.Add(new Station { nom = "Jebbas, sefseris, vestes", invite = "les jebbas, sefseris et vestes brodees", point = new Vector3(4.3f, 0f, 2.4f), partie = Tenues.Partie.Haut });

        // COFFRE A FOUTAS ET SAROUELS (gauche, devant)
        Transform co = ModeleHeros.Pivot(s, "Coffre", Monde(new Vector3(-5.1f, 0f, -0.9f)));
        ModeleHeros.Piece(co, "Coffre", new Vector3(0f, 0.35f, 0f), new Vector3(0.9f, 0.7f, 1.3f), boisFonce);
        ModeleHeros.Piece(co, "Ferrures", new Vector3(0f, 0.35f, 0f), new Vector3(0.92f, 0.06f, 1.32f), a.Mat(new Color(0.7f, 0.45f, 0.2f), 0.7f));
        for (int k = 0; k < 4; k++)
        {
            Color c = new[] { new Color(0.75f, 0.1f, 0.1f), new Color(0.07f, 0.36f, 0.66f), new Color(0.86f, 0.82f, 0.72f), new Color(0.36f, 0.42f, 0.22f) }[k];
            ModeleHeros.Piece(co, "Fouta pliee", new Vector3(0f, 0.75f + k * 0.07f, 0f), new Vector3(0.7f, 0.07f, 0.9f), a.Mat(c));
            ModeleHeros.Piece(co, "Rayure", new Vector3(0f, 0.75f + k * 0.07f, 0f), new Vector3(0.71f, 0.072f, 0.06f), a.Mat(Color.white));
        }
        stations.Add(new Station { nom = "Foutas, sarouels, jupes", invite = "les foutas, sarouels et jupes", point = new Vector3(-4.0f, 0f, -0.9f), partie = Tenues.Partie.Bas });

        // TABLE DES BALGHAS (droite, devant)
        Transform tb = ModeleHeros.Pivot(s, "Table balghas", Monde(new Vector3(5.0f, 0f, -0.9f)));
        ModeleHeros.Piece(tb, "Table", new Vector3(0f, 0.5f, 0f), new Vector3(0.9f, 0.06f, 1.3f), bois);
        for (int j = -1; j <= 1; j += 2) for (int k = -1; k <= 1; k += 2)
                ModeleHeros.Piece(tb, "Pied", new Vector3(j * 0.38f, 0.25f, k * 0.58f), new Vector3(0.06f, 0.5f, 0.06f), boisFonce);
        Color[] balghas = { new Color(0.92f, 0.78f, 0.3f), new Color(0.5f, 0.06f, 0.1f), new Color(0.92f, 0.72f, 0.25f), new Color(0.96f, 0.96f, 0.96f) };
        for (int j = 0; j < balghas.Length; j++)
            for (int k = -1; k <= 1; k += 2)
            {
                Transform b = ModeleHeros.Piece(tb, "Balgha", new Vector3(k * 0.07f - 0.1f, 0.56f, -0.45f + j * 0.3f), new Vector3(0.11f, 0.05f, 0.25f), a.Mat(balghas[j], 0.45f));
                b.localRotation = Quaternion.Euler(0f, 70f, 0f);
            }
        // un couffin plein de babouches au pied de la table
        ModeleHeros.Piece(tb, "Couffin", new Vector3(-0.5f, 0.22f, 0.8f), new Vector3(0.5f, 0.22f, 0.5f), a.Mat(new Color(0.8f, 0.66f, 0.4f)), PrimitiveType.Cylinder);
        ModeleHeros.Piece(tb, "Rayure", new Vector3(-0.5f, 0.3f, 0.8f), new Vector3(0.51f, 0.04f, 0.51f), a.Mat(new Color(0.75f, 0.12f, 0.12f)), PrimitiveType.Cylinder);
        stations.Add(new Station { nom = "Balghas et chaussures", invite = "les balghas et les chaussures", point = new Vector3(3.9f, 0f, -0.9f), partie = Tenues.Partie.Chaussures });

        // PLATEAU DE BIJOUX (fond, a gauche du miroir)
        Transform bj = ModeleHeros.Pivot(s, "Bijoux", Monde(new Vector3(-2.5f, 0f, 4.2f)));
        ModeleHeros.Piece(bj, "Gueridon", new Vector3(0f, 0.4f, 0f), new Vector3(0.18f, 0.4f, 0.18f), bois, PrimitiveType.Cylinder);
        ModeleHeros.Piece(bj, "Plateau en cuivre", new Vector3(0f, 0.82f, 0f), new Vector3(1.1f, 0.03f, 1.1f), ModeleHeros.Creer(new Color(0.75f, 0.45f, 0.22f), 0.75f, 0.9f), PrimitiveType.Cylinder);
        for (int i = 0; i < 14; i++)
        {
            float an = i / 14f * Mathf.PI * 2f;
            ModeleHeros.Piece(bj, "Perle", new Vector3(Mathf.Cos(an) * 0.3f, 0.86f, Mathf.Sin(an) * 0.3f), Vector3.one * 0.045f, a.Or(), PrimitiveType.Sphere);
        }
        ModeleHeros.Piece(bj, "Khomsa", new Vector3(0f, 0.9f, 0f), new Vector3(0.12f, 0.12f, 0.02f), a.Or());
        ModeleHeros.Piece(bj, "Bracelet", new Vector3(0.18f, 0.86f, -0.1f), new Vector3(0.14f, 0.01f, 0.14f), a.Argent(), PrimitiveType.Cylinder);
        stations.Add(new Station { nom = "Bijoux et accessoires", invite = "les bijoux et accessoires", point = new Vector3(-2.5f, 0f, 3.1f), partie = Tenues.Partie.Accessoire });

        // LE COMPTOIR, la cage a oiseaux, le the... et 3am Bechir
        Transform ct = ModeleHeros.Pivot(s, "Comptoir", Monde(new Vector3(2.9f, 0f, 4.1f)));
        ModeleHeros.Piece(ct, "Comptoir", new Vector3(0f, 0.5f, 0f), new Vector3(1.8f, 1f, 0.6f), bois);
        Transform zc = ModeleHeros.Piece(ct, "Zellige comptoir", new Vector3(0f, 0.45f, -0.305f), new Vector3(1.7f, 0.7f, 1f), Zellige(2.4f), PrimitiveType.Quad);
        zc.localRotation = Quaternion.identity;
        ModeleHeros.Piece(ct, "Dessus", new Vector3(0f, 1.02f, 0f), new Vector3(1.9f, 0.05f, 0.7f), boisFonce);
        // cage a oiseaux de Sidi Bou Said (blanche et bleue)
        Material cage = a.Mat(Color.white, 0.4f), cageB = a.Mat(new Color(0.07f, 0.36f, 0.66f), 0.4f);
        ModeleHeros.Piece(ct, "Socle cage", new Vector3(-0.55f, 1.07f, 0f), new Vector3(0.35f, 0.03f, 0.35f), cageB, PrimitiveType.Cylinder);
        for (int i = 0; i < 10; i++)
        {
            float an = i / 10f * Mathf.PI * 2f;
            ModeleHeros.Piece(ct, "Barreau cage", new Vector3(-0.55f + Mathf.Cos(an) * 0.16f, 1.27f, Mathf.Sin(an) * 0.16f), new Vector3(0.01f, 0.4f, 0.01f), cage);
        }
        ModeleHeros.Piece(ct, "Dome", new Vector3(-0.55f, 1.47f, 0f), new Vector3(0.34f, 0.24f, 0.34f), cage, PrimitiveType.Sphere);
        ModeleHeros.Piece(ct, "Anneau", new Vector3(-0.55f, 1.6f, 0f), new Vector3(0.08f, 0.01f, 0.08f), cageB, PrimitiveType.Cylinder);
        // le the (theiere + verres)
        ModeleHeros.Piece(ct, "Plateau the", new Vector3(0.45f, 1.06f, 0f), new Vector3(0.4f, 0.01f, 0.4f), ModeleHeros.Creer(new Color(0.8f, 0.8f, 0.82f), 0.8f, 0.9f), PrimitiveType.Cylinder);
        ModeleHeros.Piece(ct, "Theiere", new Vector3(0.45f, 1.15f, 0f), new Vector3(0.14f, 0.16f, 0.14f), ModeleHeros.Creer(new Color(0.85f, 0.85f, 0.87f), 0.85f, 0.9f), PrimitiveType.Sphere);
        for (int i = 0; i < 3; i++)
            ModeleHeros.Piece(ct, "Verre de the", new Vector3(0.3f + i * 0.12f, 1.1f, -0.12f), new Vector3(0.045f, 0.04f, 0.045f), a.Mat(new Color(0.55f, 0.2f, 0.05f), 0.9f), PrimitiveType.Cylinder);
        artisan = HerosVivant.Creer(Artisan(), Monde(new Vector3(2.9f, 0f, 4.75f)), Quaternion.Euler(0f, 180f, 0f), s);

        // LA PLATEFORME ET LE MIROIR
        Transform pf = ModeleHeros.Pivot(s, "Plateforme", Monde(new Vector3(PLATEFORME.x, 0f, PLATEFORME.z)));
        ModeleHeros.Piece(pf, "Socle", new Vector3(0f, 0.12f, 0f), new Vector3(1.9f, 0.12f, 1.9f), boisFonce, PrimitiveType.Cylinder);
        ModeleHeros.Piece(pf, "Anneau dore", new Vector3(0f, 0.245f, 0f), new Vector3(1.94f, 0.012f, 1.94f), a.Or(), PrimitiveType.Cylinder);
        ModeleHeros.Piece(pf, "Zellige", new Vector3(0f, 0.252f, 0f), new Vector3(1.7f, 0.004f, 1.7f), Zellige(4f), PrimitiveType.Cylinder);
        Transform mi = ModeleHeros.Pivot(s, "Miroir", Monde(new Vector3(0f, 0f, 4.95f)));
        ModeleHeros.Piece(mi, "Cadre", new Vector3(0f, 1.55f, 0.02f), new Vector3(1.7f, 2.7f, 0.08f), a.Or());
        ModeleHeros.Piece(mi, "Arc cadre", new Vector3(0f, 2.9f, 0.02f), new Vector3(1.7f, 0.04f, 1.7f), a.Or(), PrimitiveType.Cylinder).localRotation = Quaternion.Euler(90f, 0f, 0f);
        ModeleHeros.Piece(mi, "Bois sculpte", new Vector3(0f, 1.55f, 0.04f), new Vector3(1.9f, 2.9f, 0.04f), boisFonce);
        rtMiroir = new RenderTexture(512, 768, 16) { name = "Miroir" };
        rtMiroir.Create();
        Material verre = MatMiroir(rtMiroir);
        ModeleHeros.Piece(mi, "Glace", new Vector3(0f, 1.5f, -0.03f), new Vector3(1.4f, 2.4f, 1f), verre, PrimitiveType.Quad);
        camMiroir = new GameObject("Camera du miroir").AddComponent<Camera>();
        camMiroir.transform.SetParent(mi, false);
        camMiroir.transform.localPosition = new Vector3(0f, 1.5f, -0.1f);
        camMiroir.transform.localRotation = Quaternion.Euler(4f, 180f, 0f);
        camMiroir.fieldOfView = 48f;
        camMiroir.nearClipPlane = 0.15f;
        camMiroir.farClipPlane = 20f;
        camMiroir.clearFlags = CameraClearFlags.SolidColor;
        camMiroir.backgroundColor = new Color(0.1f, 0.08f, 0.06f);
        camMiroir.depth = -60;
        camMiroir.targetTexture = rtMiroir;
        stations.Add(new Station { nom = "Le miroir", invite = "ta tenue devant le miroir", point = new Vector3(0f, 0f, 1.0f), partie = Tenues.Partie.Haut });

        // Jarres, couffins, plantes
        foreach (Vector3 p in new[] { new Vector3(-5.4f, 0f, 4.6f), new Vector3(5.4f, 0f, 4.6f), new Vector3(-5.4f, 0f, -3.4f), new Vector3(5.4f, 0f, -3.4f) })
        {
            P(s, "Jarre", p + new Vector3(0f, 0.45f, 0f), new Vector3(0.6f, 0.9f, 0.6f), a.Mat(new Color(0.78f, 0.42f, 0.24f)), PrimitiveType.Sphere);
            P(s, "Col jarre", p + new Vector3(0f, 0.95f, 0f), new Vector3(0.3f, 0.12f, 0.3f), a.Mat(new Color(0.7f, 0.36f, 0.2f)), PrimitiveType.Cylinder);
            P(s, "Motif jarre", p + new Vector3(0f, 0.55f, 0f), new Vector3(0.61f, 0.04f, 0.61f), a.Mat(new Color(0.1f, 0.25f, 0.5f)), PrimitiveType.Cylinder);
            P(s, "Plante", p + new Vector3(0f, 1.25f, 0f), new Vector3(0.6f, 0.5f, 0.6f), a.Mat(new Color(0.18f, 0.45f, 0.2f)), PrimitiveType.Sphere);
        }

        // Lanternes en cuivre + lumieres chaudes
        foreach (Vector3 p in new[] { new Vector3(-2.8f, 3.3f, 0.3f), new Vector3(2.8f, 3.3f, 0.3f), new Vector3(0f, 3.5f, 3.4f), new Vector3(0f, 3.3f, -2.6f) })
        {
            Transform l = ModeleHeros.Pivot(s, "Lanterne", Monde(p));
            Lanterne(l);
            ModeleHeros.Piece(l, "Chaine", new Vector3(0f, 0.95f, 0f), new Vector3(0.02f, 0.4f, 0.02f), a.Mat(new Color(0.3f, 0.2f, 0.1f)));
            Lumiere(s, Monde(p + new Vector3(0f, 0.2f, 0f)), new Color(1f, 0.62f, 0.3f), 2.4f, 8f);
        }
        Lumiere(s, Monde(new Vector3(0f, 2.6f, -3.5f)), new Color(1f, 0.92f, 0.82f), 2.2f, 12f);
        Lumiere(s, Monde(new Vector3(4.4f, 2.6f, 4.4f)), new Color(0.4f, 0.55f, 1f), 1.2f, 6f);
        Light spot = new GameObject("Projecteur plateforme").AddComponent<Light>();
        spot.transform.SetParent(s, false);
        spot.type = LightType.Spot;
        spot.transform.position = Monde(PLATEFORME + new Vector3(0f, 3.6f, -1.6f));
        spot.transform.LookAt(Monde(PLATEFORME + Vector3.up));
        spot.spotAngle = 45f;
        spot.range = 10f;
        spot.intensity = 6f;
        spot.color = new Color(1f, 0.93f, 0.82f);
        spot.shadows = LightShadows.Soft;
    }

    void P(Transform s, string n, Vector3 local, Vector3 taille, Material m, PrimitiveType t = PrimitiveType.Cube)
    {
        ModeleHeros.Piece(s, n, Monde(local), taille, m, t);
    }

    Transform P(Transform s, string n, Vector3 local, Vector3 taille, Material m)
    {
        return ModeleHeros.Piece(s, n, Monde(local), taille, m);
    }

    void Q(Transform s, string n, Vector3 local, Quaternion r, Vector3 taille, Material m)
    {
        Transform q = ModeleHeros.Piece(s, n, Monde(local), taille, m, PrimitiveType.Quad);
        q.rotation = r;
    }

    static Material Zellige(float rep)
    {
        Material m = ModeleHeros.Creer(Color.white, 0.6f, 0f);
        m.mainTexture = StyleUI.Zellige;
        if (m.HasProperty("_BaseMap")) { m.SetTexture("_BaseMap", StyleUI.Zellige); m.SetTextureScale("_BaseMap", new Vector2(rep, 1f)); }
        m.mainTextureScale = new Vector2(rep, 1f);
        return m;
    }

    static Material MatMiroir(Texture t)
    {
        Shader sh = Shader.Find("Universal Render Pipeline/Unlit");
        if (sh == null) sh = Shader.Find("Unlit/Texture");
        Material m = sh != null ? new Material(sh) : ModeleHeros.Creer(Color.white, 0.9f, 0f);
        m.mainTexture = t;
        if (m.HasProperty("_BaseMap")) { m.SetTexture("_BaseMap", t); m.SetTextureScale("_BaseMap", new Vector2(-1f, 1f)); m.SetTextureOffset("_BaseMap", new Vector2(1f, 0f)); }
        m.mainTextureScale = new Vector2(-1f, 1f);
        m.mainTextureOffset = new Vector2(1f, 0f);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", new Color(0.92f, 0.95f, 1f));
        return m;
    }

    static void Lumiere(Transform s, Vector3 pos, Color c, float i, float portee)
    {
        Light l = new GameObject("Lumiere").AddComponent<Light>();
        l.transform.SetParent(s, true);
        l.transform.position = pos;
        l.type = LightType.Point;
        l.color = c;
        l.intensity = i;
        l.range = portee;
    }

    static void Lanterne(Transform l)
    {
        Material cuivre = ModeleHeros.Creer(new Color(0.72f, 0.42f, 0.2f), 0.7f, 0.85f);
        Material verre = ModeleHeros.Lumineux(new Color(1f, 0.55f, 0.18f), 3f);
        Material verre2 = ModeleHeros.Lumineux(new Color(0.85f, 0.15f, 0.2f), 2f);
        ModeleHeros.Piece(l, "Fond", new Vector3(0f, 0f, 0f), new Vector3(0.22f, 0.04f, 0.22f), cuivre, PrimitiveType.Cylinder);
        ModeleHeros.Piece(l, "Verre", new Vector3(0f, 0.28f, 0f), new Vector3(0.2f, 0.24f, 0.2f), verre, PrimitiveType.Cylinder);
        for (int i = 0; i < 6; i++)
        {
            float an = i * 60f;
            ModeleHeros.Piece(l, "Montant", Quaternion.Euler(0f, an, 0f) * new Vector3(0.105f, 0.28f, 0f), new Vector3(0.018f, 0.5f, 0.018f), cuivre);
            ModeleHeros.Piece(l, "Vitrail", Quaternion.Euler(0f, an + 30f, 0f) * new Vector3(0.103f, 0.28f, 0f), new Vector3(0.006f, 0.06f, 0.06f), i % 2 == 0 ? verre2 : verre)
                .localRotation = Quaternion.Euler(0f, an + 30f, 45f);
        }
        ModeleHeros.Piece(l, "Toit", new Vector3(0f, 0.56f, 0f), new Vector3(0.28f, 0.1f, 0.28f), cuivre, PrimitiveType.Sphere);
        ModeleHeros.Piece(l, "Pointe", new Vector3(0f, 0.66f, 0f), new Vector3(0.04f, 0.08f, 0.04f), cuivre, PrimitiveType.Cylinder);
    }

    // ------------------------------------------------------------------ Ecran

    void Message(string t, Color c) { message = t; couleurMessage = c; finMessage = Time.unscaledTime + 3f; }

    void OnGUI()
    {
        if (heros == null) return;
        float W = Screen.width, H = Screen.height, u = StyleUI.Unite;
        StyleUI.Image(new Rect(0, 0, W, H), StyleUI.Vignette, Color.white);
        StyleUI.Rectangle(new Rect(0, 0, W, u * 2.2f), Color.black);
        StyleUI.Rectangle(new Rect(0, H - u * 2.2f, W, u * 2.2f), Color.black);
        StyleUI.BandeZellige(new Rect(0, u * 2.2f, W, u * 0.8f), 0.85f);
        if (mode == Mode.Promenade) EcranPromenade(W, H, u);
        else EcranEssayage(W, H, u);

        // la parole de l'artisan
        float tp = Time.unscaledTime - debutParole;
        if (!string.IsNullOrEmpty(parole) && tp < 5f)
        {
            float a = Mathf.Clamp01(tp / 0.2f) * Mathf.Clamp01((5f - tp) / 0.4f);
            Color av = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, a);
            Vector2 pointe = new Vector2(W * 0.5f, H * 0.4f);
            if (artisan != null && cam != null)
            {
                Vector3 sp = cam.WorldToScreenPoint(artisan.PointAuDessus);
                if (sp.z > 0f) pointe = new Vector2(sp.x, H - sp.y);
            }
            float lb = Mathf.Min(30f * u, W * 0.3f);
            Rect r = new Rect(mode == Mode.Essayage ? u * 3f : Mathf.Clamp(pointe.x - lb * 0.5f, u * 2f, W - lb - u * 2f), mode == Mode.Essayage ? u * 5.5f : Mathf.Max(u * 12f, pointe.y - u * 12f), lb, u * 8f);
            StyleUI.Bulle(r, "3am Bechir, l'artisan", "« " + StyleUI.Machine(parole, tp) + " »", StyleUI.Ocre, mode == Mode.Essayage ? new Vector2(r.x + u * 3f, r.yMax + u * 2f) : pointe);
            GUI.color = av;
        }
        if (Time.unscaledTime < finMessage)
        {
            GUIStyle m = StyleUI.Texte(2.1f, couleurMessage, TextAnchor.MiddleCenter, true);
            StyleUI.Ombre(new Rect(0, H - u * 9f, mode == Mode.Essayage ? W * 0.55f : W, u * 3f), message, m, 2f, 0.85f);
        }
    }

    void AfficherArgent(float W, float u)
    {
        if (!OptionsJeu.Actuel.avecArgent) return;
        string ar = global::Argent.Texte(global::Argent.Total);
        GUIStyle s = StyleUI.Texte(2.2f, StyleUI.Vert, TextAnchor.MiddleCenter, true);
        float l = s.CalcSize(new GUIContent(ar)).x + u * 3f;
        Rect r = new Rect(W - l - u * 2.5f, u * 4f, l, u * 4f);
        StyleUI.Panneau(r, StyleUI.A(StyleUI.Nuit, 0.8f));
        StyleUI.Cadre(r, StyleUI.A(StyleUI.Vert, 0.5f));
        GUI.Label(r, ar, s);
    }

    void EcranPromenade(float W, float H, float u)
    {
        float a = Mathf.Clamp01((Time.unscaledTime - debut) / 0.6f);
        GUI.Label(new Rect(u * 3f, u * 4f, W, u * 2f), "BOUTIQUE ARTISANALE", StyleUI.Texte(1.4f, StyleUI.A(StyleUI.Ocre, a), TextAnchor.UpperLeft, true));
        StyleUI.Ombre(new Rect(u * 3f, u * 5.8f, W, u * 6f), "LE HANOUT DE 3AM BECHIR", StyleUI.Texte(4.2f, StyleUI.A(StyleUI.Creme, a), TextAnchor.UpperLeft, false, true), 3f, 0.8f);
        GUI.Label(new Rect(u * 3f, u * 11.2f, W, u * 2.4f), "Tenues tunisiennes faites a la main, pour " + fiche.nom,
                  StyleUI.Texte(1.5f, StyleUI.A(StyleUI.Creme, 0.75f * a), TextAnchor.UpperLeft));
        AfficherArgent(W, u);

        // les meubles (clic = y aller)
        float y = u * 15f;
        GUI.Label(new Rect(u * 3f, y, u * 40f, u * 2f), "DANS LA BOUTIQUE", StyleUI.Texte(1.2f, StyleUI.A(StyleUI.Or, 0.85f), TextAnchor.UpperLeft, true));
        y += u * 2.4f;
        for (int i = 0; i < stations.Count; i++)
        {
            Station s = stations[i];
            if (StyleUI.BoutonMenu(new Rect(u * 3.6f, y, u * 30f, u * 3.6f), "station" + i, s.nom.ToUpper(), null, i % 2 == 0 ? StyleUI.Bleu : StyleUI.Ocre))
            {
                cibleMarche = Monde(s.point);
                cibleStation = s;
                debutMarche = Time.time;
            }
            y += u * 4.1f;
        }

        // boutons a droite
        if (StyleUI.BoutonPetit(new Rect(W - u * 30f, u * 9f, u * 27.5f, u * 4f), "atelier", "ATELIER DU PICK-UP  →", StyleUI.Ocre))
        { Fermer(true); return; }
        if (StyleUI.BoutonPetit(new Rect(W - u * 30f, u * 13.6f, u * 27.5f, u * 3.4f), "sortir", "SORTIR  [Echap]", StyleUI.Creme))
        { Fermer(false); return; }
        GUI.Label(new Rect(W - u * 30f, u * 17.6f, u * 27.5f, u * 6f), "Atelier : moteur, peinture, jantes,\naccessoires et CACHETTE du pick-up.",
                  StyleUI.Texte(1.25f, StyleUI.A(StyleUI.Creme, 0.6f), TextAnchor.UpperLeft, false, false, true));

        // invitation pres d'un meuble
        if (proche != null)
        {
            string t = "E  :  essayer " + proche.invite;
            GUIStyle st = StyleUI.Texte(2f, StyleUI.Creme, TextAnchor.MiddleCenter, true);
            float l = st.CalcSize(new GUIContent(t)).x + u * 4f;
            Rect r = new Rect((W - l) / 2f, H - u * 14f, l, u * 4.6f);
            StyleUI.Panneau(r, StyleUI.A(StyleUI.Nuit, 0.85f));
            StyleUI.Cadre(r, StyleUI.Or);
            GUI.Label(r, t, st);
            if (GUI.Button(r, GUIContent.none, GUIStyle.none)) Essayage(proche.partie);
        }
        GUI.Label(new Rect(0, H - u * 2.2f, W, u * 2.2f), "ZQSD / fleches : marcher   ·   clic sur un meuble : y aller   ·   E : essayer   ·   ECHAP : sortir",
                  StyleUI.Texte(1.25f, StyleUI.A(StyleUI.Creme, 0.65f), TextAnchor.MiddleCenter));
    }

    static readonly string[] nomsOnglets = { "COIFFES", "HAUTS", "BAS", "PIEDS", "ACCESS." };

    void EcranEssayage(float W, float H, float u)
    {
        // panneau de droite
        float px = W * 0.56f, pw = W * 0.44f - u * 2.5f, py = u * 4f, ph = H - u * 7f;
        StyleUI.Image(new Rect(W * 0.45f, 0, W * 0.55f, H), StyleUI.DegradeH, StyleUI.A(StyleUI.Nuit, 0f));
        Rect fond = new Rect(px - u * 1.5f, py, pw + u * 1.5f, ph);
        StyleUI.Panneau(fond, StyleUI.A(StyleUI.Nuit, 0.88f));
        StyleUI.Rectangle(new Rect(fond.x + u, fond.y, fond.width - u * 2f, u * 0.35f), StyleUI.Ocre);
        float y = py + u * 1.2f;
        GUI.Label(new Rect(px, y, pw, u * 2f), "LE HANOUT DE 3AM BECHIR", StyleUI.Texte(1.2f, StyleUI.Ocre, TextAnchor.UpperLeft, true));
        // le personnage qu'on habille
        y += u * 1.8f;
        GUI.Label(new Rect(px, y, pw, u * 4.4f), fiche.nom.ToUpper(), StyleUI.Texte(3.4f, StyleUI.Creme, TextAnchor.UpperLeft, false, true));
        if (StyleUI.BoutonPetit(new Rect(px + pw - u * 12.6f, y + u * 0.4f, u * 5.8f, u * 3f), "hprec", "◀", fiche.theme)) ChangerHeros(-1);
        if (StyleUI.BoutonPetit(new Rect(px + pw - u * 6.4f, y + u * 0.4f, u * 5.8f, u * 3f), "hsuiv", "▶", fiche.theme)) ChangerHeros(1);
        y += u * 5f;

        // onglets
        float lo = (pw - u * 0.4f * 4f) / 5f;
        for (int i = 0; i < 5; i++)
        {
            Rect r = new Rect(px + i * (lo + u * 0.4f), y, lo, u * 3.2f);
            bool actif = (int)onglet == i;
            if (StyleUI.BoutonPetit(r, "onglet" + i, nomsOnglets[i], actif ? StyleUI.Or : StyleUI.Creme)) { onglet = (Tenues.Partie)i; defilement = 0f; }
            if (actif) StyleUI.Rectangle(new Rect(r.x + u, r.yMax + u * 0.2f, r.width - u * 2f, u * 0.3f), StyleUI.Or);
        }
        y += u * 4.4f;

        // les articles (2 colonnes, on fait defiler avec la molette)
        List<Tenues.Article> liste = Tenues.De(onglet, fiche);
        float hz = ph - (y - py) - u * 13.5f;
        Rect zone = new Rect(px, y, pw, hz);
        float lc = (pw - u) / 2f, hc = u * 8.6f;
        float total = Mathf.Ceil(liste.Count / 2f) * (hc + u * 0.8f);
        if (Event.current.type == EventType.ScrollWheel && zone.Contains(Event.current.mousePosition))
        {
            defilement = Mathf.Clamp(defilement + Event.current.delta.y * u * 1.5f, 0f, Mathf.Max(0f, total - hz));
            Event.current.Use();
        }
        GUI.BeginGroup(zone);
        for (int i = 0; i < liste.Count; i++)
        {
            Tenues.Article art = liste[i];
            Rect r = new Rect((i % 2) * (lc + u), (i / 2) * (hc + u * 0.8f) - defilement, lc, hc);
            if (r.yMax < 0f || r.y > hz) continue;
            bool porte = Porte(art), achete = Tenues.Achete(art);
            bool dessus = r.Contains(Event.current.mousePosition);
            float s = StyleUI.Survol("art" + art.id, dessus || porte);
            StyleUI.Panneau(r, StyleUI.A(Color.Lerp(new Color(0.09f, 0.09f, 0.12f), art.couleur, 0.1f + s * 0.1f), 0.95f));
            if (porte) StyleUI.Cadre(r, StyleUI.Or); else if (dessus) StyleUI.Cadre(r, StyleUI.A(StyleUI.Ocre, 0.7f));
            // pastille de couleur (tissu)
            Rect rp = new Rect(r.x + u * 0.8f, r.y + u * 0.8f, u * 5f, hc - u * 1.6f);
            StyleUI.Panneau(rp, art.couleur);
            StyleUI.Image(new Rect(rp.x, rp.yMax - u * 1f, rp.width, u * 1f), StyleUI.Zellige, StyleUI.A(Color.white, 0.6f));
            StyleUI.Cadre(rp, StyleUI.A(Color.white, 0.3f));
            float tx = rp.xMax + u * 0.9f, tl = r.xMax - tx - u * 0.6f;
            GUI.Label(new Rect(tx, r.y + u * 0.6f, tl, u * 2.6f), art.nom, StyleUI.Texte(1.6f, StyleUI.Creme, TextAnchor.UpperLeft, true));
            // la description s'arrete AU-DESSUS de "ACHETE / PORTE / prix" (plus de chevauchement)
            float hd = Mathf.Max(u * 1.2f, (r.yMax - u * 2.6f) - (r.y + u * 3.0f));
            GUIStyle sDet = StyleUI.Texte(1.05f, StyleUI.A(StyleUI.Creme, 0.78f), TextAnchor.UpperLeft, false, false, true);
            sDet.clipping = TextClipping.Clip;
            GUI.Label(new Rect(tx, r.y + u * 3.0f, tl, hd), art.detail, sDet);
            string etat = porte ? "<color=#FFCC52>✔ PORTE</color>" : (achete ? "<color=#7FE0A0>ACHETE</color>" : art.prix + " DT");
            GUI.Label(new Rect(tx, r.yMax - u * 2.4f, tl, u * 2f), etat, StyleUI.Texte(1.4f, StyleUI.Or, TextAnchor.UpperRight, true));
            if (GUI.Button(r, GUIContent.none, GUIStyle.none)) Essayer(art);
        }
        GUI.EndGroup();
        if (total > hz)
            GUI.Label(new Rect(px, zone.yMax, pw, u * 1.8f), "molette : voir plus d'articles", StyleUI.Texte(1.05f, StyleUI.A(StyleUI.Creme, 0.5f), TextAnchor.UpperCenter));

        // en bas : cout et boutons
        float by = py + ph - u * 11.6f;
        int cout = Cout();
        bool change = essai.Signature != sauve.Signature;
        GUI.Label(new Rect(px, by, pw, u * 2.4f), change ? (cout > 0 ? "A payer : <b>" + cout + " DT</b>  (articles pas encore achetes)" : "Tout est deja achete : gratuit !") : "C'est la tenue actuelle de " + fiche.nom,
                  StyleUI.Texte(1.4f, StyleUI.Creme, TextAnchor.UpperLeft, false, false, true));
        by += u * 3f;
        float lb = (pw - u * 1.2f) / 3f;
        if (StyleUI.BoutonPetit(new Rect(px, by, lb, u * 3.2f), "comparer", comparer ? "✔ COMPARER" : "COMPARER", StyleUI.BleuClair))
        { comparer = !comparer; MettreAJourAvant(); }
        if (StyleUI.BoutonPetit(new Rect(px + lb + u * 0.6f, by, lb, u * 3.2f), "annuler", "ANNULER", StyleUI.Creme, change)) Annuler();
        if (StyleUI.BoutonPetit(new Rect(px + 2f * (lb + u * 0.6f), by, lb, u * 3.2f), "origine", "TENUE D'ORIGINE", StyleUI.Creme)) Origine();
        by += u * 3.9f;
        string tg = cout > 0 ? "ACHETER ET GARDER  (" + cout + " DT)" : "GARDER CETTE TENUE";
        if (StyleUI.BoutonAction(new Rect(px, by, pw, u * 4.2f), "garder", tg, StyleUI.Rouge, change)) Garder();

        // a gauche : aide + retour
        if (StyleUI.BoutonPetit(new Rect(u * 3f, H - u * 7.4f, u * 26f, u * 3.4f), "retourb", "←  RETOUR DANS LA BOUTIQUE  [Echap]", StyleUI.Creme))
            RetourPromenade();
        if (comparer)
        {
            GUIStyle et = StyleUI.Texte(1.6f, StyleUI.Creme, TextAnchor.MiddleCenter, true);
            if (cam != null && avant != null)
            {
                Vector3 s1 = cam.WorldToScreenPoint(avant.PointAuDessus);
                Vector3 s2 = cam.WorldToScreenPoint(heros.PointAuDessus);
                Etiquette(new Rect(s1.x - u * 5f, H - s1.y - u * 1.6f, u * 10f, u * 3f), "AVANT", StyleUI.A(StyleUI.Creme, 0.8f), et);
                Etiquette(new Rect(s2.x - u * 5f, H - s2.y - u * 1.6f, u * 10f, u * 3f), "APRES", StyleUI.Or, et);
            }
        }
        // glisser pour faire tourner le personnage
        Event e = Event.current;
        if (e.type == EventType.MouseDrag && e.button == 0 && e.mousePosition.x < px - u * 2f)
        {
            rotationHeros -= e.delta.x * 0.5f;
            e.Use();
        }
        GUI.Label(new Rect(0, H - u * 2.2f, W * 0.55f, u * 2.2f), "clic : essayer   ·   glisse la souris : tourner   ·   ◀ ▶ : rayon   ·   ECHAP : retour",
                  StyleUI.Texte(1.2f, StyleUI.A(StyleUI.Creme, 0.65f), TextAnchor.MiddleCenter));
    }

    static void Etiquette(Rect r, string t, Color c, GUIStyle s)
    {
        StyleUI.Panneau(r, StyleUI.A(StyleUI.Nuit, 0.85f));
        StyleUI.Cadre(r, c);
        s.normal.textColor = c;
        GUI.Label(r, t, s);
    }
}
